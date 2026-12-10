# Implementation Plan: Message Aggregator (Correlated Elements, Durable Group State, Completion Criteria, Timeout)

> **Issue**: [#246](https://github.com/dlrivada/Encina/issues/246)
> **Related**: #245 (Splitter; its `SplitInfo` is the sequence, total and last marker this plan reads; `docs/plans/message-splitter-implementation-plan-245.md`), #243 (shared EIP diagnostics), #244 (same family), #248 (Async Request-Reply), ADR-001, ADR-021, ADR-050, ADR-054
> **Estimated Scope**: ~1100 lines of production code (about 60 per provider) + ~2300 lines of tests, in 16 pull requests of at most 15 files

---

## Summary

### What exists today (read on 2026-12-09, `main` `84323ad86`, `net11.0`)

- No `IAggregationStrategy`, `IMessageAggregator` or `AggregatorOrchestrator` exists in `src/`. `src/Encina.Messaging/ScatterGather/` gathers the answers of one in-process fan-out and keeps no state across calls.
- `ISagaStore` (`src/Encina.Messaging/Sagas/ISagaStore.cs`) offers `GetAsync(Guid)`, `AddAsync`, `UpdateAsync`, `GetStuckSagasAsync`, `GetExpiredSagasAsync`, `SaveChangesAsync`. `ISagaState` has a `Guid SagaId`, `Data`, `Status`, `CurrentStep`, `TimeoutAtUtc`, and **no row version and no atomic read-modify-write**: two concurrent `GetAsync` then `UpdateAsync` calls lose one element. A correlation id is a `string`, so reuse would need a derived `Guid`.
- `IRequestContext` carries `CorrelationId`, `TenantId` and `Metadata`; `IMessageSerializer` (`src/Encina.Messaging/Serialization/`) and `IDeadLetterStore` (`src/Encina.Messaging/DeadLetter/`) exist; the database tables are created by `Scripts/000_CreateAllTables.sql` plus numbered scripts (the last is `030_...` in `Encina.ADO.SqlServer` and `Encina.Dapper.SqlServer`).
- The #243 plan (T2) owns the shared `Encina.Messaging.Integration` source and counter; #245 owns `SplitInfo`. The "Aggregation" types in sharding and `Encina.MongoDB` are unrelated database aggregation.

### What this plan delivers

- Namespace `Encina.Messaging.Aggregation`: `IAggregationStrategy<TElement, TAggregate>`, `IMessageAggregator<TElement, TAggregate>`, `AggregatorOrchestrator`, `AggregationOutcome<TAggregate>`, `IAggregateStore` (atomic append, exactly-one completion), `InMemoryAggregateStore` (default and test double), completion criteria, error codes, `AggregationTimeoutProcessor`.
- A durable `IAggregateStore` for all 10 database providers (`AggregatorStoreADO`, `AggregatorStoreDapper`, `AggregatorStoreEF` for SqlServer, PostgreSQL and MySQL, and `AggregatorStoreMongoDB`) with two tables (`AggregationGroups`, `AggregationElements`).
- Provider category: Database (10). Affected packages: `Encina.Messaging`, `Encina` (EventId range), the 10 provider packages, tests, docs.

---

## Design Choices

<details>
<summary><strong>1. Where the group state lives</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Reuse `ISagaStore` (derived `Guid` from the correlation id, serialized elements in `Data`)** | No new tables, no provider work | Lost updates under concurrency unless a distributed lock wraps every append (a lock provider becomes mandatory, #713-#716 are not built); no element dedup; `CurrentStep` and `Status` are overloaded; saga timeout processors would see aggregator rows |
| **B) A dedicated `IAggregateStore` with atomic append and exactly-one completion, in all 10 providers** | Atomic by construction (unique keys and a conditional status update); dedup and late detection come from the data model; no lock dependency | 10 implementations, two tables, 10 integration test files |
| **C) In-memory store only, durable providers later** | Small | Loses state on restart, fails the "persistent aggregate state" criterion and the database rule |

### Chosen Option: **B - Dedicated store, all 10 providers** (recommended, pending the maintainer)

### Rationale

- B wins for any multi-instance or restart-surviving aggregation (the issue's own motivation); A wins only for a single-instance, low-volume case where a lock provider already exists; C is excluded by `AGENTS.md` section 5 for a persistent feature. The in-memory store stays as the default and test double (Design Choice 7).

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Rules, telemetry and time</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Either<EncinaError, T>` everywhere; a store `Left` fails the operation; `TimeProvider` for every timestamp (`CreatedAtUtc`, `LastElementAtUtc`, `TimeoutAtUtc`, `CompletedAtUtc`); the shared #243 source and counter (pattern `aggregator`) plus `encina.aggregator.groups` (tag `outcome`); no element content, ids or correlation ids in logs or tags** | Complies with the rules | Depends on #243 T2 |
| **B) Exceptions, own source, system clock** | Independent | Breaks ROP, fragments telemetry, untestable time |

### Chosen Option: **A - Rules and shared pieces**

### Rationale

- The persistent store follows the 10-provider rule; the timeout loop, whose behavior depends on Design Choice 3, follows the background-loop rule.

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (TimeProvider, errors never swallowed, background loops, privacy, ROP), section 5 (10 database providers) and section 4 (naming); ADR-054; #243 plan (shared pieces)

</details>

<details>
<summary><strong>3. Timeout of an incomplete group</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Dead-letter the partial group (`IDeadLetterStore`)** | A partial result is never mistaken for a complete one; fail closed | A scatter-gather that can live with some answers needs a manual replay |
| **B) Deliver the partial aggregate to an `IAggregationTimeoutHandler<TElement, TAggregate>` registered by the application** | Wins for "enough answers" cases | The handler must tell partial from complete; a missing handler must still not drop the group |

### Chosen Option: **A - Dead-letter** (recommended, pending the maintainer)

### Rationale

- A wins when a partial aggregate is wrong for the business; B wins for best-effort gathering. Under both, `TryTimeOutAsync` closes the group atomically (one instance wins), a store or dead-letter `Left` leaves the group open for the next sweep, and nothing reports success after a failure.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Duplicate, late and out-of-order elements</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The caller passes a required `elementId` (no implicit default; a splitter pipeline passes the sequence number as text); the store enforces uniqueness per group (a duplicate is `Duplicate`, no change); an element for a closed group is `Left` `encina.aggregator.group_closed`; elements are ordered by sequence, then arrival; the deadline is absolute: `TimeoutAtUtc` is set once, from the first element's arrival plus `Timeout`; closed groups are kept for `ClosedGroupRetention` (default 7 days) so late and duplicate detection works, then purged by the processor** | Safe under at-least-once delivery; nothing dropped silently; out-of-order is handled by ordering; a group cannot outlive its deadline | One more parameter; closed rows consume storage until purged |
| **B) Leave duplicates and ordering to the strategy** | Simplest interface | Every strategy re-implements dedup; a late element after completion is lost silently |
| **C) As A, but a sliding deadline: each append moves `TimeoutAtUtc`** | Suits slow trickles (inactivity timeout) | A steady trickle never times out |

### Chosen Option: **A - Store-enforced dedup, late is an error, absolute deadline** (recommended, pending the maintainer)

### Rationale

- A wins under at-least-once transports (outbox, inbox, queue consumers) and gives a bounded wait; B wins when elements are naturally idempotent and storage must stay minimal; C wins when the wait should end only after silence. The filed signature gains `elementId` and an `IRequestContext`.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Completion criteria and the incomplete result</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Criteria composed by `AggregationCompletion`: `AfterCount(n)`, `WhenSplitComplete()` (distinct count equals `SplitInfo.Total`, or last marker at sequence S and count S+1; a context without `SplitInfo` is `Left` `encina.aggregator.split_info_missing`, fail closed, never `Pending` forever), `WhenStrategyComplete()` (`IAggregationStrategy.IsComplete`); any satisfied criterion completes; timeout is separate (Design Choice 3). `AggregateAsync` returns `Either<EncinaError, AggregationOutcome<TAggregate>>` (`Pending(received)` or `Completed(aggregate)`)** | Covers the four filed strategies; count and split criteria are answered from the store without replay; "last marker" is correct for out-of-order arrival; progress is explicit | Three criteria types; differs from the filed `Either<EncinaError, TAggregate>` |
| **B) Only `IAggregationStrategy.IsComplete`, helper base classes for count and marker; `AggregateAsync` returns `Either<EncinaError, Option<TAggregate>>`** | One concept, smallest API | Every completion check replays all elements; `Option` hides how many were received |

### Chosen Option: **A - Composed criteria, explicit outcome** (recommended, pending the maintainer)

### Rationale

- A wins for large groups (the check is a count) and for callers that log or branch on progress; B wins for the smallest surface. The default criterion is `WhenStrategyComplete()`.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. How the aggregate is built</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Store only serialized elements (`IMessageSerializer`); on completion replay `CreateAggregate` then `Add` in order** | Works for any mutable aggregate type; no aggregate serialization contract; encryption decorators of the serializer apply | `WhenStrategyComplete` replays per append (O(n) each) |
| **B) Persist the serialized aggregate and update it per element** | O(1) per element | The aggregate must be serializable and mergeable; concurrent updates need a lock or row version in 10 providers |

### Chosen Option: **A - Replay from elements** (recommended, pending the maintainer)

### Rationale

- A wins for groups of up to hundreds of elements and for atomicity; B wins for very large groups with a predicate criterion, where count criteria (Design Choice 5 A) avoid the cost anyway.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. Registration, naming and the default store</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `AddEncinaMessageAggregator<TElement, TAggregate, TStrategy>(name?)`: name defaults to the strategy's `FullName` (as `ISagaState.SagaType` holds a type name); a second registration with the same name and a different strategy throws `InvalidOperationException`; the in-memory store is added with `TryAdd`, and each provider's registration wins over it in any registration order** | A conflict is a startup error; one partition key per aggregator | A rename of the strategy changes the name (open groups orphaned) unless an explicit name is given |
| **B) Name is always explicit** | Stable | More ceremony |

### Chosen Option: **A - Name defaults to the strategy type** (recommended, pending the maintainer)

### Rationale

- A wins for the common case; B wins for teams that rename types often. The provider-over-in-memory rule, the store naming (`AggregatorStoreADO`, `AggregatorStoreDapper`, `AggregatorStoreEF`, `AggregatorStoreMongoDB`) and `TenantId` partitioning (empty string, not null, so unique keys hold in PostgreSQL and MySQL) are fixed below.

**Class:** Dilemma

</details>

---

## Implementation Phases

### Delivery order and size

| PR | Phase | Content | Files |
|----|-------|---------|-------|
| A1 | 1 | Log class, metrics and EventId range | 9 |
| A2 | 2 | Contracts, in-memory store, shared store contract suite | 15 |
| A3 | 3 | Orchestrator, criteria, registration, integration, load | 13 (15 under Design Choice 1 A) |
| A4 | 4 | Timeout and purge processor, `Aggregator` dead-letter source pattern | 11 |
| A5 | 4b | Aggregation store health check | 10 (11 under Design Choice 1 A) |
| P1-P10 | 5 | One provider each (ADO x3, Dapper x3: 9; EF x3: 11; MongoDB: 8) | 8-11 each |
| A15 | 6 | Documentation, ADR, load and benchmark justifications | 7 |

### Phase 1: Logging, Metrics and EventIds (A1)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.Messaging/Diagnostics/AggregatorLog.cs` (`internal static partial`, `[LoggerMessage]`): 14350 element accepted (Debug), 14351 duplicate ignored (Debug), 14352 late element rejected (Warning), 14353 aggregate completed (Debug), 14354 group timed out (Warning), 14355 store returned an error code (Warning), 14356 strategy threw (Error, exception type and `ForLogging()`), 14357 timeout sweep iteration failed (Error), 14358 dead-letter of a timed-out group failed (Error). Arguments: type names, counts, error codes.
2. **Create** `AggregatorMetrics.cs` (`Counter<long>` `encina.aggregator.groups`, tag `outcome`; no tenant, id or content).
3. **Modify** `src/Encina/Diagnostics/EventIdRanges.cs` (`MessagingAggregator = (14350, 14399)`), `src/Encina/PublicAPI.Unshipped.txt`, `docs/engineering/eventid-block-registry.md`, `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs` (`["Encina.Messaging"]`).
4. Manifests `Encina.Messaging.json`, `Encina.json`; unit test `tests/Encina.UnitTests/Messaging/Aggregation/AggregatorDiagnosticsTests.cs` (`MeterListener`).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina (net11.0). Issue #246, plan docs/plans/message-aggregator-implementation-plan-246.md, phase 1. #243 T2 is merged.
TASK: add AggregatorLog (14350-14358), AggregatorMetrics and register MessagingAggregator (14350-14399).
KEY RULES: ADR-021; re-check the registry, docs/plans and open PRs for the range first; ADR-054 names; no element content, ids or correlation ids in logs or tags.
REFERENCE FILES: src/Encina.Messaging/Diagnostics/, src/Encina/Diagnostics/EventIdRanges.cs.
```

</details>

---

### Phase 2: Contracts and In-Memory Store (A2)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** in `src/Encina.Messaging/Aggregation/`: `IAggregationStrategy.cs` (`CreateAggregate()`, `Add(aggregate, element)`, `IsComplete(aggregate)`), `IMessageAggregator.cs` (`ValueTask<Either<EncinaError, AggregationOutcome<TAggregate>>> AggregateAsync(string correlationId, string elementId, TElement element, IRequestContext context, CancellationToken cancellationToken = default)`), `AggregationOutcome.cs`, `AggregatorErrorCodes.cs` (`encina.aggregator.group_closed`, `strategy_failed`, `store_failed`, `timeout_dead_letter_failed`, `deserialization_failed`), `IAggregateStore.cs`, `AggregationRecords.cs` (`AggregationGroupKey(Name, TenantId, CorrelationId)`, `AggregationElementRecord`), `InMemoryAggregateStore.cs`.
2. `IAggregateStore` (all `Task<Either<EncinaError, ...>>`, token last): `AppendAsync(key, elementId, sequence, payload, timeoutAtUtc, receivedAtUtc)` returning `Added(received)`, `Duplicate` or `Closed`; it serializes against completion by starting with a conditional write on the group row (Phase 5 names it per provider), so an append either commits before a completion flips the status or is refused; `GetElementsAsync(key)` ordered by sequence then arrival; `TryCompleteAsync(key, completedAtUtc)` (Open to Completed, true for exactly one caller); `GetExpiredGroupsAsync(nowUtc, batchSize)`; `TryTimeOutAsync(key, nowUtc)`; `PurgeClosedAsync(olderThanUtc, batchSize)`. Every read names its columns (no `SELECT *`).
3. `PublicAPI.Unshipped.txt`, manifest, `changelog.d/246-message-aggregator.added.md` through `mechanical-fixer`.
4. **Create** the abstract provider suite `tests/Encina.TestInfrastructure/Messaging/Aggregation/AggregateStoreContractSuite.cs` (append, duplicate, closed, ordering, exactly-one completion under parallel `TryCompleteAsync`, parallel appends racing one completion: every `Added` element is in the winner's re-read and every other append is `Closed`, expiry, purge); tests: `InMemoryAggregateStoreTests.cs` (the suite), `AggregationOutcomeTests.cs`, `tests/Encina.GuardTests/Messaging/Aggregation/InMemoryAggregateStoreGuardTests.cs`, `tests/Encina.ContractTests/Messaging/Aggregation/AggregateStoreContractTests.cs` (the suite against the in-memory store).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: issue #246 plan, phase 2. Phase 1 merged.
TASK: the interfaces, outcome, error codes, IAggregateStore, records and InMemoryAggregateStore with the shared store contract suite.
KEY RULES: Either<EncinaError, T>; apply the maintainer's answers to Design Choices 1 to 4 first; atomic append and exactly-one completion; TimeProvider by parameter, never the system clock; empty string, not null, for no tenant.
REFERENCE FILES: src/Encina.Messaging/Sagas/ISagaStore.cs, src/Encina.Messaging/DeadLetter/IDeadLetterStore.cs, src/Encina.Messaging/Outbox/.
```

</details>

---

### Phase 3: Orchestrator, Criteria and Registration (A3)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `AggregatorOrchestrator.cs` (implements `IMessageAggregator<TElement, TAggregate>`; constructor `(IAggregateStore store, IMessageSerializer serializer, IAggregationStrategy<TElement, TAggregate> strategy, AggregatorOptions options, TimeProvider timeProvider, ILogger<...> logger)`), `AggregationCompletion.cs` (`AfterCount`, `WhenSplitComplete`, `WhenStrategyComplete`), `AggregatorOptions.cs` (name, completion, `Timeout`, `ClosedGroupRetention`, sweep interval; `ToString()` free of content), `AggregatorServiceCollectionExtensions.cs`.
2. Flow of `AggregateAsync`: read `SplitInfo.From(context)`; serialize; `AppendAsync` (`Duplicate` returns the current progress as `Pending`; `Closed` returns `group_closed`); evaluate the criteria; when satisfied call `TryCompleteAsync`; only the winner reads the elements again (any append after the transition is refused as `Closed`, so none is lost), replays the strategy and returns `Completed`; the loser returns `Pending`. A strategy exception becomes `strategy_failed`; cancellation propagates; a store `Left` fails the call.
3. Registration (Design Choice 7): `TryAdd` of the in-memory store, scoped orchestrator, options validated at startup; a name conflict throws; `PublicAPI.Unshipped.txt`, manifest, `changelog.d/246-message-aggregator-orchestrator.added.md` through `mechanical-fixer`.
3b. **Only under Design Choice 1 A** the aggregator stores its groups in `ISagaStore`, which only the saga pattern registers (`RegisterSagas`, a provider-specific type with no in-memory default), so the core aggregator cannot register it and the saga pattern is a required module (`AGENTS.md` section 3, ADR-050). A3 then adds a row to the ADR-050 closed list (Message aggregator requires Saga, Source column #246) and **creates** `Aggregation/AggregatorSagaStoreStartupCheck.cs`: a startup error, independent of registration order, naming the missing saga store (the interim pattern of `Recoverability/DelayedRetryStartupCheck.cs`, to migrate into the #2382 validator). Its test goes in `AggregatorRegistrationTests.cs`, so A3 becomes 15 files (the 13 plus the check and `docs/architecture/adr/050-*.md`, written through `docs-writer`). Manifest target for the check: unit 95, guard 0, contract 0, property 0, integration 0 (internal type, exercised only through the registration test).
4. Tests: `AggregatorOrchestratorTests.cs` (each criterion, duplicate, late, out-of-order, strategy exception, store `Left`, cancellation, fake clock), `AggregatorRegistrationTests.cs` (`ValidateOnBuild` and `ValidateScopes`; nothing without the call; conflict throws; a provider store wins in either order), `tests/Encina.GuardTests/Messaging/Aggregation/AggregatorGuardTests.cs` (orchestrator constructor and method, and the extension's null `services`), `tests/Encina.PropertyTests/Messaging/Aggregation/AggregatorOrchestratorPropertyTests.cs` (any arrival order and duplicates yield one `Completed` with every distinct element once), `tests/Encina.IntegrationTests/Messaging/Aggregation/SplitterAggregatorIntegrationTests.cs` (real `AddEncina`, in-memory store: #245 split then aggregate), `tests/Encina.LoadTests/Messaging/Aggregation/AggregatorConcurrencyLoadTests.cs` (parallel appends, exactly one `Completed`, no lost element).
5. Cross-cutting: assert in these tests that span, counters and log events carry no element content, element ids or correlation ids; the integration test validates the completed aggregate when the application sends it ("validate aggregated result"); the key takes `IRequestContext.TenantId` and no tenant tag is emitted until the #2676 helper exists.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: issue #246 plan, phase 3. Phases 1 and 2 merged; #245 SplitInfo available.
TASK: AggregatorOrchestrator, AggregationCompletion, options and registration with unit, guard, property, DI, integration and load tests.
KEY RULES: confirm Design Choices 2 to 7 first; the completion winner re-reads after TryCompleteAsync; never swallow a Left; ValidateOnBuild and ValidateScopes; no scoped service in a singleton.
REFERENCE FILES: src/Encina.Messaging/Sagas/SagaOrchestrator.cs, src/Encina.Messaging/MessagingServiceCollectionExtensions.cs.
```

</details>

---

### Phase 4: Timeout and Purge Processor (A4)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `AggregationTimeoutProcessor.cs` (`BackgroundService`, `PeriodicTimer` from the injected `TimeProvider`, catches per iteration and logs 14357; cancellation ends the loop): each sweep takes `GetExpiredGroupsAsync` and, per group, calls `TryTimeOutAsync` first (conditional update Open to `TimedOut`, so one instance wins without a lock and later appends are `Closed`), then re-reads the elements and dead-letters them (Design Choice 3 A): the message is built with the provider's `IDeadLetterMessageFactory.Create(DeadLetterData)` (serialized partial elements, source pattern `DeadLetterSourcePatterns.Aggregator` (`"Aggregator"`, see task 1b), code `encina.aggregator.timeout`, no content in the error) and stored with `IDeadLetterStore.AddAsync`. A dead-letter `Left` is logged by code and leaves the group `TimedOut` and not yet dead-lettered; `GetExpiredGroupsAsync` also returns such groups, so the next sweep retries only the dead-letter step (a `dead_lettered` flag on the group row, set after success). The processor also purges closed groups past `ClosedGroupRetention`. `IAggregationTimeoutHandler<TElement, TAggregate>` is added only under Design Choice 3 B.
1b. **Modify** `src/Encina.Messaging/DeadLetter/DeadLetterSourcePatterns.cs` (add `public const string Aggregator = "Aggregator";`, same capitalized style as `Outbox` and `Saga`) and `src/Encina.Messaging/DeadLetter/DeadLetterOrchestrator.cs` (add `DeadLetterSourcePatterns.Aggregator` to `SourcePatternsCounted`, so `GetStatisticsAsync` counts timed-out aggregation groups; a one-line change to a static array, no method logic changes). `DeadLetterSourceCapture` is not touched: the processor calls `AddAsync` directly, so no `IntegrateWith*` option is added. Edit `tests/Encina.UnitTests/Messaging/DeadLetter/DeadLetterOrchestratorTests.cs` with a statistics test that a message with source pattern `Aggregator` is counted by `GetStatisticsAsync`. The new constant goes in `PublicAPI.Unshipped.txt` of `Encina.Messaging` (already in A4). Issue #5023 tracks this. **Sequencing:** the #250 plan (Message Filter, PR F3) edits the same two files (adds `Filter` to the same array), so the #246 A4 and #250 F3 implementations must not run in parallel: the second to start rebases on the first and adds its line to the existing array.
2. Registration only through the aggregator options (`UseTimeoutProcessor`, default off, `AGENTS.md` section 1); `PublicAPI.Unshipped.txt`, manifest, `changelog.d/246-aggregation-timeout.added.md` through `mechanical-fixer`.
3. Tests: `AggregationTimeoutProcessorTests.cs` (`FakeTimeProvider`, a failing store keeps the loop alive, dead-letter `Left` is logged and retried, the stored dead letter has source pattern `Aggregator`), `AggregationTimeoutProcessorGuardTests.cs`, and the statistics test of task 1b.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: issue #246 plan, phase 4. Phases 1 to 3 merged.
TASK: the timeout and purge processor and its opt-in registration with tests.
KEY RULES: PeriodicTimer loop catches per iteration, cancellation ends it; TimeProvider; a Left is retried or logged by code, never reported as success; Design Choice 3 answer first.
REFERENCE FILES: src/Encina.Messaging/DeadLetter/DeadLetterCleanupProcessor.cs, src/Encina.Messaging/Scheduling/.
ALSO (issue #5023): add DeadLetterSourcePatterns.Aggregator and count it in DeadLetterOrchestrator.SourcePatternsCounted, with a statistics test; #250 F3 edits the same two files, so sequence the two.
```

</details>

---

### Phase 4b: Aggregation Store Health Check (A5)

<details>
<summary><strong>Tasks</strong></summary>

Matrix row 4 is **Integrate** (maintainer decision). What the check verifies depends on Design Choice 1, which this plan does not decide:

| Design Choice 1 answer | What `AggregateStoreHealthCheck` checks |
|------------------------|------------------------------------------|
| **B) Dedicated `IAggregateStore` (recommended)** | The store answers (`GetExpiredGroupsAsync(nowUtc, batchSize)` with `batchSize` one above the critical threshold, so no new store method and no work in P1-P10) and the number of overdue groups it returns (open groups past `TimeoutAtUtc`, plus `TimedOut` groups not yet dead-lettered: the timeout processor is off or not keeping up) against warning and critical thresholds; a full batch is already at or above critical, so truncation cannot hide a backlog |
| **A) Reuse `ISagaStore`** | The overdue aggregator rows, from `ISagaStore.GetExpiredSagasAsync(batchSize)` with `batchSize = OverdueCriticalThreshold + 1`, which has no saga type filter, so the check filters the returned rows by the registered aggregator names (each strategy name is a saga type under Design Choice 7 A). A full batch is only a lower bound, because other expired sagas can hide aggregator rows: when it is full the check never reports Healthy (Unhealthy if the filtered count reaches critical, otherwise Degraded with `lowerBound` set). No new store method; reachability is also covered by `SagaHealthCheck` |
| **C) In-memory store only** | Nothing external to check: this PR is dropped and the check is not registered; row 4 then becomes Not applicable with the sentence "in-memory state has no dependency to probe" |

1. **Create** `src/Encina.Messaging/Health/AggregateStoreHealthCheck.cs` (`EncinaHealthCheck` subclass named `encina-aggregator`, tags `["database", "messaging"]` as `OutboxHealthCheck` and `InboxHealthCheck`; under B the constructor is `(IAggregateStore store, AggregateStoreHealthCheckOptions? options = null, TimeProvider? timeProvider = null)`; under A it is `(ISagaStore store, IEnumerable<AggregatorSagaType> sagaTypes, AggregateStoreHealthCheckOptions? options = null)`, with `AggregatorSagaType` (a record holding one registered name) in the extra file `Aggregation/AggregatorSagaType.cs`; `ArgumentNullException.ThrowIfNull` on the required parameters; a store `Left` returns `Unhealthy` with only the error code in `data`, as `OutboxHealthCheck.StoreFailure` does; the count is across all tenants (`GetExpiredGroupsAsync` takes no tenant) and `data` holds counts and thresholds only, no `TenantId`, element content, ids or correlation ids; no log lines, so no EventIds are claimed) and `AggregateStoreHealthCheckOptions.cs` (`OverdueWarningThreshold`, `OverdueCriticalThreshold`). Not tagged `ready` by default.
2. **Modify** `AggregatorOptions.cs` (opt-in `UseHealthCheck`, default off, `AGENTS.md` section 1) and `AggregatorServiceCollectionExtensions.cs`: when `UseHealthCheck` is set, `AddEncinaMessageAggregator` does `services.TryAddSingleton(new AggregateStoreHealthCheckOptions())` and `services.TryAddEnumerable(ServiceDescriptor.Scoped<IEncinaHealthCheck, AggregateStoreHealthCheck>())` (the `DeadLetterHealthCheck` precedent in `MessagingServiceCollectionExtensions`; scoped because EF stores are scoped; several aggregators register one check); under A each registration also adds `services.AddSingleton(new AggregatorSagaType(name))`. The application sets the thresholds by registering its own `AggregateStoreHealthCheckOptions` singleton. Also `PublicAPI.Unshipped.txt`, manifest `Encina.Messaging.json`, `changelog.d/246-aggregator-health-check.added.md` through `mechanical-fixer`. **Sequencing:** A4 and A5 both edit `AggregatorOptions.cs` and the extensions, so A5 starts after A4 merges.
3. Tests: `tests/Encina.UnitTests/Messaging/Health/AggregateStoreHealthCheckTests.cs` (healthy, degraded, unhealthy by threshold, store `Left`, fake clock, no content in the result; under A, a full batch of other sagas is never Healthy), `tests/Encina.GuardTests/Messaging/Health/AggregateStoreHealthCheckGuardTests.cs` (null required parameters throw; null `options` and `timeProvider` construct successfully), and the DI test in `AggregatorRegistrationTests.cs` (no check by default; with `UseHealthCheck` and `ValidateOnBuild` plus `ValidateScopes`, one scoped check resolves from two aggregator registrations, and thresholds registered by the application win). Under A the DI test registers the saga pattern through a provider (`UseSagas = true`), never the testing fakes, so the check resolves; without it, the build with `ValidateOnBuild` fails naming `ISagaStore` and a host started without it fails with the A3 startup check (task 3b of Phase 3): the aggregator cannot work without a saga store, so the check is never silently skipped.

File count of A5: 10 under B; 11 under A (the extra `AggregatorSagaType.cs`).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4b</strong></summary>

```text
CONTEXT: issue #246 plan, phase 4b. Phases 1 to 4 merged; Design Choice 1 answered.
TASK: AggregateStoreHealthCheck and its options next to OutboxHealthCheck in src/Encina.Messaging/Health/, opt-in registration, unit, guard and DI tests.
KEY RULES: the check follows the answer to Design Choice 1 (table above); under C do not implement it; errors reported by code only; TimeProvider; no new store method; never Healthy on a full unfiltered batch (A); scoped TryAddEnumerable registration with its DI test; no content or ids in the result.
REFERENCE FILES: src/Encina.Messaging/Health/OutboxHealthCheck.cs, InboxHealthCheck.cs, EncinaHealthCheck.cs.
```

</details>

---

### Phase 5: Provider Implementations (P1 to P10)

<details>
<summary><strong>Tasks</strong></summary>

1. Per provider, one pull request that runs the shared suite from `tests/Encina.TestInfrastructure/Messaging/Aggregation/AggregateStoreContractSuite.cs`: ADO and Dapper (SqlServer, PostgreSQL, MySQL): `Aggregation/AggregatorStoreADO.cs` or `AggregatorStoreDapper.cs`, a new `Scripts/<next free number>_CreateAggregationTables.sql` in the provider's own `Scripts` folder (read on 2026-12-09: `031` for the SqlServer and PostgreSQL packages, whose last script is `030`; `030` for `Encina.ADO.MySQL` and `Encina.Dapper.MySQL`, whose last is `029`; re-check before each PR), the edit of that package's `Scripts/000_CreateAllTables.sql`, the registration edit, `PublicAPI.Unshipped.txt`, manifest, integration test, guard test, changelog = 9 files. EF Core: `AggregatorStoreEF.cs`, two entities, `AggregationGroupConfiguration.cs`, its unit test (the manifest rule `*Configuration.cs` requires one), registration, PublicAPI, manifest, integration, guard, changelog = 11. MongoDB: store, one `AggregationGroupDocument` (elements embedded), registration, PublicAPI, manifest, integration, guard, changelog = 8. Integration tests follow `SagaStore*` placement: `tests/Encina.IntegrationTests/ADO/<Db>/Aggregation/`, `Dapper/<Db>/Aggregation/`, `Infrastructure/EntityFrameworkCore/<Db>/Aggregation/`, `Infrastructure/MongoDB/Stores/`; guard tests under `tests/Encina.GuardTests/` in the same folders as the saga store guard tests.
2. Schema: `AggregationGroups` (`AggregatorName`, `TenantId` not null, `CorrelationId`, `Status` Open, Completed or TimedOut, `CreatedAtUtc`, `LastElementAtUtc`, `TimeoutAtUtc`, `CompletedAtUtc`, `DeadLetteredAtUtc`; unique on name, tenant and correlation) and `AggregationElements` (group key, `ElementId`, `SequenceNumber`, `Payload`, `ReceivedAtUtc`; unique on group and element id). **Serialization of append against completion** (never a plain read of the status): SQL Server, PostgreSQL and MySQL (ADO, Dapper and EF `ExecuteUpdateAsync`) open a transaction whose first statement is `UPDATE AggregationGroups SET LastElementAtUtc = @now WHERE <key> AND Status = Open`, which takes the row lock `TryCompleteAsync` (`UPDATE ... SET Status = Completed WHERE <key> AND Status = Open`, affected rows decide the winner) must wait for; zero affected rows means no group or a closed one (a second query tells them apart; a missing group is inserted, and a unique-key race retries the update once); then the element is inserted, a unique violation becomes `Duplicate`, and the transaction commits. MongoDB has no cross-document lock and the shared fixture runs standalone (no transactions, see `MongoDbFixture`), so the group document embeds its elements: append is `findOneAndUpdate` with filter `Status = Open` and `Elements.ElementId` not equal to the new id (`$push`; an upsert creates the group), completion is `findOneAndUpdate` on `Status = Open`; single-document atomicity gives the same guarantee, and the 16 MB document limit bounds a group (documented in the guide). All calls are asynchronous with the token (`AGENTS.md` section 3).
3. Each class uses the provider's registered `IMessageSerializer`; a database store registration wins over the in-memory default in any order. Integration tests use the shared `[Collection("<Family>-<Database>")]` fixtures with `ClearAllDataAsync` and `[Trait("Category", "Integration")]`. One `changelog.d/246-aggregator-store-<provider>.added.md` per pull request through `mechanical-fixer`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```text
CONTEXT: issue #246 plan, phase 5, one provider per pull request. Phases 1 to 3 merged.
TASK: the aggregator store for the named provider, its schema scripts and registration, and the shared contract suite run against a real database.
KEY RULES: atomic append and conditional completion; explicit column lists; TenantId empty string for none; async with CancellationToken; naming AggregatorStore{ADO|Dapper|EF|MongoDB}; keep every provider's behavior identical.
REFERENCE FILES: src/Encina.ADO.SqlServer/Sagas/SagaStoreADO.cs, src/Encina.EntityFrameworkCore/Sagas/, src/Encina.MongoDB/Sagas/, the 000_CreateAllTables.sql of the provider.
```

</details>

---

### Phase 6: Documentation and Finalization (A15)

<details>
<summary><strong>Tasks</strong></summary>

1. Through `docs-writer`: `docs/features/message-aggregator.md` (criteria, outcome, duplicates and late elements, timeout, provider table, Splitter-Aggregator example), `src/Encina.Messaging/README.md`, `docs/INVENTORY.md`, `ROADMAP.md`.
2. **Create** the justification files of `AGENTS.md` section 9: `tests/Encina.LoadTests/Messaging/Aggregation/AggregatorStoreProviders.md` (provider concurrency is covered by the contract suite; the in-memory load test covers the orchestrator) and `tests/Encina.BenchmarkTests/Messaging/Aggregation/MessageAggregator.md`.
3. `dotnet build --configuration Release` with zero warnings; each flag reaches the per-file targets. ADR: one record of Design Choices 1 and 6 (new stateful pattern) in `docs/architecture/adr/`, through `docs-writer`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 6</strong></summary>

```text
CONTEXT: issue #246 plan, phase 6.
TASK: ask docs-writer for the guide, ADR, README, INVENTORY and ROADMAP lines; add the two justification files; run build and tests; report per-file coverage.
KEY RULES: no hand-typed coverage figures (covref markers).
REFERENCE FILES: docs/features/, .claude/skills/encina-docs/SKILL.md.
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Provision | Use in this feature |
|--------|-----------|---------------------|
| Enterprise Integration Patterns, Aggregator | Stateful filter that collects correlated messages and publishes one when a completeness condition is met | Orchestrator, criteria, timeout |
| `AGENTS.md` sections 3, 5, 6, 9 | ROP, 10-provider rule, cross-cutting check, test types | Store, tests, matrix |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `ISagaStore`, `SagaStoreADO`, `SagaStoreEF`, `SagaStoreMongoDB` | `src/Encina.Messaging/Sagas/` and provider packages | Shape of stores, scripts and registration; not reused as storage (Design Choice 1) |
| `IMessageSerializer` | `src/Encina.Messaging/Serialization/` | Element payloads |
| `IDeadLetterStore` | `src/Encina.Messaging/DeadLetter/` | Timed-out groups |
| `IntegrationPatternActivitySource`, `IntegrationPatternMetrics` | `src/Encina.Messaging/Diagnostics/` (#243) | Spans and counter |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` | `MessagingAggregator` = **14350-14399** (14350-14358 used) | 14000-14299 are claimed by the #124, #126, #243 and #244 plans and 14300-14349 by the #245 plan; searched `EventIdRanges.cs`, the block registry, `docs/plans` and open PR diffs on 2026-12-09, nothing claims 14350 or above |

### Estimated File Count

| PR | New src | Changed src | New tests | Edited tests | Manifest | Other | Files |
|----|---------|-------------|-----------|--------------|----------|-------|-------|
| A1 | 2 | 2 (`EventIdRanges.cs`, Encina PublicAPI) | 1 | 1 | 2 | 1 (registry) | 9 |
| A2 | 7 | 1 (PublicAPI) | 5 (suite, in-memory, outcome, guard, contract) | 0 | 1 | 1 (changelog) | 15 |
| A3 | 4 (5 under A with the startup check) | 1 (PublicAPI) | 6 | 0 | 1 | 1 (changelog; plus ADR-050 under A) | 13 (15 under A) |
| A4 | 1 | 5 (PublicAPI, options, extensions, `DeadLetterSourcePatterns.cs`, `DeadLetterOrchestrator.cs`) | 2 | 1 (`DeadLetterOrchestratorTests.cs`) | 1 | 1 (changelog) | 11 |
| A5 | 2 (`AggregateStoreHealthCheck.cs`, its options; 3 under A with `AggregatorSagaType.cs`) | 3 (PublicAPI, options, extensions) | 2 (unit, guard) | 1 (`AggregatorRegistrationTests.cs`) | 1 | 1 (changelog) | 10 (11 under A) |
| P1-P10 | 1-4 | 2 (registration, PublicAPI) | 2-3 (integration, guard, EF configuration) | 0 | 1 | 1-3 (scripts, changelog) | 8-11 |
| A15 | 0 | 0 | 0 | 0 | 0 | 7 (docs 4, ADR 1, justifications 2) | 7 |

Interfaces are new, so no existing implementer or caller changes; `InMemoryAggregateStore` is the test double (no `Encina.Testing.Fakes` class) and no provider factory is needed because rows are plain records. Per-file coverage targets (provider rows repeat for each provider; precedents: `Sagas/SagaStoreADO.cs` integration 92 guard 10, `Sagas/SagaStoreDapper.cs` integration 72 guard 8, `Sagas/SagaStoreMongoDB.cs` unit 92 guard 12 integration 95):

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `Aggregation/AggregatorOrchestrator.cs` | 95 | 45 | 0 | 70 | 55 | Every outcome unit tested; properties vary order and duplicates; integration runs the real pipeline; contract 0 because the store suite covers the contract of the interface it consumes |
| `Aggregation/AggregationCompletion.cs` | 95 | 40 | 0 | 60 | 0 | Pure criteria, unit and property tested; contract 0 because it is a static factory |
| `Aggregation/InMemoryAggregateStore.cs` | 95 | 40 | 70 | 0 | 0 | Contract suite plus unit; property 0 because the suite already enumerates the state transitions |
| `Aggregation/AggregationTimeoutProcessor.cs` | 90 | 40 | 0 | 0 | 0 | Fake clock unit tests; contract and property 0 because a background loop has no public contract to keep stable and no input space |
| `Health/AggregateStoreHealthCheck.cs` | 95 | 8 | 0 | 0 | 0 | Mocked store drives every threshold and the `Left` path; guard tests reach only the constructor (null checks and the valid null-options case), as the precedents `DeadLetterHealthCheck.cs` (guard 8) and `SagaHealthCheck.cs` (guard 4); contract and property 0 as a health check has no stable public contract beyond `EncinaHealthCheck` and a small input space; integration 0 because the store itself is covered by the P1-P10 suites |
| `Health/AggregateStoreHealthCheckOptions.cs` | 80 | 0 | 0 | 0 | 0 | Thresholds POCO exercised through the health check tests; no argument validation to guard |
| `DeadLetter/DeadLetterOrchestrator.cs` (touched by A4) | 96 | 10 | 0 | 0 | 40 | Existing manifest targets are kept (they never go down); the one-line array change is covered by the new statistics test |
| `DeadLetter/DeadLetterSourcePatterns.cs` (touched by A4) | 0 | 0 | 0 | 0 | 0 | String constant, no executable lines (existing manifest entry) |
| `Aggregation/AggregatorServiceCollectionExtensions.cs` | 90 | 60 | 0 | 0 | 40 | DI tests; guard covers null `services`; contract and property 0 as registration is a fixed sequence of `TryAdd` calls |
| `Aggregation/AggregatorStoreADO.cs` (3) | 0 | 10 | 0 | 0 | 92 | Precedent `SagaStoreADO.cs` (92, 10); the suite runs every query; unit 0 because the SQL needs a real database |
| `Aggregation/AggregatorStoreDapper.cs` (3) | 0 | 8 | 0 | 0 | 80 | Above the `SagaStoreDapper.cs` precedent (72, 8); the suite runs every query; unit 0 as above |
| `Aggregation/AggregatorStoreEF.cs` (3), `AggregationGroupConfiguration.cs` | 0 | 10 | 0 | 0 | 85 | Real `DbContext` suite; guard covers argument checks; the configuration also has a unit test as its manifest rule requires |
| `Aggregation/AggregatorStoreMongoDB.cs` | 0 | 12 | 0 | 0 | 95 | Precedent `SagaStoreMongoDB.cs` (guard 12, integration 95); unit 0 because the atomicity of `findOneAndUpdate` is only observable on a real server, a mocked collection proves nothing |
| Interfaces, records, `AggregatorErrorCodes.cs`, `AggregationOutcome.cs`, `AggregatorOptions.cs` | 0 | 0 | 0 | 0 | 0 | No executable logic (interfaces, constants, records); options are exercised through the orchestrator |
| `Diagnostics/AggregatorLog.cs` | 0 | 0 | 0 | 0 | 0 | Source-generated `[LoggerMessage]` delegates; A1 adds the `*Log.cs` rule entry to `Encina.Messaging.json` as #244 does |
Benchmarks are not required (justification in A15); Load is implemented for the orchestrator in A3.

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
You are implementing issue #246 (Message Aggregator) in pull requests A1 to A5, P1 to P10 and A15, plan docs/plans/message-aggregator-implementation-plan-246.md, after #243 T2 and #245 S2.

PROJECT CONTEXT:
Encina, net11.0, pre-1.0. Edit with Edit/Write only; PublicAPI, manifest, changelog through mechanical-fixer; docs through docs-writer. The store is durable for all 10 database providers; ISagaStore has no atomic read-modify-write and is not reused (Design Choice 1, until the maintainer answers).

IMPLEMENTATION OVERVIEW:
A1 log, metrics and EventIds 14350-14399. A2 contracts and in-memory store with a shared contract suite. A3 orchestrator, criteria, registration. A4 timeout processor. P1-P10 providers. A15 docs.

KEY PATTERNS:
Either<EncinaError, T>; atomic append, conditional completion, the winner re-reads; replay from elements; TimeProvider; PeriodicTimer loop with per-iteration catch; no content, ids or correlation ids in telemetry; TryAdd with conflict rejection; DB store wins over the default in any order; DI tests with ValidateOnBuild and ValidateScopes; shared [Collection] fixtures. Confirm Design Choices 1 to 7 first.

REFERENCE FILES:
src/Encina.Messaging/Sagas/, src/Encina.Messaging/DeadLetter/, src/Encina.Messaging/Diagnostics/, docs/plans/message-splitter-implementation-plan-245.md, docs/plans/message-translator-implementation-plan-243.md.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | Group state is read-modify-write under concurrency; a cache would add stale reads (the issue deferred it to #695-#701 without need) |
| 2 | OpenTelemetry | ✅ Phases 1, 3, 4 | Shared integration span and counter (pattern `aggregator`) plus `encina.aggregator.groups` |
| 3 | Structured Logging | ✅ Phases 1, 3, 4 | EventIds 14350-14358, codes and counts only |
| 4 | Health Checks | ✅ Phase 4b | `AggregateStoreHealthCheck` in `src/Encina.Messaging/Health/` next to `OutboxHealthCheck` and `InboxHealthCheck`; what it checks depends on Design Choice 1 (dedicated store: reachability and overdue groups; saga store: overdue aggregator rows; in-memory only: not implemented, row becomes Not applicable) |
| 5 | Validation | ✅ Phase 6 | The completed aggregate is validated when the application sends it; proved by the integration test |
| 6 | Resilience | ❌ N/A | Store calls use the provider's own retry; the timeout is a data deadline (Design Choices 3 and 4), not a call policy |
| 7 | Distributed Locks | ❌ N/A | Atomic append and conditional completion replace locks; the sweep is safe across instances |
| 8 | Transactions | ✅ Phase 5 | Append is one transaction per provider; completion is one conditional update |
| 9 | Idempotency | ✅ Phases 2, 5 | Unique (group, element id) makes at-least-once delivery safe |
| 10 | Multi-Tenancy | ✅ Phases 2, 5 | `TenantId` is part of the group key and unique index |
| 11 | Module Isolation | ❌ N/A | `IRequestContext` has no module id today; aggregator names already partition groups |
| 12 | Audit Trail | ❌ N/A | Infrastructure state like the outbox; the application audits the handlers that consume the aggregate |

---

## Prerequisites & Dependencies

| Prerequisite | Status | Notes |
|--------------|--------|-------|
| #243 PR T2 (shared diagnostics) | Planned | Required before A1 |
| #245 PR S2 (`SplitInfo`) | Planned | Required for A3 criteria `WhenSplitComplete` |

---

## Next Steps

1. Link this plan from #246 and ask the maintainer to answer Design Choices 1, 3 to 7 when work starts (choice 1 decides the provider work P1-P10).
2. Merge #243 T2 and #245 S2, then implement A1 to A5 and the provider pull requests; re-check the 14350-14399 claim before A1. Do not run A4 in parallel with #250 F3 (both edit `DeadLetterSourcePatterns.cs` and `DeadLetterOrchestrator.cs`), and start A5 after A4.
