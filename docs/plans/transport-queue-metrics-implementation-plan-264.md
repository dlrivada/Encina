# Implementation Plan: Transport Queue Gauges (Queue Depth, Consumer Lag, Active Consumers, Dead-Letter Count)

> **Issue**: [#264](https://github.com/dlrivada/Encina/issues/264)
> **Type**: Feature (observability, Transports category)
> **Related**: #263 (queue health checks: owns the broker readers this plan reads), #725 (publish and consume instruments and spans of the ten transports), #177 (messaging attribute constants), #1787 and #1790 (meter subscription and dead sources), #906 (observability guide), #622 (health umbrella, status gauge), #1609, #4392 and #4393 (consumers), ADR-054, ADR-062, ADR-018
> **Complexity**: Medium (one shared collector, five transport registrations)
> **Estimated Scope**: ~450 lines of production code + ~1,100 lines of tests, in five pull requests (M0 to M4) of at most 15 files

---

## Summary

### What exists today (read on 2026-12-02, main `e396b43cd`)

- No transport emits a metric: no `Meter` is created in `Encina.RabbitMQ`, `Encina.Kafka`, `Encina.AzureServiceBus`, `Encina.AmazonSQS` or `Encina.NATS`. The Messaging processors share one meter named plain `"Encina"` (`OutboxProcessorMetrics.cs` line 50, `SchedulingProcessorMetrics`); ADR-054 D3 renames the 27 plain meters to their package names in a follow-up of #1791.
- `WithEncina()` in `Encina.OpenTelemetry` subscribes explicit names today (`ServiceCollectionExtensions.cs`: `AddMeter("Encina")`, no wildcard), so a meter named `Encina.RabbitMQ` is not collected until the wildcard of ADR-054 D3 and the architecture test of #1787 land; until then a host adds `AddMeter("Encina.RabbitMQ")` itself, and the README says so.
- `ObservableGauge<T>` callbacks are synchronous (`Func<IEnumerable<Measurement<T>>>`). A callback that queried a broker would have to block on a task; this decides Design Choice 1.
- There is no queue topology in the transports (the plan of #263 documents it): the queues to read are named in configuration. That plan owns `QueueHealthData`, `QueueHealthTarget` (logical `Name`, broker `Destination`, optional `DeadLetterDestination` and `ConsumerGroup`) and `IQueueHealthReader`, plus the RabbitMQ, SQS, Kafka, NATS and Azure Service Bus readers; this plan consumes them and adds no broker call of its own.
- Background loop precedent: `PeriodicTimer` loops exist in the repository (`BreachDeadlineMonitorService`, `MartenOperationAuditRetentionService`); a `PeriodicTimer` created with a `TimeProvider` is driven by `FakeTimeProvider` in tests.
- Precedent for gauges: `src/Encina/Diagnostics/DatabasePoolMetrics.cs` uses `CreateObservableGauge`.
- `Encina.Messaging` references `Microsoft.Extensions.Hosting.Abstractions`, so a `BackgroundService` can live there; `System.Diagnostics.Metrics` is part of the BCL.

### What this plan delivers

- In `Encina.Messaging/Diagnostics`: `QueueFigures` (flags: depth, consumer lag, consumers, dead letter), `QueueMetricsOptions` (opt-in, `CollectionInterval`, `Timeout`, `Include*` switches, targets), `QueueFigureSnapshot` (the last value per target, swapped atomically), `QueueMetricsCollector` (a `BackgroundService` that refreshes the snapshot on a `PeriodicTimer` and owns one `Meter` named after the package with four `ObservableGauge<long>` whose callbacks only read the snapshot) and `AddEncinaQueueMetrics`.
- Instruments (ADR-054 D3 and settled point 4: lowercase, dot-separated, no `_total`, unit in the metadata): `encina.transport.queue.depth` (`{message}`), `encina.transport.consumer.lag` (`{message}`), `encina.transport.consumers.active` (`{consumer}`), `encina.transport.dlq.count` (`{message}`). Attributes: `messaging.system`, `messaging.destination.name` (the logical `QueueHealthTarget.Name`), `messaging.consumer.group.name` when the target has a group.
- Per-transport registration through an options property `QueueMetrics` on RabbitMQ, SQS, Kafka, NATS and Azure Service Bus (off by default). A transport registers a gauge only for the figures its reader delivers: RabbitMQ depth, consumers, DLQ; SQS depth, DLQ; Kafka lag, DLQ; NATS depth, lag; Azure Service Bus depth, DLQ.
- Not delivered, each in the matrix below: Redis.PubSub, MQTT, gRPC, GraphQL (no queue), Kafka consumer count and InMemory (Design Choice 5), the six planned transports (their own plans adopt the collector).
- Shared pieces and owner: the readers, `QueueHealthTarget` and `QueueHealthData` are #263's; the publish and consume instruments are #725's; the attribute constants are #177's; this plan owns the collector, the snapshot and the four gauge names.
- Affected packages: `Encina.Messaging`, `Encina` (EventId registration), the five transports. `Encina.OpenTelemetry` is not changed.

---

## Design Choices

<details>
<summary><strong>1. How a gauge callback gets its value (issue Dilemma D1, answered together with Dilemma D2 of #263)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A background collector refreshes a snapshot every `CollectionInterval`; the callback reads the snapshot** | Constant broker load whatever the scrape rate; the synchronous callback never touches the network | A loop per transport to own (it catches per iteration and never throws, `AGENTS.md` section 3); values stale up to the interval; no value before the first cycle |
| **B) The callback queries the broker when the exporter collects** | No background work; always current | The callback is synchronous, so the broker call blocks the collection thread; the scrape rate drives broker calls and several exporters multiply them; a slow broker delays every metric of the process |

### Chosen Option: **A - snapshot** (recommended, pending the maintainer)

### Rationale

- A wins when the broker API is rate limited or billed (SQS, cloud brokers), when exporters scrape often, or because the callback cannot await; B wins when the broker call is cheap (a RabbitMQ passive declare) and scraping is rare and the maintainer accepts blocking. A is recommended mainly for the synchronous-callback reason. If #263 picks the on-demand check, both coexist: the collector and the check each call the reader; if #263 picks the snapshot, the check reads this plan's `QueueFigureSnapshot`.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Which `Meter` object carries the gauges</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The `Meter` of `TransportTelemetry`** (the core helper of the #725 plan) gets a gauge-registration method | Exactly one `Meter` object per package | Waits for #725 and changes its public surface; the #725 helper is itself pending there |
| **B) The collector creates its own `Meter` with the package name** (`Encina.RabbitMQ`, ...) | Independent of #725; `WithEncina()` and `AddMeter` subscribe by name, so both objects are collected | Two `Meter` objects of the same name in a package once #725 lands, a pattern the OpenTelemetry documentation advises against |

### Chosen Option: **B - own meter, same name** (recommended, pending the maintainer)

### Rationale

- B wins while #725 is not on `main` and when #264 must ship independently; A wins if the maintainer wants a single `Meter` object per package and accepts ordering #264 after #725. With A, Phase 1 shrinks (no `Meter` in the collector) and Phases 2 to 5 call the helper.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. What a gauge reports after repeated collection failures</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Keep the last value indefinitely** (the acceptance criterion of the issue), log by code on each failure, log recovery | Simple; no gap in dashboards | A stale value looks healthy while the broker is unreachable |
| **B) Stop reporting a target's measurements after `StaleAfter` (a multiple of the interval, default 3)** | Alerts on absent data fire; no misleading flat line | A deviation from the issue's acceptance criterion; one more option; gaps in graphs during a broker outage |

### Chosen Option: **A - keep the last value** (recommended, pending the maintainer)

### Rationale

- A follows the issue as written and wins where the connectivity check (#622) already reports the outage; B wins where operators alert on missing metrics and do not run the check. The health check of #263 reports the failure in both cases.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Tenant tag on the gauges (ADR-054 D4)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) No tenant tag**: a queue is a broker resource and the collector runs without a request, tenant or principal | Matches the issue; no invented tenant; no cardinality growth | ADR-054 D4 (Accepted 2026-10-22) says that when multi-tenancy is enabled the tenant id is a metric tag "in every package", the rule of SPEC-002 AC-044 "applied across all of Encina"; the key, the on/off rule and the value are owned by #2676. Choosing A is an exception to an Accepted ADR and a SPEC criterion, so it needs an amendment of ADR-054 D4 (or a recorded exception) approved by the maintainer. With multi-tenancy off, A and ADR-054 D4 give the same result |
| **B) A tenant tag on the gauges when multi-tenancy is on**, with the value taken through the helper of #2676 (an optional tenant label on `QueueHealthTarget` is the alternative source for queue-per-tenant deployments) | Follows ADR-054 D4 and AC-044 literally; per-tenant backlog for queue-per-tenant deployments | Needs the helper of #2676 to be on `main`, or adds a tenant property to the shared #263 type; a cardinality risk; the collector has no request, so the tenant value comes from configuration or the helper, not from a request |

### Chosen Option: **A - no tenant tag** (recommended, pending the maintainer; the price is the ADR-054 D4 amendment above)

### Rationale

- A wins for the shared-queue deployments Encina's transports assume (their options name no per-tenant queue); B wins for queue-per-tenant deployments that need per-tenant backlog alerts and when the maintainer does not want an exception to ADR-054 D4 and AC-044. No tenant-qualified id is built in either option, so the reserved `default` tenant segment is not involved.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. InMemory and Kafka consumer count: scope of the `Partial` cells</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Not here**: InMemory depth follows the answer to Design Choice 4 of #263 (its #622 fill-ratio check); Kafka consumer count waits for a consumer, because Encina has no Kafka consumer on `main` | No new dependency for `Encina.InMemory`; no figure that would read 0 for a group Encina never joins | The issue's two `Partial` cells are not delivered |
| **B) Deliver both**: an `InMemory` reader over `IInMemoryMessageBus.PendingCount` and a Kafka group description call | Matrix complete | `Encina.InMemory` gains a reference to `Encina.Messaging`; a second Kafka admin call per cycle for a figure about foreign consumers |

### Chosen Option: **A - not here** (recommended, pending the maintainer)

### Rationale

- A wins until #1609 delivers the consumers and the maintainer answers #263 Design Choice 4; B wins if the maintainer wants the full matrix of the issue at once.

**Class:** Dilemma

</details>

### Register of defaults and semantics

| Id | Choice | Class | Basis |
|----|--------|-------|-------|
| C1 | One meter per package named after it (`Encina.RabbitMQ`, `Encina.Kafka`, `Encina.AzureServiceBus`, `Encina.AmazonSQS`, `Encina.NATS`); no `Encina.Transport` meter and no `AddEncinaTransportInstrumentation` in `Encina.OpenTelemetry`, which must not reference every transport | Settled | ADR-054 D3 |
| C2 | Names lowercase and dot-separated, units in the metadata, no `_total`, a duration (none here) in seconds | Settled | ADR-054 settled point 4 |
| C3 | The counters `messaging.client.sent.messages`, `messaging.client.consumed.messages`, the duration histogram and the dead-letter counter are not built here | Settled | They are the #725 instruments named in the issue's own table; a dead-letter counter needs a consumer (#1609) |
| C4 | `ObservableGauge<long>`, not the synchronous `Gauge<T>` of the original text, because the value is read by a callback | Trivial | `DatabasePoolMetrics.cs` uses `CreateObservableGauge` |
| C5 | A figure the broker does not expose registers no gauge and emits no measurement; a `null` reading emits nothing, never zero | Trivial | The issue's gauge contract (a figure the broker does not expose is not reported); no rule of `AGENTS.md` section 5 names fake values, so the choice is recorded here |
| C6 | Attribute values: `messaging.system` from one constant per transport package; `messaging.destination.name` is the logical `QueueHealthTarget.Name` (an SQS destination URL carries the account id and is never an attribute); `messaging.consumer.group.name` only when set; no `message.type`, no ids, no bodies, no `EncinaError.Message` | Settled | ADR-054 settled point 2; `AGENTS.md` section 3 |
| C7 | The collector's loop is a `PeriodicTimer(interval, TimeProvider)`; each cycle reads the targets with a per-read timeout; any failure is caught per target and logged by error code (or exception type through `ForLogging()`); only an `OperationCanceledException` of the stopping token ends the loop. What a gauge reports after a failure (keep the last value or stop reporting) is Design Choice 3, not decided here | Settled | `AGENTS.md` section 3 (background loops never let an exception escape; `PeriodicTimer` loops catch per iteration; errors are logged by code) |
| C8 | New error codes and ADR-062 categories: none new for reads; the codes of #263 (`TRANSPORT_QUEUE_HEALTH_*`) are reused and logged as they arrive, with the categories its plan assigns in its register row C9 (ADR-062 R1, R3, R4, R7), so this row inherits whatever that plan finally settles; a configuration error at registration is `TRANSPORT_QUEUE_METRICS_INVALID_OPTIONS` (`Validation`, ADR-062 R3) | Trivial | ADR-062 R3 for the one new code; the others belong to the #263 plan |
| C9 | Misconfiguration fails at registration: enabled with no targets, `CollectionInterval` below one second, `Timeout` not below the interval, a figure the transport cannot deliver switched on is ignored (it is a capability, not an error) | Trivial | `EncinaNATSOptionsValidator.cs` startup validation precedent |
| C10 | `Include*` switches default to `true`; the effective set is the transport's capability intersected with the switches | Trivial | The issue's configuration sample |
| C14 | Defaults: `CollectionInterval` 15 s and `Timeout` 5 s (C9 requires the timeout below the interval and the interval of at least one second); `Include*` true (C10); `Enabled` false. A short interval raises broker cost (SQS and Azure are billed per call) and a long one makes the gauges stale, so both are tunable | Trivial | The 5 s timeout is the value of `ProviderHealthCheckOptions.Timeout`; 15 s is a common scrape-aligned interval and no rule fixes it |
| C11 | EventIds: new range `TransportQueueMetrics` 40750-40799 (Transports area, directly after #263's 40700-40749; verified free in the registry, in every plan on `main` and in #203); used 40750-40752 (cycle failed with the code, read timed out, recovered); the log class lives in `Encina.Messaging` (mapped in `AssemblyRanges`), in the Transports area because the family is shared with #263 and about transports | Settled | `AGENTS.md` section 7; `docs/engineering/eventid-block-registry.md` |
| C12 | Zero cost off: with `Enabled` false nothing is registered, no timer runs and no meter exists | Settled | `AGENTS.md` section 1 (pay-for-what-you-use) |
| C13 | The collector never fails the host: a broker outage at start leaves an empty snapshot and the gauges emit nothing until the first success (before any success there is no value to keep, so this holds under either option of Design Choice 3, which concerns the period after a first success) | Trivial | `AGENTS.md` section 3 (background infrastructure); gauge semantics in C5 |

---

## Implementation Phases

### Phase 0: EventId Range (pull request M0)

<details>
<summary>Tasks</summary>

1. **Modify** `src/Encina/Diagnostics/EventIdRanges.cs` (`TransportQueueMetrics = (40750, 40799)`), `src/Encina/PublicAPI.Unshipped.txt` (the new `EventIdRanges` field, a public type of `Encina`), `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs` (`Encina.Messaging` gains the name) and `docs/engineering/eventid-block-registry.md` (blocks row and registered row). Four files, about 40 lines; it merges before M1 so M1 keeps a margin under 15 files. #263 Q0 edits the same four files for its range: whichever merges second rebases.
2. Run the architecture tests (`EncinaEventIdAllocationTests`, `EventIdRegistryAgreementTests`).

</details>

<details>
<summary>Prompt for AI Agents — Phase 0</summary>

```text
CONTEXT: Encina issue #264, pull request M0 of five. EventIdRanges.cs holds the ranges; the registry agreement and allocation tests keep them in agreement. #263 Q0 registers 40700-40749 in the same files.
TASK: Register TransportQueueMetrics = (40750, 40799), map it to Encina.Messaging in AssemblyRanges, add the registry rows and the PublicAPI field.
KEY RULES: Edit/Write only; the PublicAPI line and registry rows through the owners named in the brief; four files; run the architecture tests.
REFERENCE FILES: src/Encina/Diagnostics/EventIdRanges.cs, docs/engineering/eventid-block-registry.md, tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs.
```

</details>

### Phase 1: Shared Collector, Snapshot and Registration (pull request M1, after M0, #263 Q1 and #177)

<details>
<summary>Tasks</summary>

1. **Create** in `src/Encina.Messaging/Diagnostics`: `QueueFigures.cs` (`[Flags] enum`), `QueueMetricsOptions.cs` (`Enabled` false, `CollectionInterval` 15 s, `Timeout` 5 s, `IncludeQueueDepth`, `IncludeConsumerLag`, `IncludeConsumers`, `IncludeDeadLetter` all true, `IList<QueueHealthTarget> Targets`, `Either<EncinaError, Unit> Validate()`), `QueueFigureSnapshot.cs` (immutable array of `(QueueHealthTarget, QueueHealthData)` swapped with `Volatile.Write`), `QueueMetricsCollector.cs` (`public sealed class QueueMetricsCollector : BackgroundService, IDisposable`, constructor `(string meterName, string messagingSystem, QueueFigures supported, IQueueHealthReader reader, QueueMetricsOptions options, TimeProvider timeProvider, ILogger logger)`; creates `Meter(meterName, "1.0")` and only the gauges in `supported & included`; the callbacks read the snapshot and emit tags `messaging.system`, `messaging.destination.name`, optional `messaging.consumer.group.name`; `ExecuteAsync` runs a first cycle immediately then `PeriodicTimer`), `QueueMetricsLog.cs` (40750-40752) and `QueueMetricsServiceCollectionExtensions.cs` (`AddEncinaQueueMetrics(this IServiceCollection services, string meterName, string messagingSystem, QueueFigures supported, QueueMetricsOptions options, Func<IServiceProvider, IQueueHealthReader> readerFactory)` validating and registering `services.AddSingleton<IHostedService>(sp => new QueueMetricsCollector(...))`; `TimeProvider` from `sp.GetService<TimeProvider>() ?? TimeProvider.System`).
2. **Modify** `src/Encina.Messaging/PublicAPI.Unshipped.txt` (the new public types and members). The EventId range is registered by M0. The PR summary of M1 states that it builds only after M0, #263 Q1 and #177 are merged.
3. **Tests**: `tests/Encina.UnitTests/Messaging/Diagnostics/QueueMetricsCollectorTests.cs` (a `MeterListener` reads the values; `FakeTimeProvider` advances the interval; a failing target logs the code and, under the recommended option of Design Choice 3, keeps its previous value (the test follows the maintainer's answer); a timeout; recovery; a `null` figure emits nothing; cancellation ends the loop; the DI test with `ValidateOnBuild` and `ValidateScopes` registers two transports and asserts two collectors with their own meter names), `tests/Encina.GuardTests/Messaging/Diagnostics/QueueMetricsGuardTests.cs` (null arguments; blank meter name; a `Targets` entry rejected when null), `tests/Encina.ContractTests/Messaging/QueueMetricsContractTests.cs` (instrument names, units and attribute keys pinned; the same four names on every transport).
4. **Manifest** `.github/coverage-manifest/Encina.Messaging.json`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina issue #264, pull request M1 of five. M0 merged (the range is registered). #263 Q1 merged: QueueHealthTarget, QueueHealthData and IQueueHealthReader exist in Encina.Messaging/Health. #177 merged: MessagingSemanticConventions exists in core.
TASK: Add QueueFigures, QueueMetricsOptions, QueueFigureSnapshot, QueueMetricsCollector, QueueMetricsLog and AddEncinaQueueMetrics exactly as in the plan Phase 1; the EventId range 40750-40799 is registered by M0.
KEY RULES: Edit/Write only; the snapshot is read by a synchronous callback and never awaits; the loop catches per target and per iteration and only cancellation ends it; the value kept or dropped after a failure and the tenant tag follow the maintainer's answers to Design Choices 3 and 4 (recommended: keep the last value, no tenant tag); attribute values are logical names; time from TimeProvider; Max 15 files.
REFERENCE FILES: src/Encina/Diagnostics/DatabasePoolMetrics.cs, src/Encina.Messaging/Diagnostics/OutboxProcessorMetrics.cs, src/Encina.Compliance.BreachNotification/BreachDeadlineMonitorService.cs, src/Encina.NATS/EncinaNATSOptionsValidator.cs.
```

</details>

### Phase 2: RabbitMQ and Amazon SQS Registration (pull request M2)

<details>
<summary>Tasks</summary>

1. **Modify** `EncinaRabbitMQOptions.cs` (`public QueueMetricsOptions QueueMetrics { get; } = new();`), `ServiceCollectionExtensions.cs` (when enabled, `AddEncinaQueueMetrics("Encina.RabbitMQ", "rabbitmq", QueueFigures.QueueDepth | QueueFigures.Consumers | QueueFigures.DeadLetter, ...)` with the reader factory extracted to one private static method shared with the #263 registration) and the README (the explicit `AddMeter("Encina.RabbitMQ")` until the wildcard of ADR-054 D3 lands).
2. The same three files for `Encina.AmazonSQS` (`QueueDepth | DeadLetter`, system `aws_sqs`), and `EncinaAmazonSQSOptionsValidator.cs` so metric targets obey the URL rules of `DefaultQueueUrl`.
3. **Tests**: `tests/Encina.UnitTests/RabbitMQ/Health/RabbitMQQueueMetricsTests.cs` and `tests/Encina.UnitTests/AmazonSQS/Health/AmazonSQSQueueMetricsTests.cs` (a provider built with `ValidateOnBuild` and `ValidateScopes`, the collector registered, gauges present for the declared figures only), and integration tests `tests/Encina.IntegrationTests/MessageBrokers/RabbitMQ/RabbitMQQueueMetricsIntegrationTests.cs` and `.../AmazonSQS/AmazonSQSQueueMetricsIntegrationTests.cs` (real broker, a `MeterListener`, the depth and DLQ values after publishing).
4. **Manifests** `Encina.RabbitMQ.json` and `Encina.AmazonSQS.json`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Encina issue #264, pull request M2; M1 and the #263 readers for RabbitMQ and SQS (Q2, Q3) merged.
TASK: Wire QueueMetrics into AddEncinaRabbitMQ and AddEncinaAmazonSQS with the figures each reader delivers, plus unit and integration tests.
KEY RULES: a transport registers only the gauges whose figure its reader delivers; options are off by default; no new broker call; the README names the explicit AddMeter line; Max 15 files.
REFERENCE FILES: src/Encina.RabbitMQ/ServiceCollectionExtensions.cs, src/Encina.AmazonSQS/EncinaAmazonSQSOptionsValidator.cs, tests/Encina.TestInfrastructure/Fixtures/RabbitMqFixture.cs and LocalStackFixture.cs.
```

</details>

### Phase 3: Kafka and NATS Registration (pull request M3)

<details>
<summary>Tasks</summary>

1. **Modify** `EncinaKafkaOptions.cs`, `ServiceCollectionExtensions.cs` (`QueueFigures.ConsumerLag | QueueFigures.DeadLetter`, system `kafka`, meter `Encina.Kafka`) and the README; the same for `Encina.NATS` (`QueueDepth | ConsumerLag`, system `nats`, meter `Encina.NATS`) plus `EncinaNATSOptionsValidator.cs` (metrics enabled with `UseJetStream` false fails at startup).
2. **Tests**: unit tests for both registrations and integration tests on the `KafkaFixture` and `NatsFixture` (real lag after producing and partially committing; JetStream pending).
3. **Manifests** `Encina.Kafka.json` and `Encina.NATS.json`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: Encina issue #264, pull request M3; M1 and the #263 readers for Kafka and NATS (Q4, Q5) merged.
TASK: Wire QueueMetrics into AddEncinaKafka and AddEncinaNATS with the figures each reader delivers, plus unit and integration tests.
KEY RULES: Kafka registers no consumers gauge (no Encina consumer exists, Design Choice 5); NATS requires JetStream; no exception message in logs; Max 15 files.
REFERENCE FILES: src/Encina.Kafka/ServiceCollectionExtensions.cs, src/Encina.NATS/EncinaNATSOptionsValidator.cs, tests/Encina.TestInfrastructure/Fixtures/KafkaFixture.cs and NatsFixture.cs.
```

</details>

### Phase 4: Azure Service Bus, Justifications and Documentation (pull request M4)

<details>
<summary>Tasks</summary>

1. **Modify** `EncinaAzureServiceBusOptions.cs`, `ServiceCollectionExtensions.cs` (`QueueDepth | DeadLetter`, system `servicebus`, meter `Encina.AzureServiceBus`) and the README; unit test `tests/Encina.UnitTests/AzureServiceBus/Health/AzureServiceBusQueueMetricsTests.cs`; manifest `Encina.AzureServiceBus.json`. If #263 chooses to drop the Service Bus reader, this registration is dropped too.
2. **Create** the justification files: `tests/Encina.IntegrationTests/MessageBrokers/AzureServiceBus/ServiceBusQueueMetrics.md` (the emulator has no management API), `tests/Encina.PropertyTests/Messaging/QueueMetrics.md` (gauges are last-value snapshots, no complex logic), `tests/Encina.LoadTests/Messaging/QueueMetricsCollector.md` and `tests/Encina.BenchmarkTests/Messaging/QueueMetricsCollector.md` (the snapshot read is a volatile read; reconsider the load file if Design Choice 1 picks option B).
3. **Create** the changelog fragment `changelog.d/264-transport-queue-gauges.added.md` and update the observability guide (the #906 page) through the docs agent: the four gauges, the explicit `AddMeter` line, collection interval and broker cost, alerting examples.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: Encina issue #264, pull request M4; M1 to M3 merged.
TASK: Wire QueueMetrics into AddEncinaAzureServiceBus, add the four justification files, the changelog fragment and the guide section.
KEY RULES: documentation through the docs writer, the fragment through the mechanical fixer, never CHANGELOG.md; justification files follow the title and sections of AGENTS.md section 9; no hand-typed coverage figures; Max 15 files.
REFERENCE FILES: src/Encina.AzureServiceBus/ServiceCollectionExtensions.cs, changelog.d/README.md, docs/guides.
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Provision | Use in this feature |
|--------|-----------|---------------------|
| ADR-054 | D3 meter names, D4 tenant tag, settled points 2 and 4 | Names, tags, no `_total` |
| OpenTelemetry messaging semantic conventions | `messaging.system`, `messaging.destination.name`, `messaging.consumer.group.name`; queue depth and lag are not defined | Attribute keys; the four gauge names are Encina's |
| `AGENTS.md` section 5 | Category consistency, no invented values | The matrix |
| `AGENTS.md` section 3 | Background loops never throw | Collector design |

**Per-transport matrix of this plan** (`Yes` means the gauge is registered):

| Transport | Depth | Lag | Consumers | DLQ | Why |
|-----------|:-----:|:---:|:---------:|:---:|-----|
| RabbitMQ | Yes | N/A | Yes | Yes | Passive declare gives depth and consumers |
| Kafka | N/A | Yes | N/A (Design Choice 5) | Yes (DLQ topic configured) | A log has no depth |
| Azure Service Bus | Yes | N/A | N/A | Yes | Runtime properties; no emulator coverage (#263 Design Choice 3) |
| Amazon SQS | Yes | N/A | N/A | Yes | `GetQueueAttributes`; counts approximate |
| NATS | Yes (JetStream) | Yes | N/A | N/A | Consumer info; core NATS has no queue |
| InMemory | Design Choice 5 | N/A | Design Choice 5 | N/A | |
| Redis.PubSub, MQTT, gRPC, GraphQL | N/A | N/A | N/A | N/A | No backlog or no queue |
| Six planned transports | own plans | | | | They adopt `AddEncinaQueueMetrics` |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `QueueHealthTarget`, `QueueHealthData`, `IQueueHealthReader` and the five readers | `src/Encina.Messaging/Health` and the transports (#263) | The only source of broker figures |
| `DatabasePoolMetrics` | `src/Encina/Diagnostics/DatabasePoolMetrics.cs` | Observable gauge precedent |
| `BreachDeadlineMonitorService` | `src/Encina.Compliance.BreachNotification` | `PeriodicTimer` loop precedent |
| `MessagingSemanticConventions` | #177 (core, not on `main`) | Attribute keys |
| `WithEncina()` | `src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs` | Subscribes by explicit name today; wildcard follows #1787 |
| Broker fixtures | `tests/Encina.TestInfrastructure/Fixtures` | Integration tests |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` (new range `TransportQueueMetrics`) | 40750-40799 | Directly after #263's 40700-40749; used 40750-40752, 40753-40799 free. Verified free in `docs/engineering/eventid-block-registry.md`, every plan on `main` (the planned-transport plans stop at 40699) and #203 |

### Estimated File Count

| PR | Content | New src | Changed src | New tests | Edited tests | Manifest | Other | Files | Lines (est.) |
|----|---------|:-------:|:-----------:|:---------:|:------------:|:--------:|:-----:|:-----:|:------------:|
| M0 | EventId range | 0 | 1 | 0 | 1 | 0 | 2 (Encina PublicAPI, registry) | 4 | ~40 |
| M1 | Collector, snapshot, options, registration | 6 | 0 | 3 | 0 | 1 | 1 (Messaging PublicAPI) | 11 | ~860 |
| M2 | RabbitMQ and SQS | 0 | 5 (2 options, 2 registrations, SQS validator) | 4 | 0 | 2 | 2 (READMEs) | 13 | ~560 |
| M3 | Kafka and NATS | 0 | 5 | 4 | 0 | 2 | 2 | 13 | ~540 |
| M4 | Service Bus, justifications, fragment, guide | 0 | 2 | 1 | 0 | 1 | 7 (README, 4 justification files, fragment, guide) | 11 | ~330 |

Counts include every file of the PR, among them `src/Encina/PublicAPI.Unshipped.txt` (it carries the `EventIdRanges` field, so the EventId range is its own PR M0, as in #263 Q0). Each PR builds and passes alone relative to its prerequisites: M1 depends on M0, #263 Q1 and #177 (merged first); M2 to M4 depend on M1 and on the matching #263 reader PR; no interface changes, so no test double changes.

**Per-file coverage targets** (numeric, never below the package manifest; measured values are reported by the PR):

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|:----:|:-----:|:--------:|:--------:|:-----------:|---------------|
| `QueueMetricsCollector.cs` | 90 | 25 | 50 | 0 | 60 | The loop, failure and timeout paths run on `FakeTimeProvider` and a `MeterListener`; guard covers the constructor; contract pins names, units and attributes; property is justified (last-value gauges); integration is raised in M2 where real brokers run it |
| `QueueMetricsOptions.cs` | 95 | 0 | 0 | 0 | 0 | Validation is pure; guard 0 because `Validate()` has no parameters and no public member validates an argument (its failures are unit tested) |
| `QueueFigureSnapshot.cs` | 95 | 0 | 0 | 0 | 0 | Internal immutable holder, covered through the collector; no public parameters to guard |
| `QueueMetricsServiceCollectionExtensions.cs` | 90 | 30 | 0 | 0 | 0 | Registration paths with the DI test; guard covers null arguments |
| `QueueFigures.cs`, `QueueMetricsLog.cs` | 0 | 0 | 0 | 0 | 0 | A flags enum and source-generated delegates have no logic |
| RabbitMQ `ServiceCollectionExtensions.cs` (M2) | 95 | 45 | 0 | 0 | 0 | Manifest values kept (unit 95, guard 45); the enabled-metrics branch is added to the unit DI test |
| Kafka `ServiceCollectionExtensions.cs` (M3) | 95 | 38 | 0 | 0 | 0 | Manifest values kept (unit 95, guard 38) |
| NATS `ServiceCollectionExtensions.cs` (M3) | 85 | 55 | 0 | 0 | 0 | Manifest values kept (unit 85, guard 55) |
| Azure Service Bus `ServiceCollectionExtensions.cs` (M4) | 95 | 95 | 0 | 0 | 90 | Manifest values kept (unit 95, guard 95, integration 90); M4 ships only a justification for the metrics integration, so the 90 is held by the existing integration tests that build the provider with the check disabled, and the enabled branch is covered by unit |
| SQS `ServiceCollectionExtensions.cs` (M2) | 0 | 0 | 0 | 0 | 55 | Manifest integration 55 kept; the enabled branch is covered by the SQS integration test of M2 |
| `EncinaAzureServiceBusOptions.cs` (M4) | 0 | 0 | 0 | 0 | 85 | Manifest integration 85 kept |
| `EncinaAmazonSQSOptionsValidator.cs` (M2) | 0 | 0 | 0 | 0 | 85 | Manifest integration 85 kept |
| Other touched `Encina<X>Options.cs`, `EncinaNATSOptionsValidator.cs` | 0 | 0 | 0 | 0 | 0 | No per-file manifest target today; unit tests of the registrations cover the new property and rule |

In the rows of existing files a 0 means this plan sets no new target for that flag; no manifest target is lowered. The integration number of `QueueMetricsCollector.cs` (60) is set by M2, where real brokers run it, and the contract number (50) by M1.

The guard target of `QueueMetricsCollector.cs` and `QueueMetricsServiceCollectionExtensions.cs` names `QueueMetricsGuardTests.cs` of M1.

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
You are implementing issue #264 - transport queue gauges - in five pull requests (M0 EventId range, M1 shared collector, M2 RabbitMQ and SQS, M3 Kafka and NATS, M4 Service Bus and documentation), after #263 Q1 and #177, and each transport PR after the matching #263 reader.

PROJECT CONTEXT:
- Encina .NET 10 / C# 14, pre-1.0, no compatibility layers. Edit with Edit/Write only; PublicAPI, manifests and changelog through mechanical-fixer; documentation through docs-writer.
- Broker figures come only from IQueueHealthReader (#263). Gauge callbacks are synchronous and read a snapshot refreshed by a PeriodicTimer loop that never throws.
- Pending Dilemmas (do not decide them): snapshot versus on demand, which Meter object, stale values, tenant tag, InMemory and Kafka consumer scope.

IMPLEMENTATION OVERVIEW:
1. M1: QueueFigures, QueueMetricsOptions, QueueFigureSnapshot, QueueMetricsCollector, QueueMetricsLog (40750-40752), AddEncinaQueueMetrics. 2. M2 to M4: per-transport options property, registration with the supported figures, tests, then justifications, fragment and guide.

KEY PATTERNS:
- One Meter per package named Encina.<Package>; four ObservableGauge<long>; names lowercase, dot-separated, no _total.
- Tags: messaging.system, messaging.destination.name (logical name), messaging.consumer.group.name when set; never ids, bodies, URLs or EncinaError.Message.
- A null figure emits nothing; a failure logs the error code (the value kept afterwards is Design Choice 3, recommended: the last value).

REFERENCE FILES:
- src/Encina/Diagnostics/DatabasePoolMetrics.cs, src/Encina.Messaging/Diagnostics/OutboxProcessorMetrics.cs, src/Encina.<Transport>/ServiceCollectionExtensions.cs, tests/Encina.TestInfrastructure/Fixtures.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | The snapshot is a last-value holder, not an `ICacheProvider` use |
| 2 | OpenTelemetry | ✅ Phases 1-4 | Core purpose: four gauges on the per-package meters |
| 3 | Structured Logging | ✅ Phase 1 | `QueueMetricsLog` 40750-40752, error codes and exception types only |
| 4 | Health Checks | ⏭️ Defer | Queue thresholds are #263; the status gauge is #622 |
| 5 | Validation | ✅ Phase 1 | `QueueMetricsOptions.Validate` at registration, `ErrorCategory.Validation` |
| 6 | Resilience | ✅ Phase 1 | Per-read timeout; a failure never fails the host (the value kept afterwards is Design Choice 3) |
| 7 | Distributed Locks | ❌ N/A | Every instance reports its own view |
| 8 | Transactions | ❌ N/A | Read-only collection |
| 9 | Idempotency | ❌ N/A | Gauges are last-value |
| 10 | Multi-Tenancy | ⏭️ Deviation pending Design Choice 4 | ADR-054 D4 and SPEC-002 AC-044 require a tenant metric tag when multi-tenancy is on (helper owned by #2676); the recommended option A omits it and needs an ADR-054 D4 amendment; the collector has no tenant context; `ITenantContext` does not exist (`IRequestContext.TenantId`, `ITenantProvider`) |
| 11 | Module Isolation | ⏭️ Defer | Per-module dimension has no source (`IModuleContext` does not exist, `IModuleExecutionContext`); tracked with #364 |
| 12 | Audit Trail | ❌ N/A | Operational monitoring, no payload |

---

## Prerequisites & Dependencies

### Required Prerequisites

| Prerequisite | Status | Notes |
|-------------|--------|-------|
| #263 Q1 (shared reader types) and, per transport, its reader PR | Open (plan in this batch) | M1 needs `QueueHealthTarget`, `QueueHealthData`, `IQueueHealthReader`; M2 to M4 need the readers |
| #177 constants class | Open (plan merged) | Attribute keys; `ConsumerGroupName` is added there if absent |

### Recommended (Not Blocking)

| Dependency | Issue | Notes |
|-----------|-------|-------|
| Publish and consume instruments | #725 | Same meters by name; Design Choice 2 |
| Meter wildcard subscription and architecture test | #1787, #1790 | Until then hosts add `AddMeter("Encina.<Package>")` |
| Consumers of the publish-only transports | #1609, #4392, #4393 | Kafka consumer count and the consumed side |
| Observability guide | #906 | Documentation home |
| Health umbrella | #622 | Status gauge and InMemory depth |

---

## Next Steps

1. Link this plan from #264 and ask the maintainer to answer Design Choices 1 to 5 when work starts; answer Design Choice 1 together with Dilemma D2 of #263.
2. Implement M0, then M1 after #263 Q1 and #177; M2 to M4 follow their readers.
3. Follow-up: the six planned transports adopt `AddEncinaQueueMetrics` in their own plans (#237, #238, #239, #240, #241, #242).

---

## Maintainer Decisions

Dilemmas 1 to 5 above are recommended and pending the maintainer; the dated entries are written when work on #264 starts.
