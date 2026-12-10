# Implementation Plan: Consumer Groups abstraction

> **Issue**: [#256](https://github.com/dlrivada/Encina/issues/256)
> **Type**: Feature
> **Complexity**: High (7 phases, 93 file changes, 8 pull requests of at most 15 files and 1500 lines)
> **Estimated Scope**: about 1,000 lines of production code + about 2,600 lines of tests, documentation and manifests
> **Depends on**: [#4392](transport-consumer-resilience-implementation-plan-4392.md) (consumer contracts and consumers), [#130](competing-consumers-implementation-plan-130.md) (competing consumption and its host). Both have open Dilemmas; see choice 8.

## Summary

`IConsumerGroup` gives an application one way to join a group of instances that share a message source, leave it, commit a position, list members and hear about rebalances. Where a broker cannot do one of these, the operation returns a `Left` (or startup fails); nothing is silently ignored. Group handlers run through the same DI scope and fail-closed tenant gate as #130's competing consumers.

Facts verified on `origin/main` (2026-12-10):

- No transport consumes today: `IConsumerGroup`, `ConsumerGroupMember`, `MessageOffset` and `IMessageConsumer` do not exist. `Encina.Kafka` is publish-only.
- Options already exist and are read by no consumer: `EncinaKafkaOptions.GroupId` (`encina-consumer`) and `EnableAutoCommit`; `EncinaAzureServiceBusOptions.SubscriptionName` and `UseSessions`.
- #4392 plans `IMessageConsumer`, `ConsumerHandler<TMessage>` and one consumer for eight of the ten transports (not gRPC or GraphQL). #130 plans `ICompetingMessageConsumer`, concurrency, locks, the consumer identity and a host (`CompetingConsumerHostedService`) that applies the DI scope, `RunInboundAsync` and the tenant gate. Under its recommended choice 1 (pending) it leaves `IConsumerGroup`, offsets and rebalance notifications to this issue.
- [#255](https://github.com/dlrivada/Encina/issues/255) (plan on branch `docs/plan-255`) is producer side only. This plan adds no partition key type.
- There is no Redis Streams package; [#240](redis-streams-implementation-plan-240.md) builds it, and #4393 adopts `IMessageConsumer` for it.
- Lag gauges belong to [#264](transport-queue-metrics-implementation-plan-264.md); transport spans to #725.

**Affected packages**: `Encina.Messaging`, `Encina.Kafka`, `Encina.Redis.Streams` (from #240), `Encina.AzureServiceBus`, and test and documentation files. **Provider category**: Transports (10 existing, 6 planned; AGENTS.md section 5). No database work.

### Mapping per transport

`J` = join and leave, `C` = commit a position, `M` = list members, `R` = rebalance notifications. "no" means a `Left` `encina.consumer_group.unsupported`, or a startup failure when the registration asks for it.

| Transport | Group concept | J | C | M | R |
| --- | --- | :-: | :-: | :-: | :-: |
| Kafka | native consumer group | yes | yes | yes (admin describe) | yes |
| Redis.Streams (#240, #4393) | `XGROUP`, `XREADGROUP`; position is the entry id | yes | yes (`XACK`) | yes (`XINFO CONSUMERS`) | no (no assignment) |
| Azure Service Bus | subscription or queue; competing receivers. With `UseSessions` join works only if the consumer receives sessions, otherwise it returns `Left` (P5) | yes | no (settled by the handler result) | no | no |
| Amazon SQS | queue; competing receivers | yes | no | no | no |
| RabbitMQ | consumers on one queue | yes | no | no | no |
| NATS | queue group or shared durable consumer | yes | no | no | no |
| MQTT | MQTT 5 shared subscription | yes | no | no | no |
| InMemory | competing subscriptions (#130) | yes | no | no | no |
| Redis.PubSub | none: every subscriber receives every message | fails | - | - | - |
| gRPC, GraphQL | none: request bridges without a queue | fails | - | - | - |

Planned transports besides Redis.Streams, to confirm in their own plans: GoogleCloudPubSub (subscription; competing), Pulsar (subscription name), ActiveMQ (queue; competing), AmazonEventBridge (no consumption group: fails), Dapr (component dependent: fails unless its plan declares competing delivery).

## Design Choices

<details>
<summary><strong>1. What the group consumes through (Dilemma D1)</strong></summary>

**Options Considered**

| Option | Pros | Cons |
| --- | --- | --- |
| **A) `IConsumerGroup` sits on #4392 and #130: one shared adapter over `ICompetingMessageConsumer` for queue brokers, native implementations only where the broker has group features (Kafka, Redis Streams); every handler goes through the shared delivery runner** | One consumption loop and one gate | Waits for #4392 and #130 |
| **B) Each transport implements `IConsumerGroup` with its own loop** | Independent of the sibling plans | Duplicate ack, lock, shutdown and gate logic |
| **C) Only Kafka and Redis Streams** | Smallest | Application code is not portable, against the issue |

**Chosen Option:** A (recommended, pending the maintainer)
**Rationale**
A wins when portable consumer code is the goal; B if #4392 and #130 stall; C if only log-style brokers matter before 1.0.
**Class:** Dilemma
</details>

<details>
<summary><strong>2. Group name source and option names (Dilemma D4)</strong></summary>

**Options Considered**

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Follow whatever #130 choice 26 decides for transport settings that overlap `ConsumerGroup`; add no new option names** | One rule for competing consumers and groups | The result depends on #130 |
| **B) Rename to the issue's `ConsumerGroupId`, `ConsumerId`, `AutoCommit`, `SessionTimeout`** | Matches the issue text | Contradicts #130 choice 26 for Kafka |

**Chosen Option:** A (recommended, pending the maintainer)
**Rationale**
Under #130 choice 26 A (its recommendation) `EncinaKafkaOptions.GroupId` is removed and `ConsumerGroupDefinition.GroupId` is the Kafka group id; under B a set transport value wins and `IConsumerGroup.GroupId` reports it; under C startup fails when both are set and differ. P7 applies the same rule to #240's `ConsumerGroup` and `ConsumerName`. B of this choice wins only if the issue's names matter more than coherence.
**Class:** Dilemma
</details>

<details>
<summary><strong>3. A rebalance listener that returns <code>Left</code> or throws (Dilemma D6)</strong></summary>

**Options Considered**

| Option | Pros | Cons |
| --- | --- | --- |
| **A) The group becomes `Faulted`, leaves, and its health check is unhealthy** | A listener that could not flush state does not keep processing | One bad callback stops consumption |
| **B) Log and keep consuming** | Availability | State handed over wrongly with only a log |

**Chosen Option:** A (recommended, pending the maintainer)
**Rationale**
A wins when listeners guard state; B for best-effort notifications. Under both, nothing is reported as success.
**Class:** Dilemma
</details>

<details>
<summary><strong>4. When a position is committed (Dilemma D7)</strong></summary>

**Options Considered**

| Option | Pros | Cons |
| --- | --- | --- |
| **A) `CommitMode.AfterSuccess` (default) and `Manual`; neither commits past an unprocessed or failed offset** | At-least-once without code | Two modes to document |
| **B) Manual only** | Explicit | Every application writes the same commit code |

**Chosen Option:** A (recommended, pending the maintainer)
**Rationale**
A wins for typical consumers; B where commits join a database transaction. `CommitMode` applies only to providers with `Commit`. A commit past the lowest unprocessed offset, or for a revoked partition, is a `Left`.
**Class:** Dilemma
</details>

<details>
<summary><strong>5. Dependence on the pending choices of #130 (Dilemma D8)</strong></summary>

**Options Considered**

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Membership, rebalancing and the group interface stay here (needs #130 choice 1 A, choice 2 B, choice 5 A)** | One owner for the group API | Amended if #130 is answered otherwise |
| **B) #130 owns membership or rebalancing (its choice 1 C or D, or choice 2 A)** | #130's group criteria are met there | This plan shrinks to offsets and adapters |

**Chosen Option:** A (recommended, pending the maintainer)
**Rationale**
No brief is written before #130's choices are answered. If they differ: under 1 B the merged plan replaces this one. Under 1 C, P1 drops `IConsumerGroupListener` and the `Rebalance` flag, choice 3 moves to #130, P4 drops rebalance events and P6 consumes #130's. Under 1 D or 2 A, `JoinAsync`, `LeaveAsync` and `GetMembersAsync` delegate to #130's `IConsumerGroupManager`, P1 drops the listener, P6 backs the manager for Kafka, and `CommitAsync` stays here. If choice 5 is not A, P3 subscribes through what #130 chooses; the gate of P2 still comes from #130's host.
**Class:** Dilemma
</details>

### Decision register

| Id | Choice | Class | Settled by, or alternative |
| --- | --- | --- | --- |
| T1 | Contracts in `Encina.Messaging/Consumers/Groups`; broker code in the transport packages | Settled | AGENTS.md section 3 (provider coherence) |
| T2 | Every operation returns `Either<EncinaError, T>` | Settled | AGENTS.md section 3, ADR-001 |
| T3 | Times come from `TimeProvider`, end in `AtUtc`; `JoinedAtUtc` is nullable (brokers report no join time for other members) | Settled | AGENTS.md sections 3 and 4 |
| T4 | What a transport cannot do fails visibly (startup or `Left`), never broadcasts or ignores | Settled | AGENTS.md section 3 (never swallowed, fail closed), ADR-062 R4 |
| T5 | With tenancy on, a delivery for which the gate finds no tenant never reaches a group handler; groups use the same runner as competing consumers, never a weaker gate | Settled | AGENTS.md section 3 (compliance and security gates fail closed) |
| T6 | `EnableAutoCommit = true` with a group registration fails startup | Settled | AGENTS.md section 3: a handler `Left` could not hold the offset back |
| T7 | The application joins by calling `JoinAsync` with its handler; no auto-join | Trivial | The issue's `IConsumerGroup.JoinAsync` |
| T8 | Lag gauges are not built here (#264) | Trivial | #130 plan boundaries table |
| D2 | `MessageOffset(Source, int? Partition, string Position)` with an opaque token | Dilemma (recommended: A, pending the maintainer) | B) the issue's `long Offset`; wins if the abstraction is Kafka-first (cannot hold a Redis id) |
| D3 | One interface with `Capabilities` flags; an unsupported call is a `Left` | Dilemma (recommended: A, pending the maintainer) | B) capability interfaces; unsupported calls do not compile, at the price of casts |
| D5 | The Redis Streams adapter is P7 of this plan | Dilemma (recommended: A, pending the maintainer) | B) move the criterion into #4393; #256 closes sooner |
| D9 | Where a group message's tenant comes from, and what happens to a denied message | Dilemma (recommended: A, pending the maintainer) | A) follow #130 choices 19 and 23, whatever is answered there (its recommendations: header trusted only when switched on; dead-letter or stop receiving), through the shared runner. B) answer both separately for groups; wins if group sources need another trust or failure policy than competing consumers |

## Implementation Phases

| PR | Content | Files |
| --- | --- | ---: |
| P1 | Contracts, records, error codes and tests | 15 |
| P2 | Shared delivery runner extracted from #130's host | 5 |
| P3 | Decorator, competing adapter, DI, health check, contract suite | 14 |
| P4 | Logs, metrics, EventId range, justification files | 14 |
| P5 | Queue transport tests and Azure Service Bus session refusal | 15 |
| P6 | Kafka consumer group | 12 |
| P7 | Redis Streams group (after #240 and #4393) | 12 |
| P8 | Guide, ADR and index, INVENTORY, transports page, changelog | 6 |

Order: P1 (needs #4392 PR-1 and #130 PR-1), P2 (needs #130 PR-3), P3, P4, then P5 and P6 (need the #4392 and #130 transport PRs and P4), P7 (needs #240, #4393 and P4), P8 last.

### Files per pull request

`G` = `src/Encina.Messaging/Consumers/Groups/`.

- **P1**: `G/IConsumerGroup.cs`, `G/IConsumerGroupListener.cs`, `G/IConsumerGroupProvider.cs`, `G/ConsumerGroupCapabilities.cs`, `G/ConsumerGroupState.cs`, `G/CommitMode.cs`, `G/ConsumerGroupMember.cs`, `G/MessageOffset.cs`, `G/ConsumerGroupDefinition.cs`, `G/ConsumerGroupErrors.cs`, `ConsumerGroupContractsTests.cs`, `ConsumerGroupContractsGuardTests.cs`, `MessageOffsetPropertyTests.cs`, `PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Messaging.json`.
- **P2**: `src/Encina.Messaging/Consumers/InboundDeliveryRunner.cs`, `CompetingConsumerHostedService.cs`, `InboundDeliveryRunnerTests.cs`, `InboundDeliveryRunnerGuardTests.cs`, `Encina.Messaging.json`.
- **P3**: `G/ConsumerGroupDecorator.cs`, `G/CompetingConsumerGroup.cs`, `G/CompetingConsumerGroupProvider.cs`, `G/ConsumerGroupHostedService.cs`, `G/ConsumerGroupServiceCollectionExtensions.cs`, `G/ConsumerGroupHealthCheck.cs`, `ConsumerGroupDecoratorTests.cs`, `CompetingConsumerGroupTests.cs`, `ConsumerGroupRegistrationTests.cs`, `CompetingConsumerGroupGuardTests.cs`, `ConsumerGroupContractTests.cs` (abstract), `CompetingConsumerGroupContractTests.cs` (concrete), `PublicAPI.Unshipped.txt`, `Encina.Messaging.json`.
- **P4**: `G/ConsumerGroupDecorator.cs`, `G/ConsumerGroupServiceCollectionExtensions.cs`, `G/ConsumerGroupMetrics.cs`, `Diagnostics/ConsumerGroupLogMessages.cs`, `src/Encina/Diagnostics/EventIdRanges.cs`, `docs/engineering/eventid-block-registry.md`, `EncinaEventIdAllocationTests.cs`, `ConsumerGroupLogMessagesTests.cs`, `ConsumerGroupMetricsTests.cs`, `ConsumerGroupMetricsGuardTests.cs`, `tests/Encina.LoadTests/Messaging/ConsumerGroups.md`, `tests/Encina.BenchmarkTests/Messaging/ConsumerGroups.md`, core `PublicAPI.Unshipped.txt`, `Encina.Messaging.json`.
- **P5**: `{RabbitMQ,NATS,MQTT,AzureServiceBus,AmazonSQS,InMemory,RedisPubSub}ConsumerGroupContractTests.cs` (7), `{RabbitMQ,NATS,MQTT,AzureServiceBus,AmazonSQS}ConsumerGroupIntegrationTests.cs` (5), `AzureServiceBusMessageConsumer.cs`, `AzureServiceBusMessageConsumerTests.cs`, `Encina.Messaging.json`.
- **P6**: `KafkaConsumerGroup.cs`, `KafkaConsumerGroupProvider.cs`, `KafkaMessageConsumer.cs`, `ServiceCollectionExtensions.cs`, `KafkaConsumerGroup{,Registration,Guard,Contract,Integration}Tests.cs` (5), `PublicAPI.Unshipped.txt`, `Encina.Kafka.json`, `README.md`.
- **P7**: `RedisStreamsConsumerGroup.cs`, `RedisStreamsConsumerGroupProvider.cs`, `ServiceCollectionExtensions.cs`, `EncinaRedisStreamsOptions.cs`, `RedisStreamsConsumerGroup{,Registration,Guard,Contract,Integration}Tests.cs` (5), `PublicAPI.Unshipped.txt`, `Encina.Redis.Streams.json`, `README.md`.
- **P8**: `docs/features/consumer-groups.md`, the ADR file, `docs/architecture/adr/index.md`, `docs/INVENTORY.md`, `docs/messaging/transports.md`, the changelog fragment.

### Phase 1: Core Models and Contracts (P1)

<details>
<summary><strong>Tasks</strong></summary>

1. `IConsumerGroup : IAsyncDisposable`: `GroupId`, `ConsumerId`, `Capabilities`, `State`; `JoinAsync<TMessage>(ConsumerHandler<TMessage>, CancellationToken)` and `LeaveAsync` returning `ValueTask<Either<EncinaError, Unit>>`; `CommitAsync(MessageOffset, CancellationToken)`; `GetMembersAsync` returning `Either<EncinaError, IReadOnlyList<ConsumerGroupMember>>`.
2. `ConsumerGroupMember(ConsumerId, AssignedPartitions, DateTimeOffset? JoinedAtUtc)` (rejects blank id, null list); `MessageOffset` (rejects blank `Source` and `Position`, negative `Partition`); `ConsumerGroupDefinition` (name, source, group, consumer id, `CommitMode`, listener type, #130's `CompetingConsumerSettings`; rejects blank name, source, group); flags `Commit`, `ListMembers`, `Rebalance`; `ConsumerGroupState`.
3. `IConsumerGroupListener`: `OnPartitionsAssignedAsync`, `...RevokedAsync`, `...LostAsync`, each `(IReadOnlyList<int>, CancellationToken)` returning `ValueTask<Either<EncinaError, Unit>>`; `IConsumerGroupProvider.Create(ConsumerGroupDefinition, IConsumerGroupListener)` returning `Either<EncinaError, IConsumerGroup>`.
4. `ConsumerGroupErrors` (constant messages, ADR-062): `encina.consumer_group.unsupported`, `.configuration_invalid`, `.faulted` (`Internal`); `.not_joined`, `.already_joined`, `.partition_revoked` (`Conflict`); `.broker_unavailable` (`Unavailable`).
5. Unit, guard and property tests; PublicAPI and manifest.

</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Plan docs/plans/consumer-groups-implementation-plan-256.md. #4392 added ConsumerHandler<TMessage>, #130 added CompetingConsumerSettings.
TASK: Implement Phase 1 Tasks 1 to 5.
KEY RULES: Either<EncinaError, T>; constant error messages without broker addresses or payloads; XML docs; no DI.
REFERENCE FILES: src/Encina/Errors/ErrorCategory.cs, docs/plans/competing-consumers-implementation-plan-130.md.
```

</details>

### Phase 2: Shared Delivery Runner (P2)

<details>
<summary><strong>Tasks</strong></summary>

1. Extract, without changing behaviour, what `CompetingConsumerHostedService` does around each handler call (DI scope, `IRequestContextScopeFactory.RunInboundAsync`, the tenant source and gate of #130 choice 19, the denied-message handling of its choice 23) into the internal `InboundDeliveryRunner`; the host calls it.
2. Tests: with tenancy on and no tenant from that source the handler is not called; the host's tests keep passing. Whatever #130 answers for choices 19 and 23 lives here once (D9).

</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: #130 PR-3 built CompetingConsumerHostedService.
TASK: Implement Phase 2.
KEY RULES: gate fails closed; no second copy of the logic; no scoped service in a singleton.
REFERENCE FILES: src/Encina.Messaging/Consumers/CompetingConsumerHostedService.cs, src/Encina/Identity/IRequestContextScopeFactory.cs.
```

</details>

### Phase 3: Decorator, Competing Adapter, Configuration and DI (P3)

<details>
<summary><strong>Tasks</strong></summary>

1. `ConsumerGroupDecorator : IConsumerGroup` (internal), the only group DI hands out. `JoinAsync` wraps the application handler in `InboundDeliveryRunner` before passing it to the inner group, so every provider (queue, Kafka, Redis) is gated; it wraps the listener before `Create` and applies choice 3 (a fault requests the leave after the callback returns).
2. `CompetingConsumerGroup` and its provider: join subscribes through the keyed `ICompetingMessageConsumer`; leave uses #130's drain and redelivery; `CommitAsync`, `GetMembersAsync` return `unsupported`.
3. `AddEncinaConsumerGroup(name, providerKey, source, configure)`: `TryAdd*`, `AddOptions`, `AddLogging`, `TimeProvider`, the keyed group, the runner, a health check, and a hosted service that checks the provider at start and calls `LeaveAsync` on stop (a `Left` makes `StopAsync` throw). It prefers a keyed `IConsumerGroupProvider`, then the competing one, and fails startup when neither exists. The transport consumer comes from `AddEncina<Transport>Consumer()` (#4392); its absence fails startup.
4. Startup fails (`configuration_invalid`) for `CommitMode.Manual` without `Commit`, or a custom listener without `Rebalance`.
5. Health check: unhealthy when `Faulted` or left without being asked.
6. Tests: unit (including the deny test through the decorator), DI test with `ValidateOnBuild` and `ValidateScopes` with the #4392 and #130 registrations, guard, abstract contract suite and one concrete class over a fake competing consumer.

</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: P2 added InboundDeliveryRunner.
TASK: Implement Phase 3.
KEY RULES: an unwrapped handler never reaches a provider; a Left from join is returned, never reported as success; no second consumption loop.
REFERENCE FILES: docs/plans/competing-consumers-implementation-plan-130.md (Phases 1 and 2), src/Encina.Messaging/Health/.
```

</details>

### Phase 4: Observability (P4)

<details>
<summary><strong>Tasks</strong></summary>

1. `ConsumerGroupLogMessages` (`[LoggerMessage]`, EventIds from 14500): joined, left, join failed, commit failed, faulted, partitions assigned, revoked, lost. `ConsumerGroupDecorator` emits them from its own `JoinAsync`, `LeaveAsync`, `CommitAsync` and listener wrapper, so providers in other packages need no log class. Logical names only; errors by code or `ForLogging()`.
2. `ConsumerGroupMetrics`: `encina.messaging.consumer_group.rebalances` and `.commit.failures` (ADR-054), recorded by the same hooks.
3. `EventIdRanges.MessagingConsumerGroups = (14500, 14549)`, the registry row, the allocation test; Load and Benchmark `.md`.

</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: P3 added the decorator. EventIds are registered before use (ADR-021).
TASK: Implement Phase 4; re-check that 14500-14549 is still free in the registry, docs/plans and open PRs.
KEY RULES: no payload, key or EncinaError.Message in logs or tags; sequential ids.
REFERENCE FILES: src/Encina/Diagnostics/EventIdRanges.cs, docs/engineering/eventid-block-registry.md.
```

</details>

### Phase 5: Queue Transports (P5)

<details>
<summary><strong>Tasks</strong></summary>

1. Contract classes for RabbitMQ, NATS, MQTT, Azure Service Bus, SQS and InMemory; one for Redis.PubSub asserting the failure.
2. Integration classes for the five brokers that drive `IConsumerGroup` from `AddEncinaConsumerGroup` on the shared collection fixtures: two members share one source, each message handled once, leave redelivers, a delivery for which the gate finds no tenant is not handled. Raise the integration targets in the manifest.
3. `AzureServiceBusMessageConsumer`: with `UseSessions` true and no session receiver, subscribe returns a `Left` (nothing if #4392 already receives sessions).

</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```text
CONTEXT: #130 provides competing consumers for these transports.
TASK: Implement Phase 5.
KEY RULES: shared [Collection] fixtures; confirm shared-delivery and session behaviour in vendor documentation.
REFERENCE FILES: tests/Encina.IntegrationTests/, tests/Encina.TestInfrastructure/Fixtures/.
```

</details>

### Phase 6: Kafka (P6)

<details>
<summary><strong>Tasks</strong></summary>

1. `KafkaConsumerGroup` and its provider; `KafkaMessageConsumer` gains an internal seam for the assigned, revoked and lost callbacks and explicit offset store and commit. Leave closes the consumer so the broker rebalances at once.
2. `AfterSuccess` stores the offset only after `Right`; a `Left` (including a gate denial) uses #4392's negative acknowledgement and holds the commit position. Manual commit follows choice 4.
3. `GetMembersAsync` uses the admin client's group description (`JoinedAtUtc` only for the local member).
4. `AddEncinaKafkaConsumerGroups()` registers the keyed provider and the admin client; startup fails when `EnableAutoCommit` is true; group name per choice 2.
5. Unit, guard, DI, contract, integration on `KafkaFixture` (members split partitions; one leaves and the other takes them; a failed message is redelivered); PublicAPI, manifest, README.

</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 6</strong></summary>

```text
CONTEXT: Confluent.Kafka callbacks run synchronously on the consume thread.
TASK: Implement Phase 6; verify the APIs against the referenced Confluent.Kafka version.
KEY RULES: never commit past a failed offset; callbacks do not throw; cancellation propagates.
REFERENCE FILES: src/Encina.Kafka/ServiceCollectionExtensions.cs, EncinaKafkaOptions.cs.
```

</details>

### Phase 7: Redis Streams and Documentation (P7, P8)

<details>
<summary><strong>Tasks</strong></summary>

1. P7 needs #240 and #4393. It builds on #4393's Redis Streams `IMessageConsumer`, whose handler returns `Either`, not on #240's `SubscribeAsync` (its choice 3 A returns no `Either`, so a `Left` could not hold `XACK`). `CommitAsync` is `XACK` of the entry id; `GetMembersAsync` reads the group's consumers; no `Rebalance`. Group and consumer names per choice 2 (the options file changes under #130 choice 26 A).
2. P8: guide with the verified mapping and delivery guarantees (at-least-once; use the Inbox), ADR, INVENTORY, transports page, `changelog.d/256-consumer-groups.added.md`.

</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 7</strong></summary>

```text
CONTEXT: documentation and changelog fragments have path owners (docs-writer, mechanical-fixer).
TASK: Implement Phase 7; list only broker behaviour confirmed by tests.
KEY RULES: English only; coverage figures only through covref markers.
REFERENCE FILES: docs/plans/redis-streams-implementation-plan-240.md, changelog.d/README.md.
```

</details>

### Per-file coverage targets (entered in the PR that carries the tests)

Other touched files keep their current values, which never go down. Precedents (2026-12-10): Kafka publisher unit 95 and guard 15, extensions unit 95 and guard 38; SQS publisher contract 75.

| File | PR | Targets | Reason, including each 0 |
| --- | --- | --- | --- |
| Three interfaces and the enums | P1 | all 0 | No executable code |
| `ConsumerGroupMember.cs`, `MessageOffset.cs`, `ConsumerGroupDefinition.cs` | P1 | unit 100, guard 40, property 60, contract 0, integration 0 | Guard reaches the constructor checks of Phase 1 Task 2; records have no contract surface or infrastructure |
| `ConsumerGroupErrors.cs` | P1 | unit 100, guard 0, property 0, contract 0, integration 0 | Factories validate no parameter; constants only |
| `InboundDeliveryRunner.cs` | P2 | unit 100, guard 40, contract 0, property 0, integration 0 | Internal, visible to guard tests; no interface suite or invariant; broker tests reach it only incidentally |
| `ConsumerGroupDecorator.cs`, `CompetingConsumerGroup.cs`, its provider | P3, P5 | unit 90, guard 30, contract 75, property 0; integration 0 in P3, 60 in P5 | P3 has no broker test; no invariant to fuzz |
| Extensions and `ConsumerGroupHostedService.cs` | P3, P4 | unit 95, guard 40, contract 0, property 0, integration 0 | DI and host tests; registration is no contract surface and has no invariant |
| `ConsumerGroupHealthCheck.cs` | P3 | unit 95, guard 30, contract 0, property 0, integration 0 | State mapping only |
| `ConsumerGroupMetrics.cs`, `ConsumerGroupLogMessages.cs` | P4 | unit 90, guard 20, contract 0, property 0, integration 0 | Internal; no contract surface, invariant or infrastructure; logs are generated |
| `KafkaConsumerGroup.cs`, its provider | P6 | unit 80, guard 15, contract 60, integration 60, property 0 | Callbacks driven by substitutes and the broker; no invariant |
| Kafka `ServiceCollectionExtensions.cs`, `KafkaMessageConsumer.cs`, `AzureServiceBusMessageConsumer.cs` | P5, P6 | existing rows | Unchanged |
| `RedisStreamsConsumerGroup.cs`, its provider | P7 | unit 80, guard 15, contract 60, integration 60, property 0 | As Kafka |

## Research

### Relevant Standards & Specifications

| Standard or source | Relevance |
| --- | --- |
| Kafka consumer group and rebalance documentation; Redis Streams groups | Join, assignment, commit |
| Service Bus sessions; SQS visibility; MQTT 5 shared subscriptions; NATS queue groups | Competing delivery |
| Enterprise Integration Patterns, Competing Consumers | The queue-broker mapping |
| AGENTS.md sections 3, 5, 6, 7, 9; ADR-001, ADR-021, ADR-054, ADR-062 | Rules |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
| --- | --- | --- |
| `IMessageConsumer`, `ConsumerHandler<TMessage>` (#4392) | `Encina.Messaging/Consumers` (planned) | Handler shape |
| `ICompetingMessageConsumer`, host and settings (#130) | same (planned) | Queue-broker groups and the gate |
| `IRequestContextScopeFactory` | `src/Encina/Identity/` | Context per message |
| Inbox, `IEncinaHealthCheck` | `Encina.Messaging` | Deduplication, health |
| Broker fixtures | `tests/Encina.TestInfrastructure/Fixtures/` | Integration |

### Event ID Allocation

| Package | Range | Notes |
| --- | --- | --- |
| `Encina.Messaging` | 14500-14549 `MessagingConsumerGroups` | First slot after #254's 14450-14499; #255 claims no id there. No registry row or plan claim on `origin/main` or the `origin/docs/*` branches (2026-12-10); P4 re-checks |
| `Encina.Kafka`, `Encina.Redis.Streams` | none new | Group events are logged by the decorator |

### Estimated File Count

| Category | Files | Notes |
| --- | ---: | --- |
| Source and registry | 33 | P1 10, P2 2, P3 6, P4 6, P5 1, P6 4, P7 4 |
| Tests and justifications | 40 | P1 3, P2 2, P3 6, P4 6, P5 13, P6 5, P7 5 |
| PublicAPI and manifests | 12 | P1 2, P2 1, P3 2, P4 2, P5 1, P6 2, P7 2 |
| READMEs and documentation | 8 | P6 1, P7 1, P8 6 |
| **Total** | **93** | Equals the PR table |

## Combined AI Agent Prompts

<details>
<summary><strong>Combined Prompt — All Phases</strong></summary>

```text
PROJECT CONTEXT: Encina, pre-1.0, .NET 10 / C# 14. Issue #256, plan docs/plans/consumer-groups-implementation-plan-256.md. Read AGENTS.md first. #4392 and #130 provide consumers, competing consumption and its host; their choices must be answered first.
IMPLEMENTATION OVERVIEW: P1 contracts; P2 shared delivery runner; P3 decorator, competing adapter, DI, health; P4 logs, metrics, EventIds 14500-14549; P5 queue transport tests; P6 Kafka; P7 Redis Streams after #240 and #4393; P8 documentation.
KEY PATTERNS: Either<EncinaError, T>; every group handler goes through the runner (fail-closed tenant gate); unsupported is a Left or a startup failure; never commit past a failed message; no swallowed Left; no payload or error message in logs.
REFERENCE FILES: docs/plans/transport-consumer-resilience-implementation-plan-4392.md, docs/plans/competing-consumers-implementation-plan-130.md, docs/plans/redis-streams-implementation-plan-240.md.
```

</details>

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Messages and membership are not cached |
| 2 | OpenTelemetry | ✅ | Phase 4 counters; consumer spans are #725 |
| 3 | Structured Logging | ✅ | Phase 4 events |
| 4 | Health Checks | ✅ | One check per group (Phase 3) |
| 5 | Validation | ✅ | Definition and conflicting options validated at startup; payload validation is #729 to #732 |
| 6 | Resilience | ⏭️ | The decorator of #4392 and #130's composition apply |
| 7 | Distributed Locks | ❌ | The broker assigns work to members |
| 8 | Transactions | ❌ | Commit is not atomic with a database; use the Inbox |
| 9 | Idempotency | ✅ | #130's runner sets the message id as idempotency key; the Inbox deduplicates |
| 10 | Multi-Tenancy | ✅ | Group handlers run through the fail-closed gate (T5, Phase 2); tenant source and denied messages are conditional on #130 choices 19 and 23 (D9); header restore is #1164 and #4363 |
| 11 | Module Isolation | ⏭️ | Inbound module headers are #4363 |
| 12 | Audit Trail | ❌ | Membership changes are operational, logged only |

## Prerequisites & Dependencies

- #4392 PR-1 and #130 PR-1 before P1; #130 PR-3 before P2; the #4392 and #130 transport PRs before P5 and P6; #240 and #4393 before P7.
- #4392 and #130 choices are pending; if they change the consumer shape or ownership (choice 5), this plan is amended before a brief.
- Coordination: #264 (lag), #1609 (subscribe on other transports), #255 (keys).

## Next Steps

1. Maintainer answers choices 1 to 5 and D2, D3, D5 and D9 when work starts.
2. Orchestrator updates #256: lag moves to #264; signatures follow the answers; brokers report no per-member health, so "member health" is the local group's check.
3. Worker briefs per pull request after the prerequisites merge.
