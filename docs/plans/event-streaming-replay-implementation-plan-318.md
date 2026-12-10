# Implementation Plan: Replay from a start position over the consumer contract (event streaming)

> **Issue**: [#318](https://github.com/dlrivada/Encina/issues/318)
> **Type**: Feature
> **Verified against**: origin/main `04ff8106a` (2026-12-10)
> **Complexity**: Medium (3 phases, 3 pull requests of at most 10 files)
> **Estimated Scope**: about 350 lines of production code and 800 lines of tests and documentation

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

No plan covers **reading from a chosen start position** (beginning, offset, timestamp). This plan adds exactly that on the #4392 contract, for Kafka and Redis Streams first. Provider category: messaging transports; transports without a replayable log answer with a `Left`. Affected packages: `Encina.Messaging`, `Encina.Kafka`, `Encina.Redis.Streams` (from #240).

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
| **A) Kafka and Redis Streams** | Tests the contract on a partitioned log and on a stream with pending entries | Event Hubs, Kinesis and Pulsar follow later |
| **B) Kafka and RabbitMQ Streams (issue's original)** | Serves RabbitMQ users | No RabbitMQ Streams issue or plan exists |
| **C) Every log-shaped transport at once** | Consistent from day one | Waits for #611, #612 and #239 |

### Chosen Option: **A — Kafka and Redis Streams** (recommended, pending the maintainer)

### Rationale

- A wins to test the two shapes early; B when RabbitMQ is the audience; C when the transport category rule is read as binding for this contract. Under A the other log transports answer with a `Left` until their follow-up lands, so nothing is silently missing.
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
| **A) A `Left` from the handler is handled exactly as in #4392: negative acknowledgement or no commit, never success** | One failure rule for live and replayed messages | A poison message stops progress until handled |
| **B) Skip failed messages during replay** | Replay always finishes | Loses messages silently |

### Chosen Option: **A — the #4392 failure rule**

### Rationale

- A failed delivery must never report success.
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
| **A) `IReplayableMessageConsumer : IMessageConsumer` with `SubscribeFromAsync(source, StartPosition, handler)`** | Only log transports implement it; the type says what a transport can do | Callers test for the capability (done by an extension) |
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
| **A) The extension returns `Left` `encina.consumer.replay_unsupported` (`ErrorCategory.FailedPrecondition`)** | Visible; the transport packages need no change | A run-time answer |
| **B) Subscribe live and ignore the position** | Never fails | Data the caller asked for is silently missing |

### Chosen Option: **A — fail visibly**

### Rationale

- B reports success for work not done.
- **Class:** Settled
- **Settled by:** AGENTS.md section 3 (errors are never swallowed); ADR-062 R4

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

- A wins for analytics and debugging replays; B wins when the aim is to reprocess for the whole service after a defect, and then #256's commit operation already supports it.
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

---

## Implementation Phases

### Phase 1: Contract (pull request 1, after #4392 Phase 1 and #256 Phase 1)

<details>
<summary><strong>Tasks</strong></summary>

In `src/Encina.Messaging/Consumers/Replay/`, namespace `Encina.Messaging.Consumers`:

1. `StartPosition.cs`: `public abstract record StartPosition` with nested records `Beginning`, `Latest`, `FromOffset(MessageOffset Offset)`, `FromTimestamp(DateTimeOffset AtUtc)`.
2. `IReplayableMessageConsumer.cs`: `ValueTask<Either<EncinaError, IConsumerSubscription>> SubscribeFromAsync<TMessage>(string source, string group, StartPosition start, ConsumerHandler<TMessage> handler, CancellationToken cancellationToken = default) where TMessage : class`.
3. `MessageConsumerReplayExtensions.cs`: `SubscribeFromAsync` over any `IMessageConsumer`; returns `replay_unsupported` when the instance is not replayable.
4. `ReplayErrorCodes.cs`: `encina.consumer.replay_unsupported` (`FailedPrecondition`), `encina.consumer.replay_position_invalid` (`InvalidRequest`: an offset of another source or a malformed position).
5. `PublicAPI.Unshipped.txt`, manifest, `changelog.d/318-consumer-replay.added.md`.
6. Tests: `tests/Encina.UnitTests/Messaging/Consumers/MessageConsumerReplayExtensionsTests.cs`, `tests/Encina.GuardTests/Messaging/Consumers/ReplayGuardTests.cs` (null consumer, source, group, start and handler), `tests/Encina.ContractTests/Messaging/Consumers/ReplayableConsumerContractBase.cs` (abstract suite).

Targets: `MessageConsumerReplayExtensions.cs` unit 100, guard 90; `StartPosition.cs` unit 100, guard 0 (records with no checks); interface and constants 0.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina.Messaging, issue #318. #4392 defines IMessageConsumer, IConsumerSubscription and ConsumerHandler<T>;
#256 defines MessageOffset. Plan: docs/plans/event-streaming-replay-implementation-plan-318.md.
TASK: Add StartPosition, IReplayableMessageConsumer, the extension and the two error codes with their tests.
KEY RULES: a transport that cannot replay returns a Left, never a live subscription; ADR-062 category on each code;
no payload or message text in logs; TimeProvider-based times end in AtUtc.
REFERENCE FILES: src/Encina.Messaging/Consumers (after #4392), src/Encina/Errors/ErrorCategory.cs
```

</details>

### Phase 2: Kafka (pull request 2, after #4392's Kafka consumer)

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.Kafka/KafkaMessageConsumer.cs` (from #4392): implement `IReplayableMessageConsumer`; a replay creates a consumer in the caller's group and assigns partitions at the requested position (`Offset.Beginning`, `Offset.End`, `OffsetsForTimes` for a timestamp, or the offset of `FromOffset`).
2. Kafka `Log.cs`: 40080 replay started (Information: source, group, position kind), 40081 replay position rejected (Warning, error code). Existing `Kafka` range; 40056-40079 are claimed by the plans of #587, #252 and one sibling.
3. `PublicAPI.Unshipped.txt`, manifest, `changelog.d/318-kafka-replay.added.md`, `src/Encina.Kafka/README.md`.
4. Tests: unit over a substituted `IConsumer`, guard additions, the contract subclass, and an integration test on a Kafka container (replay from beginning and from a timestamp, a `Left` handler does not commit).
5. Spans and counters of the consumer come from #725 and #4392; the replay adds the attribute `encina.consumer.replay` to its span and a tenant tag only with multi-tenancy.

Targets (added lines): `KafkaMessageConsumer.cs` keeps the targets of #4392 or higher, with unit 85 for the replay branches and integration 60.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: issue #318 Phase 2, Encina.Kafka consumer from #4392; contract from Phase 1.
TASK: Implement SubscribeFromAsync on KafkaMessageConsumer with the two logs and tests.
KEY RULES: use the caller's group; never move another group's offsets; a handler Left does not commit; EventIds
40080-40081 (re-check docs/plans for new claims first).
REFERENCE FILES: src/Encina.Kafka/KafkaMessageConsumer.cs, src/Encina.Kafka/Log.cs
```

</details>

### Phase 3: Redis Streams (pull request 3, after #240 and its consumer adoption in #4393)

<details>
<summary><strong>Tasks</strong></summary>

1. The Redis Streams consumer of #4393 implements `IReplayableMessageConsumer`: it creates the caller's group at `0`, `$`, a given entry id or the id derived from a timestamp (`<ms>-0`), with `XGROUP CREATE`; an existing group with the same name is reused only when it already has that start, otherwise `replay_position_invalid`.
2. PublicAPI, manifest, changelog, README, unit tests over the #240 operations seam, the contract subclass and a Redis integration test. No new log ids: the #240 range `RedisStreams` is fully planned and subscription logs cover the replay.

Targets: the consumer keeps its targets or higher; unit 85 and integration 60 for the replay branches.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: issue #318 Phase 3; Encina.Redis.Streams from #240, consumer from #4393.
TASK: Implement replay with XGROUP CREATE from the requested id.
KEY RULES: a caller-named group; no silent reuse of a group with another start; tests on a Redis container.
REFERENCE FILES: docs/plans/redis-streams-implementation-plan-240.md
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
| ADR-054 | Telemetry names and tenant tag | Phase 2 |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
| --- | --- | --- |
| `IMessageConsumer` (planned) | #4392 | Base contract |
| `MessageOffset` (planned) | #256 | Position type |
| Kafka transport | `src/Encina.Kafka/` | Consumer added by #4392 |
| Redis Streams transport (planned) | #240 | Operations seam and tests |

### Event ID Allocation

| Package | Range | Notes |
| --- | --- | --- |
| `Encina.Messaging` | none | The contract logs nothing |
| `Encina.Kafka` | 40080-40081 inside `Kafka` (40050-40099) | 40056-40079 claimed by sibling plans |
| `Encina.Redis.Streams` | none | `RedisStreams` 40650-40659 is fully planned by #240 |

### Estimated File Count

| Category | Files | Notes |
| --- | --- | --- |
| Production, new | 4 | Contract files |
| Production, modified | 4 | Consumers and logs |
| Tests | 11 | Unit, guard, contract, integration |
| Docs and metadata | 10 | PublicAPI, manifests, changelog, READMEs |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10 / C# 14, pre-1.0, Railway Oriented Programming. Consumer contracts come from #4392
and #256; no consumer exists on main yet.

IMPLEMENTATION OVERVIEW: PR1 replay contract in Encina.Messaging, PR2 Kafka, PR3 Redis Streams. Other transports
answer replay with a Left.

KEY PATTERNS: caller-named group; errors never swallowed; opt-in; ADR-062 codes; no new package.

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
| 3 | Structured Logging | ✅ | Kafka 40080-40081; codes only |
| 4 | Health Checks | ❌ | The transport health checks already cover connectivity |
| 5 | Validation | ✅ | Source, group and position arguments are checked; invalid positions are a Left |
| 6 | Resilience | ✅ | The #4392 decorator wraps the same consumer |
| 7 | Distributed Locks | ❌ | The broker's group assignment arbitrates |
| 8 | Transactions | ❌ | No store is written |
| 9 | Idempotency | ✅ | Handlers use the Inbox; replay redelivers by design |
| 10 | Multi-Tenancy | ✅ | Replayed messages pass the same tenant gate as live ones |
| 11 | Module Isolation | ❌ | Module headers of the transports are owned by their plans |
| 12 | Audit Trail | ❌ | Reading a broker log changes no audited data |

## Prerequisites & Dependencies

| Item | Kind | Needed by |
| --- | --- | --- |
| #4392 | Blocks | All phases |
| #256 | Blocks | `MessageOffset` |
| #240 and #4393 | Blocks | Phase 3 |
| #611, #612, #239 | Related | Replay for them is a follow-up |

## Next Steps

1. The maintainer answers D1, D2 and the pending choices 7, 8, 10 and 11.
2. Open the follow-up issue for Event Hubs, Kinesis and Pulsar replay.
