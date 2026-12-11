# Implementation Plan: Replay from a start position over the consumer contract (event streaming)

> **Issue**: [#318](https://github.com/dlrivada/Encina/issues/318)
> **Type**: Feature
> **Verified against**: origin/main `04ff8106a` (2026-12-10)
> **Complexity**: Medium (5 phases, 5 pull requests of at most 14 files)
> **Estimated Scope**: about 500 lines of production code and 1,100 lines of tests and documentation

---

## Summary

The issue asks for event streaming abstractions: consumer groups, replay from a position, acknowledgement and a position type. `src/` has no consumer abstraction today (no `IEventStream*` type, no `IMessageTransport`), but plans on `main` or in open pull requests already own most of it:

| Part of the issue | Owner |
| --- | --- |
| Subscribe, handle, acknowledge (push consumer) | #4392 (`IMessageConsumer`, `ConsumerHandler<TMessage>`) |
| Consumer groups, members, rebalance, position commit (`MessageOffset`) | #256 (`IConsumerGroup`) |
| Competing consumers and their host | #130 |
| Redis Streams, Event Hubs, Kinesis, Pulsar transports | #240, #611, #612, #239 |
| Batch publish | #252 |
| Consume support for the publish-only transports | #1609 |
| Consumer lag and queue metrics | #264 |

No plan covers **reading from a chosen start position** (beginning, offset, timestamp). This plan adds exactly that on the #4392 contract, for Kafka and Redis Streams first. NATS JetStream, which `Encina.NATS` can publish to (`EncinaNATSOptions.UseJetStream`) and which #4392 gives a consumer, is also a replayable log; it is a follow-up under the recommended Dilemma D2, as are Event Hubs, Kinesis, Pulsar and Google Pub/Sub seek. Provider category: messaging transports; transports without a replayable log answer with a `Left`. Affected packages: `Encina.Messaging`, `Encina.Resilience` (planned by #4380, for the decorator of #4392), `Encina.Kafka`, `Encina.Redis.Streams` (from #240).

---

## Design Choices

<details>
<summary><strong>1. Whether a common abstraction is built (Dilemma D1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) New `Encina.EventStreaming` package with publisher, subscription and factory interfaces** | One API for every log transport | Duplicates `IMessageConsumer` and `IConsumerGroup`; a new package per transport |
| **B) Close the issue; each transport issue adds consume support** | No shared type | Replay has no owner and differs per transport |
| **C) A small contract in `Encina.Messaging` shared by those transports, only for what is not owned (replay)** | No new package; builds on #4392 | Only consumption is shared; publishing and expected version stay per transport |

### Chosen Option: **C — replay contract over the planned consumer** (recommended, pending the maintainer)

### Rationale

- A wins when applications must switch between log transports without code changes, including publishing. B wins when each log's semantics differ too much and registration-level switching is enough. C wins because the shared part is consumption and #4392 already defines it.
- **Class:** Dilemma

</details>

<details>
<summary><strong>2. Which implementations come first (Dilemma D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Kafka and Redis Streams** | Tests the contract on a partitioned log and on a stream with pending entries | NATS, Event Hubs, Kinesis and Pulsar follow later |
| **B) Kafka and RabbitMQ Streams (issue's original)** | Serves RabbitMQ users | No RabbitMQ Streams issue or plan exists |
| **C) Every log-shaped transport at once** | Consistent from day one | Waits for #611, #612 and #239 |
| **D) Kafka, Redis Streams and NATS JetStream** | Every log the library can publish to today or in #240 | NATS adds a third semantics (start by sequence or time) to the first delivery |

### Chosen Option: **A — Kafka and Redis Streams** (recommended, pending the maintainer)

### Rationale

- A wins to test the two shapes early; B when RabbitMQ is the audience; C when the transport category rule is read as binding for this contract; D when NATS users need replay before 1.0. Under A the other log transports answer with a `Left` until their follow-up lands, so nothing is silently missing.
- **Class:** Dilemma

</details>

<details>
<summary><strong>3. Opt-in</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Replay only when an application calls it** | No effect on live consumers | One more call to learn |
| **B) A global start position option** | One switch | Rewinds consumers that did not ask |

### Chosen Option: **A — explicit call**

### Rationale

- Features are opt-in.
- **Class:** Settled
- **Settled by:** AGENTS.md section 1 (pay-for-what-you-use)

</details>

<details>
<summary><strong>4. Handler failure during replay</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) A `Left` from the handler never counts as success** | A failed message is not lost | A poison message stops progress until handled |
| **B) Skip failed messages during replay** | Replay always finishes | Loses messages silently |

### Chosen Option: **A — never success**

### Rationale

- A failed delivery must never report success. How it is acknowledged (negative acknowledgement or no commit) follows #4392 under choice 7 A and its open Dilemma on push delivery.
- **Class:** Settled
- **Settled by:** AGENTS.md section 3 (errors are never swallowed in background infrastructure); issue #318 implicit choice 2

</details>

<details>
<summary><strong>5. EventStoreDB</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Excluded** | Matches the project decision | Original reference dropped |
| **B) Include it** | Closer to the original body | Reopens a deprecated provider |

### Chosen Option: **A — excluded**

### Rationale

- The provider is deprecated for every new feature.
- **Class:** Settled
- **Settled by:** ADR-027

</details>

<details>
<summary><strong>6. Delivery guarantee</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) At-least-once, deduplicated by the Inbox** | Honest with brokers | Handlers must tolerate duplicates |
| **B) Promise exactly-once from offsets** | Sounds stronger | Offsets alone cannot deliver it |

### Chosen Option: **A — at-least-once**

### Rationale

- Replaying a range by definition redelivers messages.
- **Class:** Settled
- **Settled by:** AGENTS.md section 3 (at-least-once publishing and idempotent processing through the Inbox); issue #318 implicit choice 4; the #240 plan states the same

</details>

<details>
<summary><strong>7. Which types the contract reuses</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) `IMessageConsumer`/`ConsumerHandler` of #4392 and `MessageOffset` of #256** | One consumer model and one position type | Both plans carry pending choices; the contract follows them |
| **B) Own `StreamEvent`, `StreamPosition` and subscription types** | Independent of the sibling plans | A second position type and a second handler shape |

### Chosen Option: **A — reuse** (recommended, pending the maintainer)

### Rationale

- A wins while the sibling plans stand; B wins if the maintainer drops the push handler of #4392 or the opaque offset of #256 in favor of a log-first model.
- **Class:** Dilemma

</details>

<details>
<summary><strong>8. Shape of the replay operation</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) `IReplayableMessageConsumer : IMessageConsumer` with `SubscribeFromAsync(source, group, StartPosition, handler)`** | Only log transports offer it; the type says what a transport can do | Callers test for the capability (done by an extension) |
| **B) A `StartPosition` parameter on `IMessageConsumer.SubscribeAsync`** | One method | Eight transports must accept a parameter most cannot honor |

### Chosen Option: **A — capability interface** (recommended, pending the maintainer)

### Rationale

- A wins while only some transports are logs; B wins if replay is expected from most of them.
- **Class:** Dilemma

</details>

<details>
<summary><strong>9. A transport that cannot replay</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) A visible `Left` `encina.consumer.replay_unsupported` (`ErrorCategory.Internal`)** | Visible; the transport packages need no change | A run-time answer |
| **B) Subscribe live and ignore the position** | Never fails | Data the caller asked for is silently missing |

### Chosen Option: **A — fail visibly, never subscribe live**

### Rationale

- B reports success for work not done. The category is `Internal`: ADR-062 R2 forbids `FailedPrecondition` before #3420, and R1 and R4 give missing capabilities and wiring faults `Internal`. Under choice 8 A the extension returns this `Left`.
- **Class:** Settled
- **Settled by:** AGENTS.md section 3 (errors are never swallowed); ADR-062 R2 and R4

</details>

<details>
<summary><strong>10. Replay and a consumer group</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) A replay uses a group of its own, named by the caller; it never moves a shared group's position** | Live consumers are never rewound | The caller names one more group |
| **B) Rewind the position of the configured group** | Reprocessing after a bug fix with no new group | Every member reprocesses, including side effects |

### Chosen Option: **A — separate group** (recommended, pending the maintainer)

### Rationale

- A wins for analytics and debugging replays; B wins when the aim is to reprocess for the whole service after a defect, and then a seek operation is needed, which the #256 plan does not have (it plans commit).
- **Class:** Dilemma

</details>

<details>
<summary><strong>11. Appending with an expected version</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Not part of this contract; optimistic concurrency belongs to event sourcing (Marten)** | Brokers do not offer it | The original sketch's `ExpectedVersion` is dropped |
| **B) Add it to publishers where a broker has an equivalent** | Matches the sketch | Kafka has none and Redis Streams only an id check; a second publish API |

### Chosen Option: **A — not part of this plan** (recommended, pending the maintainer)

### Rationale

- A wins unless the maintainer wants log transports used as event stores; B wins in that case, and then it needs its own issue.
- **Class:** Dilemma

</details>

<details>
<summary><strong>12. The tenant gate on replayed messages</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Every replayed handler runs through the #256 delivery runner, so with tenancy on a message without a trusted tenant never reaches it** | A replay of history is gated like a group delivery | Waits for #256's runner and #130's tenant choices |
| **B) Replay delivers like the #4392 push consumer, which has no gate; the gap stays with #1164 and #4363** | No dependency on #256 | A replay reads the whole history across tenants into an ungated handler |

### Chosen Option: **A — gated**

### Rationale

- B violates the fail-closed rule. Where the tenant comes from and what happens to a denied message follow the open Dilemmas of #130 and #256.
- **Class:** Settled
- **Settled by:** AGENTS.md section 3 (compliance and security gates fail closed when the tenant is missing); #256 plan decision T5

</details>

<details>
<summary><strong>13. Where the replay gate sits</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Transports implement an internal replay seam; only a gating decorator of `Encina.Messaging` implements the public `IReplayableMessageConsumer`** | No call path reaches a transport without the gate | A registration step and `InternalsVisibleTo` for the transports |
| **B) Each transport implements the public interface and calls the delivery runner itself** | No decorator | Every transport, and every future one, must remember the gate |

### Chosen Option: **A — gating decorator** (recommended, pending the maintainer)

### Rationale

- A wins as transports are added; B wins if a transport needs to control the gate, for example to acknowledge a denied message differently.
- **Class:** Dilemma

</details>

<details>
<summary><strong>14. Partitions without an offset in a replay from offsets</strong></summary>

`MessageOffset(Source, int? Partition, string Position)` names one partition, so a start from offsets takes a set of them.

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) A `Left` `replay_position_invalid` when a partition of the source has no offset** | No partition is skipped or reread without the caller saying so | The caller must name every partition |
| **B) The other partitions start at the beginning** | Nothing is missed | Rereads far more than asked |
| **C) The other partitions start at the end** | Cheap | Messages of those partitions are silently missing |

### Chosen Option: **A — every partition** (recommended, pending the maintainer)

### Rationale

- A wins when the caller knows the positions (it saved them); B wins for ad hoc reprocessing; C wins for debugging one partition.
- **Class:** Dilemma

</details>

<details>
<summary><strong>15. A replay group that already exists</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Refuse a group that already has offsets or members; a restarted replay uses a new group name** | A live group's position can never be moved by mistake | A replay cannot be resumed after a restart |
| **B) Resume a group that replay created (marked by a `replay-` name prefix) from its stored position and refuse any other** | Long replays survive a restart | The requested position is ignored on resume, and the prefix becomes a contract |

### Chosen Option: **A — refuse** (recommended, pending the maintainer)

### Rationale

- A wins when replays are short or can be restarted; B wins for replays of large logs. The refusal is `encina.consumer.replay_group_exists` (`ErrorCategory.AlreadyExists`, ADR-062 R2).
- **Class:** Dilemma

</details>

---

## Implementation Phases

### Phase 1: Contract and gate (pull request 1, after #4392 Phase 1, #256 Phase 1 and #256 pull request P2)

<details>
<summary><strong>Tasks</strong></summary>

In `src/Encina.Messaging/Consumers/Replay/`, namespace `Encina.Messaging.Consumers`, assuming choices 8 A and 13 A:

1. `StartPosition.cs`: `public abstract record StartPosition` with nested records `Beginning`, `Latest`, `FromOffsets(IReadOnlyList<MessageOffset> Offsets)` (null or empty throws), `FromTimestamp(DateTimeOffset AtUtc)`. Positions are inclusive: the message at the offset or timestamp is delivered. A timestamp later than the last message of a partition starts that partition at its end.
2. `IReplayableMessageConsumer.cs`: `ValueTask<Either<EncinaError, IConsumerSubscription>> SubscribeFromAsync<TMessage>(string source, string group, StartPosition start, ConsumerHandler<TMessage> handler, CancellationToken cancellationToken = default) where TMessage : class`.
3. `IReplayTransport.cs` (internal): the seam the transport consumers implement.
4. `GatedReplayableMessageConsumer.cs` (internal): implements `IReplayableMessageConsumer` over an `IReplayTransport`, running every handler through `InboundDeliveryRunner`.
5. `MessageConsumerReplayExtensions.cs`: `SubscribeFromAsync` over any `IMessageConsumer`; returns `replay_unsupported` when the instance is not replayable.
6. `ReplayServiceCollectionExtensions.cs`: `AddEncinaMessageReplay(this IServiceCollection services, string providerKey)` replaces the keyed `IMessageConsumer` registration with the gating decorator; a provider whose consumer is not an `IReplayTransport` fails the host start. The gate stays innermost because the resilience decorator of #4392 composes after it: `AddEncinaMessageReplay` is called before consumer resilience is added, and calling it afterwards fails the host start, since the registered consumer is then not an `IReplayTransport`.
7. `ReplayErrorCodes.cs`: `encina.consumer.replay_unsupported` (`Internal`), `encina.consumer.replay_position_invalid` (`Validation`, ADR-062 R3: an offset of another source, a partition without an offset or a malformed position), `encina.consumer.replay_group_exists` (`AlreadyExists`, ADR-062 R2: the group already has offsets or members).
8. `Encina.Messaging.csproj`: `InternalsVisibleTo` for `Encina.Kafka` and `Encina.Redis.Streams`. `PublicAPI.Unshipped.txt`, manifest, `changelog.d/318-consumer-replay.added.md`.
9. Tests: `tests/Encina.UnitTests/Messaging/Consumers/MessageConsumerReplayTests.cs` (extension, decorator with a fake transport and tenancy on and off, DI with `ValidateOnBuild` and `ValidateScopes`), `tests/Encina.GuardTests/Messaging/Consumers/ReplayGuardTests.cs` (null and valid calls of the extension and registration, null or blank source and group, null start and handler, empty `FromOffsets`), `tests/Encina.ContractTests/Messaging/Consumers/ReplayableConsumerContractBase.cs` (abstract suite: inclusive positions, failure never success, tenant gate, existing group refused with `replay_group_exists`).

This pull request is 14 files.

Targets: `MessageConsumerReplayExtensions.cs` unit 100, guard 60 (the guard tests call it with a replayable and a non-replayable fake); `GatedReplayableMessageConsumer.cs` unit 95, guard 25, contract 60; `ReplayServiceCollectionExtensions.cs` unit 100, guard 30; `StartPosition.cs` unit 100, guard 40 (the `FromOffsets` check); interfaces and constants unit 0, guard 0.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina.Messaging, issue #318. #4392 defines IMessageConsumer, IConsumerSubscription and ConsumerHandler<T>;
#256 defines MessageOffset and InboundDeliveryRunner. Plan: docs/plans/event-streaming-replay-implementation-plan-318.md.
Read the maintainer's answers to D1 and choices 7, 8, 13, 14 and 15 first.
TASK: Add StartPosition, the public interface, the internal transport seam, the gating decorator, the extension,
registration and error codes with their tests.
KEY RULES: a transport that cannot replay returns a Left, never a live subscription; every replayed handler passes the
delivery runner; ADR-062 category on each code; no payload or message text in logs; times end in AtUtc.
REFERENCE FILES: src/Encina.Messaging/Consumers (after #4392 and #256), src/Encina/Errors/ErrorCategory.cs
```

</details>

### Phase 2: Replay through the resilience decorator (pull request 2, after Phase 1 and #4392's decorator)

<details>
<summary><strong>Tasks</strong></summary>

The #4392 decorator `ResilientMessageConsumer` implements only `IMessageConsumer`, so with consumer resilience on the keyed consumer would not be replayable.

1. `src/Encina.Resilience/ResilientReplayableMessageConsumer.cs`: extends the decoration to `IReplayableMessageConsumer`, wrapping the replay subscription in the same pause and resume behavior.
2. The #4392 registration (`ConsumerResilienceServiceCollectionExtensions.cs`) picks this class when the inner consumer is `IReplayableMessageConsumer`.
3. PublicAPI, manifest of `Encina.Resilience`, `changelog.d/318-replay-resilience.added.md`.
4. Tests: unit and DI tests (replay then resilience stays replayable and gated; resilience then replay fails the host start), guard additions.

This pull request is 8 files. Targets: `ResilientReplayableMessageConsumer.cs` unit 90, guard 20, contract 70 (the values #4392 sets for its decorator and transports).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: issue #318 Phase 2; Phase 1 and the #4392 resilience decorator merged.
TASK: Keep the replay capability through the resilience decorator, with a DI test of each registration order (replay
first works; resilience first fails the host start).
KEY RULES: the gate stays innermost; a replay through resilience still returns a Left when unsupported.
REFERENCE FILES: src/Encina.Resilience (after #4392), docs/plans/transport-consumer-resilience-implementation-plan-4392.md
```

</details>

### Phase 3: Kafka (pull request 3, after #4392's Kafka consumer and Phase 1)

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.Kafka/KafkaMessageConsumer.cs` (from #4392): implement `IReplayTransport`. A replay creates a consumer with the caller's group and assigns the partitions at the requested position (`Offset.Beginning`, `Offset.End`, `OffsetsForTimes` for a timestamp, the offsets of `FromOffsets`). Before assigning it asks the admin client for the group's committed offsets and members and refuses a group that has any with `replay_group_exists` (choice 15 A). It commits to its own group only after a `Right`. The check is not atomic: two instances started at once with one new group name both read the range, which the Inbox covers; the XML docs say so.
2. Kafka `Log.cs`: 40078 replay started (Information: source, group, position kind), 40079 replay refused (Warning, error code). The claim row for 40078-40079 is added to `docs/engineering/eventid-block-registry.md` (40056-40075 are claimed by #587, 40076-40077 by #252).
3. `PublicAPI.Unshipped.txt`, manifest, `changelog.d/318-kafka-replay.added.md`, `src/Encina.Kafka/README.md`.
4. Tests: unit over a substituted consumer and admin client, guard additions, the contract subclass, and an integration test on a Kafka container (from beginning, from a timestamp, from offsets, a `Left` handler does not commit, a group with offsets is refused).
5. Spans and counters of the consumer come from #725 and #4392; the replay adds the attribute `encina.consumer.replay` to its span and a tenant tag only with multi-tenancy.

Targets: `KafkaMessageConsumer.cs` unit 90, guard 20, contract 70, integration 60 (the values #4392 sets for each transport consumer), kept or raised.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: issue #318 Phase 3, Encina.Kafka consumer from #4392; contract from Phase 1.
TASK: Implement IReplayTransport on KafkaMessageConsumer with the two logs and tests.
KEY RULES: use the caller's group; refuse a group with offsets or members; never move another group's offsets; a
handler Left does not commit; EventIds 40078-40079 (re-check docs/plans for new claims first).
REFERENCE FILES: src/Encina.Kafka/KafkaMessageConsumer.cs, src/Encina.Kafka/Log.cs
```

</details>

### Phase 4: Redis Streams (pull request 4, after #240 and its consumer adoption in #4393)

<details>
<summary><strong>Tasks</strong></summary>

1. The Redis Streams consumer of #4393 implements `IReplayTransport`: it creates the caller's group with `XGROUP CREATE`. Redis ids passed to it are exclusive, so the inclusive rule uses the predecessor id: `0` for the beginning, `$` for the end, the predecessor of the requested entry id, or `<ms - 1>-18446744073709551615` for a timestamp. `BUSYGROUP` (the group exists) is a `Left` `replay_group_exists` (choice 15 A), so a restarted replay uses a new group.
2. The operations seam of #240 (`IRedisStreamOperations` and its `RedisStreamOperations` adapter) gets a "create group at id" member, with its test doubles.
3. PublicAPI, manifest, changelog, README, unit tests over the seam, the contract subclass and a Redis integration test. No new log ids: the #240 range `RedisStreams` is fully planned and subscription logs cover the replay.

Targets: the consumer keeps unit 90, guard 20, contract 70, integration 60 (#4392) or higher; the seam and adapter keep their #240 targets.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: issue #318 Phase 4; Encina.Redis.Streams from #240, consumer from #4393.
TASK: Implement IReplayTransport with XGROUP CREATE from the predecessor of the requested id.
KEY RULES: inclusive positions; an existing group is refused; tests on a Redis container.
REFERENCE FILES: docs/plans/redis-streams-implementation-plan-240.md
```

</details>

### Phase 5: Documentation (pull request 5, after Phases 3 and 4)

<details>
<summary><strong>Tasks</strong></summary>

1. Via `docs-writer`: `docs/features/event-replay.md` (registration, positions, groups, the tenant gate, failure behavior, which transports can replay), its link in `docs/features/index.md`, and `docs/INVENTORY.md`.
2. An ADR recording the answers to D1, D2 and choices 8, 13 and 15 (the issue ticks "ADR"), with its row in `docs/architecture/adr/index.md` (ADR number assigned when the ADR pull request opens).

This pull request is 5 files and touches no `src/` file.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```text
CONTEXT: issue #318 Phase 5; Phases 1 to 4 merged.
TASK: Write the guide and the ADR, link them and update the inventory.
KEY RULES: one Diataxis quadrant per page; every identifier verified in src/; no hand-typed figures.
REFERENCE FILES: docs/features/index.md, docs/INVENTORY.md, docs/architecture/adr/index.md
```

</details>

---

## Research

### Standards and Specifications

| Standard | Relevance | Where |
| --- | --- | --- |
| EIP Message Store and Event-Driven Consumer | Replay from a stored log | The contract |
| ADR-027 | EventStoreDB excluded | Choice 5 |
| ADR-062 | Error categories | `ReplayErrorCodes` |
| ADR-054 | Telemetry names and tenant tag | Phase 3 |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
| --- | --- | --- |
| `IMessageConsumer`, `ResilientMessageConsumer` (planned) | #4392 | Base contract and its decorator |
| `MessageOffset`, `InboundDeliveryRunner` (planned) | #256 | Position type and tenant gate |
| Kafka transport | `src/Encina.Kafka/` | Consumer added by #4392 |
| Redis Streams transport (planned) | #240 | Operations seam and tests |

### Event ID Allocation

| Package | Range | Notes |
| --- | --- | --- |
| `Encina.Messaging` | none | The contract logs nothing |
| `Encina.Kafka` | 40078-40079 inside `Kafka` (40050-40099) | 40056-40077 are claimed by #587 and #252; claim row added in Phase 3 |
| `Encina.Redis.Streams` | none | `RedisStreams` 40650-40659 is fully planned by #240 |
| `Encina.Resilience` | none | The #4392 decorator logs pause and resume |

### Estimated File Count

| Category | Files | Notes |
| --- | --- | --- |
| Production, new | 8 | Contract, gate, registration, resilience decorator |
| Production, modified | 7 | Consumers, logs, seam, project file, resilience registration |
| Tests | 14 | Unit, guard, contract, integration |
| Docs and metadata | 19 | PublicAPI, manifests, changelog, READMEs, registry, guide, inventory, ADR |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10 / C# 14, pre-1.0, Railway Oriented Programming. Consumer contracts come from #4392
and #256; no consumer exists on main yet.

IMPLEMENTATION OVERVIEW: PR1 replay contract and tenant gate in Encina.Messaging, PR2 resilience forwarding, PR3 Kafka,
PR4 Redis Streams, PR5 guide and ADR. Other transports answer replay with a Left.

KEY PATTERNS: gate fails closed; caller-named group, existing group refused; inclusive positions; errors never
swallowed; opt-in; ADR-062 codes; no new package.

REFERENCE FILES: docs/plans/transport-consumer-resilience-implementation-plan-4392.md,
docs/plans/redis-streams-implementation-plan-240.md, src/Encina.Kafka
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
| --- | --- | --- | --- |
| 1 | Caching | ❌ | A log is read, not cached |
| 2 | OpenTelemetry | ✅ | Replay attribute on the consumer span; tenant tag only with multi-tenancy |
| 3 | Structured Logging | ✅ | Kafka 40078-40079; codes only |
| 4 | Health Checks | ❌ | The transport health checks already cover connectivity |
| 5 | Validation | ✅ | Source, group and position arguments are checked; invalid positions are a Left |
| 6 | Resilience | ✅ | Phase 2 keeps the capability through the #4392 decorator |
| 7 | Distributed Locks | ❌ | The existing-group check is not atomic; the Inbox covers a doubled read |
| 8 | Transactions | ❌ | No store is written |
| 9 | Idempotency | ✅ | Handlers use the Inbox; replay redelivers by design |
| 10 | Multi-Tenancy | ✅ | Phase 1 runs every replayed handler through the #256 delivery runner (choice 12). The live push consumer of #4392 has no gate; that gap belongs to #1164 and #4363 |
| 11 | Module Isolation | ❌ | Module headers of the transports are owned by their plans |
| 12 | Audit Trail | ❌ | Reading a broker log changes no audited data |

## Prerequisites & Dependencies

| Item | Kind | Needed by |
| --- | --- | --- |
| #4392 (contract, decorator, Kafka consumer) | Blocks | All phases |
| #256 (`MessageOffset`, delivery runner P2, which extracts #130's host) | Blocks | Phase 1 |
| #4380 (`Encina.Resilience`) | Blocks | Phase 2 |
| #240 and #4393 | Blocks | Phase 4 |
| #611, #612, #239 | Related | Replay for them is a follow-up |

## Next Steps

1. The maintainer answers D1, D2 and the pending choices 7, 8, 10, 11, 13, 14 and 15.
2. Open the follow-up issue for NATS JetStream, Event Hubs, Kinesis, Pulsar and Google Pub/Sub replay.
