# Implementation Plan: Native Delayed Delivery (broker-level scheduling for the message transports)

> **Issue**: [#253](https://github.com/dlrivada/Encina/issues/253)
> **Type**: Feature
> **Verified against**: origin/main `d8d526bdd` (2026-12-04)
> **Complexity**: High (8 phases, 8 pull requests of 7 to 15 files, plus a ninth if Phase 7 must split)
> **Estimated Scope**: about 900 lines of production code and 2,200 lines of tests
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

**Provider category**: Messaging transports (10 existing, 6 planned; `AGENTS.md` section 5). Eight publishers get a defined behaviour; gRPC and GraphQL are not publishers; planned transports adopt the contract when they land (Design Choice 10). The database providers change nothing: the existing `IScheduledMessageStore` of all 10 is reused.

**How the acceptance criteria are met** (with the recommended options):

| Criterion of #253 | Met by |
|--------------------|--------|
| `IDelayedDeliveryPublisher` interface | Design Choice 1 option A, Phase 1 |
| Azure Service Bus native | Phase 3 |
| SQS with the 15-minute limit | Phase 4 |
| RabbitMQ delayed message plugin | Design Choice 4 option A, Phase 5 (option B replaces the plugin and the criterion) |
| Fallback to database scheduling | Design Choices 2 and 6, Phase 2 |
| Message cancellation | Design Choice 3, Phases 2 to 5 |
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

A wins when most delays are never cancelled (retries, reminders that fire anyway); B wins when timeouts that are usually cancelled are the main use. The handle keeps its parts separate (`Transport`, `Scheduler`, `Destination`, `Id`, `DeliverAtUtc`) and is never one concatenated string, so no two messages map to one handle. Cancelling an id the store or broker does not know is `delayed_delivery.not_found` (`NotFound`, ADR-062 R1); cancelling an already delivered message is `Conflict` (R2).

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

B wins when the delayed publish is part of a command handler with a transaction behaviour; A wins for fire-and-schedule calls from background code. The orchestrator never calls `SaveChangesAsync` itself; this plan claims no atomicity.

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

B wins when the HTTP status must distinguish an operator problem from a bad request; A wins for a uniform client message. `delayed_delivery.invalid_time` is `Validation` (R3), publish and provider failures are `Internal` (R4), `not_found` is `NotFound` (R1); `FailedPrecondition` is not used (R2, before #3420).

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

A wins until a NATS Server version and `NATS.Net` support are verified; B wins for test suites that need real delay in memory. SQS FIFO queues do not take a per-message delay and SNS publish has no delay (both to be verified against AWS documentation before Phase 4); both follow Design Choice 2. The planned transports adopt the contract when they land (Pulsar and ActiveMQ plans already carry `deliverAt`); an issue file records this.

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
<summary><strong>12. How the fallback stores the payload</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Serialize the payload with `IMessageSerializer.SerializeAsRuntimeType` before wrapping it in the command** | Decorators such as `EncryptingMessageSerializer` act on the payload type, as `SchedulerOrchestrator` does for requests | The command holds a string, not the object |
| **B) Put the object in the command and let the command be serialized** | Simpler | Attribute-driven encryption looks at the command type, so a marked payload would be stored in plain text |

### Chosen Option: **A, serialize the payload first**

### Rationale

Only A keeps a payload marked for encryption encrypted in the scheduling table.

**Class:** Settled
**Settled by:** #3780 (a scheduled request is stored and encrypted by its runtime type; `src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs`) and `AGENTS.md` section 3 (stored data is never weakened by a wrapper)

</details>

---

## Implementation Phases

Phases 1 and 2 are the base; 3 to 7 are independent of each other once 2 is merged; 8 is last. Order of shared files: `Encina.Messaging` `PublicAPI.Unshipped.txt` and `EventIdRanges.cs` are edited only in Phases 1 and 2; each transport `PublicAPI.Unshipped.txt` is edited only in its phase. #252 also changes the publisher interfaces and `Log.cs` files: merge #252 first or rebase after it.

### Phase 1: Contract and error codes (pull request 1, 10 files)

<details>
<summary>Tasks</summary>

1. `src/Encina.Messaging/Transport/Delayed/IDelayedDeliveryPublisher.cs`: `PublishDelayedAsync<TMessage>(TMessage message, TimeSpan delay, DelayedPublishOptions? options = null, CancellationToken cancellationToken = default)`, `PublishScheduledAsync<TMessage>(TMessage message, DateTimeOffset deliverAt, DelayedPublishOptions? options = null, CancellationToken cancellationToken = default)`, both returning `ValueTask<Either<EncinaError, DelayedDeliveryHandle>>`, and `ValueTask<Either<EncinaError, Unit>> CancelAsync(DelayedDeliveryHandle handle, CancellationToken cancellationToken = default)`.
2. `DelayedDeliveryHandle.cs` (record: `Transport`, `Scheduler` of enum `DeliveryScheduler { Broker, SchedulingStore }`, `Destination?`, `Id`, `DeliverAtUtc`; constructor rejects empty `Transport` and `Id`).
3. `DelayedPublishOptions.cs` (`Destination`, `MessageId`, both optional).
4. `DelayedDeliveryErrorCodes.cs`: the codes of Design Choices 3, 8, 9 and 11.
5. `DelayedDeliveryTime.cs` (internal static, `InternalsVisibleTo` the transport packages that use it): resolves a delay or an absolute time against `TimeProvider.GetUtcNow()` and applies Design Choice 9.
6. `src/Encina.Messaging/PublicAPI.Unshipped.txt` (through `mechanical-fixer`).
7. `.github/coverage-manifest/Encina.Messaging.json`: entries for the new files.
8. `tests/Encina.UnitTests/Messaging/Delayed/DelayedDeliveryContractTypesTests.cs`.
9. `tests/Encina.GuardTests/Messaging/Delayed/DelayedDeliveryGuardTests.cs`.
10. `tests/Encina.ContractTests/Messaging/Delayed/DelayedDeliveryContractTestBase.cs`: abstract base each transport subclasses (`Left` on invalid time, handle fields, cancel of unknown id).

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

### Phase 2: Scheduling-store fallback and observability (pull request 2, 14 files)

<details>
<summary>Tasks</summary>

1. `Transport/Delayed/DelayedTransportPublishCommand.cs` (`ICommand<Unit>`: transport name, destination, message type name, serialized payload, message id) and `DelayedTransportPublishCommandHandler.cs`: resolves the `IOutboxTransportPublisher` by transport name (#2385), rebuilds the payload with `IMessageSerializer`, returns the adapter's `Either` unchanged; an unknown type or transport is a `Left` (`Internal`).
2. `SchedulingDelayedDelivery.cs`: public sealed, constructor `(SchedulerOrchestrator scheduler, IMessageSerializer serializer, TimeProvider timeProvider, MultiTenancyMarker? tenancy = null)`; `ScheduleAsync(transport, message, deliverAt, options)` returns a handle with `Scheduler = SchedulingStore`; `CancelAsync` calls `SchedulerOrchestrator.CancelAsync`; applies Design Choices 7, 11 and 12.
3. `DelayedDeliveryFallbackServiceCollectionExtensions.cs`: `AddEncinaDelayedDeliveryFallback()` registers the handler and `SchedulingDelayedDelivery` with `TryAdd*`; it fails at start-up when Scheduling or its store is not registered.
4. `Diagnostics/DelayedDeliveryMetrics.cs`: counter `encina.messaging.delayed_delivery.published` (tags `messaging.system`, `encina.delayed_delivery.scheduler`, `error.type` on failure) and `encina.messaging.delayed_delivery.cancelled`; no `_total` suffix; the tenant tag only when multi-tenancy is on (ADR-054 D4, through the helper of #2676); spans come from the `TransportTelemetry` of #725.
5. `Diagnostics/DelayedDeliveryLog.cs`: ids 13500 (fallback scheduled, Debug), 13501 (fallback refused, Warning, error code), 13502 (fallback dispatch failed, Warning, error code), 13503 (cancelled, Debug).
6. `src/Encina/Diagnostics/EventIdRanges.cs`: `MessagingDelayedDelivery = (13500, 13549)`.
7. `docs/engineering/eventid-block-registry.md` row (through `docs-writer`).
8. `PublicAPI.Unshipped.txt` for `Encina` and `Encina.Messaging`.
9. `.github/coverage-manifest/Encina.Messaging.json`.
10. `tests/Encina.UnitTests/Messaging/Delayed/SchedulingDelayedDeliveryTests.cs`.
11. `tests/Encina.UnitTests/Messaging/Delayed/DelayedTransportPublishCommandHandlerTests.cs`.
12. `tests/Encina.UnitTests/Messaging/Delayed/DelayedDeliveryRegistrationTests.cs` (`ValidateOnBuild` and `ValidateScopes`).
13. `tests/Encina.GuardTests/Messaging/Delayed/SchedulingDelayedDeliveryGuardTests.cs` (handler, fallback and registration arguments).

Targets: `SchedulingDelayedDelivery.cs` unit 95, guard 40 (guard test: constructor and null arguments); handler unit 95, guard 30; extensions unit 95, guard 60; metrics and log files unit 0 (recorded through the paths above).

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Phase 1 added the contract. The scheduling pattern dispatches stored requests in process; the fallback must re-publish to a transport through the IOutboxTransportPublisher adapters of #2385.
TASK: Add the command, handler, SchedulingDelayedDelivery, DI extension, metrics, log messages (EventIds 13500-13503) and their tests.
KEY RULES: Register MessagingDelayedDelivery (13500, 13549) in EventIdRanges.cs first and re-check docs/plans and open plan branches for a competing claim; never log EncinaError.Message; payload serialized before wrapping; a Left from the adapter is returned, never swallowed; a DI test proves registration.
REFERENCE FILES: src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs, src/Encina.Messaging/Scheduling/ScheduledMessageProcessor.cs, docs/plans/outbox-transport-publisher-implementation-plan-2385.md.
```

</details>

### Phase 3: Azure Service Bus (pull request 3, 15 files)

<details>
<summary>Tasks</summary>

1. `IAzureServiceBusMessagePublisher` inherits the contract and drops `ScheduleAsync` and `CancelScheduledAsync` (Design Choices 1 and 5).
2. `AzureServiceBusMessagePublisher`: `PublishScheduledAsync` uses `ScheduleMessageAsync` on a sender for the destination; the handle `Id` is the sequence number; `CancelAsync` uses `CancelScheduledMessageAsync`; cancellation propagates (it is not turned into a `Left`); the constructor gains optional trailing `TimeProvider?` and `SchedulingDelayedDelivery?`.
3. `EncinaAzureServiceBusOptions`: `UseNativeDelayedDelivery` and `FallbackToSchedulingStore`, both `false`; `ServiceCollectionExtensions` copies them.
4. `Log.cs`: ids 4322 and 4323 (existing range, free; 4312 to 4321 are claimed by merged plans).
5. `Encina.AzureServiceBus.csproj` (`InternalsVisibleTo` is not needed if only public types are used), `PublicAPI.Shipped.txt` and `Unshipped.txt`, `.github/coverage-manifest/Encina.AzureServiceBus.json` (numbers at or above today's: publisher unit 90, guard 15, integration 90, contract 90).
6. Tests: unit (publisher, error category), guard, contract (subclass of the base), integration (schedule and receive on the emulator; cancel stays skipped because the emulator accepts a cancel and still delivers, as the manifest records), README.

Files: publisher, interface, options, SCE, Log, 2 PublicAPI, manifest, 3 unit test files, guard, contract, integration, README (at most 15).

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: Azure Service Bus already schedules and cancels through its own members; replace them with IDelayedDeliveryPublisher.
TASK: Implement the contract natively, remove the old members, add the two options, update every test that calls them and the README.
KEY RULES: No aliases; ErrorCategory per Design Choice 8; publish failures Internal; TimeProvider; EventIds 4322-4323 only; coverage targets never lowered.
REFERENCE FILES: src/Encina.AzureServiceBus/AzureServiceBusMessagePublisher.cs, tests/Encina.ContractTests/MessageBrokers/AzureServiceBus/AzureServiceBusPublisherContractTests.cs.
```

</details>

### Phase 4: Amazon SQS (pull request 4, 13 files)

<details>
<summary>Tasks</summary>

1. `IAmazonSQSMessagePublisher` inherits the contract; the publisher sends with `DelaySeconds` (rounded up to whole seconds, at most 900) to a standard queue; a delay over 900 s, a FIFO destination or `PublishDelayedAsync` aimed at an SNS topic follow Design Choice 2.
2. The handle `Id` is the SQS message id; `CancelAsync` returns `not_cancellable` for a broker handle (Design Choice 3) and delegates a store handle to the fallback.
3. Options (both `false`), registration, `Log.cs` ids 4364 and 4365 (4350-4363 in use), PublicAPI files, manifest (publisher unit 95, guard 10, integration 85, contract 75, none lowered).
4. Tests: unit, guard, contract, integration against LocalStack (verify before writing that LocalStack honours `DelaySeconds`; if not, record the skip with the reason in the manifest justification).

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
4. Options, registration, `Log.cs` ids 4109 and 4110 (4106-4108 are claimed by #252), PublicAPI, manifest (publisher unit 95, guard 20; registration unit 95, guard 45), README.
5. Tests: unit, guard, contract, integration on a RabbitMQ container with the plugin enabled (a Dockerfile or plugin download under `tests/Encina.TestInfrastructure`; pin the plugin version).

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

### Phase 6: Kafka and NATS (pull request 6, 14 files)

<details>
<summary>Tasks</summary>

1. Each publisher interface inherits the contract; each publisher delegates to `SchedulingDelayedDelivery` when `FallbackToSchedulingStore` is on, otherwise `Left` `delayed_delivery.unsupported`; `CancelAsync` accepts only store handles.
2. Options per package (`FallbackToSchedulingStore = false`), registration, PublicAPI (2 files), manifests (current targets kept: Kafka publisher unit 95, guard 15; NATS publisher unit 95, guard 15, integration 30).
3. Tests: one unit file and one guard addition per package, one contract subclass per package.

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

### Phase 7: MQTT, Redis.PubSub and InMemory (pull request 7, 15 files)

<details>
<summary>Tasks</summary>

1. Same shape as Phase 6 for `IMQTTMessagePublisher`, `IRedisPubSubMessagePublisher` and `IInMemoryMessageBus`.
2. `Encina.Redis.PubSub.csproj` and `Encina.InMemory.csproj` reference `Encina.Messaging` if #252 has not added it.
3. Registration and options edits counted in the same files; one contract file covers the three subclasses; PublicAPI and manifests per package; unit and guard tests in one file per package.

If the count passes 15 after rebasing on #252, split InMemory into its own pull request.

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT: MQTT, Redis Pub/Sub and the in-memory bus have no broker-side delay here.
TASK: Implement the contract over the fallback with a Left when it is off.
KEY RULES: Redis Pub/Sub keeps no message, so the fallback is the only delayed path; the pull request builds alone; at most 15 files.
REFERENCE FILES: src/Encina.MQTT/MQTTMessagePublisher.cs, src/Encina.Redis.PubSub/RedisPubSubMessagePublisher.cs, src/Encina.InMemory/InMemoryMessageBus.cs.
```

</details>

### Phase 8: Integration test, documentation and ADR (pull request 8, 7 files)

<details>
<summary>Tasks</summary>

1. `tests/Encina.IntegrationTests/Messaging/Delayed/DelayedDeliveryFallbackIntegrationTests.cs`: store fallback end to end on EF Core PostgreSQL (`[Collection("EFCore-PostgreSQL")]`) with a recording adapter, including a cancel before the due time.
2. `tests/Encina.LoadTests/Messaging/Delayed.md` and `tests/Encina.BenchmarkTests/Messaging/Delayed.md`: not a hot path, no concurrency of its own.
3. `docs/messaging/delayed-delivery.md` (configuration guide), `docs/messaging/transports.md` (drop the old Azure members), ADR (number assigned when the ADR pull request opens).
4. `changelog.d/253-native-delayed-delivery.added.md`.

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

Pull request 9 (only if a Phase 7 split is needed) carries InMemory.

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
| `Encina.Messaging` (`MessagingDelayedDelivery`, new) | 13500-13549, ids 13500-13503 | Verified free on 2026-12-04 in `docs/plans` of `origin/main` and the open `docs/plan-*` heads; 13000-13499 and 13750-13799 are claimed by other plans |
| `Encina.AzureServiceBus` (existing 4300-4349) | 4322-4323 | 4312-4321 claimed by merged plans |
| `Encina.AmazonSQS` (existing 4350-4399) | 4364-4365 | 4350-4363 in use |
| `Encina.RabbitMQ` (existing 4100-4149) | 4109-4110 | 4106-4108 claimed by #252 |

Re-check each id against the registry and open pull requests before registering.

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Contract and fallback (`Encina.Messaging`) | 12 | Phases 1 and 2 |
| Transport implementations | 28 | Interfaces, publishers, options, registration, logs |
| PublicAPI and manifests | 22 | Per package |
| Tests | 40 | Unit, guard, contract, integration, justifications |
| Documentation and changelog | 6 | Phase 8 and READMEs |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Complete implementation prompt</strong></summary>

```text
PROJECT CONTEXT: Encina is a pre-1.0 .NET 10 library with per-broker publisher interfaces and a database-backed scheduling pattern that dispatches in process.
IMPLEMENTATION OVERVIEW: PR1 contract; PR2 scheduling-store fallback, metrics, EventIds 13500-13549; PR3 Azure Service Bus; PR4 SQS; PR5 RabbitMQ plugin; PR6 Kafka and NATS; PR7 MQTT, Redis Pub/Sub, InMemory; PR8 integration test, docs, ADR, changelog.
KEY PATTERNS: Either<EncinaError, T>; TimeProvider; opt-in options (both false); a Left from the broker or store fails the operation; ADR-062 categories; ADR-054 D2 and D4; TryAdd registration with a DI test; PublicAPI and coverage manifest in every pull request.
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
- **Follow-up to open**: planned transports (#237-#242, #610-#612) adopt `IDelayedDeliveryPublisher` when they land.

## Next Steps

1. The maintainer answers the Dilemmas D1 to D11 when work starts.
2. Verify the external limits (SQS FIFO and SNS, RabbitMQ plugin, NATS scheduling, emulator support).
3. Land #252, #2385 and #725, then Phases 1 to 8 in order.
