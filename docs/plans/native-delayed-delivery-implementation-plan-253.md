# Implementation Plan: Native Delayed Delivery (broker-level scheduling for the message transports)

> **Issue**: [#253](https://github.com/dlrivada/Encina/issues/253)
> **Type**: Feature
> **Verified against**: origin/main `83944e21c` (2026-12-07)
> **Complexity**: High (8 phases, 15 pull requests of 8 to 15 files)
> **Estimated Scope**: about 1,100 lines of production code and 2,800 lines of tests
> **Family**: transport batch (#253, #258, #260, #261, #262). This plan owns the delayed delivery contract; #262 may use it later for MassTransit scheduling.

---

## Summary

The issue asks for broker-side delayed delivery, with the Encina scheduling store as the fallback. State of `origin/main`, read from the publishers:

| Transport | Delay or schedule member today | Cancel today |
|-----------|--------------------------------|--------------|
| Azure Service Bus | `IAzureServiceBusMessagePublisher.ScheduleAsync(message, scheduledEnqueueTime, queueName, messageId)` returns the sequence number (`ScheduleMessageAsync`) | `CancelScheduledAsync(sequenceNumber, queueName)` |
| Amazon SQS | none (`SendMessageRequest` is built without `DelaySeconds`) | none |
| RabbitMQ | none | none |
| Kafka, NATS, MQTT, Redis.PubSub, InMemory | none | none |
| gRPC, GraphQL | request bridges (`GrpcEncinaService`, `GraphQLEncinaBridge`), no publisher | n/a |

Scheduling (`SchedulerOrchestrator`, `IScheduledMessageStore`, `ScheduledMessageProcessor`) dispatches a stored request **in process** through `IEncina`; it does not send anything to a broker. A fallback therefore needs a dispatch path from the store back to a transport (Design Choice 6).

**Affected packages**: `Encina.Messaging` (contract, fallback, diagnostics), `Encina.AzureServiceBus`, `Encina.AmazonSQS`, `Encina.RabbitMQ`, `Encina.Kafka`, `Encina.NATS`, `Encina.MQTT`, `Encina.Redis.PubSub`, `Encina.InMemory`.

**Provider category**: Messaging transports (10 existing, 6 planned; `AGENTS.md` section 5). Eight publishers get a defined behaviour; gRPC and GraphQL are not publishers; planned transports adopt the contract when they land (Design Choice 10, #4874). The existing `IScheduledMessageStore` of all 10 database providers is reused; its `CancelAsync` changes only under the recommendation of Design Choice 13.

**What `CancelAsync` returns today** (read on `origin/main`): ADO.NET and Dapper run `DELETE ... WHERE Id = @MessageId` without reading the row count, MongoDB only logs `DeletedCount == 0`, EF Core returns `Right` when the row is absent and only calls `Remove` (the delete waits for `SaveChangesAsync`). No store reports an unknown id or an already processed message, and a processed row is deleted like a pending one.

**How the acceptance criteria are met** (with the recommended options):

| Criterion of #253 | Met by |
|--------------------|--------|
| `IDelayedDeliveryPublisher` interface | Design Choice 1 option A, Phase 1 |
| Azure Service Bus native | Phase 3 |
| SQS with the 15-minute limit | Phase 4 |
| RabbitMQ delayed message plugin | Design Choice 4 option A, Phase 5 (option B replaces the plugin and the criterion) |
| Fallback to database scheduling | Design Choices 2 and 6, Phase 2 |
| Message cancellation | Design Choices 3 and 13, Phases 2 to 5 |
| Test types, coverage, zero warnings | Phases 1 to 8 |

---

## Design Choices

<details>
<summary><strong>1. Public shape of the delay API (Dilemma D1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A capability interface `IDelayedDeliveryPublisher` in `Encina.Messaging`, inherited by each transport publisher interface** (`IAzureServiceBusMessagePublisher : IDelayedDeliveryPublisher`); constraint `where TMessage : class` as the publishers use | The interface of the acceptance criterion; no ambiguity with several transports; same shape as the batch capability of #252 (its Design Choice 1) | Callers inject the transport interface; eight publishers change |
| **B) A schedule member per publisher, no shared contract** (the shape the plans of #239 and #241 use for `deliverAt`) | Follows each broker's limits | No uniform fallback; the interface criterion is not met |
| **C) One registered `IDelayedDeliveryPublisher` that routes to the configured transport** | Transport-neutral call site | Ambiguous with two transports; a router and route options to design |

### Chosen Option: **A, capability interface inherited by each publisher interface** (recommended, pending the maintainer)

### Rationale

A wins for an application with more than one transport that still wants one fallback and cancellation contract; B wins when every application is tied to one broker; C wins for single-transport applications that never name the broker. #3379 (open) decides the transport contract at large; A stays valid under its options 1B and 1C and would be folded into `IMessageTransport` under 1A.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Broker cannot hold the requested delay (Dilemma D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Fall back to the scheduling store automatically** (`FallbackToSchedulingStore` on once native delay is on) | The call succeeds | Needs a registered store; the delivery path changes without the caller asking |
| **B) Return a `Left` unless the application set `FallbackToSchedulingStore = true`** | Explicit; no hidden database dependency | The SQS 15-minute limit is an error by default |

### Chosen Option: **B, `Left` unless the fallback is turned on** (recommended, pending the maintainer)

### Rationale

B wins for transport-only applications and keeps pay-for-what-you-use (`AGENTS.md` section 1); A wins when portability of the call matters more than knowing which path delivered. Under both, a fallback that cannot be used (no store, no dispatch target) fails at registration or start-up, never at the first call silently.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Cancellation (Dilemma D3)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Every call returns a `DelayedDeliveryHandle`; `CancelAsync` works where the broker (Azure Service Bus) or the store can cancel, otherwise `Left` `delayed_delivery.not_cancellable`** | Native delivery everywhere it exists | SQS and plugin messages cannot be cancelled |
| **B) `DelayedPublishOptions.RequireCancellable` routes to the store when the broker cannot cancel** | Uniform cancellation | Loses native delivery for those messages and needs the store |

### Chosen Option: **A, opaque handle, cancel where possible** (recommended, pending the maintainer)

### Rationale

A wins when most delays are never cancelled (retries, reminders that fire anyway); B wins when timeouts that are usually cancelled are the main use. The handle keeps its parts separate (`Transport`, `Scheduler`, `Destination`, `Id`, `DeliverAtUtc`) and is never one concatenated string, so no two messages map to one handle. What a cancel of an unknown or already delivered message returns is Design Choice 13.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. RabbitMQ delay mechanism (Dilemma D4)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `rabbitmq_delayed_message_exchange` plugin**: Encina declares an `x-delayed-message` exchange from the new option `DelayedExchangeName` and publishes with the `x-delay` header | Arbitrary delay per message; the criterion's wording | Broker plugin to install; delay range, `mandatory` flag behaviour and maintenance state to verify against the plugin README before Phase 5 |
| **B) TTL plus dead-letter exchange with delay buckets** | No plugin, works on managed brokers | One queue per bucket; per-message TTL expires only at the queue head |
| **C) A, but the application declares the exchange; Encina only publishes** | No broker topology owned by the library | First publish fails on a missing exchange |

### Chosen Option: **A, plugin with an Encina-declared exchange** (recommended, pending the maintainer)

### Rationale

A wins where the operator controls the broker; B wins on managed brokers that forbid plugins; C wins where topology is provisioned outside the application. A declaration failure (plugin missing) is a `Left` (`Internal`, ADR-062 R4) and the delay is never silently dropped.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. The existing Azure Service Bus schedule members (Dilemma D5)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Replace `ScheduleAsync` and `CancelScheduledAsync` by the contract members** (queue or topic through `DelayedPublishOptions.Destination`; the handle's `Id` is the sequence number) | One way to schedule; no alias (`AGENTS.md` section 3) | Callers and 6 test files change |
| **B) Keep both** | No change for today's calls | Two surfaces for one feature, which `AGENTS.md` section 3 forbids unless they differ in behaviour |

### Chosen Option: **A, replace** (recommended, pending the maintainer)

### Rationale

A applies only when Design Choice 1 is A or C. Under Design Choice 1 B the current members stay and are the Azure part of B. It is a Dilemma because it rests on D1.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. What the fallback does when the message is due (Dilemma D6)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A scheduled `DelayedTransportPublishCommand` whose handler publishes through the `IOutboxTransportPublisher` adapter of the target transport (#2385)** | Reuses the per-transport adapters; the message reaches the broker | Needs #2385 first |
| **B) The same command with an own `IDelayedDispatchTarget` per transport in this plan** | No dependency on #2385 | A second adapter per transport that does the same job |
| **C) Schedule the notification itself and dispatch in process; the application publishes it** | No new dispatch path | The "fallback" does not publish to the transport, so the caller's contract changes |

### Chosen Option: **A, reuse the #2385 adapters** (recommended, pending the maintainer)

### Rationale

A wins when #2385 lands first (it is planned and in v0.18.0, the milestone of this issue); B wins if #253 must ship before it; C wins only where publishing is the application's job. A `Left` from the adapter fails the scheduled message, which the existing retry policy then retries or dead-letters (`AGENTS.md` section 3).

**Class:** Dilemma

</details>

<details>
<summary><strong>7. Who commits the fallback row (Dilemma D7)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The fallback calls `IScheduledMessageStore.SaveChangesAsync` after scheduling** | The returned handle is durable even outside a handler | Flushes the caller's pending changes with EF Core |
| **B) Leave the commit to the caller's unit of work, as `SchedulerOrchestrator.ScheduleAsync` does** | The row joins the caller's changes | Outside a unit of work the row may never be written while the call reports success |

### Chosen Option: **B, commit stays with the caller** (recommended, pending the maintainer)

### Rationale

B wins when the delayed publish is part of a command handler with a transaction behaviour; A wins for fire-and-schedule calls from background code. The choice covers cancel as well as schedule: EF Core's `AddAsync` and `CancelAsync` change only the context until `SaveChangesAsync`, while ADO.NET, Dapper and MongoDB write at once. The InMemory bus is a singleton and must open its own scope (Phase 7), so under B nothing else could commit that scope: it saves in its own scope even under B. The orchestrator never calls `SaveChangesAsync` itself; this plan claims no atomicity.

**Class:** Dilemma

</details>

<details>
<summary><strong>8. Error codes and categories (Dilemma D8)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `delayed_delivery.unsupported`, `.disabled`, `.exceeds_limit`, `.not_cancellable` are `InvalidRequest`** (the choice of the #239 plan for its delay refusal) | The caller asked for something this transport cannot do | A missing configuration is reported as a client error |
| **B) `unsupported` and `disabled` are `Internal` (R1 configuration), `exceeds_limit` is `Validation`, `not_cancellable` is `Conflict`** | Matches R1 and R3 more closely | `not_cancellable` as a conflict stretches R2 |

### Chosen Option: **B, per-cause categories** (recommended, pending the maintainer)

### Rationale

B wins when the HTTP status must distinguish an operator problem from a bad request; A wins for a uniform client message. `delayed_delivery.invalid_time` is `Validation` (R3), publish and provider failures are `Internal` (R4), a cancel of an unknown id, under Design Choice 13 A, is `scheduling.message_not_found` (`NotFound`, R1); `FailedPrecondition` is not used (R2, before #3420).

**Class:** Dilemma

</details>

<details>
<summary><strong>9. Zero or past delivery time (Dilemma D9)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Reject: `delayed_delivery.invalid_time`**, as `SchedulerOrchestrator` rejects past times and non-positive delays | One rule across native and fallback paths | Callers with computed delays must guard |
| **B) Publish immediately** | Convenient for computed delays | A wrong time goes unnoticed |

### Chosen Option: **A, reject** (recommended, pending the maintainer)

### Rationale

A wins for coherence with the scheduling pattern; B wins for callers that compute "deliver at the deadline, or now if passed".

**Class:** Dilemma

</details>

<details>
<summary><strong>10. Which transports get native delay in this issue (Dilemma D10)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Native: Azure Service Bus, SQS standard queues, RabbitMQ. Fallback or `Left`: Kafka, NATS, MQTT, Redis.PubSub, InMemory** | The issue's list; no unverified broker feature | NATS Server message scheduling (to be verified) stays unused |
| **B) Add NATS JetStream message scheduling and an InMemory `TimeProvider` timer** | More native paths; useful in tests | NATS feature and client support unverified; an in-memory timer loses messages on restart |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

A wins until a NATS Server version and `NATS.Net` support are verified; B wins for test suites that need real delay in memory. SQS FIFO queues do not take a per-message delay and SNS publish has no delay (both to be verified against AWS documentation before Phase 4); both follow Design Choice 2. The planned transports adopt the contract when they land (Pulsar and ActiveMQ plans already carry `deliverAt`); #4874 tracks it.

**Class:** Dilemma

</details>

<details>
<summary><strong>11. Fallback under multi-tenancy before the persisted context exists (Dilemma D11)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) With `MultiTenancyMarker` registered, the fallback refuses with `delayed_delivery.tenant_unavailable` until #1164 restores the context** | Fails closed; no message runs without its tenant | Multi-tenant applications get no fallback until #1164 |
| **B) Allow it; the dispatch runs without tenant until #1164** | Available now | A background dispatch with no tenant context |

### Chosen Option: **A, fail closed** (recommended, pending the maintainer)

### Rationale

A wins for the tenancy rule of `AGENTS.md` section 3 (context missing, gate denies) and is removed by #1164, whose plan on `main` stores a `ContextEnvelope` on scheduled rows and restores it on dispatch; B wins where the transport message carries no tenant at all and the application accepts that. `delayed_delivery.tenant_unavailable` is `InvalidRequest` (R3, missing tenant). If #1164 lands first, this choice disappears.

**Class:** Dilemma

</details>

<details>
<summary><strong>12. How the fallback stores the payload (Dilemma D12)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Serialize the payload with `IMessageSerializer.SerializeAsRuntimeType` before wrapping it in the command** | Decorators such as `EncryptingMessageSerializer` act on the payload type, as `SchedulerOrchestrator` does for requests | The command holds a string, not the object |
| **B) Put the object in the command and let the command be serialized** | Simpler | Attribute-driven encryption looks at the command type, so a marked payload would be stored in plain text |

### Chosen Option: **A, serialize the payload first** (recommended, pending the maintainer)

### Rationale

This choice exists only when Design Choice 6 is A or B, which wrap the payload in a command (under 6 C there is no command), so it rests on a pending Dilemma. A wins when payload types are marked for encryption; B wins only where no payload is ever marked. The orchestrator already serializes a scheduled request by its runtime type for the same reason (`src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs`; the open bug #3780 records the case).

**Class:** Dilemma

</details>

<details>
<summary><strong>13. Cancel of an unknown or already delivered message (Dilemma D13)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Change `IScheduledMessageStore.CancelAsync` on all 10 providers: it cancels only a pending row and returns `Left` `scheduling.message_not_found` (`NotFound`, ADR-062 R1) or `scheduling.message_already_processed` (`Conflict`, R2); `delayed_delivery` passes them through** | A caller learns whether the message was really stopped | Three extra pull requests; changes cancel for every scheduled message |
| **B) Keep the stores; `CancelAsync` returning `Right` means only "no row with this id remains"** and the contract promises no `not_found` or `Conflict` | No store change | An already delivered message is deleted and looks cancelled |

### Chosen Option: **A, change the store contract** (recommended, pending the maintainer)

### Rationale

A wins for timeouts and reminders where "was it stopped" matters; B wins when cancel is only a clean-up. Under B the store pull requests of Phase 2 are dropped and the contract base asserts only that a cancel succeeds. For a native broker handle, Azure Service Bus reports whatever the service returns (verify its error for an unknown sequence number before Phase 3); the emulator limit of the manifest still applies.

**Class:** Dilemma

</details>

<details>
<summary><strong>14. Broker message id on the fallback path (Dilemma D14)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The fallback builds an in-memory `IOutboxMessage` whose `Id` is a Guid fixed at schedule time and used as the broker message id (the outbox rule of #2385); a caller `MessageId` that is not a Guid is refused with `delayed_delivery.invalid_message_id` (`Validation`)** | The id is stable across retries and visible in the command | String ids are not accepted on the fallback path |
| **B) Derive a deterministic Guid from any caller string** | Any id works | The broker id differs from the caller's id |

### Chosen Option: **A, a Guid fixed at schedule time** (recommended, pending the maintainer)

### Rationale

This choice exists only under Design Choice 6 A, because `IOutboxTransportPublisher.PublishAsync(IOutboxMessage message, object payload, OutboxRoute route, ct)` takes an outbox message. A wins when ids are already Guids; B wins when applications use string ids.

**Class:** Dilemma

</details>

---

## Implementation Phases

Phases 1 and 2 are the base; 3 to 7 are independent of each other once 2 is merged; 8 is last. Pull requests: 1; 2a to 2e; 3; 4; 5; 6a and 6b; 7a to 7c; 8. Only `Encina` and `Encina.Messaging` have `PublicAPI` files (the transport packages have none, and no README), and only Phases 1 and 2 edit them. `ContractTests.csproj` references no RabbitMQ, Kafka, NATS, MQTT or InMemory project today, so those phases add the reference. #252 also changes the publisher interfaces and `Log.cs` files: merge #252 first or rebase after it.

**Lifetimes**: `SchedulingDelayedDelivery` is **scoped** (it depends on the scoped `SchedulerOrchestrator` and its scoped store). Seven publishers are registered scoped and take it as an optional constructor dependency. `IInMemoryMessageBus` is a **singleton** (`src/Encina.InMemory/ServiceCollectionExtensions.cs`), so it takes `IServiceScopeFactory` and resolves the fallback inside a new scope per call; it never captures the scoped service.

### Phase 1: Contract and error codes (pull request 1, 11 files)

<details>
<summary>Tasks</summary>

1. `src/Encina.Messaging/Transport/Delayed/IDelayedDeliveryPublisher.cs`: `PublishDelayedAsync<TMessage>(TMessage message, TimeSpan delay, DelayedPublishOptions? options = null, CancellationToken cancellationToken = default)`, `PublishScheduledAsync<TMessage>(TMessage message, DateTimeOffset deliverAt, DelayedPublishOptions? options = null, CancellationToken cancellationToken = default)`, both returning `ValueTask<Either<EncinaError, DelayedDeliveryHandle>>`, and `ValueTask<Either<EncinaError, Unit>> CancelAsync(DelayedDeliveryHandle handle, CancellationToken cancellationToken = default)`.
2. `DelayedDeliveryHandle.cs` (record: `Transport`, `Scheduler` of enum `DeliveryScheduler { Broker, SchedulingStore }`, `Destination?`, `Id`, `DeliverAtUtc`; constructor rejects empty `Transport` and `Id`).
3. `DelayedPublishOptions.cs` (`Destination`, `MessageId`, both optional).
4. `DelayedDeliveryErrorCodes.cs`: the codes of Design Choices 3, 8, 9, 11 and 14.
5. `DelayedDeliveryTime.cs` (internal static): resolves a delay or an absolute time against `TimeProvider.GetUtcNow()` and applies Design Choice 9; `src/Encina.Messaging/Encina.Messaging.csproj` adds `InternalsVisibleTo` for the eight transport packages.
6. `src/Encina.Messaging/PublicAPI.Unshipped.txt` (through `mechanical-fixer`).
7. `.github/coverage-manifest/Encina.Messaging.json`: entries for the new files.
8. `tests/Encina.UnitTests/Messaging/Delayed/DelayedDeliveryContractTypesTests.cs`.
9. `tests/Encina.GuardTests/Messaging/Delayed/DelayedDeliveryGuardTests.cs`.
10. `tests/Encina.ContractTests/Messaging/Delayed/DelayedDeliveryContractTestBase.cs`: abstract base each transport subclasses (`Left` on invalid time, handle fields, and the cancel outcomes of Design Choice 13: `Left` for an unknown id under 13 A, nothing asserted beyond success under 13 B).

Targets: `DelayedDeliveryHandle.cs` unit 95, guard 90, property 0 (no invariant beyond the constructor checks); `DelayedDeliveryTime.cs` unit 100, guard 60 (guard test: invalid-time cases); other files are declarations or constants (0).

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina transports have per-broker publisher interfaces; delayed delivery needs one capability contract in Encina.Messaging.
TASK: Add IDelayedDeliveryPublisher, DelayedDeliveryHandle, DeliveryScheduler, DelayedPublishOptions, DelayedDeliveryErrorCodes, DelayedDeliveryTime, with unit, guard and contract base tests.
KEY RULES: Either<EncinaError, T>; TimeProvider only; no DateTime.UtcNow; XML docs on every public member; PublicAPI.Unshipped and the coverage manifest updated; do not add DI registrations.
REFERENCE FILES: src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs, src/Encina.AzureServiceBus/IAzureServiceBusMessagePublisher.cs, docs/architecture/adr/062-error-category-contract.md.
```

</details>

### Phase 2: Scheduling-store fallback, observability and store cancel (pull requests 2a to 2e: 11, 10, 12, 10 and 15 files)

<details>
<summary>Tasks</summary>

**2a, fallback (11 files)**

1. `Transport/Delayed/DelayedTransportPublishCommand.cs` (`ICommand<Unit>`: `Transport`, `Destination` (resolved at schedule time from the options or the transport default, never null), `MessageTypeName`, `Payload`, `MessageId` (Guid), `TenantId?`, `CorrelationId?`).
2. `DelayedTransportPublishCommandHandler.cs`: constructor `(IEnumerable<IOutboxTransportPublisher> publishers, IMessageSerializer serializer, TimeProvider? timeProvider = null)`; builds the `DelayedOutboxMessage` and `OutboxRoute(Transport, Destination, TenantId, CorrelationId)` and calls the adapter of the transport (#2385); its `Either` is returned unchanged; an unknown type or transport is a `Left` (`Internal`).
3. `DelayedOutboxMessage.cs` (internal `IOutboxMessage`: `Id` = `MessageId`, which is the broker message id, `NotificationType`, `Content`, `CreatedAtUtc`; Design Choice 14).
4. `SchedulingDelayedDelivery.cs` (scoped): constructor `(SchedulerOrchestrator scheduler, IScheduledMessageStore store, IMessageSerializer serializer, IRequestContextAccessor requestContext, TimeProvider? timeProvider = null, MultiTenancyMarker? tenancy = null)`; `ScheduleAsync` returns a handle with `Scheduler = SchedulingStore`; `CancelAsync` calls `SchedulerOrchestrator.CancelAsync`; applies Design Choices 7, 11, 12 and 14.
5. `DelayedDeliveryFallbackServiceCollectionExtensions.cs`: `AddEncinaDelayedDeliveryFallback()` registers the handler and the fallback with `TryAdd*` and fails at start-up when Scheduling or its store is not registered.
6. `PublicAPI.Unshipped.txt` of `Encina.Messaging`, 7. the manifest, 8 to 10. unit tests (fallback, handler, registration with `ValidateOnBuild` and `ValidateScopes`), 11. guard tests (handler, fallback, registration arguments).

Targets: fallback unit 95, guard 40; handler unit 95, guard 30; message type unit 90, guard 0 (no parameters); extensions unit 95, guard 60.

**2b, observability (10 files)**: `Diagnostics/DelayedDeliveryMetrics.cs` (counters `encina.messaging.delayed_delivery.published` and `.cancelled`; tags `messaging.system`, `encina.delayed_delivery.scheduler`, `error.type`; no `_total` suffix; tenant tag only when multi-tenancy is on, ADR-054 D4, through the helper of #2676; spans from the `TransportTelemetry` of #725), `Diagnostics/DelayedDeliveryLog.cs` (13500 fallback scheduled, 13501 refused, 13502 dispatch failed, 13503 cancelled), the edit of the two 2a classes that call them, `src/Encina/Diagnostics/EventIdRanges.cs` (`MessagingDelayedDelivery = (13500, 13549)`), `src/Encina/PublicAPI.Unshipped.txt`, the registry row (`docs-writer`), `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs` (add the range to `AssemblyRanges["Encina.Messaging"]`), the manifest, one unit test file. Targets for the two new files: unit 0 (recorded through the 2a paths and the new test).

**2c to 2e, store cancel contract (only under Design Choice 13 A)**

- 2c (12 files): `IScheduledMessageStore.cs` documentation, the two codes in `SchedulingErrorCodes`, `PublicAPI.Unshipped.txt`, the three ADO.NET stores (`DELETE ... WHERE Id = @MessageId AND ProcessedAtUtc IS NULL`, then a lookup to choose `not_found` or `already_processed` when no row was affected), their three manifests and three integration test files.
- 2d (10 files): the three Dapper stores, manifests and integration test files, and `tests/Encina.UnitTests/Dapper/Messaging/DapperStoreEnlistmentTests.cs` (it cancels over a substitute connection, which reports no affected row).
- 2e (15 files): `ScheduledMessageStoreEF.cs`, `ScheduledMessageStoreMongoDB.cs`, `src/Encina.Testing.Fakes/Stores/FakeScheduledMessageStore.cs`, their three manifests, four integration test files (three EF Core databases and MongoDB), one unit test of the fake, and the four existing tests that assert `Right` for a cancel of an unknown or empty id: `ScheduledMessageStoreEFAdditionalTests` and `ScheduledMessageStoreEFTimeProviderTests` (unit), `ScheduledMessageStoreEFDeepGuardTests` (guard) and `MongoDB/Transactions/MessagingStoresSessionTests` (unit).

The ADO.NET and Dapper guard tests and the Dapper store unit tests cancel only an empty Guid and expect `ArgumentException`, which is unchanged. Run every test that calls `CancelAsync` before each of these pull requests and, if one more file must change, move it into the count (split 2e into EF Core and MongoDB plus fake if it passes 15).

Targets for each changed store: never below its current manifest numbers, integration test of pending, unknown and processed ids on its real database.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Phase 1 added the contract. The scheduling pattern dispatches stored requests in process; the fallback must re-publish to a transport through the IOutboxTransportPublisher adapters of #2385.
TASK: Add the command, handler, SchedulingDelayedDelivery, DI extension, metrics, log messages (EventIds 13500-13503), the store cancel contract (if Design Choice 13 A) and their tests, one pull request each as listed.
KEY RULES: Register MessagingDelayedDelivery (13500, 13549) in EventIdRanges.cs and in AssemblyRanges first and re-check docs/plans and open plan branches for a competing claim; the fallback is scoped; never log EncinaError.Message; payload serialized before wrapping; a Left from the adapter is returned, never swallowed; database calls async; a DI test proves registration.
REFERENCE FILES: src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs, src/Encina.Messaging/Scheduling/ScheduledMessageProcessor.cs, docs/plans/outbox-transport-publisher-implementation-plan-2385.md.
```

</details>

### Phase 3: Azure Service Bus (pull request 3, 13 files)

<details>
<summary>Tasks</summary>

1. `IAzureServiceBusMessagePublisher` inherits the contract and drops `ScheduleAsync` and `CancelScheduledAsync` (Design Choices 1 and 5).
2. `AzureServiceBusMessagePublisher`: `PublishScheduledAsync` uses `ScheduleMessageAsync` on a sender for the destination; the handle `Id` is the sequence number; `CancelAsync` uses `CancelScheduledMessageAsync`; cancellation propagates (it is not turned into a `Left`); the constructor gains optional trailing `TimeProvider?` and `SchedulingDelayedDelivery?`.
3. `EncinaAzureServiceBusOptions`: `UseNativeDelayedDelivery` and `FallbackToSchedulingStore`, both `false`; `ServiceCollectionExtensions` copies them and, when the fallback is on, adds a `ValidateOnStart` check that `SchedulingDelayedDelivery` is registered, so a missing `AddEncinaDelayedDeliveryFallback()` fails at start-up, not at the first call.
4. `Log.cs`: ids 4315 and 4316 (4312 to 4314 are claimed by #252).
5. `.github/coverage-manifest/Encina.AzureServiceBus.json` (numbers at or above today's: publisher unit 90, guard 15, integration 90, contract 90).
6. Tests: three existing unit files that use the old members (publisher, message id, error category), the registration unit tests (start-up check), guard, contract (subclass of the base), integration (schedule and receive on the emulator; cancel stays skipped because the emulator accepts a cancel and still delivers, as the manifest records).

Files: publisher, interface, options, registration, `Log.cs`, manifest, 3 unit files, the registration unit test file (`ServiceCollectionExtensionsTests`), guard, contract, integration (13).

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: Azure Service Bus already schedules and cancels through its own members; replace them with IDelayedDeliveryPublisher.
TASK: Implement the contract natively, remove the old members, add the two options and the start-up check, update every test that calls them.
KEY RULES: No aliases; ErrorCategory per Design Choice 8; publish failures Internal; TimeProvider; EventIds 4315-4316 only; coverage targets never lowered.
REFERENCE FILES: src/Encina.AzureServiceBus/AzureServiceBusMessagePublisher.cs, tests/Encina.ContractTests/MessageBrokers/AzureServiceBus/AzureServiceBusPublisherContractTests.cs.
```

</details>

### Phase 4: Amazon SQS (pull request 4, 11 files)

<details>
<summary>Tasks</summary>

1. `IAmazonSQSMessagePublisher` inherits the contract; the publisher sends with `DelaySeconds` (rounded up to whole seconds, at most 900) to a standard queue; a delay over 900 s, a FIFO destination or `PublishDelayedAsync` aimed at an SNS topic follow Design Choice 2.
2. The handle `Id` is the SQS message id; `CancelAsync` returns `not_cancellable` for a broker handle (Design Choice 3) and delegates a store handle to the fallback.
3. Options (both `false`), registration with the same start-up check as Phase 3, `Log.cs` ids 4364 and 4365 (4350-4363 in use), manifest (publisher unit 95, guard 10, integration 85, contract 75, none lowered).
4. Tests: unit publisher, unit registration, guard, contract, integration against LocalStack (verify before writing that LocalStack honours `DelaySeconds`; if not, record the skip with the reason in the manifest justification).

Files: interface, publisher, options, registration, `Log.cs`, manifest, 2 unit, guard, contract, integration (11).

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: SQS supports a per-message delay of at most 900 seconds on standard queues.
TASK: Implement the contract with DelaySeconds and the fallback rules, with unit, guard, contract and integration tests.
KEY RULES: Verify FIFO and SNS limits against the AWS documentation first; round delays up, never down; no credential or payload in logs; EventIds 4364-4365.
REFERENCE FILES: src/Encina.AmazonSQS/AmazonSQSMessagePublisher.cs, tests/Encina.UnitTests/AmazonSQS/Publishing/AmazonSQSMessagePublisherTests.cs.
```

</details>

### Phase 5: RabbitMQ (pull request 5, 14 files)

<details>
<summary>Tasks</summary>

1. Verify the plugin README (delay range, `mandatory` behaviour, supported broker versions) and record the result in the pull request.
2. Interface inherits the contract; publisher declares the delayed exchange once (single-flight, `DelayedExchangeName` default `encina.delayed`, type argument from `x-delayed-type`) and publishes with the `x-delay` header; a delay above the verified maximum follows Design Choice 2.
3. `CancelAsync`: `not_cancellable` for broker handles.
4. Options, registration with the start-up check, `Log.cs` ids 4109 and 4110 (4106-4108 are claimed by #252), manifest (publisher unit 95, guard 20; registration unit 95, guard 45).
5. Tests: unit publisher, unit registration, guard, contract (with the `ContractTests.csproj` reference to `Encina.RabbitMQ`), integration on a RabbitMQ container with the plugin enabled (fixture and plugin under `tests/Encina.TestInfrastructure`, pinned version; add the `IntegrationTests.csproj` reference if absent).

Files: interface, publisher, options, registration, `Log.cs`, manifest, 2 unit, guard, contract, `ContractTests.csproj`, integration, fixture, `IntegrationTests.csproj` (14).

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: RabbitMQ delays through the rabbitmq_delayed_message_exchange plugin (Design Choice 4).
TASK: Add exchange declaration and delayed publish, the options and tests on a broker with the plugin.
KEY RULES: A missing plugin is a Left, never an immediate publish; no synchronous broker calls; verify plugin facts before writing code; EventIds 4109-4110.
REFERENCE FILES: src/Encina.RabbitMQ/RabbitMQMessagePublisher.cs, src/Encina.RabbitMQ/ServiceCollectionExtensions.cs.
```

</details>

### Phase 6: Kafka and NATS (pull requests 6a and 6b, 10 files each)

<details>
<summary>Tasks</summary>

1. Each publisher interface inherits the contract; each publisher delegates to `SchedulingDelayedDelivery` when `FallbackToSchedulingStore` is on, otherwise `Left` `delayed_delivery.unsupported`; `CancelAsync` accepts only store handles.
2. Options (`FallbackToSchedulingStore = false`), registration with the start-up check of Phase 3, manifest (current targets kept: Kafka publisher unit 95, guard 15; NATS publisher unit 95, guard 15, integration 30).
3. One pull request per package (6a Kafka, 6b NATS): interface, publisher, options, registration, manifest, unit publisher, unit registration, guard, contract subclass and the `ContractTests.csproj` reference (10).

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT: Kafka and NATS get no native delay in this issue (Design Choice 10).
TASK: Implement the contract over the fallback with a Left when it is off.
KEY RULES: No broker call on the unsupported path; same error codes as the other transports; guard tests for each new constructor parameter.
REFERENCE FILES: src/Encina.Kafka/KafkaMessagePublisher.cs, src/Encina.NATS/NATSMessagePublisher.cs.
```

</details>

### Phase 7: MQTT, Redis.PubSub and InMemory (pull requests 7a to 7c: 10, 10 and 11 files)

<details>
<summary>Tasks</summary>

1. One pull request per package, the shape of Phase 6: 7a MQTT (`IMQTTMessagePublisher`, 10 files with the `ContractTests.csproj` reference); 7b Redis Pub/Sub (`IRedisPubSubMessagePublisher`, with `Encina.Redis.PubSub.csproj` referencing `Encina.Messaging` if #252 has not added it; `ContractTests` already references the package: 10 files); 7c InMemory (`IInMemoryMessageBus`, with `Encina.InMemory.csproj` referencing `Encina.Messaging` if absent, and the `ContractTests.csproj` reference: 11 files).
2. InMemory is a singleton: the bus takes `IServiceScopeFactory` and resolves `SchedulingDelayedDelivery` in a new scope per call, saves in that scope (Design Choice 7), and a unit test builds the provider with `ValidateOnBuild` and `ValidateScopes`.
3. Manifest targets: current numbers kept (MQTT publisher unit 85, guard 10; Redis publisher unit 70, guard 20, integration 85).

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT: MQTT, Redis Pub/Sub and the in-memory bus have no broker-side delay here.
TASK: Implement the contract over the fallback with a Left when it is off.
KEY RULES: Redis Pub/Sub keeps no message, so the fallback is the only delayed path; InMemory is a singleton and uses IServiceScopeFactory; each pull request builds alone; at most 15 files.
REFERENCE FILES: src/Encina.MQTT/MQTTMessagePublisher.cs, src/Encina.Redis.PubSub/RedisPubSubMessagePublisher.cs, src/Encina.InMemory/InMemoryMessageBus.cs.
```

</details>

### Phase 8: Integration test, documentation and ADR (pull request 8, 8 files)

<details>
<summary>Tasks</summary>

1. `tests/Encina.IntegrationTests/Messaging/Delayed/DelayedDeliveryFallbackIntegrationTests.cs`: store fallback end to end on EF Core PostgreSQL (`[Collection("EFCore-PostgreSQL")]`) with a recording adapter, including a cancel before the due time.
2. `tests/Encina.LoadTests/Messaging/Delayed.md` and `tests/Encina.BenchmarkTests/Messaging/Delayed.md`: not a hot path, no concurrency of its own.
3. `docs/messaging/delayed-delivery.md` (configuration guide), `docs/messaging/transports.md` (drop the old Azure members), ADR (number assigned when the ADR pull request opens).
4. `changelog.d/253-native-delayed-delivery.added.md`, `docs/INVENTORY.md`.

Documentation is written by `docs-writer`, the fragment by `mechanical-fixer`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 8</summary>

```text
CONTEXT: The contract and every transport behaviour are merged.
TASK: Add the end-to-end fallback test, the justification files, the guide, the ADR and the changelog fragment.
KEY RULES: English; no hand-typed coverage figures; shared collection fixtures; never edit CHANGELOG.md.
REFERENCE FILES: docs/messaging/transports.md, tests/Encina.IntegrationTests (EF Core collection fixtures).
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Relevance | State |
|--------|-----------|-------|
| EIP: Message Expiration and Delayed Delivery | Broker-side delay | Pattern background |
| Azure Service Bus scheduled messages (Microsoft Learn) | `ScheduleMessageAsync`, cancel by sequence number | In use today |
| Amazon SQS message timers (AWS documentation) | 0 to 900 s, per message | Verify FIFO and SNS limits before Phase 4 |
| `rabbitmq_delayed_message_exchange` README | `x-delayed-message`, `x-delay` | Verify range and limits before Phase 5 |
| ADR-054 | Delayed messages start a new trace with a link (D2); tenant tag (D4) | Settled |
| ADR-062 | Error categories | Settled; R2 bars `FailedPrecondition` before #3420 |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `SchedulerOrchestrator`, `IScheduledMessageStore`, `ScheduledMessageProcessor` | `src/Encina.Messaging/Scheduling/` | Fallback store and cancel |
| `IMessageSerializer` and runtime-type serialization | `src/Encina.Messaging/Serialization/` | Payload of the fallback command |
| `IOutboxTransportPublisher` | planned by #2385 | Dispatch back to a transport |
| `TransportTelemetry` | planned by #725 | Spans and tenant tag |
| `MultiTenancyMarker` | `src/Encina/Abstractions/MultiTenancyMarker.cs` | Fail-closed fallback |
| Transport publishers | `src/Encina.*/` | Capability implementation |

### Event ID Allocation

Per #4790 (decided), the 12200-12999 tail is filled first; it has no free 50-id slot, so this plan takes the next free one.

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` (`MessagingDelayedDelivery`, new) | 13500-13549, ids 13500-13503 | Verified free on 2026-12-07 in `docs/plans` of `origin/main` and the open `docs/plan-*` heads; no 50-id slot of the 12200-12999 tail is free |
| `Encina.AzureServiceBus` (existing 4300-4349) | 4315-4316 | 4312-4314 claimed by #252 |
| `Encina.AmazonSQS` (existing 4350-4399) | 4364-4365 | 4350-4363 in use |
| `Encina.RabbitMQ` (existing 4100-4149) | 4109-4110 | 4106-4108 claimed by #252 |

Re-check each id against the registry and open pull requests before registering.

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Contract and fallback (`Encina.Messaging`) | 14 | Phases 1 and 2a, 2b |
| Store cancel contract | 37 | Pull requests 2c to 2e, under Design Choice 13 A |
| Transport implementations | 40 | Interfaces, publishers, options, registration, logs, project files |
| PublicAPI and manifests | 20 | `Encina`, `Encina.Messaging` and per package manifests |
| Tests | 50 | Unit, guard, contract, integration, justifications |
| Documentation and changelog | 6 | Phase 8 |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Complete implementation prompt</strong></summary>

```text
PROJECT CONTEXT: Encina is a pre-1.0 .NET 10 library with per-broker publisher interfaces and a database-backed scheduling pattern that dispatches in process.
IMPLEMENTATION OVERVIEW: PR1 contract; PR2a fallback, PR2b metrics and EventIds 13500-13549, PR2c-2e store cancel contract; PR3 Azure Service Bus; PR4 SQS; PR5 RabbitMQ plugin; PR6a Kafka, PR6b NATS; PR7a MQTT, PR7b Redis Pub/Sub, PR7c InMemory; PR8 integration test, docs, ADR, changelog.
KEY PATTERNS: Either<EncinaError, T>; TimeProvider; opt-in options (both false) with a start-up check; the fallback is scoped; a Left from the broker or store fails the operation; ADR-062 categories; ADR-054 D2 and D4; TryAdd registration with a DI test; coverage manifest in every pull request.
REFERENCE FILES: src/Encina.Messaging/Scheduling/, src/Encina.AzureServiceBus/, src/Encina.RabbitMQ/, src/Encina.AmazonSQS/, docs/plans/outbox-transport-publisher-implementation-plan-2385.md.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Nothing is read repeatedly |
| 2 | OpenTelemetry | ✅ | Two counters here; spans through #725, new trace with a link for delayed messages (ADR-054 D2); tenant tag per D4 |
| 3 | Structured Logging | ✅ | 13500-13503 and the transport ids above; error codes only |
| 4 | Health Checks | ✅ | The existing transport health checks cover the broker; the store is covered by `SchedulingHealthCheck` |
| 5 | Validation | ✅ | Time and option checks; handle constructor guards |
| 6 | Resilience | ⏭️ | Publisher retry and circuit breaker are #742 |
| 7 | Distributed Locks | ❌ | The existing scheduled-message processor owns claiming; this plan adds no processor |
| 8 | Transactions | ⏭️ | The fallback row joins the caller's unit of work (Design Choice 7); no atomicity is claimed |
| 9 | Idempotency | ✅ | At-least-once fallback; the message id travels as the broker id and consumers use the Inbox |
| 10 | Multi-Tenancy | ✅ | Fails closed (Design Choice 11); restore is #1164 |
| 11 | Module Isolation | ⏭️ | Module context with #1164 and the header contract of #4543 |
| 12 | Audit Trail | ❌ | Delivery timing is infrastructure, not a compliance decision |

---

## Prerequisites & Dependencies

- **Required for Phase 2 under Design Choice 6 option A**: #2385 (outbox-to-transport adapters).
- **Required for observability**: #725 (`TransportTelemetry`) and #2676 (tenant tag helper); without them Phase 2 records the counters only and the pull request states it.
- **Merge order**: #252 (batch) touches the same publisher interfaces and `Log.cs` files; land it first or rebase.
- **Related, not blocking**: #3379 (transport contract), #1164 (context envelope), #239 and #241 (their `deliverAt`), #742, #4543.
- **#1609** is not needed: this feature only publishes.
- **Follow-up**: #4874 (planned transports adopt `IDelayedDeliveryPublisher` when they land).

## Next Steps

1. The maintainer answers the Dilemmas D1 to D14 when work starts.
2. Verify the external limits (SQS FIFO and SNS, RabbitMQ plugin, NATS scheduling, emulator support).
3. Land #252, #2385 and #725, then Phases 1 to 8 in order.
