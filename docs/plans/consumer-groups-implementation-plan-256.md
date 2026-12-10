# Implementation Plan: Consumer Groups abstraction

> **Issue**: [#256](https://github.com/dlrivada/Encina/issues/256)
> **Type**: Feature
> **Complexity**: High (6 phases, 81 file changes, 7 pull requests of at most 15 files and 1500 lines)
> **Estimated Scope**: about 900 lines of production code + about 2,200 lines of tests, documentation and manifests
> **Depends on**: [#4392](transport-consumer-resilience-implementation-plan-4392.md) (consumer contracts and consumers), [#130](competing-consumers-implementation-plan-130.md) (competing consumption); both plans have open Dilemmas.

## Summary

`IConsumerGroup` gives an application one way to join a group of instances that share a message source, leave it, commit a position, list members and hear about rebalances. Where a broker cannot do one of these, the operation returns a `Left` (or startup fails); nothing is silently ignored.

Facts verified on `origin/main` (2026-12-10):

- No transport consumes today: `IConsumerGroup`, `ConsumerGroupMember`, `MessageOffset` and `IMessageConsumer` do not exist. `Encina.Kafka` is publish-only.
- Options already exist and are read by no consumer: `EncinaKafkaOptions.GroupId` (`encina-consumer`) and `EnableAutoCommit`; `EncinaAzureServiceBusOptions.SubscriptionName` and `UseSessions`.
- #4392 owns `IMessageConsumer`, `IConsumerSubscription`, `ConsumerHandler<TMessage>` and one consumer per existing transport. #130 owns `ICompetingMessageConsumer`, concurrency, locks, the consumer identity and the explicit group name, and leaves `IConsumerGroup`, offsets and rebalance notifications to this issue.
- [#255](https://github.com/dlrivada/Encina/issues/255) (plan on branch `docs/plan-255`) is producer side only. This plan adds no partition key type: ordering per key inside a group comes from #255's keys and the broker's partitioning.
- There is no Redis Streams package; its plan ([#240](redis-streams-implementation-plan-240.md)) builds `XREADGROUP` consumption with Redis-specific options.
- Lag gauges belong to [#264](transport-queue-metrics-implementation-plan-264.md); transport spans to #725.

**Affected packages**: `Encina.Messaging`, `Encina.Kafka`, `Encina.Redis.Streams` (from #240), and test and documentation files for the other transports. **Provider category**: Transports (10 existing, 6 planned; AGENTS.md section 5). No database work.

### Mapping per transport

`J` = join and leave, `C` = commit a position, `M` = list members, `R` = rebalance notifications. "Unsupported" means a `Left` `encina.consumer_group.unsupported` from the operation, or a startup failure for join.

| Transport | Group concept | J | C | M | R |
| --- | --- | :-: | :-: | :-: | :-: |
| Kafka | native consumer group | yes | yes | yes (admin describe) | yes |
| Redis.Streams (#240, planned) | `XGROUP`, `XREADGROUP`; position is the entry id | yes | yes (`XACK`) | yes (`XINFO CONSUMERS`) | unsupported (no assignment) |
| Azure Service Bus | topic subscription or queue; competing receivers | yes | unsupported (settled by the handler result) | unsupported | unsupported |
| Amazon SQS | queue; competing receivers | yes | unsupported | unsupported | unsupported |
| RabbitMQ | consumers on one queue | yes | unsupported | unsupported | unsupported |
| NATS | queue group or shared durable consumer | yes | unsupported | unsupported | unsupported |
| MQTT | MQTT 5 shared subscription | yes | unsupported | unsupported | unsupported |
| InMemory | competing subscriptions in the consumer (#130) | yes | unsupported | unsupported | unsupported |
| Redis.PubSub | none: every subscriber receives every message | startup fails | - | - | - |
| gRPC, GraphQL | none: request bridges without a queue | startup fails | - | - | - |

Planned transports other than Redis.Streams, to confirm in their own plans: GoogleCloudPubSub (subscription; competing), Pulsar (subscription name, shared types), ActiveMQ (queue; competing), AmazonEventBridge (no consumption group: startup fails), Dapr (component dependent: startup fails unless its plan declares competing delivery).

## Design Choices

<details>
<summary><strong>1. What the group consumes through (Dilemma D1)</strong></summary>

**Options Considered**

| Option | Pros | Cons |
| --- | --- | --- |
| **A) `IConsumerGroup` sits on #4392 and #130: one shared adapter over `ICompetingMessageConsumer` for queue brokers, native implementations only where the broker has group features (Kafka, Redis Streams)** | One consumption loop per transport; five brokers need no new code | Waits for #4392 and #130 |
| **B) Each transport implements `IConsumerGroup` with its own loop** | Independent of #4392 and #130 | Two consumers per transport; duplicate ack, lock and shutdown logic |
| **C) Only Kafka and Redis Streams; others have no group** | Smallest | Application code is not portable, against the issue |

**Chosen Option:** A (recommended, pending the maintainer)
**Rationale**
A wins when portable consumer code is the goal; B if #4392 and #130 stall; C if only log-style brokers matter before 1.0.
**Class:** Dilemma
</details>

<details>
<summary><strong>2. Position model (Dilemma D2)</strong></summary>

**Options Considered**

| Option | Pros | Cons |
| --- | --- | --- |
| **A) `MessageOffset(string Source, int? Partition, string Position)`; `Position` is the broker's token** | Fits Kafka offsets and Redis entry ids | Applications cannot do arithmetic on it |
| **B) The issue's `MessageOffset(Topic, Partition, long Offset)`** | Simple for Kafka | Cannot hold a Redis Streams id |

**Chosen Option:** A, opaque token (recommended, pending the maintainer)
**Rationale**
A wins for portability; B if the abstraction is Kafka-first and Redis Streams stays out.
**Class:** Dilemma
</details>

<details>
<summary><strong>3. Capability the broker lacks (Dilemma D3)</strong></summary>

**Options Considered**

| Option | Pros | Cons |
| --- | --- | --- |
| **A) One interface; `Capabilities` flags; an unsupported call returns `Left`** | One type to inject; matches the issue | Failure at run time unless the flag is checked |
| **B) `IOffsetCommittingGroup`, `IMemberListingGroup` capability interfaces** | Unsupported calls do not compile | Casts at every call site; four types |

**Chosen Option:** A (recommended, pending the maintainer)
**Rationale**
A wins when most code only joins and leaves; B when code that commits must be proven at compile time.
**Class:** Dilemma
</details>

<details>
<summary><strong>4. Option names and group name source (Dilemma D4)</strong></summary>

**Options Considered**

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Group name and consumer id come from the registration (`ConsumerGroupDefinition`, rules of #130 choices 18 and 25); Kafka options `GroupId` and `EnableAutoCommit` keep their names; a conflicting value fails startup** | No renaming; one source per value | `GroupId` on the Kafka options is not read by groups |
| **B) Rename to the issue's `ConsumerGroupId`, `ConsumerId`, `AutoCommit`, `SessionTimeout`** | Matches the issue text | Churn; transport-specific copies of a shared setting |

**Chosen Option:** A (recommended, pending the maintainer)
**Rationale**
A wins when one portable registration is the contract; B when the Kafka options are the main user surface. Under A, `EnableAutoCommit = true` with a group registration is a startup failure (a handler `Left` could not hold the offset back).
**Class:** Dilemma
</details>

<details>
<summary><strong>5. Redis Streams criterion (Dilemma D5)</strong></summary>

**Options Considered**

| Option | Pros | Cons |
| --- | --- | --- |
| **A) This plan delivers the adapter as P6 after #240 merges** | The criterion stays here, one owner | #256 closes late |
| **B) Move the criterion into #240** | #256 closes sooner | #240 grows; its consumer options must adopt this contract |

**Chosen Option:** A (recommended, pending the maintainer)
**Rationale**
A wins if #240 is close; B if it is far off.
**Class:** Dilemma
</details>

<details>
<summary><strong>6. A rebalance listener that returns <code>Left</code> or throws (Dilemma D6)</strong></summary>

**Options Considered**

| Option | Pros | Cons |
| --- | --- | --- |
| **A) The group becomes `Faulted`, stops consuming, leaves, and its health check is unhealthy** | A listener that could not flush state does not keep processing | One bad callback stops consumption |
| **B) Log and keep consuming** | Availability | State handed over wrongly with only a log |

**Chosen Option:** A (recommended, pending the maintainer)
**Rationale**
A wins when listeners guard state; B for best-effort notifications. Under both, nothing is reported as success.
**Class:** Dilemma
</details>

<details>
<summary><strong>7. When a position is committed (Dilemma D7)</strong></summary>

**Options Considered**

| Option | Pros | Cons |
| --- | --- | --- |
| **A) `CommitMode.AfterSuccess` (default) and `Manual`; neither ever commits past an unprocessed or failed offset** | At-least-once without code; control when wanted | Two modes to document |
| **B) Manual only** | Explicit | Every application writes the same commit code |

**Chosen Option:** A (recommended, pending the maintainer)
**Rationale**
A wins for typical consumers; B where commits join a database transaction. A manual commit beyond the lowest unprocessed offset, or for a revoked partition, is a `Left`.
**Class:** Dilemma
</details>

### Decision register

| Id | Choice | Class | Settled by |
| --- | --- | --- | --- |
| T1 | Contracts live in `Encina.Messaging/Consumers/Groups`; broker code in the transport packages | Settled | AGENTS.md section 3 (provider coherence) |
| T2 | Every operation returns `Either<EncinaError, T>`; the issue's `Task` signatures change | Settled | AGENTS.md section 3, ADR-001 |
| T3 | Times come from `TimeProvider` and end in `AtUtc`; `JoinedAtUtc` is nullable because brokers report no join time for other members | Settled | AGENTS.md sections 3 and 4 |
| T4 | A transport that cannot do what was asked fails visibly (startup or `Left`), never broadcasts or ignores | Settled | AGENTS.md section 3 (never swallowed, fail closed), ADR-062 R4 |
| T5 | Lag gauges are not built here (#264) | Trivial | #130 plan boundaries table |

## Implementation Phases

| PR | Content | Files |
| --- | --- | ---: |
| P1 | Contracts, records, error codes and their tests | 15 |
| P2 | Shared competing adapter, DI, health check, contract suite | 13 |
| P3 | Listener decorator, logs, metrics, EventId range | 12 |
| P4 | Contract and integration classes for the queue transports | 12 |
| P5 | Kafka consumer group | 12 |
| P6 | Redis Streams group (after #240) | 11 |
| P7 | Guide, ADR and index, INVENTORY, transports page, changelog | 6 |

### Files per pull request

- **P1** (`G` = `src/Encina.Messaging/Consumers/Groups/`): `G/IConsumerGroup.cs`, `G/IConsumerGroupListener.cs`, `G/IConsumerGroupProvider.cs`, `G/ConsumerGroupCapabilities.cs`, `G/ConsumerGroupState.cs`, `G/CommitMode.cs`, `G/ConsumerGroupMember.cs`, `G/MessageOffset.cs`, `G/ConsumerGroupDefinition.cs`, `G/ConsumerGroupErrors.cs`, `ConsumerGroupContractsTests.cs` (unit), `ConsumerGroupContractsGuardTests.cs`, `MessageOffsetPropertyTests.cs`, `PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Messaging.json`.
- **P2**: `G/CompetingConsumerGroup.cs`, `G/CompetingConsumerGroupProvider.cs`, `G/ConsumerGroupHostedService.cs`, `G/ConsumerGroupServiceCollectionExtensions.cs`, `G/ConsumerGroupHealthCheck.cs`, `CompetingConsumerGroupTests.cs`, `ConsumerGroupRegistrationTests.cs`, `CompetingConsumerGroupGuardTests.cs`, `ConsumerGroupContractTests.cs`, `tests/Encina.LoadTests/Messaging/ConsumerGroups.md`, `tests/Encina.BenchmarkTests/Messaging/ConsumerGroups.md`, `PublicAPI.Unshipped.txt`, `Encina.Messaging.json`.
- **P3**: `G/ObservedConsumerGroupListener.cs`, `G/ConsumerGroupMetrics.cs`, `Diagnostics/ConsumerGroupLogMessages.cs`, `G/ConsumerGroupServiceCollectionExtensions.cs`, `src/Encina/Diagnostics/EventIdRanges.cs`, `docs/engineering/eventid-block-registry.md`, `EncinaEventIdAllocationTests.cs`, `ObservedConsumerGroupListenerTests.cs`, `ConsumerGroupMetricsTests.cs`, `ObservedConsumerGroupListenerGuardTests.cs`, `PublicAPI.Unshipped.txt` (Encina core, for the range), `Encina.Messaging.json`.
- **P4**: `{RabbitMQ,NATS,MQTT,AzureServiceBus,AmazonSQS,InMemory,RedisPubSub}ConsumerGroupContractTests.cs` (7) and `{RabbitMQ,NATS,MQTT,AzureServiceBus,AmazonSQS}ConsumerGroupIntegrationTests.cs` (5).
- **P5**: `KafkaConsumerGroup.cs`, `KafkaConsumerGroupProvider.cs`, `KafkaMessageConsumer.cs`, `ServiceCollectionExtensions.cs`, `KafkaConsumerGroup{,Registration,Guard,Contract,Integration}Tests.cs` (5), `PublicAPI.Unshipped.txt`, `Encina.Kafka.json`, `README.md`.
- **P6**: `RedisStreamsConsumerGroup.cs`, `RedisStreamsConsumerGroupProvider.cs`, `ServiceCollectionExtensions.cs`, `RedisStreamsConsumerGroup{,Registration,Guard,Contract,Integration}Tests.cs` (5), `PublicAPI.Unshipped.txt`, `Encina.Redis.Streams.json`, `README.md`.
- **P7**: `docs/features/consumer-groups.md`, the ADR file, `docs/architecture/adr/index.md`, `docs/INVENTORY.md`, `docs/messaging/transports.md`, the changelog fragment.

Order: P1 (needs #4392 PR-1), P2 (needs #130 PR-1 to PR-3), P3, then P4 (needs the #130 transport PRs), P5 (needs the #4392 and #130 Kafka PRs), P6 (needs #240), P7 last. P5 and P6 need P3.

### Phase 1: Core Models and Contracts (P1)

<details>
<summary><strong>Tasks</strong></summary>

All under `src/Encina.Messaging/Consumers/Groups/`.

1. `IConsumerGroup : IAsyncDisposable`: `string GroupId`, `string ConsumerId`, `ConsumerGroupCapabilities Capabilities`, `ConsumerGroupState State`; `JoinAsync<TMessage>(ConsumerHandler<TMessage> handler, CancellationToken)` and `LeaveAsync(CancellationToken)` returning `ValueTask<Either<EncinaError, Unit>>`; `CommitAsync(MessageOffset, CancellationToken)`; `GetMembersAsync(CancellationToken)` returning `Either<EncinaError, IReadOnlyList<ConsumerGroupMember>>`.
2. `ConsumerGroupMember(string ConsumerId, IReadOnlyList<int> AssignedPartitions, DateTimeOffset? JoinedAtUtc)`, `MessageOffset` (choice 2), `ConsumerGroupDefinition` (name, source, group, consumer id, `CommitMode`, listener type), `ConsumerGroupCapabilities` (`[Flags]`: `Commit`, `ListMembers`, `Rebalance`), `ConsumerGroupState`.
3. `IConsumerGroupListener`: `OnPartitionsAssignedAsync`, `OnPartitionsRevokedAsync`, `OnPartitionsLostAsync`, each `(IReadOnlyList<int>, CancellationToken)` returning `ValueTask<Either<EncinaError, Unit>>`; `IConsumerGroupProvider`: `Either<EncinaError, IConsumerGroup> Create(ConsumerGroupDefinition, IConsumerGroupListener)`.
4. `ConsumerGroupErrors` (constant messages, ADR-062): `encina.consumer_group.unsupported` and `.configuration_invalid` (`Internal`), `.not_joined`, `.already_joined`, `.partition_revoked` (`Conflict`), `.broker_unavailable` (`Unavailable`), `.faulted` (`Internal`).
5. Tests: unit (records, error categories), guard, property (offset equality and round trip of the token); PublicAPI and manifest.

</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Plan docs/plans/consumer-groups-implementation-plan-256.md. #4392 PR-1 added ConsumerHandler<TMessage> in Encina.Messaging/Consumers.
TASK: Implement Phase 1 Tasks 1 to 5.
KEY RULES: Either<EncinaError, T>; constant error messages without broker addresses or payloads; XML docs; no DI registration here.
REFERENCE FILES: src/Encina/Errors/ErrorCategory.cs, docs/plans/transport-consumer-resilience-implementation-plan-4392.md (Phase 1).
```

</details>

### Phase 2: Default Implementation, Configuration and DI (P2)

<details>
<summary><strong>Tasks</strong></summary>

1. `CompetingConsumerGroup` (internal): join subscribes through the keyed `ICompetingMessageConsumer` with `ConsumerGroup` and `ConsumerId`; leave stops it with #130's drain and redelivery; `CommitAsync` and `GetMembersAsync` return `unsupported`; `Capabilities` is none. `CompetingConsumerGroupProvider` creates it.
2. `ConsumerGroupServiceCollectionExtensions.AddEncinaConsumerGroup<TMessage>(name, providerKey, source, configure)`: uses `TryAdd*`; registers the options, `TimeProvider`, the group (keyed by name) and a hosted starter that joins on start and leaves on stop. It prefers a keyed `IConsumerGroupProvider`, falls back to the competing one, and fails startup when neither exists (Redis.PubSub, gRPC, GraphQL, unknown key).
3. `ConsumerGroupHealthCheck : IEncinaHealthCheck` (one per group): unhealthy when `Faulted`, or left without being asked.
4. Nothing is accepted and then ignored: startup fails (`configuration_invalid`) when a provider without `Commit` gets `CommitMode.Manual`, or a provider without `Rebalance` gets a custom listener. A `Left` from join fails startup and a `Left` from leave on stop makes `StopAsync` throw. The registration adds `AddOptions` and `AddLogging`; the transport consumer itself comes from `AddEncina<Transport>Consumer()` (#4392), and its absence fails startup.
5. Tests: unit (adapter, startup failure), DI test with `ValidateOnBuild` and `ValidateScopes` (also with the #130 and #4392 registrations), guard, abstract `ConsumerGroupContractTests` with a fake competing consumer; Load and Benchmark `.md`.

</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: #130 provides ICompetingMessageConsumer keyed by provider key and its settings record.
TASK: Implement Phase 2 Tasks 1 to 5.
KEY RULES: never report a join as success when the subscription returned Left; a hosted service Left on start fails startup; async with CancellationToken; no second consumption loop.
REFERENCE FILES: docs/plans/competing-consumers-implementation-plan-130.md (Phases 1 and 2), src/Encina.Messaging/Health/.
```

</details>

### Phase 3: Cross-Cutting Integration and Observability (P3)

<details>
<summary><strong>Tasks</strong></summary>

1. `ObservedConsumerGroupListener` (internal): wraps the application listener before it reaches the provider; logs, counts, and applies choice 6 (a `Left` or exception faults the group; cancellation propagates).
2. `Diagnostics/ConsumerGroupLogMessages.cs`, `[LoggerMessage]`, EventIds from 14550 (joined, left, join failed, partitions assigned, revoked, lost, commit failed, faulted), with logical group names only; errors by code or `ForLogging()`.
3. `ConsumerGroupMetrics`: `encina.messaging.consumer_group.rebalances` and `.commit.failures` (ADR-054 naming).
4. `EventIdRanges.MessagingConsumerGroups = (14550, 14599)`, the registry row, the range added to the allocation test; unit tests; PublicAPI; manifest.

</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: P2 registers the groups. EventIds are registered before use (ADR-021).
TASK: Implement Phase 3 Tasks 1 to 4; re-check that 14550-14599 is still free in the registry, docs/plans and open PRs.
KEY RULES: no payload, key or EncinaError.Message in logs or tags; sequential ids.
REFERENCE FILES: src/Encina/Diagnostics/EventIdRanges.cs, docs/engineering/eventid-block-registry.md.
```

</details>

### Phase 4: Queue Transports (P4)

<details>
<summary><strong>Tasks</strong></summary>

1. One class derived from the contract suite for RabbitMQ, NATS, MQTT, Azure Service Bus, Amazon SQS and InMemory, plus one for Redis.PubSub asserting the startup failure (7 files).
2. One integration class for RabbitMQ, NATS, MQTT, Azure Service Bus and Amazon SQS on the shared broker collection fixtures: two members share one source, each message handled once, leave redelivers (5 files).

</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: the queue transports need no production code; #130 provides their competing consumers.
TASK: Implement Phase 4: tests only, executing the real consumers.
KEY RULES: shared [Collection] fixtures, no new fixture per class; confirm shared-delivery behaviour in vendor documentation.
REFERENCE FILES: tests/Encina.IntegrationTests/, tests/Encina.TestInfrastructure/Fixtures/.
```

</details>

### Phase 5: Kafka (P5)

<details>
<summary><strong>Tasks</strong></summary>

1. `KafkaConsumerGroup` and `KafkaConsumerGroupProvider` in `Encina.Kafka`; `KafkaMessageConsumer` (#4392, #130) gains an internal seam for the assigned, revoked and lost callbacks and explicit offset store and commit. Leave closes the consumer so the broker rebalances at once.
2. `AfterSuccess` stores the offset only after `Right`; a `Left` uses #4392's negative acknowledgement and holds the partition's commit position. Manual commit follows choice 7.
3. `GetMembersAsync` uses the admin client's group description (member id and assignment; `JoinedAtUtc` set only for the local member).
4. `AddEncinaKafkaConsumerGroups()` registers the keyed provider and the admin client; startup fails when `EnableAutoCommit` is true.
5. Unit (substitute consumer and admin client), guard, DI, contract, integration on `KafkaFixture` (two members split partitions; one leaves and the other takes them; a failed message is redelivered); PublicAPI, manifest, README.

</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```text
CONTEXT: Confluent.Kafka callbacks run synchronously on the consume thread.
TASK: Implement Phase 5 Tasks 1 to 5; verify the admin and handler APIs against the referenced Confluent.Kafka version.
KEY RULES: never commit past a failed offset; callbacks do not throw; catch per loop iteration, cancellation propagates; confirm rebalance protocol behaviour in Kafka documentation.
REFERENCE FILES: src/Encina.Kafka/ServiceCollectionExtensions.cs, EncinaKafkaOptions.cs.
```

</details>

### Phase 6: Redis Streams and Documentation (P6, P7)

<details>
<summary><strong>Tasks</strong></summary>

1. P6 (after #240): `RedisStreamsConsumerGroup`, provider and registration over #240's reader loop; `CommitAsync` is `XACK` of the entry id; `GetMembersAsync` reads the group's consumers; `Rebalance` capability off. Unit, guard, DI, contract, integration, PublicAPI, manifest, README (10 files with the project file).
2. P7: guide `docs/features/consumer-groups.md` with the verified mapping table and delivery guarantees (at-least-once; use the Inbox), ADR, INVENTORY, `docs/messaging/transports.md`, `changelog.d/256-consumer-groups.added.md`.

</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 6</strong></summary>

```text
CONTEXT: documentation and changelog fragments have path owners (docs-writer, mechanical-fixer).
TASK: Implement Phase 6; list only broker behaviour confirmed by tests.
KEY RULES: English only; coverage figures only through covref markers.
REFERENCE FILES: docs/plans/redis-streams-implementation-plan-240.md, changelog.d/README.md.
```

</details>

### Per-file coverage targets (entered in the PR that carries the tests)

Other touched files keep their current manifest values, which never go down. Precedents (2026-12-10): `Encina.Kafka.json` publisher unit 95 and guard 15, extensions unit 95 and guard 38; SQS publisher contract 75; NATS publisher integration 30.

| File | PR | Targets | Reason, including each 0 |
| --- | --- | --- | --- |
| `IConsumerGroup.cs`, `IConsumerGroupListener.cs`, `IConsumerGroupProvider.cs`, enums | P1 | all flags 0 | Interfaces and enums: no executable code |
| `ConsumerGroupMember.cs`, `MessageOffset.cs`, `ConsumerGroupDefinition.cs`, `ConsumerGroupErrors.cs` | P1 | unit 100, guard 80, property 60, contract 0, integration 0 | Records and factories; contract and integration use them only through other files |
| `CompetingConsumerGroup.cs`, its provider | P2 | unit 90, guard 30, contract 75, integration 60, property 0 | Every path unit-tested; no invariant to fuzz |
| `ConsumerGroupServiceCollectionExtensions.cs`, `ConsumerGroupHostedService.cs` | P2, P3 | unit 95, guard 40, contract 0, property 0, integration 0 | DI and host tests; registration is not a contract surface, has no invariant, and broker tests build groups without it |
| `ConsumerGroupHealthCheck.cs` | P2 | unit 95, guard 30, contract 0, property 0, integration 0 | State mapping: no interface suite, invariant or infrastructure of its own |
| `ObservedConsumerGroupListener.cs`, `ConsumerGroupMetrics.cs`, `ConsumerGroupLogMessages.cs` | P3 | unit 90, guard 20, contract 0, property 0, integration 0 | A fake listener drives every path; internal types with no contract surface, invariant or infrastructure; logs are generated code |
| `KafkaConsumerGroup.cs`, its provider | P5 | unit 80, guard 15, contract 60, integration 60, property 0 | SDK callbacks driven by substitutes and by the broker; guard reaches constructor checks only |
| Kafka `ServiceCollectionExtensions.cs` | P5 | unit 95, guard 38 | Existing |
| `KafkaMessageConsumer.cs` | P5 | as #4392 | Existing row |
| `RedisStreamsConsumerGroup.cs`, its provider | P6 | unit 80, guard 15, contract 60, integration 60, property 0 | As Kafka |

## Research

### Relevant Standards & Specifications

| Standard or source | Relevance |
| --- | --- |
| Kafka consumer group and rebalance documentation | Join, assignment, commit |
| Redis Streams consumer groups (`XGROUP`, `XREADGROUP`, `XACK`) | Group and entry ids |
| Azure Service Bus subscriptions; SQS visibility; MQTT 5 shared subscriptions; NATS queue groups | Competing delivery |
| Enterprise Integration Patterns, Competing Consumers | The queue-broker mapping |
| AGENTS.md sections 3, 5, 6, 7, 9; ADR-001, ADR-021, ADR-054, ADR-062 | Rules |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
| --- | --- | --- |
| `IMessageConsumer`, `ConsumerHandler<TMessage>` (#4392) | `Encina.Messaging/Consumers` (planned) | Handler shape |
| `ICompetingMessageConsumer`, consumer identity (#130) | same (planned) | Queue-broker groups |
| Inbox | `Encina.Messaging` | Deduplication after redelivery |
| `IEncinaHealthCheck` | `Encina.Messaging/Health` | Group health |
| Broker fixtures | `tests/Encina.TestInfrastructure/Fixtures/` | Integration |
| Partition keys (#255) | transport publishers | Per-key order |

### Event ID Allocation

| Package | Range | Notes |
| --- | --- | --- |
| `Encina.Messaging` | 14550-14599 `MessagingConsumerGroups` | No registry row or claim in `docs/plans` on `origin/main`; open plan branches not exhaustively checked, so P3 re-checks |
| `Encina.Kafka`, `Encina.Redis.Streams` | none new | Group events are logged by the shared listener wrapper |

### Estimated File Count

| Category | Files | Notes |
| --- | ---: | --- |
| Source and registry files | 28 | P1 10, P2 5, P3 6, P5 4, P6 3 |
| Tests and justifications | 35 | P1 3, P2 6, P3 4, P4 12, P5 5, P6 5 |
| PublicAPI and manifests | 10 | P1 2, P2 2, P3 2, P5 2, P6 2 |
| READMEs and documentation | 8 | P5 1, P6 1, P7 6 |
| **Total** | **81** | Equals the PR table |

## Combined AI Agent Prompts

<details>
<summary><strong>Combined Prompt — All Phases</strong></summary>

```text
PROJECT CONTEXT: Encina, pre-1.0, .NET 10 / C# 14. Issue #256, plan docs/plans/consumer-groups-implementation-plan-256.md. Read AGENTS.md first. #4392 and #130 provide consumers and competing consumption and must have merged the pull requests each phase names.
IMPLEMENTATION OVERVIEW: P1 contracts; P2 shared adapter over competing consumers, DI, health; P3 listener wrapper, logs, metrics, EventIds 14550-14599; P4 queue transport tests; P5 Kafka native group; P6 Redis Streams group after #240; P7 documentation.
KEY PATTERNS: Either<EncinaError, T>; an unsupported operation is a Left and a transport without groups fails startup; never commit past a failed message; no swallowed Left; fail closed; TimeProvider; opaque MessageOffset position; no payload or error message in logs.
REFERENCE FILES: docs/plans/transport-consumer-resilience-implementation-plan-4392.md, docs/plans/competing-consumers-implementation-plan-130.md, docs/plans/redis-streams-implementation-plan-240.md, src/Encina.Kafka/.
```

</details>

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Messages and membership are not cached |
| 2 | OpenTelemetry | ✅ | Phase 3 counters; consumer spans are #725 |
| 3 | Structured Logging | ✅ | Phase 3 events |
| 4 | Health Checks | ✅ | One check per group (Phase 2); broker connectivity checks exist |
| 5 | Validation | ✅ | Definition and conflicting options validated at startup; payload validation is #729 to #732 |
| 6 | Resilience | ⏭️ | The consumer decorator of #4392 and #130's composition apply; nothing added here |
| 7 | Distributed Locks | ❌ | The broker assigns work to members |
| 8 | Transactions | ❌ | Commit is not atomic with a database; use the Inbox |
| 9 | Idempotency | ❌ | Delivery is at-least-once; the Inbox deduplicates (documented in Phase 6) |
| 10 | Multi-Tenancy | ⏭️ | Inbound tenant restore is #130 choice 19, #1164 and #4363 |
| 11 | Module Isolation | ⏭️ | Inbound module headers are #4363 |
| 12 | Audit Trail | ❌ | Membership changes are operational, logged only |

## Prerequisites & Dependencies

- #4392 PR-1 before P1; #130 PR-1 to PR-3 before P2; the #130 and #4392 transport PRs before P4 and P5; #240 before P6.
- #4392 and #130 choices are pending Dilemmas; if they change the consumer shape, this plan is amended before a brief.
- Coordination: #264 (lag), #1609 (other transports gain subscribe), #255 (keys).

## Next Steps

1. Maintainer answers choices 1 to 7 when work starts.
2. Orchestrator updates #256: lag moves to #264; `MessageOffset` and the signatures follow the answers.
3. Worker briefs per pull request after the prerequisites merge.
