# Implementation Plan: Transport Queue-Level Health Checks (Queue Depth, Consumer Lag, Dead-Letter Count, Oldest Message Age)

> **Issue**: [#263](https://github.com/dlrivada/Encina/issues/263)
> **Type**: Feature (observability and health, Transports category)
> **Related**: #622 (health umbrella, connectivity checks of Redis.PubSub and InMemory), #754 (owner of `ProviderHealthCheckOptions`), #454 (probe tags and endpoints), #203 (aggregate endpoint), #264 (transport gauges, same broker figures), #725 (transport telemetry), #1609, #4392 and #4393 (consumers and their resilience), #181, #364, #2396, #177, ADR-054, ADR-062, ADR-018
> **Complexity**: Medium (one shared check, five broker readers)
> **Estimated Scope**: ~700 lines of production code + ~1,700 lines of tests, in eight pull requests (Q0 to Q7) of at most 15 files

---

## Summary

### What exists today (read on 2026-12-02, main `e396b43cd`)

- Seven transports have a connectivity check (`RabbitMQHealthCheck`, `KafkaHealthCheck`, `AzureServiceBusHealthCheck`, `AmazonSQSHealthCheck`, `NATSHealthCheck`, `MQTTHealthCheck`, `GrpcHealthCheck`). Each extends `EncinaHealthCheck` (`src/Encina.Messaging/Health/EncinaHealthCheck.cs`) and is registered inside `AddEncina<X>` as `services.AddSingleton<IEncinaHealthCheck, XHealthCheck>()` after `services.AddSingleton(options.ProviderHealthCheck)` (RabbitMQ `ServiceCollectionExtensions.cs` lines 66-69; the same two lines in Kafka, Azure Service Bus, SQS and NATS). `AddEncinaHealthChecks` in `Encina.AspNetCore` adds ONE framework registration named `encina`, tagged `encina` and `ready` (plus any tags the host passes), whose factory resolves every `IEncinaHealthCheck` and wraps them in `CompositeEncinaHealthCheck` (`HealthCheckBuilderExtensions.cs` lines 70-92). The composite runs them one after another and takes the worst status; it never reads `IEncinaHealthCheck.Tags` or a per-check failure status. So every `IEncinaHealthCheck` singleton lands in the `ready` composite, whatever tags it declares. The outbox backlog check escapes `ready` only because `AddEncinaOutbox` is its own `HealthCheckRegistration` (`DefaultTagsWithoutReady`, line 38 of the same file).
- None reports queue data. They prove a connection or one cheap call (`IConnection.IsOpen`, `IProducer.Handle`, SQS `ListQueuesAsync`).
- **The transports are publish-only and have no queue topology.** A search of `src/Encina.RabbitMQ`, `Encina.Kafka`, `Encina.AzureServiceBus`, `Encina.AmazonSQS` and `Encina.NATS` finds no `QueueDeclare`, no admin client (`IAdminClient`, `ServiceBusAdministrationClient`), no `GetQueueAttributes`, no consumer and no dead-letter queue code; the only JetStream code is `JetStreamPublishAsync`. `EncinaRabbitMQOptions` has `ExchangeName` and no queue name. So a queue-level check needs the queues it watches to be named in configuration; nothing on `main` names them. Related options that do exist: Kafka `GroupId` and topics, Azure Service Bus `DefaultQueueName`, `DefaultTopicName`, `SubscriptionName`, SQS `DefaultQueueUrl` (nullable), NATS `StreamName`, `ConsumerName`, `UseJetStream`.
- `ProviderHealthCheckOptions` is `sealed` and defaults `Tags` to `["encina", "database", "ready"]` (`ProviderHealthCheckOptions.cs` line 30 and the `Tags` property), so it cannot be extended for queue checks. Registering it as a singleton (`AddSingleton(options.ProviderHealthCheck)`) means a second check built from another options instance would be shadowed; the new check is registered by factory.
- `OutboxHealthCheck` is the threshold precedent: `Classify(count, warningThreshold, criticalThreshold)` returns Unhealthy at or above critical, Degraded at or above warning; its `Data` keys are counts and thresholds. `HealthCheckResult` has `Status`, `Description` and `Data` (`IReadOnlyDictionary<string, object>`). `EncinaHealthCheck.CheckHealthAsync` turns an exception into the exception type only.
- Broker APIs, verified in the local NuGet cache at the versions of `Directory.Packages.props`: RabbitMQ.Client 7.2.1 `IChannel.QueueDeclarePassiveAsync`; Confluent.Kafka 2.14.0 `IAdminClient.ListConsumerGroupOffsetsAsync` and `ListOffsetsAsync`; Azure.Messaging.ServiceBus 7.20.1 `ServiceBusAdministrationClient.GetQueueRuntimePropertiesAsync` (`ActiveMessageCount`, `DeadLetterMessageCount`); AWSSDK.SQS 4.0.2.17 `GetQueueAttributesAsync`; NATS.Net 2.7.3 `INatsJSContext.GetConsumerAsync` (its documentation warns against calling it repeatedly in a loop). Kafka's `ListOffsetsAsync` is an extension that needs a concrete `AdminClient`, so the Kafka reader needs a seam to be unit tested.
- **The Azure Service Bus emulator has no management API** (header of `tests/Encina.TestInfrastructure/Fixtures/ServiceBusEmulatorFixture.cs`), so the runtime properties above cannot be exercised against the emulator (Design Choice 3).
- `Encina.Messaging` references only `Encina` and exposes internals to `Encina.UnitTests`, `GuardTests`, `ContractTests`, `PropertyTests` and `IntegrationTests`. RabbitMQ, Kafka and Azure Service Bus have no `InternalsVisibleTo`; SQS and NATS expose internals to `Encina.UnitTests` only. No transport has a `PublicAPI.*.txt`. So every type the guard tests must reach in a transport is public.
- `IInMemoryMessageBus.PendingCount` exists; the #622 plan checks it against `BoundedCapacity` for InMemory. `Encina.Redis.PubSub`, `Encina.MQTT`, `Encina.gRPC` and `Encina.GraphQL` have no queue.

### What this plan delivers

- In `Encina.Messaging/Health`: `QueueHealthData` (the figures), `QueueHealthTarget` (one watched queue: a logical `Name`, the broker `Destination`, optional `DeadLetterDestination` and `ConsumerGroup`), `QueueHealthCheckOptions` (opt-in, thresholds, timeout, targets), `IQueueHealthReader` (one broker read, `Either<EncinaError, QueueHealthData>`), `QueueHealthCheck` (an `EncinaHealthCheck` mapping figures to Healthy, Degraded or Unhealthy) and `AddEncinaQueueHealthCheck` (validated factory registration).
- One reader per transport that has the figures: RabbitMQ (depth, consumers, DLQ), SQS (depth, DLQ), Kafka (lag, DLQ topic size), NATS JetStream (depth, lag), Azure Service Bus (depth, DLQ, and per Design Choice 5 the oldest age). Each is wired through an options property `QueueHealthCheck` on that transport's options, off by default.
- The per-transport statement the maintainer asked for: Redis.PubSub, MQTT, gRPC, GraphQL have no queue and get no queue check; InMemory depth is #622's fill-ratio check (Design Choice 4); the six planned transports adopt `IQueueHealthReader` in their own plans.
- Shared pieces and owner: this plan owns `QueueHealthData`, `QueueHealthTarget`, `IQueueHealthReader` and the five readers; #264 reads the same readers for its gauges and owns the metric side.
- Affected packages: `Encina.Messaging`, `Encina` (EventId registration only), `Encina.RabbitMQ`, `Encina.AmazonSQS`, `Encina.Kafka`, `Encina.NATS`, `Encina.AzureServiceBus`. `Encina.AspNetCore` needs no change: the checks reach `/health` through `AddEncinaHealthChecks`. Provider category: Messaging transports (`AGENTS.md` section 5).
- No new `EncinaError` is thrown: reader failures are `Left` values mapped to a result carrying only the error code.

---

## Design Choices

<details>
<summary><strong>1. Readiness impact of the queue-level checks (issue Dilemma D1)</strong></summary>

### Options Considered

The registration path decides what is deliverable (see "What exists today"): a queue check registered as `IEncinaHealthCheck` runs inside the `ready` composite and its tags are ignored.

| Option | Pros | Cons |
|--------|------|------|
| **A) Accept the composite as it is**: queue checks are `IEncinaHealthCheck` singletons, inside the `ready` composite; no `Tags` option | Nothing outside the transports and `Encina.Messaging` changes | A backlog past the critical threshold (default Unhealthy) turns the whole `encina` readiness check off, and with it the pod, which makes a consumer backlog worse; the only mitigation is raising or nulling the thresholds (a `null` threshold is not evaluated) |
| **B) Depend on the owner of the composite (#203 and #454) making it honour per-check tags**, then add `QueueHealthCheckOptions.Tags` (default without `ready`, as the outbox check) in the PR that changes the composite | The backlog is visible in `/health` and in the #203 aggregate without leaving rotation; one registration path | Delivery waits for that change; if neither #203 nor #454 takes it, a follow-up issue is needed |
| **C) Register each queue check as its own `HealthCheckRegistration`** through a new seam in `Encina.AspNetCore` (like `AddEncinaOutbox`) | Tags and failure status work per check today | A new PR in `Encina.AspNetCore`, which cannot reference every transport, so the seam takes the registered checks by name; touches the area #203 owns |

### Chosen Option: **B - per-check tags once the composite honours them** (recommended, pending the maintainer)

### Rationale

- A wins when the maintainer accepts that backlog-driven readiness is the behaviour of every Encina health check; B and C win when the pod is itself the consumer and is scaled by the backlog, where taking it out of rotation makes the backlog worse. B is recommended because the repository's own outbox backlog check already follows "not `ready`" (`HealthCheckBuilderExtensions.cs` line 38) and B keeps one registration path; C is the fallback if #203 and #454 do not change the composite. Until the composite honours tags, Q1 ships without a `Tags` property, because a property with no effect would be dead code.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. How a check obtains the broker figures (issue Dilemma D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) On demand at each probe**, bounded by the per-check `Timeout` | No background work; always current; no timer to own | Every probe calls the broker (RabbitMQ passive declare, SQS `GetQueueAttributes`, Kafka offsets, NATS `GetConsumerAsync`, whose documentation warns against repeated calls); billed or rate-limited on SQS and Azure |
| **B) A background snapshot** refreshed every `CheckInterval`; probes read it | Constant broker load whatever the probe rate | A timer to own (its failures are caught and logged, `AGENTS.md` section 3), data stale up to the interval, a startup state with no snapshot |

### Chosen Option: **A - on demand** (recommended, pending the maintainer)

### Rationale

- A wins when probes are few and the broker call is cheap; B wins when the broker API is rate limited or billed or many callers poll. A is recommended because it adds no timer and `IQueueHealthReader` already isolates the call: if the maintainer chooses B, the snapshot collector (owned by the #264 plan, which has the same question as its Dilemma D1) wraps the reader and the check reads the snapshot, with no change to the readers. #264 needs the answer together with this one.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Azure Service Bus: the emulator cannot exercise the management API</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Ship the Service Bus reader tested with unit and contract tests over a substituted `ServiceBusAdministrationClient`**, and an integration justification `.md` (the emulator has no management API) | The matrix cell is delivered and the category stays consistent (`AGENTS.md` section 5) | The real call is never run by CI; a defect against real Azure would appear only in a user's environment |
| **B) No Service Bus queue-level check in 1.0**; the matrix states `N/A until the emulator exposes management operations` | Nothing untested ships | The issue's acceptance criterion for every `Yes` or `Partial` transport is not met; the category is inconsistent |

### Chosen Option: **A - ship with the justification** (recommended, pending the maintainer)

### Rationale

- A wins when users run on real Azure and the maintainer accepts a manually verified path (the plan puts the verification command in the README); B wins when the maintainer will not ship broker code CI cannot run. Integration tests of a non-database feature may be justified with a `.md` (`AGENTS.md` section 9).

**Class:** Dilemma

</details>

<details>
<summary><strong>4. InMemory: queue depth in this plan or in #622</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Nothing here**; InMemory depth is the `PendingCount` fill-ratio check of the #622 plan | One check per transport, no duplicate; `Encina.InMemory` gains no dependency from this plan | If #622 does not adopt an InMemory check, the issue's item "InMemory depth where a queue exists" has no owner |
| **B) An `InMemoryQueueHealthReader` over `PendingCount` in this plan** | Complete here; uses the same thresholds as the other transports | Duplicates #622's InMemory check; adds a project reference from `Encina.InMemory` to `Encina.Messaging`, which #622 also proposes |

### Chosen Option: **A - nothing here** (recommended, pending the maintainer)

### Rationale

- A wins while the #622 plan stands; B wins if the maintainer rejects an InMemory check in #622 and still wants thresholds on the bus. The statement in the Summary (InMemory covered by #622) is therefore part of this recommendation, not a settled fact.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Scope of `OldestMessageAge`</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Deliver it where a data-plane call gives it: Azure Service Bus (peek the first message and read `EnqueuedTime`); `null` for the others** | The record field and thresholds are used; matches the matrix (`Partial`) | A peek is an extra receiver call; the age is of the first message by sequence, an approximation |
| **B) Keep the field out of 1.0 and add it with the first transport that needs it** (SQS and Google Cloud Pub/Sub expose it through CloudWatch and Cloud Monitoring, which would add packages) | No dead code; no peek | The issue's check table row "Oldest message" is not delivered |

### Chosen Option: **A - Service Bus only** (recommended, pending the maintainer)

### Rationale

- A wins when operators of Service Bus want age alerts; B wins when the maintainer prefers the smallest surface and no data-plane receiver in a health probe. Thresholds for the age are nullable and default to `null` (not evaluated) so no transport pays for it unless configured.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Kafka consumer lag when the group has no committed offset</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Lag is end offset minus earliest offset** (the whole retained log) | A value always exists; a group that never started shows the real backlog it would have | The default `GroupId` is `encina-consumer` and Encina has no consumer, so a host that never consumes with that group would report the whole retained log as lag and trip the thresholds |
| **B) `ConsumerLag` is `null`** for a partition without a commit (the figure is skipped, C7) | No false alarm for a group Encina never joins; consistent with "the broker does not expose it" | A real consumer group that has not yet committed (a new deployment) shows no lag until its first commit |

### Chosen Option: **B - `null` without a commit** (recommended, pending the maintainer)

### Rationale

- A wins when the watched group is always a real consumer that must alarm from its first message; B wins while the default group is not a real consumer. B is recommended because it never raises a threshold on a figure no consumer produced.

**Class:** Dilemma

</details>

### Register of defaults and semantics

| Id | Choice | Class | Basis |
|----|--------|-------|-------|
| C1 | Reuse `IEncinaHealthCheck`, `EncinaHealthCheck` and `HealthCheckResult`; no `ITransportHealthCheck` or `TransportHealthResult` | Settled | `AGENTS.md` section 6 row 4 names `IEncinaHealthCheck` as the integration point |
| C2 | Shared types live in `Encina.Messaging/Health`, next to the base they extend; the five transports with queue data all reference `Encina.Messaging` | Trivial | `EncinaHealthCheck` and `OutboxHealthCheck` live there |
| C3 | Opt-in: `QueueHealthCheckOptions.Enabled` defaults to `false`; registration happens inside `AddEncina<X>` through a nested options property, as `ProviderHealthCheck` does | Settled | `AGENTS.md` section 1 (every feature opt-in); `EncinaRabbitMQOptions.ProviderHealthCheck` (line 64) |
| C4 | `QueueHealthCheckOptions` is its own sealed class (name, timeout, failure status, thresholds, targets; tags only under Design Choice 1), not an extension of `ProviderHealthCheckOptions`, which is sealed and defaults to the `database` tag | Trivial | `ProviderHealthCheckOptions.cs` line 30; #754 owns changes to that type |
| C5 | Registered by factory so two checks of one transport keep their own options | Trivial | `AddSingleton(options.ProviderHealthCheck)` registers one shared instance; a second would shadow it |
| C6 | Thresholds are `*WarningThreshold` and `*CriticalThreshold`, compared with `>=`, critical not below warning, a `null` threshold means the figure is not evaluated; connection or read failure uses `FailureStatus` (default Unhealthy) | Trivial | `OutboxHealthCheck.Classify`; `ProviderHealthCheckOptions.FailureStatus` |
| C7 | A `null` figure means the broker does not expose it; the check does not invent a value, and a figure with a threshold but a `null` reading is skipped | Trivial | The issue's `QueueHealthData` contract (nullable figures); no rule of `AGENTS.md` chooses between skipping and a placeholder |
| C8 | Results carry counts, thresholds, logical queue names and the error code only; never `EncinaError.Message`, exception text, broker URLs or message content. The result uses `QueueHealthTarget.Name`, not `Destination` (an SQS URL holds the account id, a per-tenant queue name would leak a tenant) | Settled | `AGENTS.md` section 3 (`EncinaError.Message` never reaches health results) |
| C9 | New error codes and ADR-062 categories: `TRANSPORT_QUEUE_HEALTH_UNAVAILABLE` (`Internal`, the broker read failed; ADR-062 R4, provider failures are `Internal`, as `KAFKA_PRODUCE_FAILED` in `KafkaMessagePublisher.cs`), `TRANSPORT_QUEUE_HEALTH_TIMEOUT` (`Timeout`, the broker read exceeded `Timeout`; R7, `timeout` is `Timeout`), `TRANSPORT_QUEUE_HEALTH_NOT_FOUND` (`Internal`, the queue named in options does not exist on the broker; R1, a configuration entry is `Internal`, `NotFound` is only for an id the caller supplies), `TRANSPORT_QUEUE_HEALTH_INVALID_OPTIONS` (`Validation`, at registration; R3, field rules are `Validation`). There is no `NOT_ENABLED` code: NATS without JetStream is rejected at registration (C10), so the reader never runs without it, and R2 still forbids `FailedPrecondition` before #3420 | Settled | ADR-062 R1, R3, R4 and R7 (each code cites its rule; no other category satisfies the rule it cites) |
| C10 | Misconfiguration fails closed and early: enabled with no targets, a blank or duplicate `Name`, a threshold pair out of order, a non-positive `Timeout` or NATS with `UseJetStream` false throws at registration (`AddEncinaQueueHealthCheck` throws `InvalidOperationException` carrying `TRANSPORT_QUEUE_HEALTH_INVALID_OPTIONS`; the NATS rule runs in `AddEncinaNATS` where `UseJetStream` is known), never a silently Healthy check | Trivial | Registration-time rejection is this plan's choice; the precedent for rejecting misconfiguration is the `IValidateOptions` startup validators `src/Encina.NATS/EncinaNATSOptionsValidator.cs` and `EncinaAmazonSQSOptionsValidator.cs`, which run at host start, not at registration |
| C11 | Time bounds use `TimeProvider` (`new CancellationTokenSource(timeout, timeProvider)`); the check never reads the system clock | Settled | `AGENTS.md` section 3 (time comes from `TimeProvider`) |
| C12 | Logging: one `[LoggerMessage]` class in `Encina.Messaging` with EventIds 40700-40702 of a new range `TransportQueueHealth` 40700-40749, in the Transports area although the class lives in `Encina.Messaging` (whose own ranges are in the Core and messaging area): the family is shared by this plan and #264 and is about transports, and the range is mapped to the `Encina.Messaging` assembly in `AssemblyRanges`; next free slot after the 40650-40699 claims of the planned-transport plans, verified free in the registry and in every plan on `main` and in #203; it logs error codes and the transport name only | Settled | `AGENTS.md` section 7 (ranges registered in `EventIdRanges.cs`, area bases); `docs/engineering/eventid-block-registry.md` |
| C13 | No tenant tag and no tenant-qualified id: the check emits no span or metric (gauges are #264), and queue names are configuration strings used verbatim; ADR-054 D4 and the reserved `default` tenant segment do not apply | Trivial | ADR-054 D4 concerns telemetry tags; this issue defines none (the tenant-tag rule is owned by #2676, and #264, which adds the gauges, applies it) |
| C14 | Per-transport `Partial` is defined: Kafka lag is the sum over the topic partitions of end offset minus committed offset (the case of a group with no commit is Dilemma 6); Kafka DLQ is the retained message count of the configured DLQ topic; NATS depth is `NumPending + NumAckPending` of the configured consumer and lag is `NumPending`; SQS depth is `ApproximateNumberOfMessages` and the figures are approximate by the broker's own definition | Trivial | The broker documentation of each figure; the matrix of the issue |
| C15 | Defaults: `Timeout` 5 s and `FailureStatus` Unhealthy (the values of `ProviderHealthCheckOptions`); depth warning 1000 and critical 10000, lag warning 1000 and critical 10000, dead-letter warning 1 and critical 100, age thresholds `null` (not evaluated). Every threshold is tunable and `null` disables it, so no deployment is forced to a number | Trivial | `ProviderHealthCheckOptions.cs` lines 45 and 75; no rule fixes a threshold, the numbers are an order of magnitude above a healthy idle queue |

---

## Implementation Phases

### Phase 0: EventId Range (pull request Q0)

<details>
<summary>Tasks</summary>

1. **Modify** `src/Encina/Diagnostics/EventIdRanges.cs` (new range `TransportQueueHealth = (40700, 40749)`), `src/Encina/PublicAPI.Unshipped.txt` (the new `static readonly Encina.Diagnostics.EventIdRanges.TransportQueueHealth -> (int Min, int Max)` field; `EventIdRanges` is a public type of `Encina`), `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs` (`Encina.Messaging` gains the name in `AssemblyRanges`) and `docs/engineering/eventid-block-registry.md` (blocks row `reserved`, registered row). Four files, about 40 lines; it merges first so Q1 stays inside 15 files.
2. Run the architecture tests (`EncinaEventIdAllocationTests`, `EventIdRegistryAgreementTests`).

</details>

<details>
<summary>Prompt for AI Agents — Phase 0</summary>

```text
CONTEXT: Encina issue #263, pull request Q0 of eight. EventIdRanges.cs holds the ranges; the registry agreement and allocation tests keep them in agreement.
TASK: Register the range TransportQueueHealth = (40700, 40749) in EventIdRanges.cs, map it to Encina.Messaging in AssemblyRanges of EncinaEventIdAllocationTests, add the registry rows, and add the field to src/Encina/PublicAPI.Unshipped.txt.
KEY RULES: Edit/Write only; the PublicAPI line and registry rows through the owners named in the brief; four files; run the architecture tests.
REFERENCE FILES: src/Encina/Diagnostics/EventIdRanges.cs, docs/engineering/eventid-block-registry.md, tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs.
```

</details>

### Phase 1: Shared Types, Check, Registration and Logging (pull request Q1)

<details>
<summary>Tasks</summary>

1. **Create** `src/Encina.Messaging/Health/QueueHealthData.cs`: `public sealed record QueueHealthData` with `long? MessageCount`, `long? ConsumerCount`, `long? ConsumerLag`, `long? DeadLetterCount`, `TimeSpan? OldestMessageAge` (init-only, as in the issue).
2. **Create** `QueueHealthTarget.cs`: `public sealed record QueueHealthTarget(string Name, string Destination)` with `string? DeadLetterDestination` and `string? ConsumerGroup` init properties; the constructor rejects a blank `Name` or `Destination` (`ArgumentException.ThrowIfNullOrWhiteSpace`).
3. **Create** `QueueHealthCheckOptions.cs`: `public sealed class` with `Enabled` (false), `Name` (null), `Timeout` (5 s; no `Tags` property until the composite honours per-check tags, Design Choice 1 option B, or the check gets its own registration, option C), `FailureStatus` (Unhealthy), `QueueDepthWarningThreshold` 1000 and `QueueDepthCriticalThreshold` 10000, `ConsumerLagWarningThreshold` 1000 and `ConsumerLagCriticalThreshold` 10000, `DeadLetterWarningThreshold` 1 and `DeadLetterCriticalThreshold` 100, `OldestMessageAgeWarningThreshold` and `OldestMessageAgeCriticalThreshold` (`TimeSpan?`, default `null`), `IList<QueueHealthTarget> Targets`; `Either<EncinaError, Unit> Validate()` implementing register row C10.
4. **Create** `IQueueHealthReader.cs`: `Task<Either<EncinaError, QueueHealthData>> ReadAsync(QueueHealthTarget target, CancellationToken cancellationToken)`.
5. **Create** `QueueHealthCheck.cs`: `public sealed class QueueHealthCheck : EncinaHealthCheck`, constructor `(string name, IQueueHealthReader reader, QueueHealthCheckOptions options, TimeProvider timeProvider, ILogger logger)`; `CheckHealthCoreAsync` reads every target with a linked token bounded by `Timeout`, classifies each non-null figure with the options, takes the worst status, and builds `Data` with keys `"<target.Name>.queue_depth"`, `.consumer_count`, `.consumer_lag`, `.dead_letter_count`, `.oldest_message_age_seconds` plus the thresholds. A `Left` becomes `FailureStatus` with `Data["<name>.error_code"]` only; a timeout uses `TRANSPORT_QUEUE_HEALTH_TIMEOUT`.
6. **Create** `QueueHealthErrors.cs` (the codes of register row C9, `EncinaErrors.Create` style of the package) and `QueueHealthLog.cs` (`[LoggerMessage]`: 40700 read failed with the error code, 40701 read timed out, 40702 a threshold was crossed with figure name and level).
7. **Create** `QueueHealthServiceCollectionExtensions.cs`: `AddEncinaQueueHealthCheck(this IServiceCollection services, string transportName, QueueHealthCheckOptions options, Func<IServiceProvider, IQueueHealthReader> readerFactory)` validating the options (throws `InvalidOperationException` carrying the error code) and registering `services.AddSingleton<IEncinaHealthCheck>(sp => new QueueHealthCheck(...))` with `TimeProvider` from `sp.GetService<TimeProvider>() ?? TimeProvider.System` and the logger from `ILoggerFactory` or `NullLogger`. The default name is `encina-<transportName>-queue`.
8. **Modify** `src/Encina.Messaging/PublicAPI.Unshipped.txt` (the new public types and members). The EventId range itself is registered by Q0, which merges first.
9. **Tests**: `tests/Encina.UnitTests/Messaging/Health/QueueHealthCheckTests.cs` (thresholds at, below and above the limit, `null` figures skipped, worst-of-targets, `Left` with each code, timeout driven by `FakeTimeProvider`, a reader that throws becomes the exception type only, Data holds no message text, options validation, DI test with `ValidateOnBuild` and `ValidateScopes` registering a connectivity-style check and two queue checks and asserting each reports its own name), and `tests/Encina.GuardTests/Messaging/Health/QueueHealthGuardTests.cs` (null reader, options, time provider, logger, service collection, factory; blank target names; a nullable `ConsumerGroup` accepts null and builds).
10. **Manifest** `.github/coverage-manifest/Encina.Messaging.json`: entries for the eight new files (see the targets table).

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina issue #263, pull request Q1 of eight (Q0 registered the EventId range and is merged). Encina.Messaging/Health has EncinaHealthCheck (exception becomes the type name only) and OutboxHealthCheck (Classify with >= comparisons).
TASK: Add QueueHealthData, QueueHealthTarget, QueueHealthCheckOptions, IQueueHealthReader, QueueHealthCheck, QueueHealthErrors, QueueHealthLog and AddEncinaQueueHealthCheck exactly as in the plan Phase 1 task list; the EventId range 40700-40749 is already registered by Q0.
KEY RULES: Edit/Write only; PublicAPI lines, the coverage manifest and the registry rows through the owners named in the brief. Result Data holds counts, thresholds, logical names and the error code, never EncinaError.Message or exception text. Time from TimeProvider. Fail closed on misconfiguration. Max 15 files in this PR.
REFERENCE FILES: src/Encina.Messaging/Health/OutboxHealthCheck.cs, EncinaHealthCheck.cs, ProviderHealthCheckOptions.cs; src/Encina.NATS/EncinaNATSOptionsValidator.cs; src/Encina/Diagnostics/EventIdRanges.cs.
```

</details>

### Phase 2: RabbitMQ Reader (pull request Q2)

<details>
<summary>Tasks</summary>

1. **Create** `src/Encina.RabbitMQ/Health/RabbitMQQueueHealthReader.cs`: `public sealed class : IQueueHealthReader`, constructor `(IConnection connection)` (`IConnection` is registered by `AddEncinaRabbitMQ`, as the connectivity check resolves it). `ReadAsync` opens a short-lived channel (`CreateChannelAsync`), `QueueDeclarePassiveAsync(target.Destination)` and maps `MessageCount` and `ConsumerCount`; when `DeadLetterDestination` is set a second passive declare maps `DeadLetterCount`. A broker reply code 404 closes the channel and maps to `TRANSPORT_QUEUE_HEALTH_NOT_FOUND` (category `Internal`, register row C9: the queue is a configuration entry); `BrokerUnreachableException` and an interrupted connection map to `TRANSPORT_QUEUE_HEALTH_UNAVAILABLE`. Never the exception message.
2. **Modify** `EncinaRabbitMQOptions.cs` (`public QueueHealthCheckOptions QueueHealthCheck { get; } = new();`) and `ServiceCollectionExtensions.cs` (when enabled, `services.AddEncinaQueueHealthCheck("rabbitmq", options.QueueHealthCheck, sp => new RabbitMQQueueHealthReader(sp.GetRequiredService<IConnection>()))`).
3. **Modify** `src/Encina.RabbitMQ/README.md` (the options, thresholds, the queues must exist because a passive declare never creates one).
4. **Tests**: `tests/Encina.UnitTests/RabbitMQ/Health/RabbitMQQueueHealthReaderTests.cs` (substituted `IConnection` and `IChannel`: counts mapped, DLQ, 404, unreachable, a DI test building the provider with `ValidateOnBuild` and `ValidateScopes` and asserting the connectivity check and the queue check coexist), `tests/Encina.GuardTests/RabbitMQ/Health/RabbitMQQueueHealthReaderGuardTests.cs`, `tests/Encina.ContractTests/Messaging/TransportQueueHealthContractTests.cs` (created here, the first reader PR: every reader plugged into `QueueHealthCheck` maps the same figure to the same status; extended by Q3 to Q6, which therefore depend on Q2), `tests/Encina.IntegrationTests/MessageBrokers/RabbitMQ/RabbitMQQueueHealthIntegrationTests.cs` (the `RabbitMqFixture` collection: declare a queue, publish N messages, assert the real depth and a Degraded then Unhealthy status; a missing queue is Unhealthy with the NOT_FOUND code).
5. **Modify** `tests/Encina.ContractTests/Encina.ContractTests.csproj` (add the `Encina.RabbitMQ` project reference; today only `Encina.AmazonSQS` and `Encina.AzureServiceBus` of the transports are referenced).
6. **Manifests**: `.github/coverage-manifest/Encina.RabbitMQ.json` and a contract-target raise in `Encina.Messaging.json` for `QueueHealthCheck.cs` (to 40, see the targets table).

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Encina issue #263, pull request Q2; Q1 merged (QueueHealthCheck, IQueueHealthReader, AddEncinaQueueHealthCheck exist).
TASK: Implement RabbitMQQueueHealthReader and wire it through EncinaRabbitMQOptions.QueueHealthCheck and AddEncinaRabbitMQ, with unit, guard, contract and integration tests.
KEY RULES: passive declare only (never create a queue); one channel per read, disposed; no exception message in any result; the reader is public because the transport has no InternalsVisibleTo; Max 15 files.
REFERENCE FILES: src/Encina.RabbitMQ/Health/RabbitMQHealthCheck.cs, ServiceCollectionExtensions.cs lines 60-75, tests/Encina.TestInfrastructure/Fixtures/RabbitMqFixture.cs.
```

</details>

### Phase 3: Amazon SQS Reader (pull request Q3)

<details>
<summary>Tasks</summary>

1. **Create** `src/Encina.AmazonSQS/Health/AmazonSQSQueueHealthReader.cs`: constructor `(IAmazonSQS client)` (resolved the same way `AmazonSQSHealthCheck` resolves it). `GetQueueAttributesAsync` for `target.Destination` (a queue URL) with `ApproximateNumberOfMessages` mapped to `MessageCount`; the same call on `DeadLetterDestination` maps `DeadLetterCount`. `QueueDoesNotExistException` (a subclass of `AmazonSQSException`) maps to NOT_FOUND, other `AmazonSQSException` to UNAVAILABLE (the error code of the AWS exception is not logged raw). `OldestMessageAge` stays `null` (a CloudWatch metric, not a queue attribute).
2. **Modify** `EncinaAmazonSQSOptions.cs`, `EncinaAmazonSQSOptionsValidator.cs` (a target `Destination` must pass the same URL rules as `DefaultQueueUrl`: `AllowInsecureHttp` and `AllowLocalEndpoints` apply) and `ServiceCollectionExtensions.cs`; **modify** the README (counts are approximate by the broker's definition).
3. **Tests**: unit (`tests/Encina.UnitTests/AmazonSQS/Health/AmazonSQSQueueHealthReaderTests.cs`), guard, the contract file extended, integration (`tests/Encina.IntegrationTests/MessageBrokers/AmazonSQS/AmazonSQSQueueHealthIntegrationTests.cs` on the LocalStack fixture: send messages to a queue and a redrive target, assert depth and DLQ count).
4. **Manifest** `Encina.AmazonSQS.json`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: Encina issue #263, pull request Q3; Q1 and Q2 merged.
TASK: Implement AmazonSQSQueueHealthReader and its options and registration wiring with unit, guard, contract and LocalStack integration tests.
KEY RULES: destination URLs follow the existing AllowInsecureHttp and AllowLocalEndpoints validation; result names are logical, never the URL; approximate counts are documented, not corrected; Max 15 files.
REFERENCE FILES: src/Encina.AmazonSQS/Health/AmazonSQSHealthCheck.cs, EncinaAmazonSQSOptionsValidator.cs, tests/Encina.TestInfrastructure/Fixtures/LocalStackFixture.cs.
```

</details>

### Phase 4: Kafka Reader (pull request Q4)

<details>
<summary>Tasks</summary>

1. **Create** `src/Encina.Kafka/Health/IKafkaOffsetSource.cs` (public seam: committed offsets of a group for a topic, earliest and latest offsets per partition) and `KafkaAdminOffsetSource.cs` (implementation over an `IAdminClient` built with `DependentAdminClientBuilder(producer.Handle)` from the registered producer, `ListConsumerGroupOffsetsAsync` and `ListOffsetsAsync`; registered as a singleton only when the check is enabled and disposed by the container).
2. **Create** `KafkaQueueHealthReader.cs` (`(IKafkaOffsetSource source)`): `ConsumerLag` per register row C14 for `target.ConsumerGroup` (default the `GroupId` option; a partition without a commit follows Dilemma 6, recommended `null`), `DeadLetterCount` from `DeadLetterDestination` as latest minus earliest summed over partitions, `MessageCount` stays `null`; `KafkaException` maps to UNAVAILABLE and an unknown topic to NOT_FOUND.
3. **Modify** `EncinaKafkaOptions.cs`, `ServiceCollectionExtensions.cs`, the README and `tests/Encina.ContractTests/Encina.ContractTests.csproj` (add the `Encina.Kafka` project reference, absent today).
4. **Tests**: unit over a substituted `IKafkaOffsetSource` (partitions with and without commits, empty topic), guard, contract extension, integration on the `KafkaFixture` (produce N messages, commit fewer, assert the real lag; a DLQ topic with M messages).
5. **Manifest** `Encina.Kafka.json`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: Encina issue #263, pull request Q4; Q1 and Q2 merged (the contract test file exists). Confluent.Kafka 2.14.0: ListOffsetsAsync is an extension needing a concrete AdminClient, hence the seam.
TASK: Implement IKafkaOffsetSource, KafkaAdminOffsetSource and KafkaQueueHealthReader, wire them through EncinaKafkaOptions.QueueHealthCheck, and test them.
KEY RULES: the admin client depends on the producer handle already registered; no new connection options; lag arithmetic never negative; no exception message in results; Max 15 files.
REFERENCE FILES: src/Encina.Kafka/Health/KafkaHealthCheck.cs, ServiceCollectionExtensions.cs, tests/Encina.TestInfrastructure/Fixtures/KafkaFixture.cs.
```

</details>

### Phase 5: NATS JetStream Reader (pull request Q5)

<details>
<summary>Tasks</summary>

1. **Create** `src/Encina.NATS/Health/NATSQueueHealthReader.cs` (`(INatsJSContext jetStream)`): `GetConsumerAsync(stream, consumer)` with `stream` taken from `target.Destination` and the consumer from `target.ConsumerGroup`; `MessageCount = NumPending + NumAckPending`, `ConsumerLag = NumPending`; `DeadLetterCount` stays `null`. A missing stream or consumer maps to NOT_FOUND. There is no "not enabled" outcome: the registration rejects `UseJetStream` false (register row C10), so `INatsJSContext` is always registered when the reader runs.
2. **Modify** `EncinaNATSOptions.cs`, `EncinaNATSOptionsValidator.cs` (queue check enabled with `UseJetStream` false also fails at host start), `ServiceCollectionExtensions.cs` (the registration-time rejection of register row C10), the README and `tests/Encina.ContractTests/Encina.ContractTests.csproj` (add the `Encina.NATS` project reference, absent today).
3. **Tests**: unit, guard, contract extension, integration on the `NatsFixture` with JetStream enabled.
4. **Manifest** `Encina.NATS.json`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: Encina issue #263, pull request Q5; Q1 and Q2 merged (the contract test file exists). INatsJSContext is registered only when UseJetStream is true (ServiceCollectionExtensions.cs line 52).
TASK: Implement NATSQueueHealthReader and its wiring and validation, with tests.
KEY RULES: call GetConsumerAsync once per read, never in a loop (library guidance); core NATS has no queue, so no figure without JetStream; no exception message in results; Max 15 files.
REFERENCE FILES: src/Encina.NATS/Health/NATSHealthCheck.cs, EncinaNATSOptionsValidator.cs, tests/Encina.TestInfrastructure/Fixtures/NatsFixture.cs.
```

</details>

### Phase 6: Azure Service Bus Reader (pull request Q6)

<details>
<summary>Tasks</summary>

1. **Create** `src/Encina.AzureServiceBus/Health/AzureServiceBusQueueHealthReader.cs` (`(ServiceBusAdministrationClient admin, ServiceBusClient client)`): for a queue `GetQueueRuntimePropertiesAsync` (`ActiveMessageCount` to `MessageCount`, `DeadLetterMessageCount` to `DeadLetterCount`); for a topic subscription (`Destination` topic and `ConsumerGroup` subscription) `GetSubscriptionRuntimePropertiesAsync`; `OldestMessageAge` from peeking one message (Design Choice 5 option A) as `now - EnqueuedTime` only when an age threshold is configured. `ServiceBusException` with `MessagingEntityNotFound` maps to NOT_FOUND, the others to UNAVAILABLE.
2. **Modify** `EncinaAzureServiceBusOptions.cs`, `ServiceCollectionExtensions.cs` (registers `ServiceBusAdministrationClient` from the connection string only when the check is enabled) and the README (the manual verification command, Design Choice 3).
3. **Tests**: unit over a substituted `ServiceBusAdministrationClient` and `ServiceBusModelFactory.QueueRuntimeProperties`, guard, contract extension; the integration part is the justification file `tests/Encina.IntegrationTests/MessageBrokers/AzureServiceBus/ServiceBusQueueHealth.md` (title `# Integration Tests - Azure Service Bus Queue Health`, status Not Implemented, the emulator has no management API, adequate coverage from unit and contract tests, recommended alternative: the manual command in the README).
4. **Manifest** `Encina.AzureServiceBus.json`. If the maintainer chooses option B of Design Choice 3 this phase is dropped and the matrix cell becomes `N/A`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT: Encina issue #263, pull request Q6; Q1 and Q2 merged (the contract test file exists). The Service Bus emulator has no management API (ServiceBusEmulatorFixture header).
TASK: Implement AzureServiceBusQueueHealthReader, its wiring, unit and contract tests and the integration justification file.
KEY RULES: the administration client is created only when the check is enabled; the connection string stays [JsonIgnore] in options and never reaches a result; peek reads only EnqueuedTime, never a body; Max 15 files.
REFERENCE FILES: src/Encina.AzureServiceBus/Health/AzureServiceBusHealthCheck.cs, EncinaAzureServiceBusOptions.cs, tests/Encina.TestInfrastructure/Fixtures/ServiceBusEmulatorFixture.cs.
```

</details>

### Phase 7: Property Tests, Documentation and Finalization (pull request Q7)

<details>
<summary>Tasks</summary>

1. **Create** `tests/Encina.PropertyTests/Messaging/Health/QueueHealthThresholdPropertyTests.cs` (status is monotonic in depth, a `null` figure never changes the status, and `Validate` accepts a threshold pair exactly when critical is not below warning, which reaches the options file) and raise the property targets in `Encina.Messaging.json` (85 for `QueueHealthCheck.cs`, 60 for `QueueHealthCheckOptions.cs`).
2. **Create** the load and benchmark justification files `tests/Encina.LoadTests/Messaging/QueueHealthCheck.md` and `tests/Encina.BenchmarkTests/Messaging/QueueHealthCheck.md` (read-only probes, not a hot path; reconsider the load file if Design Choice 2 picks the snapshot).
3. **Create** the changelog fragment `changelog.d/263-transport-queue-health-checks.added.md`; **modify** `docs/guides/health-checks.md` (queue checks, thresholds, readiness guidance from Design Choice 1) through the docs agent; XML docs on every public type are part of Q1 to Q6.
4. Build with zero warnings; run the five test projects; run the plan's per-file coverage commands.

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT: Encina issue #263, pull request Q7; Q1 to Q6 merged.
TASK: Add the property tests, the two justification files, the changelog fragment and the health-checks guide section.
KEY RULES: documentation through the docs writer, the fragment through the mechanical fixer, never CHANGELOG.md; no hand-typed coverage figures; Max 15 files.
REFERENCE FILES: docs/guides/health-checks.md, changelog.d/README.md, tests/Encina.PropertyTests/Messaging.
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Provision | Use in this feature |
|--------|-----------|---------------------|
| `AGENTS.md` section 5 | Transports must be consistent; `Yes`/`N/A` per broker | The per-transport matrix |
| `AGENTS.md` section 3 | `EncinaError.Message` never reaches health results; fail closed; time from `TimeProvider` | Register rows C8, C10, C11 |
| ADR-062 and decision #3420 D4 | Error categories, `FailedPrecondition` allowed | Register row C9 |
| ADR-054 D3 and D4 | Meter names and tenant tag (telemetry only) | Not used here: no metric (#264) |
| ASP.NET Core health checks | `Degraded` and `Unhealthy`, tags and probes | Status mapping and tags |

**Per-transport matrix of this plan** (`Yes` means a reader is delivered):

| Transport | Connectivity | Depth | Lag | DLQ | Oldest age | Why |
|-----------|--------------|:-----:|:---:|:---:|:----------:|-----|
| RabbitMQ | exists | Yes | N/A | Yes | N/A | Passive declare; the queue must be named in options |
| Kafka | exists | N/A | Yes | Yes (DLQ topic configured) | N/A | A log has no depth |
| Azure Service Bus | exists | Yes | N/A | Yes | Yes (peek, Design Choice 5) | Management API; no emulator coverage (Design Choice 3) |
| Amazon SQS | exists | Yes | N/A | Yes | N/A | Age is a CloudWatch metric |
| NATS | exists | Yes (JetStream) | Yes | N/A | N/A | Core NATS has no queue |
| InMemory | #622 | #622 | N/A | N/A | N/A | Design Choice 4 |
| Redis.PubSub | #622 | N/A | N/A | N/A | N/A | Fire-and-forget fan-out |
| MQTT | exists | N/A | N/A | N/A | N/A | No standard broker statistics |
| gRPC | exists | N/A | N/A | N/A | N/A | Request/response bridge |
| GraphQL | #622 | N/A | N/A | N/A | N/A | Server bridge |
| Six planned transports | own plans | adopt `IQueueHealthReader` | | | | Their plans, after this contract exists |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `EncinaHealthCheck`, `HealthCheckResult` | `src/Encina.Messaging/Health` | Base and result |
| `OutboxHealthCheck.Classify` | `src/Encina.Messaging/Health/OutboxHealthCheck.cs` | Threshold semantics |
| `AddEncinaHealthChecks`, `EncinaHealthCheckAdapter` | `src/Encina.AspNetCore/Health` | Exposes the checks to `/health`; no change |
| Transport options and registration | `src/Encina.<Transport>/EncinaXOptions.cs`, `ServiceCollectionExtensions.cs` | Nested options property, registration |
| Broker fixtures | `tests/Encina.TestInfrastructure/Fixtures` (`RabbitMqFixture`, `KafkaFixture`, `NatsFixture`, `LocalStackFixture`) | Integration tests |
| `HealthCheckExceptionMessageLeakStaticScanTests` | `tests/Encina.UnitTests/Messaging/Health` | The new check must pass the scan |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` (new range `TransportQueueHealth`) | 40700-40749 | Transports area, slot after the 40650-40699 claims of the planned-transport plans; checked against `docs/engineering/eventid-block-registry.md`, every plan on `main` and #203 (which uses only 241-243 inside AspNetCore). Used 40700-40702; 40703-40749 free. A new range is opened because the family is shared by this plan and #264 and is about transports (Messaging's own range 11550-11749 has few free ids left and some are claimed by other plans). #264 takes 40750-40799. Registered by Q0 |

### Estimated File Count

| PR | Content | New src | Changed src | New tests | Edited tests | Manifest | Other | Files | Lines (est.) |
|----|---------|:-------:|:-----------:|:---------:|:------------:|:--------:|:-----:|:-----:|:------------:|
| Q0 | EventId range | 0 | 1 | 0 | 1 | 0 | 2 (Encina PublicAPI, registry) | 4 | ~40 |
| Q1 | Shared types, check, registration | 8 | 0 | 2 | 0 | 1 | 1 (Messaging PublicAPI) | 12 | ~900 |
| Q2 | RabbitMQ | 1 | 2 | 4 | 0 | 2 | 2 (README, ContractTests csproj) | 11 | ~570 |
| Q3 | SQS | 1 | 3 | 3 | 1 | 1 | 1 (README) | 10 | ~520 |
| Q4 | Kafka | 3 | 2 | 3 | 1 | 1 | 2 (README, ContractTests csproj) | 12 | ~650 |
| Q5 | NATS | 1 | 3 | 3 | 1 | 1 | 2 (README, ContractTests csproj) | 11 | ~490 |
| Q6 | Azure Service Bus | 1 | 2 | 2 | 1 | 1 | 2 (README, justification) | 9 | ~470 |
| Q7 | Property tests, justifications, fragment, guide | 0 | 0 | 3 | 0 | 1 | 2 | 6 | ~330 |

Counts include every file of the PR: Q0 is `EventIdRanges.cs`, the Encina `PublicAPI.Unshipped.txt` (which carries the `EventIdRanges` fields), the registry and the allocation test. Q1 is eight new `src` files (data, target, options, reader interface, check, errors, log, registration), the unit and guard test files, the Messaging manifest and the Messaging `PublicAPI.Unshipped.txt`. Q2, Q4 and Q5 also edit `Encina.ContractTests.csproj` (it references only `Encina.AmazonSQS` and `Encina.AzureServiceBus` of the transports), and Q4 and Q5 count the contract test file as an edited test. Dependencies: Q1 depends on Q0; Q2 on Q1; **Q3 to Q6 depend on Q1 and Q2** (Q2 creates `TransportQueueHealthContractTests.cs`, which they extend); Q3 to Q6 are independent of each other; Q7 last. No interface changes, so no test doubles change (there is no `IQueueHealthReader` implementer before Q2).

**Per-file coverage targets** (numeric, never below the package manifest; measured values are reported by the PR, never typed here):

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|:----:|:-----:|:--------:|:--------:|:-----------:|---------------|
| `QueueHealthCheck.cs` | 95 | 30 | 40 | 85 | 0 | Every status path is driven with a fake reader; guard covers the constructor arguments; Q1 sets unit 95 and guard 30, Q2 sets contract 40, Q7 sets property 85; the real brokers run it from Q2 (integration measured through the reader targets) |
| `QueueHealthCheckOptions.cs` | 95 | 0 | 0 | 60 | 0 | Validation is pure; guard 0 because no public member takes an argument that is validated (`Validate()` has no parameters; its failures are unit tested); Q7 sets property 60 through the threshold-pair property; no contract on a POCO |
| `QueueHealthServiceCollectionExtensions.cs` | 90 | 30 | 0 | 0 | 0 | Registration paths with the DI test; guard covers null arguments |
| `QueueHealthData.cs`, `QueueHealthTarget.cs` | 90 | 25 | 0 | 0 | 0 | Records with one guard; `Target` guard covers blank names |
| `QueueHealthErrors.cs`, `QueueHealthLog.cs`, `IQueueHealthReader.cs` | 0 | 0 | 0 | 0 | 0 | Constants, source-generated delegates and an interface have no logic to execute |
| Each `*QueueHealthReader.cs` | 90 | 25 | 40 | 0 | 60 | Mapping paths are unit tested over substituted clients; guard covers the constructor; the integration test runs the real broker (Service Bus: integration 0, the emulator has no management API, justification file); each reader PR sets these numbers for its own file |
| `Kafka/KafkaAdminOffsetSource.cs` (Q4) | 30 | 25 | 0 | 0 | 60 | The seam is a thin adapter over the admin client: unit covers only the argument mapping reachable without a broker; guard covers the constructor; the Kafka integration test runs it against the real broker |
| `ServiceCollectionExtensions.cs` of RabbitMQ (Q2) | 95 | 45 | 0 | 0 | 0 | Existing manifest targets (unit 95, guard 45) kept; the enabled-check branch is added to the DI tests |
| `ServiceCollectionExtensions.cs` of Kafka (Q4) | 95 | 38 | 0 | 0 | 0 | Existing manifest targets (unit 95, guard 38) kept |
| `ServiceCollectionExtensions.cs` of NATS (Q5) | 85 | 55 | 0 | 0 | 0 | Existing manifest targets (unit 85, guard 55) kept |
| `ServiceCollectionExtensions.cs` of Azure Service Bus (Q6) | 95 | 95 | 0 | 0 | 90 | Existing manifest targets (unit 95, guard 95, integration 90) kept; the integration flag must keep reaching the registration lines, so the check's registration is exercised when disabled |
| `ServiceCollectionExtensions.cs` of SQS (Q3) | 0 | 0 | 0 | 0 | 55 | Existing manifest target (integration 55) kept; the unit and guard flags have no manifest target for this file today and the DI tests of the enabled check are unit tested |
| `EncinaAzureServiceBusOptions.cs` (Q6) | 0 | 0 | 0 | 0 | 85 | Existing manifest target (integration 85) kept |
| `EncinaAmazonSQSOptionsValidator.cs` (Q3) | 0 | 0 | 0 | 0 | 85 | Existing manifest target (integration 85) kept |
| Other touched `Encina<X>Options.cs` and `EncinaNATSOptionsValidator.cs` | 0 | 0 | 0 | 0 | 0 | No per-file manifest target today (default `unit` rule only); the unit tests of Q2 to Q5 cover the new property and rule |

In the rows of existing files a 0 means this plan sets no new target for that flag and the manifest value of another flag stays as quoted; no manifest target is lowered.

Each guard target above names the guard test file of the same PR (`QueueHealthGuardTests.cs` in Q1; `<Transport>QueueHealthReaderGuardTests.cs` in Q2 to Q6).

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
You are implementing issue #263 - transport queue-level health checks - in eight pull requests (Q0 EventId range, Q1 shared, Q2 RabbitMQ, Q3 SQS, Q4 Kafka, Q5 NATS, Q6 Azure Service Bus, Q7 property tests and documentation).

PROJECT CONTEXT:
- Encina .NET 10 / C# 14, pre-1.0, no compatibility layers. Edit with Edit/Write only; PublicAPI, manifests and changelog through mechanical-fixer; documentation through docs-writer.
- The transports are publish-only with no queue topology: the queues to watch are named in options (QueueHealthTarget). Checks are IEncinaHealthCheck singletons registered inside AddEncina<X>, off by default.
- Pending Dilemmas (do not decide them): readiness and the composite (per-check tags once the composite honours them), on demand versus snapshot (default on demand), Service Bus scope, InMemory scope, oldest age scope, Kafka lag without a commit (default null). The composite `AddEncinaHealthChecks` puts every IEncinaHealthCheck in one `ready` composite and ignores Tags, so no Tags property is added in Q1.

IMPLEMENTATION OVERVIEW:
1. Q1: QueueHealthData, QueueHealthTarget, QueueHealthCheckOptions, IQueueHealthReader, QueueHealthCheck, errors, log (40700-40702), AddEncinaQueueHealthCheck. 2. Q2 to Q6: one reader per transport plus options property and registration. 3. Q7: property tests, justifications, fragment, guide.

KEY PATTERNS:
- A reader returns Either<EncinaError, QueueHealthData>; the check maps Left to FailureStatus with the error code only; a null figure is skipped.
- Result keys are "<logical name>.<figure>"; never broker URLs, message text or EncinaError.Message.
- Time from TimeProvider; misconfiguration throws at registration.

REFERENCE FILES:
- src/Encina.Messaging/Health/OutboxHealthCheck.cs, EncinaHealthCheck.cs; src/Encina.<Transport>/Health/<Transport>HealthCheck.cs and ServiceCollectionExtensions.cs; tests/Encina.TestInfrastructure/Fixtures.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ⏭️ Defer | The snapshot of Design Choice 2 option B is not an `ICacheProvider` use; #264 owns any snapshot |
| 2 | OpenTelemetry | ⏭️ Defer | No span or metric here; queue gauges are #264 and the status gauge is #622 |
| 3 | Structured Logging | ✅ Phase 1 | `QueueHealthLog` with 40700-40702, error codes and transport name only |
| 4 | Health Checks | ✅ Phases 1-6 | The whole feature, reusing `IEncinaHealthCheck` |
| 5 | Validation | ✅ Phase 1 | `QueueHealthCheckOptions.Validate` at registration (register row C10); `ErrorCategory.Validation` |
| 6 | Resilience | ✅ Phase 1 | A `Timeout` bounds each broker read; a timeout maps to `FailureStatus` |
| 7 | Distributed Locks | ❌ N/A | Each instance reads its own view; no shared state |
| 8 | Transactions | ❌ N/A | Read-only probes |
| 9 | Idempotency | ❌ N/A | A probe is repeatable and has no effect |
| 10 | Multi-Tenancy | ❌ N/A | A queue is a broker resource; results use logical names so a per-tenant queue name does not leak; `ITenantContext` does not exist (`IRequestContext.TenantId`, `ITenantProvider`) |
| 11 | Module Isolation | ⏭️ Defer | Per-module health is #364; `IModuleContext` does not exist (`IModuleExecutionContext`) |
| 12 | Audit Trail | ❌ N/A | Operational monitoring, no payload |

---

## Prerequisites & Dependencies

### Required Prerequisites

| Prerequisite | Status | Notes |
|-------------|--------|-------|
| None blocking | | The plan builds on types already on `main` (`EncinaHealthCheck`, `HealthCheckResult`, `EventIdRanges`) |

### Recommended (Not Blocking)

| Dependency | Issue | Notes |
|-----------|-------|-------|
| Probe tags and endpoints; the composite | #454 (and #203) | Design Choice 1: whoever changes `CompositeEncinaHealthCheck` to honour per-check tags; until then queue checks are in the `ready` composite |
| Aggregate and detailed endpoint | #203 | Shows these checks and their `Data` |
| Connectivity checks of the transports without one | #622 | Redis.PubSub, InMemory (and GraphQL conditionally) |
| Transport gauges | #264 | Reads the same readers; Design Choice 2 is answered with its Dilemma D1 |
| Consumers of the publish-only transports | #1609, #4392, #4393 | Where a real queue name will come from once consumers exist |
| Shared options owner | #754 | Any change to `ProviderHealthCheckOptions` |
| Health checks guide | #907 | Documentation home |

---

## Next Steps

1. Link this plan from #263 and ask the maintainer to answer Design Choices 1 to 6 when work starts; answer Design Choice 2 together with the Dilemma D1 of #264, and Design Choice 1 together with whoever owns the composite change (#203, #454).
2. Implement Q0, then Q1, then Q2 (it creates the contract test file); Q3 to Q6 depend on Q1 and Q2 and can then follow in any order; Q7 last.
3. Follow-up for the planned transports: each of the six adopts `IQueueHealthReader` in its own plan (#237, #238, #239, #240, #241, #242).
4. Maintainer action: the issue's registration sample (`AddEncinaRabbitMQQueueHealth` on `IHealthChecksBuilder`) is replaced by the options property inside `AddEncina<X>`, because `Encina.AspNetCore` cannot reference every transport; this plan never comments on an issue.

---

## Maintainer Decisions

Dilemmas 1 to 6 above are recommended and pending the maintainer; the dated entries are written when work on #263 starts.
