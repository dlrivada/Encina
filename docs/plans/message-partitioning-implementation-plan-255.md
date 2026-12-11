# Implementation Plan: Message Partitioning (partition key on message transports)

> **Issue**: [#255](https://github.com/dlrivada/Encina/issues/255)
> **Type**: Feature
> **Complexity**: Medium (6 phases, 7 existing transports plus the InMemory bus, 74 file changes, 9 pull requests of at most 15 files and 1500 lines)
> **Estimated Scope**: about 400 lines of production code + about 1,400 lines of tests, documentation and manifests
> **Family**: message priority and partitioning (#123, #251, #301, #469, #1254). `IPartitionedMessage` and the outbox `PartitionKey` column are OWNED by [#1254](outbox-partition-key-implementation-plan-1254.md); ordered outbox dispatch is [#469](partitioned-sequential-messaging-implementation-plan-469.md); this plan only carries the key to the brokers.

## Summary

A message that has a partition key keeps it when it leaves Encina for a broker: as the broker's own ordering key where one exists. Where the broker has none, or the destination cannot honour it, the publisher returns a `Left` and sends nothing. A key is never silently dropped.

Facts verified on `origin/main` (2026-12-10):

- **There is no shared transport abstraction** (`IMessageTransport` does not exist). Each transport has its own publisher interface and the transports only publish, so partition assignment, rebalancing and consumer groups have no code to attach to (#256).
- `KafkaMessagePublisher` already takes `key` (`ProduceAsync`, `ProduceWithHeadersAsync`, the `ProduceBatchAsync` tuple); with a null key it sends a random GUID.
- `AmazonSQSMessagePublisher.SendToFifoQueueAsync` takes a required `messageGroupId`; `SendToQueueAsync`, `PublishToTopicAsync` and `SendBatchAsync` set none. Log event 40260 logs the group id.
- `RabbitMQMessagePublisher.PublishAsync` logs the effective routing key (event 40000); no other publisher log template carries an argument that would hold a partition key.
- `AzureServiceBusMessagePublisher` never sets `SessionId`; `EncinaAzureServiceBusOptions.UseSessions` is copied by DI and read by nothing.
- RabbitMQ, NATS, MQTT, Redis.PubSub and InMemory publishers have no key at all. `Encina.InMemory` and `Encina.Redis.PubSub` do not reference `Encina.Messaging`; the other six do.
- The outbox does not publish to transports today (#2385). **No database work is in this plan**: the nullable key column on all 10 providers is #1254.

**Affected packages**: `Encina.Messaging` and the eight transport packages below. **Provider category**: Transports (10 existing, 6 planned; AGENTS.md section 5). `Encina.gRPC` and `Encina.GraphQL` wait for spike #3400.

### Mapping per transport

Every broker cell is confirmed against vendor documentation by the implementing worker before coding.

| Transport | With a key | Otherwise (`Left`, nothing sent) | PR |
| --- | --- | --- | --- |
| Kafka | record `Key` | invalid or conflicting key | P2 |
| Amazon SQS / SNS | `MessageGroupId` on a destination ending in `.fifo` | standard queue or topic (no ordering), any batch holding a keyed message, key outside the id rules | P3 |
| Azure Service Bus | `SessionId` on send, publish and schedule when `UseSessions` is true | `UseSessions` false, key over the session id limit | P4 |
| RabbitMQ | routing key of `PublishAsync` when `ConsistentHashExchange` is true (consistent-hash exchange plugin) | option false, `SendToQueueAsync` (default exchange), a different explicit routing key | P5 |
| NATS | unsupported | publish, request and JetStream publish | P6 |
| MQTT | unsupported | publish | P6 |
| Redis.PubSub | unsupported | publish | P7 |
| InMemory | `EnqueueAsync` delivers keyed messages in enqueue order; `PublishAsync` is already inline | never | P8 |
| gRPC, GraphQL | not planned here (#3400) | | |

Planned 1.0 transports (notes only; each adopts the rule in its own plan):

| Transport | Expected mapping (to confirm in its plan) |
| --- | --- |
| GoogleCloudPubSub (#237) | its `orderingKey` argument; `Left` when message ordering is not enabled |
| AmazonEventBridge (#238) | no ordering key: unsupported, `Left` |
| Pulsar (#239) | message key (ordering depends on the subscription type) |
| Redis.Streams (#240) | one stream has no partitions: unsupported, `Left` |
| ActiveMQ (#241) | message group id (`JMSXGroupID`) if the chosen client exposes it, else `Left` |
| Dapr (#242) | `partitionKey` publish metadata only where the component honours it; the publisher cannot verify this, so its plan decides how a component is declared |

Azure Event Hubs is not one of the six. #255 asks for it; whether that criterion moves into [#611](azure-event-hubs-implementation-plan-611.md), whose plan already takes `partitionKey`, is entry T5.

## Design Choices

<details>
<summary><strong>1. Where the key comes from (Dilemma D1)</strong></summary>

**Options Considered**

| Option | Pros | Cons |
| --- | --- | --- |
| **A) `IPartitionedMessage` (#1254) read by each publisher; the existing `key` and `messageGroupId` arguments stay** | One source from outbox to broker; no publisher signature changes | A type the application does not own can supply a key only to Kafka or SQS FIFO |
| **B) Also `PartitionKeyAttribute(propertyName)`, as the issue proposes** | No code in the record | Reflection, a precedence rule, two ways to say one thing |
| **C) Also a `partitionKey` parameter on every publish method** | Works for foreign types | Changes eight publisher interfaces and their callers |

**Chosen Option:** A, the interface only (recommended, pending the maintainer)
**Rationale**
A wins when the key derives from content (SPEC-002 scenarios S3 and S9); B for message types that should hold no code; C when the caller owns the key. Under A the `PartitionKeyAttribute` acceptance bullet is dropped (Next Steps). `IPartitionedMessage` exists only if #1254's pending choice 1 is A or C; if it is B, this choice is answered again.
**Class:** Dilemma
</details>

<details>
<summary><strong>2. A transport or destination that cannot honour the key (Dilemma D2)</strong></summary>

**Options Considered**

| Option | Pros | Cons |
| --- | --- | --- |
| **A) `Left` `transport.partition_key_unsupported`, nothing sent** | Nothing is silently lost; one rule everywhere | A message keyed only for outbox ordering (#469) cannot go to MQTT, NATS or Redis |
| **B) `Left` by default, plus a per-transport `AllowUnordered` option that sends the key as metadata and logs the fact** | Such messages stay publishable | One more option and log event per transport |
| **C) Send as metadata and succeed** | Never fails | Ordering is lost without any signal |

**Chosen Option:** A, `Left` (recommended, pending the maintainer)
**Rationale**
A wins when ordering is part of correctness; B when one message type fans out to ordered and unordered brokers. C contradicts the issue's purpose. A message without a key behaves as today under every option.
**Class:** Dilemma
</details>

<details>
<summary><strong>3. Explicit argument and message key disagree (Dilemma D3)</strong></summary>

**Options Considered**

| Option | Pros | Cons |
| --- | --- | --- |
| **A) `Left` `transport.partition_key_conflict` when both exist and differ (ordinal)** | No key is discarded unnoticed | A caller cannot override on purpose |
| **B) The explicit argument wins** | The call site is the most specific | The message's key is dropped silently; outbox and broker may group differently |

**Chosen Option:** A, conflict is a `Left` (recommended, pending the maintainer)
**Rationale**
A wins when the message's key is the contract; B when callers re-key per destination.
**Class:** Dilemma
</details>

<details>
<summary><strong>4. A key valid in the outbox but not on the broker (Dilemma D4)</strong></summary>

**Options Considered**

| Option | Pros | Cons |
| --- | --- | --- |
| **A) `Left` `transport.partition_key_invalid`; never truncate or hash** | The key arrives unchanged or not at all | A long or non-ASCII key fails on SQS or Service Bus |
| **B) Hash an over-limit key** | Always publishes | The consumer sees another key; undocumented collisions |

**Chosen Option:** A, reject (recommended, pending the maintainer)
**Rationale**
A wins when consumers read the group or session id as a business key; B when only grouping matters. Base rules (not empty or whitespace, at most 256 UTF-16 code units) come from #1254. Expected broker limits: SQS group id 128 printable ASCII characters without spaces, Service Bus session id 128 characters.
**Class:** Dilemma
</details>

<details>
<summary><strong>5. RabbitMQ and Service Bus need broker topology (Dilemma D5)</strong></summary>

**Options Considered**

| Option | Pros | Cons |
| --- | --- | --- |
| **A) The application declares it: new `ConsistentHashExchange` (false) for RabbitMQ and the existing `UseSessions` for Service Bus; without it a key is a `Left`** | The publisher never assumes ordering it cannot get | A wrong declaration is not detected |
| **B) Always set `SessionId`; RabbitMQ stays unsupported** | No option | An entity without sessions ignores the id silently |

**Chosen Option:** A, explicit declaration (recommended, pending the maintainer)
**Rationale**
A wins because neither publisher manages topology today; B if every Service Bus entity in use has sessions.
**Class:** Dilemma
</details>

<details>
<summary><strong>6. InMemory (Dilemma D6)</strong></summary>

**Options Considered**

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Keyed messages on the queued path go to one dedicated channel with one reader** | Per-key order with little code; a keyed application can be tested | Keyed messages do not run in parallel across keys |
| **B) Hash the key to one lane per worker** | Parallel across keys | More channels; the capacity split must be specified |
| **C) `Left`, like the unsupported brokers** | Smallest | The in-process bus cannot run a keyed application |

**Chosen Option:** A, one ordered lane (recommended, pending the maintainer)
**Rationale**
A wins for a test and single-process bus; B if InMemory carries real load; C if it must mirror the weakest broker.
**Class:** Dilemma
</details>

<details>
<summary><strong>7. The key stays out of logs and telemetry</strong></summary>

**Options Considered**

| Option | Pros | Cons |
| --- | --- | --- |
| **A) No key in any log, error message, tag or metric: event 40260 loses the group id, and a keyed RabbitMQ publish logs a fixed placeholder as the routing key in event 40000** | A customer or tenant id never leaves through telemetry | The group is not visible in logs |
| **B) Log it at Debug** | Easier debugging | Data keys in telemetry |

**Chosen Option:** A
**Rationale**
A key is a data value; B is what the cited rule forbids.
**Class:** Settled
**Settled by:** GDPR Art. 5(1)(c) and ADR-054 D6.3 applied by analogy (it names cache keys, values and query text).
</details>

### Decision register (choices not covered above)

| Id | Decision | Class | Text |
| --- | --- | --- | --- |
| T1 | No `IPartitioningConfig` or `PartitioningStrategy`; the broker hashes the key and owns partition counts; Encina provisions nothing | Dilemma (recommended: A, pending the maintainer) | B) the issue's types, with Encina choosing the partition number; wins when producers must place records on chosen partitions. Under A the "multiple strategies" bullet is not built |
| T2 | A message without a key behaves as today on every transport | Dilemma (recommended: A, pending the maintainer) | B) an option that requires a key; wins for a topic where every record must be ordered |
| T3 | Producer side only; consumption is #256 | Dilemma (recommended: A, pending the maintainer) | B) build consumers here; wins if #256 is folded into this issue |
| T4 | A public static `TransportPartitionKey` in `Encina.Messaging` sharing #1254's key check, no DI registration; InMemory and Redis.PubSub gain the project reference | Trivial | Settled by: the existing `Encina.Messaging` reference of six transport projects |
| T5 | The issue's Event Hubs criterion moves into #611 | Dilemma (recommended: A, pending the maintainer) | A) move it into #611, whose plan already takes `partitionKey`; wins when #255 should close with the existing transports. B) keep it in #255 and wait for #611; wins when Event Hubs must be proven against the shared rule before #255 closes |

## Implementation Phases

| PR | Content | Files |
| --- | --- | ---: |
| P1 | Resolver and error codes: `TransportPartitionKey.cs`, `OutboxPartitionKey.cs`, unit, guard and property tests, PublicAPI, manifest, Load and Benchmark `.md` | 9 |
| P2 | Kafka: publisher, interface docs, unit, contract, integration, manifest, README | 7 |
| P3 | SQS/SNS: publisher, interface docs, `Log.cs`, unit, contract, integration, manifest, README | 8 |
| P4 | Service Bus: publisher, interface docs, options docs, unit, contract, integration, `ServiceBusEmulatorFixture`, manifest, README | 9 |
| P5 | RabbitMQ: options, `ServiceCollectionExtensions`, publisher, PublicAPI, unit, contract, integration, `RabbitMqFixture`, manifest, README | 10 |
| P6 | NATS and MQTT, declared identical sweep: 2 publishers, 2 unit, 2 contract, 2 manifests, 2 READMEs | 10 |
| P7 | Redis.PubSub: csproj, publisher, unit, contract, integration, manifest, README | 7 |
| P8 | InMemory: csproj, bus, unit, property, contract, load test, benchmark `.md`, manifest, README | 9 |
| P9 | Guide, ADR, ADR index, INVENTORY, changelog fragment | 5 |
| **Total** | | **74** |

P1 needs #1254's P1 merged. P2 to P8 need P1, in any order. P9 is last.

### Phase 1: Shared Resolver (P1)

<details>
<summary><strong>Tasks</strong></summary>

1. New `src/Encina.Messaging/Transport/TransportPartitionKey.cs`, `public static class TransportPartitionKey`: `Either<EncinaError, string?> Resolve(object message, string? explicitKey = null)` (both keys pass the same string check, extracted from `OutboxPartitionKey.Resolve` into an internal `OutboxPartitionKey.IsValid(string)`, and fail with the transport code, not `outbox.invalid_partition_key`; differing values are a `Left`) and `Either<EncinaError, Unit> Unsupported(object message, string transport)` (`Right` when there is no key).
2. Error codes in the same file: `transport.partition_key_unsupported` (`ErrorCategory.InvalidRequest`: the request cannot be served there, as #252's `SQS_FIFO_BATCH_UNSUPPORTED`; ADR-062 R2 bars `FailedPrecondition` before #3420), `transport.partition_key_conflict` and `transport.partition_key_invalid` (`Validation`, R3), via `EncinaErrors.Create`; no key value in any message.
3. Tests: unit (every branch), guard (null message, null transport name), property (any valid key resolves unchanged); Load and Benchmark `.md` (a type test and a length check).
4. `PublicAPI.Unshipped.txt` and the manifest entry through `mechanical-fixer`.

</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Plan docs/plans/message-partitioning-implementation-plan-255.md. #1254 added IPartitionedMessage and the internal OutboxPartitionKey in Encina.Messaging. There is no IMessageTransport.
TASK: Implement Phase 1 Tasks 1 to 4.
KEY RULES: Either<EncinaError, T> (ADR-001, ADR-006); EncinaErrors.Create with a category (ADR-062); never put the key in a message or log; XML docs; no DI registration.
REFERENCE FILES: src/Encina.Messaging/Outbox/OutboxPartitionKey.cs (from #1254), src/Encina/Errors/ErrorCategory.cs.
```

</details>

### Phase 2: Brokers with a Native Key (P2 Kafka, P3 SQS/SNS, P4 Service Bus)

<details>
<summary><strong>Tasks</strong></summary>

Kafka (P2):
1. `ProduceAsync` and `ProduceWithHeadersAsync`: `Resolve(message, key)` before building the record; a `Left` returns without calling the producer; no key keeps today's random key. `ProduceBatchAsync` materializes the input and resolves every key before the first produce, so a bad key sends nothing; a broker failure mid-batch stays partial, as today.
2. Correct the `key` documentation (a null key is random, not round-robin). New contract test and integration test on `KafkaFixture` (two records with one key land in one partition in order).

SQS and SNS (P3):
1. `SendToQueueAsync`, `PublishToTopicAsync`: a keyed message on a `.fifo` destination sets `MessageGroupId` and the deduplication id from `messageId` (the rule of `SendToFifoQueueAsync`); any other destination is unsupported.
2. `SendToFifoQueueAsync`: `Resolve(message, messageGroupId)`, so a differing message key is a conflict; apply the broker id rules.
3. `SendBatchAsync`: any keyed message is a `Left` before the call. #252 replaces the method with `PublishBatchAsync`; whichever merges second refuses keyed items.
4. `Log.cs`: drop the group argument of the FIFO send event (40260). LocalStack tests: order within a group, `Left` on a standard queue.

Service Bus (P4):
1. `SendToQueueAsync`, `PublishToTopicAsync`, `ScheduleAsync`: with `UseSessions` set `SessionId`, otherwise unsupported; enforce the session id limit; document the option.
2. Add a session-enabled queue to `ServiceBusEmulatorFixture`; the integration test receives with a session receiver.

</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: Kafka builds Message<string, byte[]> with Key = key ?? new GUID. SQS sets a group id only in SendToFifoQueueAsync; FIFO destinations end in .fifo. Service Bus never sets SessionId; UseSessions is already copied by DI. #2799 (SendBatchAsync fails on success) is not fixed here.
TASK: Implement ONE broker of Phase 2 per pull request.
KEY RULES: resolve and validate before any broker call; never log or echo the key; existing error codes unchanged; async with CancellationToken; shared collection fixtures; contract tests run the real publisher with a double only at the client boundary; confirm limits and emulator support in vendor documentation.
REFERENCE FILES: src/Encina.Kafka/KafkaMessagePublisher.cs, src/Encina.AmazonSQS/AmazonSQSMessagePublisher.cs, src/Encina.AzureServiceBus/AzureServiceBusMessagePublisher.cs, tests/Encina.TestInfrastructure/Fixtures/.
```

</details>

### Phase 3: RabbitMQ (P5)

<details>
<summary><strong>Tasks</strong></summary>

1. `EncinaRabbitMQOptions.ConsistentHashExchange` (bool, false) and its copy line in `AddEncinaRabbitMQ` (the method copies property by property), with a DI test that the option reaches the publisher.
2. `PublishAsync`: with the option the key is the routing key and a different explicit `routingKey` is a conflict; without it a key is unsupported. A keyed publish passes the fixed text `(partition key)` to event 40000 instead of the routing key; a test asserts the key is in no log entry. `SendToQueueAsync`: a key is unsupported.
3. Enable `rabbitmq_consistent_hash_exchange` in `RabbitMqFixture`; declare an `x-consistent-hash` exchange with two queues and assert one key reaches one queue in order.

</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: PublishAsync uses routingKey ?? type name on ExchangeName; SendToQueueAsync uses the default exchange. Encina declares no topology.
TASK: Implement Phase 3 Tasks 1 to 3.
KEY RULES: Left before BasicPublishAsync; the partition key never reaches a log (event 40000 included); secrets stay [JsonIgnore] with ToString; confirm plugin behaviour in RabbitMQ documentation.
REFERENCE FILES: src/Encina.RabbitMQ/RabbitMQMessagePublisher.cs, ServiceCollectionExtensions.cs, tests/Encina.TestInfrastructure/Fixtures/RabbitMqFixture.cs.
```

</details>

### Phase 4: Brokers without a Key (P6 NATS and MQTT, P7 Redis.PubSub)

<details>
<summary><strong>Tasks</strong></summary>

1. After the argument checks of every publish method (NATS `PublishAsync`, `RequestAsync`, `JetStreamPublishAsync`; MQTT and Redis `PublishAsync`), return the `Left` of `TransportPartitionKey.Unsupported(...)` before any client call.
2. P6 is one identical sweep: `NATSMessagePublisher.cs`, `MQTTMessagePublisher.cs`, their unit and new contract tests, manifests and READMEs.
3. P7 adds the `Encina.Messaging` reference (also added by #251 if it merges first); the integration test asserts no subscriber receives anything.

</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: NATS, MQTT and Redis Pub/Sub have no partition or ordering key (confirm in vendor documentation).
TASK: Implement Phase 4: P6 as one identical sweep over the listed files with no other logic, P7 separately.
KEY RULES: nothing is sent for a keyed message; unkeyed behaviour unchanged; tests execute the real publisher.
REFERENCE FILES: src/Encina.NATS/NATSMessagePublisher.cs, src/Encina.MQTT/MQTTMessagePublisher.cs, src/Encina.Redis.PubSub/RedisPubSubMessagePublisher.cs.
```

</details>

### Phase 5: InMemory (P8)

<details>
<summary><strong>Tasks</strong></summary>

1. Reference `Encina.Messaging`.
2. `EnqueueAsync`: resolve the key (`Left` when invalid); keyed messages go to one extra channel with the same capacity and `FullMode` settings and exactly one reader; `PendingCount` sums both; disposal drains both as today.
3. Unit, property (per-key delivery order equals enqueue order for any interleaving), contract and load tests with concurrent producers; benchmark `.md` (a channel write).

</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```text
CONTEXT: InMemoryMessageBus drains a Channel with WorkerCount workers; handler failures on that path are logged.
TASK: Implement Phase 5 Tasks 1 to 3.
KEY RULES: the new reader catches per iteration (cancellation ends it); no exception escapes; a failed handler is logged as today, never reported as success; no Thread.Sleep.
REFERENCE FILES: src/Encina.InMemory/InMemoryMessageBus.cs, EncinaInMemoryOptions.cs.
```

</details>

### Phase 6: Documentation (P9)

<details>
<summary><strong>Tasks</strong></summary>

1. `docs-writer`: guide "Partition keys on message transports" with the verified table and the limits of ordering (a retried message can arrive late; no personal data in keys a broker console shows); INVENTORY; an ADR (number assigned when the PR opens) with its `docs/architecture/adr/index.md` row, recording choices 1 to 6 and entries T1 to T3 and T5.
2. `changelog.d/255-message-partitioning.added.md` (`mechanical-fixer`). Release build with zero warnings; every flag at its target.

</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 6</strong></summary>

```text
CONTEXT: documentation and changelog fragments have path owners (docs-writer, mechanical-fixer).
TASK: Finish Phase 6 after P1 to P8 merged.
KEY RULES: English only; coverage figures only through covref markers; list only confirmed broker behaviour.
REFERENCE FILES: changelog.d/README.md, docs/architecture/adr/index.md.
```

</details>

### Per-file coverage targets (entered in the PR that carries the tests)

"Existing" values are the manifest values of 2026-12-10 and never go down. Other touched files keep their current targets.

| File | PR | Target per flag | Justification |
| --- | --- | --- | --- |
| `Transport/TransportPartitionKey.cs` | P1 | unit 100, guard 80, property 90 | Every branch unit-tested; guard reaches the argument checks; property covers the success path |
| `KafkaMessagePublisher.cs` | P2 | unit 95, guard 15, contract 75, integration 30 | Unit and guard existing; contract and integration new (precedents: SQS contract 75, NATS integration 30) |
| `AmazonSQSMessagePublisher.cs` | P3 | unit 95, guard 10, contract 75, integration 85 | Existing |
| `AzureServiceBusMessagePublisher.cs` | P4 | unit 90, guard 15, contract 90, integration 90 | Existing |
| `RabbitMQMessagePublisher.cs` | P5 | unit 95, guard 20, contract 75, integration 30 | Unit and guard existing; contract 75 as the SQS publisher (the new test drives every `Right` and `Left` of publish and send); integration 30 as NATS (one real-broker routing test) |
| `EncinaRabbitMQOptions.cs` | P5 | unit 100 | Auto-properties; the DI test sets and reads the new one |
| `OutboxPartitionKey.cs` | P1 | #1254's targets | The extracted check stays covered by its tests |
| `Encina.AmazonSQS/Log.cs` | P3 | 0 | Source-generated `[LoggerMessage]`, no logic |
| `IKafkaMessagePublisher.cs`, `IAmazonSQSMessagePublisher.cs`, `IAzureServiceBusMessagePublisher.cs` | P2 to P4 | 0 | Documentation-only edits to declarations |
| `EncinaAzureServiceBusOptions.cs` | P4 | integration 85 | Existing; documentation-only edit |
| RabbitMQ `ServiceCollectionExtensions.cs` | P5 | unit 95, guard 45 | Existing |
| `NATSMessagePublisher.cs` | P6 | unit 95, guard 15, contract 40, integration 30 | The contract test drives only the refusals |
| `MQTTMessagePublisher.cs` | P6 | unit 85, guard 10, contract 20 | Same; the file is large |
| `RedisPubSubMessagePublisher.cs` | P7 | unit 70, guard 20, integration 85, contract 30 | Existing; contract drives the refusal |
| `InMemoryMessageBus.cs` | P8 | unit 80, property 40, contract 40 | Unit existing; property and contract drive the queued path |

## Research

### Relevant Standards & Specifications

| Standard or source | Relevance |
| --- | --- |
| Kafka producer documentation | Key-based partitioning, per-partition order |
| AWS SQS and SNS FIFO documentation | `MessageGroupId`, deduplication, id limits |
| Azure Service Bus sessions | `SessionId`, session-enabled entities |
| RabbitMQ consistent-hash exchange plugin | Hashing the routing key |
| Enterprise Integration Patterns, Message Sequence | Per-key order |
| AGENTS.md sections 3, 5, 6, 9; ADR-001, ADR-006, ADR-054, ADR-062 | Fail visibly, category consistency, errors, telemetry |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
| --- | --- | --- |
| `IPartitionedMessage`, `OutboxPartitionKey` (#1254) | `src/Encina.Messaging/Outbox/` | Key source and validation |
| Per-transport publishers | `src/Encina.{Kafka,AmazonSQS,AzureServiceBus,RabbitMQ,NATS,MQTT,Redis.PubSub,InMemory}` | Where the key is applied or refused |
| `PartitionKeys.ForTenant` (#469) | `src/Encina.Messaging/Outbox/` | Per-tenant keys composed by the application |
| Broker fixtures | `tests/Encina.TestInfrastructure/Fixtures/` | Integration tests |
| `BatchPublishItem.Key` (#252) | `src/Encina.Messaging/Transport/` when merged | Batch keys |

### Event ID Allocation

| Package | Range | Notes |
| --- | --- | --- |
| All | none new | A refusal returns a `Left` and logs nothing; no range is claimed (14500-14549 stays free, 14450-14499 is #254's) |
| `Encina.AmazonSQS` | existing event 40260 | Template loses the group id |
| `Encina.RabbitMQ` | existing event 40000 | Template unchanged; a keyed publish passes a placeholder |

### Estimated File Count

| Category | Files | Notes |
| --- | ---: | --- |
| Source and csproj | 19 | P1 2, P2 2, P3 3, P4 3, P5 3, P6 2, P7 2, P8 2 |
| Tests, fixtures, justifications | 31 | P1 5, P2 3, P3 3, P4 4, P5 4, P6 4, P7 3, P8 5 |
| PublicAPI and manifests | 11 | P1 2, P2 1, P3 1, P4 1, P5 2, P6 2, P7 1, P8 1 |
| READMEs, guide, ADR, INVENTORY, changelog | 13 | P2 to P8 8, P9 5 |
| **Total** | **74** | Equals the PR table |

## Combined AI Agent Prompts

<details>
<summary><strong>Combined Prompt — All Phases</strong></summary>

```text
PROJECT CONTEXT: Encina, pre-1.0, .NET 10 / C# 14. Issue #255, plan docs/plans/message-partitioning-implementation-plan-255.md. Each transport has its own publisher; transports only publish. #1254 (IPartitionedMessage, outbox column on 10 providers) must have merged its first PR. Read AGENTS.md first.
IMPLEMENTATION OVERVIEW: (1) TransportPartitionKey in Encina.Messaging. (2) Kafka key, SQS/SNS FIFO group, Service Bus session. (3) RabbitMQ consistent-hash routing key. (4) NATS, MQTT and Redis refusals. (5) InMemory ordered lane. (6) Docs. Nine pull requests (P1 to P9).
KEY PATTERNS: a key is applied natively or the publish returns Left and sends nothing; unkeyed messages behave as today; no truncation or hashing; the key is never logged, tagged or echoed in an error; no publisher signature changes, a new option only for RabbitMQ; no database change; async with CancellationToken; shared collection fixtures.
REFERENCE FILES: src/Encina.Kafka/KafkaMessagePublisher.cs, src/Encina.AmazonSQS/AmazonSQSMessagePublisher.cs, src/Encina.AzureServiceBus/AzureServiceBusMessagePublisher.cs, src/Encina.RabbitMQ/RabbitMQMessagePublisher.cs, src/Encina.InMemory/InMemoryMessageBus.cs, tests/Encina.TestInfrastructure/Fixtures/.
```

</details>

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Publishing reads no cacheable data |
| 2 | OpenTelemetry | ⏭️ | Transport publish spans are #725 (open); this plan adds no tag, and never the key |
| 3 | Structured Logging | ✅ | Phase 2 removes the group id from the FIFO event, Phase 3 keeps the key out of the RabbitMQ routing-key log; no new event |
| 4 | Health Checks | ❌ | No new dependency; broker health checks exist |
| 5 | Validation | ✅ | Key rules and broker limits checked before any broker call (Phases 1 to 5) |
| 6 | Resilience | ❌ | No new external call; broker failures keep today's `Left` (#742) |
| 7 | Distributed Locks | ❌ | No shared state; brokers order within a key |
| 8 | Transactions | ❌ | Broker publish is not transactional with the database; the outbox is (#1254, #2385) |
| 9 | Idempotency | ❌ | Message ids are unchanged; duplicate handling is the inbox's |
| 10 | Multi-Tenancy | ⏭️ | Applications compose tenant and key with `PartitionKeys.ForTenant` (#469); `TenantId` on outbox rows is #737 |
| 11 | Module Isolation | ❌ | No module scoping is introduced |
| 12 | Audit Trail | ❌ | No compliance-relevant state changes |

## Prerequisites & Dependencies

- #1254's first pull request (`IPartitionedMessage`, `OutboxPartitionKey`) before P1; it assumes #1254's pending choice 1 is answered A or C.
- Coordination, not blocking: #251 edits the same publishers; #252 replaces the batch methods; #2385 will publish outbox rows to brokers and gets the key from the rehydrated message.
- #3400 decides gRPC and GraphQL; until then "every transport" is not complete for them.

## Next Steps

1. Maintainer answers choices 1 to 6 and entries T1 to T3 and T5 when work starts.
2. Orchestrator updates #255 to the answered scope: under the recommendations there is no `PartitionKeyAttribute`, `IPartitioningConfig` or `PartitioningStrategy`; Event Hubs moves to #611 (T5); consumption moves to #256.
3. Worker briefs per pull request (P1 to P9) after #1254's first pull request merges.
