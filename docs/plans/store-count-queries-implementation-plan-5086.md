# Implementation Plan: Count Queries for Active Sagas and Pending Scheduled Messages (`GetActiveCountAsync`, `GetPendingCountAsync`)

> **Issue**: [#5086](https://github.com/dlrivada/Encina/issues/5086)
> **Type**: Feature (messaging stores, observability)
> **Related**: #174 (request and messaging metrics; its plan `docs/plans/request-metrics-implementation-plan-174.md`, Design Choice 6, delivers the cached refresher and leaves these two gauges to this issue), #2678 (renames every existing instrument to the ADR-054 rules), #2676 (the one tenant tag helper), #739 (`TenantId` on scheduled messages), #159 (scheduling analytics, its plan also touches the scheduled message store), #187 (dashboards read the gauge names), ADR-054, ADR-018, ADR-062
> **Complexity**: Medium (a small query repeated on 16 stores; the cost is the provider matrix, the interface switch and keeping the gauge off the database path)
> **Estimated Scope**: ~700 lines of production code + ~1,100 lines of tests + 4 documentation files, in eleven code pull requests (M1-M11) and one documentation pull request (D1), each of at most 15 files and 1,500 changed lines

---

## Summary

Add one count query to each of the two messaging stores that have none, on all 10 database providers, and feed the two observable gauges from them:

- `ISagaStore.GetActiveCountAsync(CancellationToken)` counts the sagas in an in-flight status (`Running`, `Compensating`).
- `IScheduledMessageStore.GetPendingCountAsync(int maxRetries, CancellationToken)` counts the scheduled messages that are not processed and still have retries left, the definition of `IOutboxStore.GetPendingCountAsync` (`src/Encina.Messaging/Outbox/IOutboxStore.cs:97`).
- The cached refresher of the #174 plan reads them next to the outbox count, so a gauge callback never calls the database; `encina.saga.active_count` (declared and unfed) starts reporting and `encina.scheduling.pending_count` is created.

### What exists today (read on 2026-12-11, main `149a32876`)

- `ISagaStore` has six members and `IScheduledMessageStore` seven; neither has a count (`src/Encina.Messaging/Sagas/ISagaStore.cs`, `src/Encina.Messaging/Scheduling/IScheduledMessageStore.cs`). `IOutboxStore` has `GetPendingCountAsync`, `GetExhaustedCountAsync` and the exhaustion members (`IOutboxStore.cs:97`), implemented on the eight outbox stores and the fake.
- Each interface has 11 implementers in `src/`: 8 store classes (`SagaStoreADO` x3, `SagaStoreDapper` x3, `SagaStoreEF`, `SagaStoreMongoDB`, and the scheduled equivalents; one EF class serves SqlServer, PostgreSQL and MySQL), the decorator (`InstrumentedSagaStore`, `InstrumentedScheduledMessageStore`, `src/Encina.OpenTelemetry/MessagingStores/`) and the fake (`FakeSagaStore`, `FakeScheduledMessageStore`, `src/Encina.Testing.Fakes/Stores/`); two test classes implement `ISagaStore` (`RecordingSagaStore` in `tests/Encina.IntegrationTests/Infrastructure/Sagas/SagaRunnerOutcomeScenarios.cs:137`, `FailingUpdateStore` in `tests/Encina.UnitTests/Messaging/Sagas/SagaRunnerTests.cs:716`); no test class implements `IScheduledMessageStore`.
- `MessagingStoreMetrics` declares `encina.outbox.pending_count` and `encina.saga.active_count` as observable gauges created only when a `MessagingStoreMetricsCallbacks` exists (`src/Encina.Messaging/Diagnostics/MessagingStoreMetrics.cs:96-107`); `MessagingStoreMetricsInitializer` resolves the callbacks optionally and nothing registers them in production (`src/Encina.OpenTelemetry/MessagingStores/MessagingStoreMetricsInitializer.cs:35`). There is no scheduling gauge.
- `SchedulerOrchestrator.GetPendingCountAsync` already exists (`src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs:424`) but it answers a different question and does it expensively: it loads every due message through `GetDueMessagesAsync(int.MaxValue, ...)` and counts the list.
- The 10 providers define the saga predicate on one status set (`Running`, `Compensating`) in `GetStuckSagasAsync` and `GetExpiredSagasAsync` (for example `SagaStoreADO.cs:166` of SQL Server, `SagaStoreEF.cs:94-95`, and the array `ActiveSagaStatuses` at `SagaStoreMongoDB.cs:15`). The orchestrator moves a saga to the terminal `TimedOut` only from those two statuses (`SagaOrchestrator.cs:518-527`).
- The data is global: neither the saga rows nor the scheduled rows carry a `TenantId` (`ScheduledMessageProcessor.cs:42` says so and #739 tracks the column), and the indexes exist (`IX_SagaStates_Status_LastUpdated` on `Status, LastUpdatedAtUtc`; `IX_ScheduledMessages_ScheduledAt_Processed` on the scheduling columns, in MySQL `ScheduledAtUtc, ProcessedAtUtc, RetryCount`; EF `SagaStateConfiguration.cs:57`, `ScheduledMessageConfiguration.cs:63`), so the plan adds no schema or index change.

### What this plan delivers

- Both count methods on the interfaces and on all 10 providers (16 store implementations, one EF class for three databases), the decorators, the fakes and the two test stubs.
- The orchestrator's `GetPendingCountAsync` delegates to the store count (as `OutboxOrchestrator.GetPendingCountAsync` does, `OutboxOrchestrator.cs:165-166`) when Dilemma D2 keeps its recommendation.
- The refresher of #174 reads three counts per tick, each failing on its own; the callbacks carry a source only for a store that is registered; the new gauge `encina.scheduling.pending_count`.
- Integration tests on real databases for all 10 providers through shared scenario classes, contract tests for the eight store classes, guard tests, a DI test with `ValidateOnBuild` and `ValidateScopes`.

### Delivery order and dependency

This plan depends on the #174 plan: the refresher, the singleton callbacks and the nullable saga source are #174's pull request M5 (`OutboxPendingRefresher`, plan Phase 5). Pull requests M1-M10 (the counts on every store, the interface switch and the tests) do not depend on #174 and can merge first; M11 (gauges and refresher) starts after #174 M5 has merged and reads the merged shape, not the one this plan quotes. The scheduling analytics plan (#159) adds a statistics method on the same four scheduled stores; the two plans touch different methods of the same files, so whichever merges second rebases.

Pull request slices (all sized to the limits of `AGENTS.md` section 11; the interface switch is last among the stores because it breaks every implementer at once, see Design Choice 3):

| PR | Content | Files (approx.) |
|----|---------|-----------------|
| M1 | Shared scenarios plus ADO SqlServer (2 stores, 1 PublicAPI, 2 integration tests) | 8 |
| M2 | ADO PostgreSQL | 5 |
| M3 | ADO MySQL | 5 |
| M4 | Dapper SqlServer | 5 |
| M5 | Dapper PostgreSQL | 5 |
| M6 | Dapper MySQL | 5 |
| M7 | EF Core (2 stores, PublicAPI, 6 integration test files of the three databases, 2 unit test files) | 11 |
| M8 | MongoDB (2 stores, PublicAPI, 2 integration, 1 unit) | 6 |
| M9 | Interface switch: interfaces, orchestrator, fakes, decorators, two test stubs, PublicAPI, unit tests | 14 |
| M10 | Contract tests, guard tests, coverage manifests, load and benchmark justifications | 12 |
| M11 | Gauges, callbacks, refresher extension, DI test (after #174 M5) | 8 |
| D1 | Documentation and changelog | 4 |

---

## Design Choices

<details>
<summary><strong>1. Source of the count (Dilemma D1) — A store count query, not an in-process counter</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) An in-process `UpDownCounter` that the orchestrators increment on start and decrement on a terminal status** | No store change and no 10-provider work; no polling; always fresh in the process | Restarts at zero; never counts a saga recovered from the store; wrong across instances; a wrong gauge is worse than none for an alert on stuck sagas; says nothing about scheduled messages added by another instance |
| **B) A count query on `ISagaStore` and `IScheduledMessageStore`, read by the cached refresher** | Correct after a restart and across instances; one definition shared with the outbox gauge; reuses the #174 refresher | 16 store implementations plus fakes, decorators and tests; a value up to one refresh interval old; one query per interval per host instance |

### Chosen Option: **B — A store count query** (recommended, pending the maintainer)

### Rationale

- A wins for a single-process host that accepts drift and wants no store change; B wins for a multi-instance or restarting host, which is the deployment the library targets (the outbox, inbox and saga stores exist so state survives a restart).
- The #174 plan, Design Choice 6, recommends B and delivered neither gauge; this issue carries the choice over as its own Dilemma and the maintainer decides it when work starts.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Definition of "pending" for scheduled messages (Dilemma D2) — Not processed with retries left, future messages included</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Not processed and `RetryCount < maxRetries`, whenever it is due (the outbox definition, the issue's text)** | One definition for the two gauges and the orchestrator method; no clock in the query; EF and MongoDB already filter on the same two columns; a count of all work the store holds | A message scheduled for next month counts as pending, so an alert on the gauge cannot tell a stuck processor from a long schedule |
| **B) Due now: also `ScheduledAtUtc <= now` and `NextRetryAtUtc` null or past (the `GetDueMessagesAsync` window)** | The gauge is a backlog signal: it rises only when messages are overdue, which is what an alert on a stalled `ScheduledMessageProcessor` needs | Takes a clock into the query (`TimeProvider`, one more parameter and test dimension); differs from the outbox gauge, whose retry-scheduled messages also count while waiting; changes with time without any write |

### Chosen Option: **A — Not processed, retries left** (recommended, pending the maintainer)

### Rationale

- A matches the issue text and `IOutboxStore.GetPendingCountAsync` (not processed and `RetryCount < maxRetries`, due now or scheduled later), so the two pending gauges mean the same thing and a dashboard (#187) can add them.
- B wins when the maintainer wants the scheduling gauge to alert on a stalled processor: that is the backlog use case, and under B the orchestrator keeps its current due-only method. Either way the recurring clause of the SQL due queries (`OR IsRecurring = 1`, for example `ScheduledMessageStoreADO.cs:100` of SQL Server) is not copied, because `RescheduleRecurringMessageAsync` clears `ProcessedAtUtc` on every provider (SQL Server `ScheduledMessageStoreADO.cs:209`, EF `ScheduledMessageStoreEF.cs`), so a recurring message is counted again as soon as it is rescheduled; the only gap is the instant between `MarkAsProcessedAsync` and the reschedule.
- Under A the orchestrator's method delegates to the store (a fixed cost) instead of loading every due row.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Delivery slicing (Dilemma D3) — Concrete methods first, the interface switch last</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Eight provider pull requests add the public methods on the concrete store classes; one later pull request adds the two interface members, the fakes, the decorators and the stubs** | Every pull request is within 15 files and 1,500 lines with no exception label; each provider is reviewed and tested alone on its real database | The methods are unused through the interface until M9 (they are public and covered by integration tests that call the concrete class); the shared scenarios take the count as a delegate until M9 |
| **B) One pull request with the interface members and all 16 implementations, fakes, decorators, stubs and tests** | No intermediate state; one review of the whole contract | About 30 files and over 1,500 lines: it needs the maintainer's `size-exception-approved` label on the issue and on the pull request, and a review of 10 providers at once |

### Chosen Option: **A — Concrete methods first** (recommended, pending the maintainer)

### Rationale

- Adding a member to an interface breaks every implementer at compile time, so the switch must be atomic; the concrete-first slicing keeps that atomic step small (interfaces, fakes, decorators, stubs, orchestrator) and moves the 16 store bodies out of it.
- B wins when the maintainer prefers a single review of the contract and is willing to apply the label; the label is the maintainer's to apply (`AGENTS.md` section 11), so the plan does not assume it.
- The provider methods carry full XML documentation (not `<inheritdoc />`), so they stay valid before and after the switch and M9 does not edit them.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Method contract — Names, signatures, validation and error codes follow the outbox count</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `GetActiveCountAsync(CancellationToken)` and `GetPendingCountAsync(int maxRetries, CancellationToken)` returning `Either<EncinaError, int>`; a negative `maxRetries` throws `ArgumentOutOfRangeException` before any database access; a store failure is `Left` with the codes `saga.get_active_count_failed` and `scheduling.get_pending_count_failed`** | Identical to `IOutboxStore.GetPendingCountAsync` (`IOutboxStore.cs:97`, `OutboxStoreADO.cs:242-263`); the guard and contract tests of the outbox transfer; code names follow `saga.get_stuck_failed` and `scheduling.get_due_failed` | The scheduled store's own `GetDueMessagesAsync` throws the base `ArgumentException` for a negative `maxRetries` (a different exception type) |
| **B) Return `long` or `Option<int>`; clamp a negative `maxRetries` to zero** | A `long` avoids narrowing a MongoDB or PostgreSQL `bigint` count | Breaks the pairing with the outbox count and the refresher's `Func<long>`; silently changes a bad argument |

### Chosen Option: **A — Mirror `IOutboxStore.GetPendingCountAsync`**

### Rationale

- `ArgumentOutOfRangeException` derives from `ArgumentException`, so a caller that catches the base type used by `GetDueMessagesAsync` still works.
- `bigint` counts (PostgreSQL, MySQL through Dapper, MongoDB) are narrowed with `checked((int)n)`, as `OutboxStoreMongoDB.cs:201-213` does; a table with more than two billion rows is not a case the gauge must serve.
- The Left is a store failure created by `EitherHelpers.TryAsync`; the plan creates no new `EncinaError`, so no ADR-062 `ErrorCategory` is assigned here.

**Class:** Trivial
**Settled by:** `IOutboxStore.GetPendingCountAsync` (`src/Encina.Messaging/Outbox/IOutboxStore.cs:97`) and its eight implementations; the issue's own Alternatives Considered item 2 (method names follow it); `AGENTS.md` section 3 (ROP, `Either` on store methods)

</details>

<details>
<summary><strong>5. Meaning of "active" sagas — `Running` and `Compensating`, by status and not by `CompletedAtUtc`</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Status` is `Running` or `Compensating`** | The set every provider already uses for `GetStuckSagasAsync` and `GetExpiredSagasAsync`; `TimedOut` is terminal (`SagaOrchestrator.cs:518-527` moves a saga there only from these two statuses and nothing leaves it); an indexed predicate (`IX_SagaStates_Status_LastUpdated`) | A hand-written saga with a custom status string is not counted |
| **B) `CompletedAtUtc` is null** | One column, no status list | Counts a `TimedOut` saga forever (it never sets `CompletedAtUtc`, `SagaOrchestrator.cs:527-529`); this is the MongoDB stuck-saga predicate (`SagaStoreMongoDB.cs:139-141`), which differs from the SQL stores |

### Chosen Option: **A — The two in-flight statuses**

### Rationale

- The status set lives in one place per provider already (`ActiveSagaStatuses` in MongoDB, the `@Running OR @Compensating` pair in ADO and Dapper, the lambda in EF), so the count reuses it.
- B would make MongoDB report a different number from the SQL providers for the same saga history; the divergence in `GetStuckSagasAsync` is recorded as a separate follow-up (`artifacts/issues/mongodb-stuck-sagas-use-completedat-predicate.md`), not fixed here.

**Class:** Trivial
**Settled by:** the active-status filter of `GetExpiredSagasAsync` on every provider (`SagaStoreADO.cs:207`, `SagaStoreEF.cs:115-116`, `SagaStoreMongoDB.cs:15,164-165`); the issue's text ("statuses `Running` and `Compensating` of `SagaStatus`")

</details>

<details>
<summary><strong>6. Multi-tenancy — The counts are global, with no tenant filter or tag</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A global count per host instance, with no tenant tag** | The only possible count today: neither table has a `TenantId`; no cardinality added to the gauge | A multi-tenant deployment sees one number for all tenants |
| **B) A count per tenant with a tenant tag on the gauges** | Per-tenant dashboards | Needs a `TenantId` column on the saga and scheduled rows (#739 tracks the scheduled one) and the one helper of #2676; an unbounded tag set on a gauge that is polled every interval |

### Chosen Option: **A — Global counts**

### Rationale

- The stores cannot filter by tenant, so B is not implementable here; when #739 and #2676 land, the tag goes through their helper as one added call.
- The saga and scheduled message stores are not scoped by `ITenantContext` anywhere today (`ScheduledMessageProcessor.cs:42`), so a global count matches what the processors see.

**Class:** Settled
**Settled by:** ADR-054 D4 (the tenant tag is emitted only when multi-tenancy is on and through one helper, #2676); `src/Encina.Messaging/Scheduling/ScheduledMessageProcessor.cs:42` (the scheduled message carries no `TenantId`, #739)

</details>

<details>
<summary><strong>7. Which gauges exist — A source only for a registered store, decided on the built container</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The callbacks object carries a source only when the store is registered; the decision uses `IServiceProviderIsService` on the built provider, so registration order does not matter** | A host without sagas or scheduling gets no always-zero series; the precedent `DelayedRetryStartupCheck` asks the built container for the same reason; pay-for-what-you-use | The callbacks singleton is built by a factory at first resolution, not at registration |
| **B) Always create all three gauges and report zero for an absent store** | One code path | An always-zero series that looks like "no sagas" when the pattern is off; the #174 plan removes exactly this for the saga gauge (its task 3) |

### Chosen Option: **A — A source for each registered store**

### Rationale

- `AGENTS.md` section 1 makes every feature opt-in and section 3 requires registration completeness independent of order, proven by a DI test with `ValidateOnBuild` and `ValidateScopes` (Phase 6 task 4).
- The refresher skips an unregistered source silently (one `Debug` log at start, not a failure each tick).

**Class:** Trivial
**Settled by:** `src/Encina.Messaging/Recoverability/DelayedRetryStartupCheck.cs:18,33` (asks `IServiceProviderIsService`); `AGENTS.md` sections 1 and 3 (opt-in; registration completeness); #174 plan Phase 5 task 3 (the saga gauge only when a saga source exists)

</details>

### Register of defaults and semantics

| Id | Choice | Class | Settled by |
|----|--------|-------|------------|
| C1 | The new gauge is `encina.scheduling.pending_count`, an observable gauge with unit `{message}` (braced singular, as #174 C1 sets for new instruments); the existing `encina.saga.active_count` keeps its name and unit `{sagas}` until #2678 renames the existing ones | Trivial | ADR-054 settled point 4; #174 plan register C1; the issue's Observability Details (names per #2678) |
| C2 | The refresher is the #174 `OutboxPendingRefresher` extended, not a second loop: one `PeriodicTimer` tick runs three isolated reads (outbox, saga, scheduling), each in its own try block, so a failing source never blocks the others | Trivial | #174 plan register C6 (scope per tick, interval `MessagingMetricsRefreshInterval`); `AGENTS.md` section 3 (a timer loop catches per iteration and logs) |
| C3 | `maxRetries` for the scheduled count is `SchedulingOptions.MaxRetries` (`SchedulingOptions.cs:28`, default 3), the value `SchedulerOrchestrator` uses for `GetDueMessagesAsync` | Trivial | `src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs:424-430` |
| C4 | A `Left` from a count keeps the last cached value, logs the error code only and never reports success; no retry because the next tick is the retry | Settled | `AGENTS.md` section 3 (background loops catch per iteration; a timer with no operation to retry logs and keeps running; `EncinaError.Message` never reaches logs) |
| C5 | No new `[LoggerMessage]` and no new EventId range: the refresher's three messages of #174 (events 7010-7012 of `EventIdRanges.OpenTelemetry`) gain a constant `source` argument (`outbox`, `saga`, `scheduling`); #4007 OP-1 moves the whole range later | Trivial | ADR-021 (a range is registered before use; none is needed); #174 plan Phase 5 task 1 |
| C6 | Each store method runs on the store's own enlisted connection and transaction (`DbLease.Enlisted(_connection, _transactionAccessor)` in ADO and Dapper, `Session` in MongoDB, the shared `DbContext` in EF), as every sibling method does | Trivial | `OutboxStoreADO.cs:250-258`, `OutboxStoreMongoDB.cs:210` |
| C7 | The ADO saga and scheduled stores gain a private `ExecuteScalarAsync` helper (a `SqlCommand`, `NpgsqlCommand` or `MySqlCommand` fast path, `Task.Run` for other `IDbCommand`s), the code of `OutboxStoreADO.cs:425-431` per provider | Trivial | `OutboxStoreADO.cs:425-431` (and the PostgreSQL and MySQL twins) |
| C8 | The decorators pass the counts straight to the inner store with no span, as `InstrumentedOutboxStore.GetPendingCountAsync` does: the refresher calls them every interval and a span per call would add noise to traces | Trivial | `src/Encina.OpenTelemetry/MessagingStores/InstrumentedOutboxStore.cs:108-109` |
| C9 | The fakes count under their lock: `FakeSagaStore` counts `Running` and `Compensating` (its stuck and expired queries test `Running` only, a fake simplification the count does not copy), `FakeScheduledMessageStore` counts `!IsProcessed && !IsCancelled && !IsDeadLettered(maxRetries)` | Trivial | `FakeScheduledMessageStore.cs:117-133` (the same three conditions); `FakeOutboxStore.GetPendingCountAsync` (`FakeOutboxStore.cs:185`) |
| C10 | Load and benchmark tests are not implemented: a read-only query that runs once per interval per instance; each skip is a `.md` justification | Settled | `AGENTS.md` section 9 (justification files for load and benchmark tests of thin or non-concurrent code) |

---

## Implementation Phases

### Phase 1: Shared Scenarios and the ADO.NET Providers (pull requests M1-M3)

<details>
<summary>Tasks</summary>

1. **Create** `tests/Encina.IntegrationTests/Infrastructure/Sagas/SagaCountScenarios.cs` and `tests/Encina.IntegrationTests/Messaging/Scheduling/ScheduledCountScenarios.cs` (`internal static class`, the shape of `OutboxRetryScenarios`, `tests/Encina.IntegrationTests/Messaging/Outbox/OutboxRetryScenarios.cs:107`). They take the store for setup and the count as a delegate (`Func<CancellationToken, Task<Either<EncinaError, int>>>`) plus an optional `Func<Task>? flush` for EF Core (as `SagaRunnerOutcomeScenarios`), because the interface member does not exist until M9:
   - `SagaCountScenarios.CountsOnlyInFlightSagasAsync(ISagaStore store, Func<CancellationToken, Task<Either<EncinaError, int>>> count, Func<Task>? flush)`: empty store is `Right(0)`; one `Running` and one `Compensating` saga count 2; `Completed`, `Compensated`, `Failed` and `TimedOut` sagas add nothing; updating a `Running` saga to `Completed` lowers the count by one.
   - `ScheduledCountScenarios.CountsNotProcessedWithRetriesLeftAsync(IScheduledMessageStore store, Func<int, CancellationToken, Task<Either<EncinaError, int>>> count, Func<Task>? flush)`: a message due now and one scheduled next month both count; a processed message and a cancelled (deleted) one do not; a message failed `maxRetries` times does not count (`MarkAsFailedAsync` with a retry date), one failed `maxRetries - 1` times still does; a recurring message counts again after `RescheduleRecurringMessageAsync`.
2. **Modify** `src/Encina.ADO.SqlServer/Sagas/SagaStoreADO.cs`: add `public async Task<Either<EncinaError, int>> GetActiveCountAsync(CancellationToken cancellationToken = default)` with `EitherHelpers.TryAsync(..., "saga.get_active_count_failed")`, the SQL ``SELECT COUNT(*) FROM {_tableName} WHERE (Status = @Running OR Status = @Compensating)`` (the pair of parameters of `GetStuckSagasAsync`, line 166), `DbLease.Enlisted(_connection, _transactionAccessor)`, `lease.EnsureOpenAsync(cancellationToken)` and `Convert.ToInt32(await ExecuteScalarAsync(command, cancellationToken), CultureInfo.InvariantCulture)`; add the private `ExecuteScalarAsync` helper (`SqlCommand` fast path). Full XML documentation (summary, returns, no `<inheritdoc />`).
3. **Modify** `src/Encina.ADO.SqlServer/Scheduling/ScheduledMessageStoreADO.cs`: add `GetPendingCountAsync(int maxRetries, CancellationToken cancellationToken = default)`; `ArgumentOutOfRangeException.ThrowIfNegative(maxRetries)` first, then `TryAsync(..., "scheduling.get_pending_count_failed")` with ``SELECT COUNT(*) FROM {_tableName} WHERE ProcessedAtUtc IS NULL AND RetryCount < @MaxRetries`` (the text of `OutboxStoreADO.cs:250-254`); add the `ExecuteScalarAsync` helper.
4. **Modify** the SQL Server ADO `PublicAPI.Unshipped.txt` (two lines, through `mechanical-fixer`) and add the integration tests: `tests/Encina.IntegrationTests/ADO/SqlServer/Sagas/SagaStoreADOTests.cs` and `.../Scheduling/ScheduledMessageStoreADOTests.cs` each get one `[Fact]` calling the scenario with `ct => _store.GetActiveCountAsync(ct)` (the class already carries `[Collection("ADO-SqlServer")]`, `ClearAllDataAsync` in `InitializeAsync`).
5. **M2** repeats tasks 2-4 for `src/Encina.ADO.PostgreSQL/` (lower-case identifiers `status`, `processedatutc`, `retrycount`, the style of `Encina.ADO.PostgreSQL/Outbox/OutboxStoreADO.cs`; `NpgsqlCommand` fast path; `Collection("ADO-PostgreSQL")`) and **M3** for `src/Encina.ADO.MySQL/` (`MySqlCommand`, `Collection("ADO-MySQL")`). `COUNT(*)` is `bigint` on MySQL and PostgreSQL: `Convert.ToInt32` is what the outbox stores already do.
6. Changelog fragment `changelog.d/5086-store-count-queries.added.md` is written once, in M11 (the user-visible change is the gauge), through `mechanical-fixer`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT:
Issue #5086, plan docs/plans/store-count-queries-implementation-plan-5086.md, Phase 1 (pull requests M1, M2, M3: one per ADO package, shared scenarios in M1).
ISagaStore and IScheduledMessageStore have no count. This phase adds public methods on the concrete ADO stores only; the interfaces are not touched (Phase 4).

TASK:
1. M1: create SagaCountScenarios and ScheduledCountScenarios (tests/Encina.IntegrationTests, shape of OutboxRetryScenarios); the count is passed as a delegate.
2. Add GetActiveCountAsync (SagaStoreADO) and GetPendingCountAsync(int maxRetries, CancellationToken) (ScheduledMessageStoreADO) for the package, with a private ExecuteScalarAsync helper, the SQL of the plan, error codes saga.get_active_count_failed and scheduling.get_pending_count_failed, negative maxRetries throws ArgumentOutOfRangeException before TryAsync.
3. Add one scenario [Fact] per store to the existing provider integration test classes; add the PublicAPI.Unshipped.txt lines through mechanical-fixer.
4. Run the integration tests of the package against the Docker fixture and report per-file integration coverage against the manifest targets.

KEY RULES:
- Async with CancellationToken, DbLease.Enlisted and EnsureOpenAsync; never a synchronous overload (AGENTS.md section 3).
- Parameterized SQL only; the table name goes through SqlIdentifierValidator already in the constructor.
- Use [Collection("ADO-<Db>")] fixtures, ClearAllDataAsync in InitializeAsync; Shouldly through Encina.Testing.Shouldly.
- Edit files only with the Edit/Write tools; XML documentation on every new public member.

REFERENCE FILES:
- src/Encina.ADO.SqlServer/Outbox/OutboxStoreADO.cs (lines 242-263 and the ExecuteScalarAsync helper at 425)
- src/Encina.ADO.SqlServer/Sagas/SagaStoreADO.cs (GetStuckSagasAsync, line 155-190), src/Encina.ADO.SqlServer/Scheduling/ScheduledMessageStoreADO.cs
- tests/Encina.IntegrationTests/Messaging/Outbox/OutboxRetryScenarios.cs, tests/Encina.IntegrationTests/Infrastructure/Sagas/SagaRunnerOutcomeScenarios.cs
```

</details>

### Phase 2: The Dapper Providers (pull requests M4-M6)

<details>
<summary>Tasks</summary>

1. **M4** `src/Encina.Dapper.SqlServer/Sagas/SagaStoreDapper.cs`: `GetActiveCountAsync` with `lease.Connection.ExecuteScalarAsync<int>(new CommandDefinition(sql, new { Running = SagaStatus.Running, Compensating = SagaStatus.Compensating }, lease.Transaction, cancellationToken: cancellationToken))` inside `DbLease.Enlisted(...)`, error code `saga.get_active_count_failed`; the SQL ``SELECT COUNT(*) FROM {_tableName} WHERE (Status = @Running OR Status = @Compensating)``.
2. **M4** `src/Encina.Dapper.SqlServer/Scheduling/ScheduledMessageStoreDapper.cs`: `GetPendingCountAsync(int maxRetries, CancellationToken)` as in `OutboxStoreDapper.cs:199-215` (SQL Server returns `int`).
3. **M5** PostgreSQL (lower-case columns, `ExecuteScalarAsync<long>` narrowed with `checked((int)n)`; the outbox twin casts with `(int)`, `OutboxStoreDapper.cs:195-210`) and **M6** MySQL (`ExecuteScalarAsync<long>`, int cast as `Encina.Dapper.MySQL/Outbox/OutboxStoreDapper.cs:200`).
4. Per PR: the PublicAPI lines, and the scenario `[Fact]` in `tests/Encina.IntegrationTests/Dapper/<Db>/Sagas/SagaStoreDapperTests.cs` and `.../Scheduling/ScheduledMessageStoreDapperTests.cs` (`[Collection("Dapper-<Db>")]`).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT:
Issue #5086, plan docs/plans/store-count-queries-implementation-plan-5086.md, Phase 2 (M4 Dapper.SqlServer, M5 Dapper.PostgreSQL, M6 Dapper.MySQL; one package per pull request). Phase 1 merged: SagaCountScenarios and ScheduledCountScenarios exist.

TASK:
1. Add GetActiveCountAsync to SagaStoreDapper and GetPendingCountAsync(int maxRetries, CancellationToken) to ScheduledMessageStoreDapper of the package, with the same SQL and error codes as Phase 1, through Dapper ExecuteScalarAsync on the lease connection and transaction.
2. PostgreSQL and MySQL return bigint: narrow with checked((int)n). PostgreSQL identifiers are lower case.
3. Add the scenario [Fact] to the existing integration classes of the package and the PublicAPI.Unshipped.txt lines through mechanical-fixer.
4. Run the package integration tests against Docker and report the per-file integration coverage.

KEY RULES:
- CommandDefinition with the CancellationToken on every Dapper call; negative maxRetries throws ArgumentOutOfRangeException before TryAsync.
- [Collection("Dapper-<Db>")] shared fixtures; no per-class container.
- XML documentation on each new public member; no [Obsolete], no compatibility layer.

REFERENCE FILES:
- src/Encina.Dapper.PostgreSQL/Outbox/OutboxStoreDapper.cs (lines 195-215), src/Encina.Dapper.SqlServer/Outbox/OutboxStoreDapper.cs (199)
- src/Encina.Dapper.SqlServer/Sagas/SagaStoreDapper.cs, src/Encina.Dapper.SqlServer/Scheduling/ScheduledMessageStoreDapper.cs
- tests/Encina.IntegrationTests/Dapper/SqlServer/Sagas/SagaStoreDapperTests.cs
```

</details>

### Phase 3: EF Core and MongoDB Providers (pull requests M7-M8)

<details>
<summary>Tasks</summary>

1. **M7** `src/Encina.EntityFrameworkCore/Sagas/SagaStoreEF.cs`: `GetActiveCountAsync` as `TryAsync(async () => await _dbContext.Set<SagaState>().CountAsync(s => s.Status == SagaStatus.Running || s.Status == SagaStatus.Compensating, cancellationToken), "saga.get_active_count_failed")` (the shape of `OutboxStoreEF.cs:149-158`; `SagaState` is the entity of `SagaStoreEF.cs:39`).
2. **M7** `src/Encina.EntityFrameworkCore/Scheduling/ScheduledMessageStoreEF.cs`: `GetPendingCountAsync(int maxRetries, CancellationToken)` with `CountAsync(m => m.ProcessedAtUtc == null && m.RetryCount < maxRetries, ...)`. EF reads the context's tracked database state: a count after `AddAsync` needs `SaveChangesAsync` first, which the scenarios do through their `flush` delegate.
3. **M7** tests: the scenario `[Fact]` in the six EF integration files (`tests/Encina.IntegrationTests/Infrastructure/EntityFrameworkCore/{SqlServer,PostgreSQL,MySQL}/Sagas/SagaStoreEF*Tests.cs` and `.../Scheduling/ScheduledMessageStoreEF*Tests.cs`), and unit tests with the in-memory provider in `tests/Encina.UnitTests/EntityFrameworkCore/Sagas/SagaStoreEFTests.cs` and `.../Scheduling/ScheduledMessageStoreEFTests.cs` (the files already use `UseInMemoryDatabase`).
4. **M8** `src/Encina.MongoDB/Sagas/SagaStoreMongoDB.cs`: `GetActiveCountAsync` with `Builders<SagaState>.Filter.In(s => s.Status, ActiveSagaStatuses)` (the array at line 15) and `_collection.CountInSessionAsync(Session, filter, cancellationToken)` narrowed with `checked((int)count)`; `src/Encina.MongoDB/Scheduling/ScheduledMessageStoreMongoDB.cs`: `GetPendingCountAsync` with `Filter.And(Eq(m => m.ProcessedAtUtc, null), Lt(m => m.RetryCount, maxRetries))` (the filter of `OutboxStoreMongoDB.cs:207-209`).
5. **M8** tests: the scenario `[Fact]` in `tests/Encina.IntegrationTests/Infrastructure/MongoDB/Stores/SagaStoreMongoDBIntegrationTests.cs` and `.../ScheduledMessageStoreMongoDBIntegrationTests.cs`; a unit test in `tests/Encina.UnitTests/MongoDB/Transactions/MessagingStoresSessionTests.cs` that the count runs inside the ambient session (as the existing tests of that file do for the other methods).
6. PublicAPI lines for `Encina.EntityFrameworkCore` and `Encina.MongoDB` through `mechanical-fixer`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT:
Issue #5086, plan docs/plans/store-count-queries-implementation-plan-5086.md, Phase 3 (M7 EF Core for SqlServer, PostgreSQL and MySQL through the one store class; M8 MongoDB). Phases 1-2 merged.

TASK:
1. EF Core: GetActiveCountAsync on SagaStoreEF and GetPendingCountAsync(int maxRetries, CancellationToken) on ScheduledMessageStoreEF with CountAsync and the predicates of the plan; error codes as in Phase 1.
2. MongoDB: the same two methods with Builders filters and CountInSessionAsync, narrowing with checked((int)count).
3. Scenario [Fact]s in the six EF integration files and the two Mongo integration files; EF and Mongo unit tests as listed in the plan; PublicAPI lines through mechanical-fixer.
4. Run the EF integration tests for the three databases and the Mongo ones on Docker; report per-file coverage per flag.

KEY RULES:
- EF: the scenarios flush with SaveChangesAsync before counting; never SaveChanges inside the store method.
- Mongo: honor the ambient IClientSessionHandle through the Session property; never a count outside it.
- Negative maxRetries throws ArgumentOutOfRangeException before TryAsync. Shared [Collection] fixtures (EFCore-<Db>, MongoDB).

REFERENCE FILES:
- src/Encina.EntityFrameworkCore/Outbox/OutboxStoreEF.cs (149-158), src/Encina.EntityFrameworkCore/Sagas/SagaStoreEF.cs, src/Encina.EntityFrameworkCore/Scheduling/ScheduledMessageStoreEF.cs
- src/Encina.MongoDB/Outbox/OutboxStoreMongoDB.cs (201-213), src/Encina.MongoDB/Sagas/SagaStoreMongoDB.cs (15, 160-180)
- tests/Encina.UnitTests/MongoDB/Transactions/MessagingStoresSessionTests.cs
```

</details>

### Phase 4: The Interface Switch — Abstractions, Fakes, Decorators and Orchestrator (pull request M9)

<details>
<summary>Tasks</summary>

1. **Modify** `src/Encina.Messaging/Sagas/ISagaStore.cs`: add `Task<Either<EncinaError, int>> GetActiveCountAsync(CancellationToken cancellationToken = default);` documented as "Counts the sagas whose status is `Running` or `Compensating`" with `<returns>Right(count) on success; Left(error) on infrastructure failure.</returns>`.
2. **Modify** `src/Encina.Messaging/Scheduling/IScheduledMessageStore.cs`: add `Task<Either<EncinaError, int>> GetPendingCountAsync(int maxRetries, CancellationToken cancellationToken = default);` documented as in `IOutboxStore.cs:86-100` (not processed and `RetryCount < maxRetries`, due now or later) with `<exception cref="ArgumentOutOfRangeException">`.
3. **Modify** `src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs:424`: `GetPendingCountAsync(CancellationToken)` becomes `=> _store.GetPendingCountAsync(_options.MaxRetries, cancellationToken)` (when D2 keeps option A; under option B the method stays and this task is dropped), and the existing test at `tests/Encina.UnitTests/Messaging/Scheduling/SchedulerOrchestratorTests.cs:852` asserts the delegation.
4. **Modify** `src/Encina.Testing.Fakes/Stores/FakeSagaStore.cs` and `FakeScheduledMessageStore.cs` (counts under `_lock`, register row C9), and the decorators `src/Encina.OpenTelemetry/MessagingStores/InstrumentedSagaStore.cs` and `InstrumentedScheduledMessageStore.cs` (pass-through, register row C8).
5. **Modify** the two test stubs: `RecordingSagaStore` (`tests/Encina.IntegrationTests/Infrastructure/Sagas/SagaRunnerOutcomeScenarios.cs:137`, forwards to `inner`) and `FailingUpdateStore` (`tests/Encina.UnitTests/Messaging/Sagas/SagaRunnerTests.cs:716`, returns `Right(0)`); switch the scenario `[Fact]`s of M1-M8 to nothing (they keep calling the concrete method, which now also satisfies the interface).
6. PublicAPI: `src/Encina.Messaging/PublicAPI.Unshipped.txt` (two interface members) and `src/Encina.Testing.Fakes/PublicAPI.Unshipped.txt` (two fake methods), through `mechanical-fixer`.
7. Unit tests (new, in the existing files): `tests/Encina.UnitTests/Testing/Fakes/` fake tests for both counts (statuses, processed, cancelled, exhausted), `tests/Encina.UnitTests/OpenTelemetry/MessagingStores/InstrumentedSagaStoreTests.cs` and `InstrumentedScheduledMessageStoreTests.cs` (the count reaches the inner store and returns its result unchanged, a `Left` passes through).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT:
Issue #5086, plan docs/plans/store-count-queries-implementation-plan-5086.md, Phase 4 (pull request M9). Phases 1-3 merged: all eight store classes already have the two public methods; adding the members to the interfaces now compiles only once every other implementer has them.

TASK:
1. Add GetActiveCountAsync to ISagaStore and GetPendingCountAsync(int maxRetries, CancellationToken) to IScheduledMessageStore with full XML documentation.
2. Implement them on FakeSagaStore, FakeScheduledMessageStore, InstrumentedSagaStore, InstrumentedScheduledMessageStore and the two test stubs (RecordingSagaStore, FailingUpdateStore).
3. Make SchedulerOrchestrator.GetPendingCountAsync delegate to the store (Design Choice 2, option A) and update its unit test.
4. Add the unit tests listed in the plan; PublicAPI lines through mechanical-fixer; run dotnet build for Encina.slnx with zero warnings.

KEY RULES:
- Pre-1.0: no default interface implementation and no compatibility alias; every implementer gets a real implementation.
- Fakes: thread-safe under the existing lock; the decorators add no span (register row C8).
- A test never swallows an exception; Shouldly through Encina.Testing.Shouldly.

REFERENCE FILES:
- src/Encina.Messaging/Outbox/IOutboxStore.cs (86-100), src/Encina.Messaging/Outbox/OutboxOrchestrator.cs (165-166)
- src/Encina.Testing.Fakes/Stores/FakeOutboxStore.cs (185), src/Encina.OpenTelemetry/MessagingStores/InstrumentedOutboxStore.cs (108-109)
- tests/Encina.UnitTests/Messaging/Sagas/SagaRunnerTests.cs (716), tests/Encina.IntegrationTests/Infrastructure/Sagas/SagaRunnerOutcomeScenarios.cs (137)
```

</details>

### Phase 5: Contract, Guard and Registration Tests (pull request M10)

<details>
<summary>Tasks</summary>

1. **Create** `tests/Encina.ContractTests/Messaging/Sagas/SagaStoreCountContract.cs` and `tests/Encina.ContractTests/Messaging/Scheduling/ScheduledMessageStoreCountContract.cs` (abstract, the shape of `tests/Encina.ContractTests/Messaging/Outbox/OutboxStoreContract.cs:13`, one `Left` error-code check per method with a faulting backend) and the implementations `...ContractImplementations.cs` for the eight store classes (EF Core once, as `OutboxStoreContractImplementations.cs` notes). The faulting `DbConnection` double of `OutboxStoreContractImplementations.cs:163` is `internal` in the same assembly: move it to a shared file `tests/Encina.ContractTests/Messaging/FaultingDbConnection.cs` instead of copying it.
2. **Create** `tests/Encina.GuardTests/Messaging/Scheduling/ScheduledMessageStoreCountGuardTests.cs` (the shape of `OutboxStoreExhaustionGuardTests.cs`: a theory over the nine stores, the eight classes and the fake, asserting that a negative `maxRetries` throws `ArgumentOutOfRangeException` with `ParamName` `maxRetries` before any database access). `GetActiveCountAsync` has no argument that is checked (the token is not validated), so it gets no guard test; the decorators and `SchedulerOrchestrator` get one in their existing guard files only if their signature gains a validated argument (it does not).
3. **Modify** the coverage manifests (through `mechanical-fixer`, decided lines below): `.github/coverage-manifest/Encina.Messaging.json`, `Encina.Testing.Fakes.json`, `Encina.OpenTelemetry.json`; the per-file targets of the provider stores are raised by the measured amount only where the new method moves them, never lowered (the `target-ratchet` job).
4. **Create** the justification files `tests/Encina.LoadTests/Messaging/StoreCounts/StoreCounts.md` and `tests/Encina.BenchmarkTests/Messaging/StoreCounts/StoreCounts.md` with the sections of `AGENTS.md` section 9 (status, numbered reasons: read-only query, one execution per interval per instance, covered by integration tests).
5. Property tests: none (a count has no complex logic); the issue's matrix says "No".

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```text
CONTEXT:
Issue #5086, plan docs/plans/store-count-queries-implementation-plan-5086.md, Phase 5 (pull request M10). Phase 4 merged: both interfaces carry the count members.

TASK:
1. Create the two abstract count contracts and their eight-store implementations; share the faulting DbConnection double instead of copying it.
2. Create the guard theory for GetPendingCountAsync(-1) over the nine stores.
3. Create the load and benchmark justification .md files.
4. Update the three coverage manifests through mechanical-fixer with per-file targets and one-sentence justifications (never lower an existing target); run coverage-report.cs -- --check-justifications.

KEY RULES:
- Contract tests instantiate the real store classes (no reflection-only tests); guard tests assert ParamName.
- Per-flag coverage is independent: report unit, guard, contract and integration per touched file against the manifest.
- Justification .md files only for load and benchmark; never for unit, guard, contract or integration tests of a database feature.

REFERENCE FILES:
- tests/Encina.ContractTests/Messaging/Outbox/OutboxStoreContract.cs, OutboxStoreContractImplementations.cs
- tests/Encina.GuardTests/Messaging/Outbox/OutboxStoreExhaustionGuardTests.cs
- .github/coverage-manifest/Encina.Messaging.json (Scheduling/SchedulerOrchestrator.cs entry), docs/testing/coverage-measurement-methodology.md
```

</details>

### Phase 6: Gauges, Callbacks and the Refresher (pull request M11)

<details>
<summary>Tasks</summary>

Prerequisite: #174 M5 is merged. Read the merged `OutboxPendingRefresher`, `MessagingStoreMetricsCallbacks` and `ServiceCollectionExtensions` first; the signatures below are the #174 plan's and adapt to what merged.

1. **Modify** `src/Encina.Messaging/Diagnostics/MessagingStoreMetrics.cs`: `MessagingStoreMetricsCallbacks` gains a nullable `Func<long>? getPendingScheduledCount` (after the nullable saga source of #174 task 3) and `GetPendingScheduledCount()`; the constructor of `MessagingStoreMetrics` creates `encina.scheduling.pending_count` (`Meter.CreateObservableGauge`, unit `{message}`, description "Current number of pending scheduled messages.") only when that source is not null (register row C1); the saga gauge keeps its #174 condition.
2. **Modify** the refresher `src/Encina.OpenTelemetry/MessagingStores/OutboxPendingRefresher.cs`: each tick, in the scope it already creates, runs three isolated reads: outbox `GetPendingCountAsync(OutboxOptions.MaxRetries)`, saga `GetActiveCountAsync()` when `ISagaStore` is registered, scheduling `GetPendingCountAsync(SchedulingOptions.MaxRetries)` when `IScheduledMessageStore` is registered; each result is stored with `Interlocked.Exchange` into its own cache cell; a `Left` is logged by error code with the `source` argument and keeps the cell's last value, an exception is caught per source (`ForLogging()`), cancellation of the stopping token ends the loop (register rows C2, C4, C5). `MessagingStoreMetricsLog` gains the `source` parameter on its three messages (no new EventId, no new range).
3. **Modify** `src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs`: the `MessagingStoreMetricsCallbacks` singleton is built by a factory from the built provider; it asks `IServiceProviderIsService` for `ISagaStore` and `IScheduledMessageStore` (Design Choice 7) and passes `null` for an absent source.
4. **Tests (new)**: `tests/Encina.UnitTests/OpenTelemetry/MessagingStores/OutboxPendingRefresherTests.cs` gets cases for the two new sources (a `FakeTimeProvider` advanced one interval: each cached value equals its store's count; a `Left` on the saga source keeps its value and the other two still refresh; an exception on one source does not end the loop; an unregistered source is skipped); `tests/Encina.UnitTests/OpenTelemetry/MessagingStores/MessagingStoreMetricsWiringTests.cs` (the DI test of #174, extended: `AddEncinaMessaging` plus `AddEncinaOpenTelemetry` built with `ValidateOnBuild` and `ValidateScopes`, saga and scheduling enabled in either registration order, a `MeterListener` observes `encina.saga.active_count` and `encina.scheduling.pending_count` with the refreshed values; with scheduling off, no scheduling gauge exists); `tests/Encina.GuardTests/Messaging/Diagnostics/MessagingStoreMetricsGuardTests.cs` (a null `getPendingScheduledCount` is valid and creates no gauge).
5. Manifest entries for `Encina.OpenTelemetry.json` and `Encina.Messaging.json` (the refresher and the metrics file) and `PublicAPI.Unshipped.txt` of `Encina.Messaging` (the callbacks constructor and `GetPendingScheduledCount`) through `mechanical-fixer`; the changelog fragment `changelog.d/5086-store-count-queries.added.md` through `mechanical-fixer`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 6</strong></summary>

```text
CONTEXT:
Issue #5086, plan docs/plans/store-count-queries-implementation-plan-5086.md, Phase 6 (pull request M11). Phases 1-5 merged and #174 M5 merged: OutboxPendingRefresher, the singleton MessagingStoreMetricsCallbacks and the nullable saga source exist. Read their merged code before editing.

TASK:
1. Add the nullable scheduling source to MessagingStoreMetricsCallbacks and create the observable gauge encina.scheduling.pending_count only when it is present.
2. Extend the refresher to read the saga and scheduling counts each tick, each in its own try block, with its own cache cell; add the source argument to its three log messages (no new EventId).
3. Build the callbacks singleton from the container and pass a source only for a registered store (IServiceProviderIsService).
4. Write the unit tests, the extended DI test with ValidateOnBuild and ValidateScopes in both registration orders, and the guard test; PublicAPI, manifests and the changelog fragment through mechanical-fixer.
5. Run the OpenTelemetry and messaging unit tests and the guard tests; report per-file coverage per flag.

KEY RULES:
- The gauge callback never touches a store or a task; only the refresher awaits, with the stopping token (AGENTS.md section 3).
- A Left keeps the last value and logs the error code only; never EncinaError.Message; exceptions through ForLogging().
- No scoped service injected into the singleton: use IServiceScopeFactory. A timer loop never lets an exception escape.
- TimeProvider for the PeriodicTimer; tests drive it with FakeTimeProvider and never swallow an exception thrown by the code under test.

REFERENCE FILES:
- src/Encina.OpenTelemetry/MessagingStores/OutboxPendingRefresher.cs (merged by #174), MessagingStoreMetricsInitializer.cs, src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs
- src/Encina.Messaging/Diagnostics/MessagingStoreMetrics.cs, src/Encina.Messaging/Recoverability/DelayedRetryStartupCheck.cs (IServiceProviderIsService)
- docs/plans/request-metrics-implementation-plan-174.md (Phase 5)
```

</details>

### Phase 7: Documentation & Finalization (pull request D1)

<details>
<summary>Tasks</summary>

1. XML documentation on every new public member (done in Phases 1-4; D1 only verifies with `dotnet build --configuration Release`, zero warnings).
2. `changelog.d/5086-store-count-queries.added.md` (written in M11) and a second fragment `changelog.d/5086-scheduler-pending-count.changed.md` only when D2 keeps option A (the orchestrator's `GetPendingCountAsync` now counts every pending message instead of the due ones), through `mechanical-fixer`.
3. `src/Encina.OpenTelemetry/README.md` and `src/Encina.Messaging/README.md`: the two gauges, what each counts, that the value is refreshed every `MessagingMetricsRefreshInterval` and that every host instance reports the same global value (dashboards use `max by`, #174 register row C7); through `docs-writer`.
4. `docs/features/` observability page that lists the messaging gauges (find it with `git grep -l "outbox.pending_count" docs`; today only plans mention it, so the page is the observability guide #906 owns): add the two rows through `docs-writer`; `docs/INVENTORY.md` needs no row (no new file in `src/` beyond methods; the refresher is #174's).
5. `ROADMAP.md`: no entry (the issue is a hardening item of v0.14.0).
6. Verification: `dotnet build Encina.slnx --configuration Release` with 0 errors and 0 warnings; `dotnet test` of the unit, guard and contract projects; the integration tests of the 10 providers on Docker; per-flag coverage of every touched `src/` file against `.github/coverage-manifest/` (`coverage-report.cs`, "Per-file targets"); `coverage-report.cs -- --check-justifications`; `changelog-fragments.cs -- --check`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 7</strong></summary>

```text
CONTEXT:
Issue #5086, plan docs/plans/store-count-queries-implementation-plan-5086.md, Phase 7 (pull request D1). All code pull requests merged.

TASK:
1. Add the changelog fragment(s) through mechanical-fixer and the documentation rows through docs-writer (never by hand: CHANGELOG.md and docs/ pages are owned by those specialists).
2. Run the build, test, coverage and changelog verification commands of the Tasks block and paste their output in the pull request.

KEY RULES:
- Documentation never types coverage figures by hand; it cites covref markers.
- Mention both gauges with their real names and units; state that the counts are global across tenants.
- One Diataxis quadrant per page, English only, no emojis.

REFERENCE FILES:
- docs/engineering/prompts/implementation-plan-prompt.md, changelog.d/README.md, .claude/skills/encina-docs/SKILL.md
- src/Encina.OpenTelemetry/README.md, src/Encina.Messaging/README.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard | Relevance |
|----------|-----------|
| ADR-054 settled point 4 and D4 | Instrument names follow the OpenTelemetry metric rules (lowercase, dot-separated, unit in the metadata); the tenant tag only through one helper (#2676) |
| ADR-018 (`AGENTS.md` section 6) | The 12-function evaluation of the matrix below |
| ADR-021 and `AGENTS.md` section 7 | EventIds: a range is registered before use; this plan uses none |
| ADR-062 | `ErrorCategory` is assigned where an `EncinaError` is created; the counts create none beyond the `TryAsync` store failure |
| `AGENTS.md` section 3 | Database calls async with a token; background loops and timers catch per iteration; `EncinaError.Message` never reaches logs; registration completeness proven by a DI test |
| `AGENTS.md` section 5 | Database features on all 10 providers; tests of a provider-dependent feature cover all 10 |
| `AGENTS.md` section 9 | Per-flag coverage targets in the manifests, real database integration tests on shared collection fixtures, CRAP at most 10 on changed methods (each new method has complexity at most 2, so it passes with its integration coverage) |
| OpenTelemetry Metrics API, asynchronous instruments | An observable gauge callback runs on the metrics reader and must not block, which is why the refresher caches the value |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `IOutboxStore.GetPendingCountAsync` and its eight implementations | `src/Encina.Messaging/Outbox/IOutboxStore.cs:97`, `OutboxStoreADO.cs:242`, `OutboxStoreDapper.cs:199`, `OutboxStoreEF.cs:149`, `OutboxStoreMongoDB.cs:201` | The template for the signature, the SQL, the validation and the error code of every new method |
| `EitherHelpers.TryAsync` | `src/Encina.Messaging/EitherHelpers.cs` (used by every store) | Turns a store failure into `Left` with the error code |
| `DbLease.Enlisted`, `IDbTransactionAccessor`, `CountInSessionAsync` | the stores' own namespaces | The same connection, transaction and Mongo session semantics as the sibling methods |
| `OutboxRetryScenarios` | `tests/Encina.IntegrationTests/Messaging/Outbox/OutboxRetryScenarios.cs` | The pattern for scenario classes shared by the 10 providers |
| `OutboxStoreContract` and implementations | `tests/Encina.ContractTests/Messaging/Outbox/` | The pattern for the eight-store contract with a faulting backend |
| `OutboxStoreExhaustionGuardTests` | `tests/Encina.GuardTests/Messaging/Outbox/OutboxStoreExhaustionGuardTests.cs` | The theory over nine stores for the negative `maxRetries` guard |
| `MessagingStoreMetrics`, `MessagingStoreMetricsCallbacks`, `MessagingStoreMetricsInitializer` | `src/Encina.Messaging/Diagnostics/MessagingStoreMetrics.cs`, `src/Encina.OpenTelemetry/MessagingStores/` | The gauges and the place the callbacks are consumed |
| `OutboxPendingRefresher` (planned by #174 Phase 5) | `src/Encina.OpenTelemetry/MessagingStores/` | The cached refresher this plan extends |
| `IServiceProviderIsService` precedent | `src/Encina.Messaging/Recoverability/DelayedRetryStartupCheck.cs` | Registration-order independent detection of a registered store |
| `SchedulingOptions.MaxRetries`, `OutboxOptions.MaxRetries` | `src/Encina.Messaging/Scheduling/SchedulingOptions.cs:28`, `OutboxOptions` | The retry limit passed to the two counts |

### Provider Matrix

| Provider | Saga store (`GetActiveCountAsync`) | Scheduled store (`GetPendingCountAsync`) | Query shape | Integration test class |
|----------|------------------------------------|------------------------------------------|-------------|------------------------|
| ADO-SqlServer | `src/Encina.ADO.SqlServer/Sagas/SagaStoreADO.cs` | `src/Encina.ADO.SqlServer/Scheduling/ScheduledMessageStoreADO.cs` | saga: `SELECT COUNT(*) FROM {_tableName} WHERE (Status = @Running OR Status = @Compensating)`; scheduled: `SELECT COUNT(*) FROM {_tableName} WHERE ProcessedAtUtc IS NULL AND RetryCount < @MaxRetries`; scalar read through a new private `ExecuteScalarAsync` helper (`SqlCommand.ExecuteScalarAsync`) | `tests/Encina.IntegrationTests/ADO/SqlServer/Sagas/SagaStoreADOTests.cs` and `.../Scheduling/ScheduledMessageStoreADOTests.cs` |
| ADO-PostgreSQL | `src/Encina.ADO.PostgreSQL/Sagas/SagaStoreADO.cs` | `src/Encina.ADO.PostgreSQL/Scheduling/ScheduledMessageStoreADO.cs` | same predicates with lower-case identifiers (`status`, `processedatutc`, `retrycount`); scalar read through a new private `ExecuteScalarAsync` helper (`NpgsqlCommand`) | `tests/Encina.IntegrationTests/ADO/PostgreSQL/Sagas/SagaStoreADOTests.cs` and `.../Scheduling/ScheduledMessageStoreADOTests.cs` |
| ADO-MySQL | `src/Encina.ADO.MySQL/Sagas/SagaStoreADO.cs` | `src/Encina.ADO.MySQL/Scheduling/ScheduledMessageStoreADO.cs` | same predicates as SQL Server; scalar read through a new private `ExecuteScalarAsync` helper (`MySqlCommand`) | `tests/Encina.IntegrationTests/ADO/MySQL/Sagas/SagaStoreADOTests.cs` and `.../Scheduling/ScheduledMessageStoreADOTests.cs` |
| Dapper-SqlServer | `src/Encina.Dapper.SqlServer/Sagas/SagaStoreDapper.cs` | `src/Encina.Dapper.SqlServer/Scheduling/ScheduledMessageStoreDapper.cs` | same SQL as ADO-SqlServer through Dapper `ExecuteScalarAsync<int>` on the lease connection | `tests/Encina.IntegrationTests/Dapper/SqlServer/Sagas/SagaStoreDapperTests.cs` and `.../Scheduling/ScheduledMessageStoreDapperTests.cs` |
| Dapper-PostgreSQL | `src/Encina.Dapper.PostgreSQL/Sagas/SagaStoreDapper.cs` | `src/Encina.Dapper.PostgreSQL/Scheduling/ScheduledMessageStoreDapper.cs` | same SQL as ADO-PostgreSQL; `COUNT(*)` is `bigint`, so `ExecuteScalarAsync<long>` narrowed with `checked((int)n)` | `tests/Encina.IntegrationTests/Dapper/PostgreSQL/Sagas/SagaStoreDapperTests.cs` and `.../Scheduling/ScheduledMessageStoreDapperTests.cs` |
| Dapper-MySQL | `src/Encina.Dapper.MySQL/Sagas/SagaStoreDapper.cs` | `src/Encina.Dapper.MySQL/Scheduling/ScheduledMessageStoreDapper.cs` | same SQL as ADO-MySQL through Dapper `ExecuteScalarAsync<long>` narrowed with an int cast (as `OutboxStoreDapper` does) | `tests/Encina.IntegrationTests/Dapper/MySQL/Sagas/SagaStoreDapperTests.cs` and `.../Scheduling/ScheduledMessageStoreDapperTests.cs` |
| EFCore (SqlServer, PostgreSQL, MySQL; one store class) | `src/Encina.EntityFrameworkCore/Sagas/SagaStoreEF.cs` | `src/Encina.EntityFrameworkCore/Scheduling/ScheduledMessageStoreEF.cs` | LINQ `CountAsync`: saga `Status == Running \|\| Status == Compensating`; scheduled `ProcessedAtUtc == null && RetryCount < maxRetries` | `tests/Encina.IntegrationTests/Infrastructure/EntityFrameworkCore/{SqlServer,PostgreSQL,MySQL}/Sagas/SagaStoreEF*Tests.cs` and `.../Scheduling/ScheduledMessageStoreEF*Tests.cs` |
| MongoDB | `src/Encina.MongoDB/Sagas/SagaStoreMongoDB.cs` | `src/Encina.MongoDB/Scheduling/ScheduledMessageStoreMongoDB.cs` | `CountInSessionAsync` with `Filter.In(Status, ActiveSagaStatuses)` (the array at line 15); scheduled `Filter.And(Eq(ProcessedAtUtc, null), Lt(RetryCount, maxRetries))` narrowed with `checked((int)count)` | `tests/Encina.IntegrationTests/Infrastructure/MongoDB/Stores/SagaStoreMongoDBIntegrationTests.cs` and `.../ScheduledMessageStoreMongoDBIntegrationTests.cs` |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.OpenTelemetry` | none new | The refresher's three messages are #174's events 7010-7012 of `EventIdRanges.OpenTelemetry` (range 7000-7099, which #4007 OP-1 moves to 60250-60349); this plan adds a `source` argument to them and registers nothing |
| `Encina.Messaging`, the data packages | none | The stores log nothing for a count (a failure is returned as `Left` and logged by the caller); `EncinaEventIdAllocationTests` needs no new assembly entry |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Store classes (production) | 16 | 8 saga and scheduled pairs: ADO x3, Dapper x3, EF Core x1, MongoDB x1 |
| Abstractions, orchestrator, fakes, decorators (production) | 7 | `ISagaStore`, `IScheduledMessageStore`, `SchedulerOrchestrator`, two fakes, two decorators |
| Metrics and refresher (production) | 4 | `MessagingStoreMetrics.cs`, the refresher, its log class, `ServiceCollectionExtensions.cs` of OpenTelemetry |
| PublicAPI and manifests | 12 | 9 `PublicAPI.Unshipped.txt` (8 packages plus `Encina.Testing.Fakes`; `Encina.Messaging` is the tenth, counted with M9 and M11) and 3 or more manifests |
| Integration tests | 22 | 2 scenario classes and 20 provider test files edited |
| Unit, guard and contract tests | 14 | fakes, decorators, EF, Mongo, refresher, wiring, orchestrator, guard theory, 2 contracts and 2 implementation files |
| Justification, changelog, documentation | 6 | 2 load and benchmark `.md`, 1 or 2 changelog fragments, 2 READMEs, the observability page |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Combined prompt — all phases</strong></summary>

```text
PROJECT CONTEXT:
Encina (.NET 10, C# 14, nullable enabled, pre-1.0: no compatibility layers, no [Obsolete]). Issue #5086: ISagaStore and IScheduledMessageStore have no count query, so the observable gauges encina.saga.active_count (declared, unfed) and a new encina.scheduling.pending_count cannot report. Plan: docs/plans/store-count-queries-implementation-plan-5086.md. Read AGENTS.md first (sections 3, 5, 6, 7, 9, 11). Time comes from TimeProvider; database calls are async with a CancellationToken; errors are Either<EncinaError, T>; EncinaError.Message never reaches logs or telemetry.

IMPLEMENTATION OVERVIEW:
1. M1-M3 ADO.NET (shared integration scenarios first), M4-M6 Dapper, M7 EF Core, M8 MongoDB: add GetActiveCountAsync(CancellationToken) to every saga store and GetPendingCountAsync(int maxRetries, CancellationToken) to every scheduled message store as public methods of the concrete class, copying IOutboxStore.GetPendingCountAsync on the same provider. Saga predicate: Status is Running or Compensating. Scheduled predicate: ProcessedAtUtc is null and RetryCount < maxRetries. Error codes saga.get_active_count_failed and scheduling.get_pending_count_failed; a negative maxRetries throws ArgumentOutOfRangeException before TryAsync.
2. M9: add both members to the interfaces; implement them on the fakes, the Instrumented decorators and the two test stubs; make SchedulerOrchestrator.GetPendingCountAsync delegate to the store (Design Choice 2, option A).
3. M10: contract tests for the eight store classes, the guard theory, load and benchmark justification files, manifest targets.
4. M11 (after #174 M5): nullable scheduling source on MessagingStoreMetricsCallbacks, the gauge encina.scheduling.pending_count, the refresher reads three isolated counts per tick, sources only for registered stores (IServiceProviderIsService), DI test with ValidateOnBuild and ValidateScopes. No new EventId.
5. D1: changelog fragment(s) through mechanical-fixer, documentation through docs-writer.

KEY PATTERNS:
- Mirror the outbox count on each provider: DbLease.Enlisted plus EnsureOpenAsync (ADO), CommandDefinition with the lease transaction (Dapper), CountAsync on the DbContext (EF), CountInSessionAsync with the ambient session (MongoDB); bigint results narrowed with checked((int)n).
- Scenario classes shared by the 10 providers (OutboxRetryScenarios); [Collection("<Family>-<Db>")] shared fixtures; ClearAllDataAsync in InitializeAsync; Shouldly through Encina.Testing.Shouldly; EF flushes with SaveChangesAsync before counting.
- The gauge callback never calls a store: the refresher awaits with the stopping token, caches with Interlocked.Exchange, catches per iteration, logs by error code and keeps the last value on a Left.
- Public API lines, coverage manifest entries and changelog fragments go through mechanical-fixer; documentation through docs-writer; pull requests of at most 15 files and 1,500 lines.

REFERENCE FILES:
- src/Encina.Messaging/Outbox/IOutboxStore.cs (97), src/Encina.Messaging/Sagas/ISagaStore.cs, src/Encina.Messaging/Scheduling/IScheduledMessageStore.cs, src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs (424)
- src/Encina.ADO.SqlServer/Outbox/OutboxStoreADO.cs (242-263, 425), src/Encina.Dapper.PostgreSQL/Outbox/OutboxStoreDapper.cs (195), src/Encina.EntityFrameworkCore/Outbox/OutboxStoreEF.cs (149), src/Encina.MongoDB/Outbox/OutboxStoreMongoDB.cs (201)
- src/Encina.Messaging/Diagnostics/MessagingStoreMetrics.cs, src/Encina.OpenTelemetry/MessagingStores/ (initializer, decorators), src/Encina.Testing.Fakes/Stores/
- tests/Encina.IntegrationTests/Messaging/Outbox/OutboxRetryScenarios.cs, tests/Encina.ContractTests/Messaging/Outbox/, tests/Encina.GuardTests/Messaging/Outbox/OutboxStoreExhaustionGuardTests.cs
- docs/plans/request-metrics-implementation-plan-174.md (Design Choice 5 and 6, Phase 5)
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Not a cache provider read: the refresher caches the value for one interval inside the process (a cached cell), which is how the gauge callback stays off the database |
| 2 | OpenTelemetry | ✅ | Phase 6: the existing saga gauge starts reporting and `encina.scheduling.pending_count` is created; names per #2678, no span (register row C8) |
| 3 | Structured Logging | ✅ | Phase 6: the refresher's three messages gain a `source` argument and log the error code only; no new EventId and no new range (register row C5) |
| 4 | Health Checks | ❌ | A threshold on these gauges is an alert rule (#187), not a health check; `OutboxHealthCheck` exists for the outbox and sagas and scheduling have none to extend here |
| 5 | Validation | ✅ | Phase 1-3: a negative `maxRetries` is rejected with `ArgumentOutOfRangeException` before any database access, tested by the guard theory in Phase 5 |
| 6 | Resilience | ❌ | A failed count is retried by the next tick of the refresher (register row C4); a Polly policy on a read repeated every 30 seconds adds nothing |
| 7 | Distributed Locks | ❌ | A read-only count; every instance reads independently and reports the same global value (dashboards use `max by`, as #174 register row C7 says) |
| 8 | Transactions | ❌ | Read-only; each method joins the ambient transaction or session the same way its siblings do (register row C6), with no commit semantics of its own |
| 9 | Idempotency | ❌ | A count has no side effect and no duplicate delivery to guard |
| 10 | Multi-Tenancy | ⏭️ | The counts are global across tenants (Design Choice 6); a tenant tag on the gauges goes through the helper of #2676 and needs `TenantId` on the scheduled rows (#739): both issues already exist |
| 11 | Module Isolation | ❌ | The saga and scheduled rows carry no `ModuleId` and the gauges are host-level; nothing is scoped by `IModuleContext` |
| 12 | Audit Trail | ❌ | Infrastructure telemetry of a read, with no security-relevant state change |

---

## Prerequisites & Dependencies

### Required Prerequisites

| Prerequisite | State | Needed by |
|--------------|-------|-----------|
| #174 M5: `OutboxPendingRefresher`, the singleton `MessagingStoreMetricsCallbacks` and the nullable saga source | Open (plan merged; implementation not started on `main`) | M11 only |
| The maintainer's answers to D1, D2 and D3 | Pending (`needs-decision` on the issue) | D1 gates the whole issue, D2 gates M9 task 3 and the D1 fragment, D3 gates the slicing |

### Recommended (Not Blocking)

| Item | Why |
|------|-----|
| #2678 (instrument renames) | The gauge names may change; the code reads them from one place (`MessagingStoreMetrics`), so a rename is one edit |
| #2676 (tenant tag helper) and #739 (`TenantId` on scheduled rows) | Per-tenant counts need both; the global count here does not |
| #159 (scheduling analytics) | Touches the same four scheduled stores; rebase whichever merges second |
| `artifacts/issues/mongodb-stuck-sagas-use-completedat-predicate.md` | A separate defect found while reading the saga stores: `GetStuckSagasAsync` of MongoDB uses `CompletedAtUtc` and the SQL stores use the status set |

---

## Next Steps

1. When work on #5086 starts, put D1, D2 and D3 to the maintainer in the chat, record the answers in a final `## Maintainer Decisions` section, and run `check-plan.ps1` without `-Draft`.
2. Re-check this plan against `main` at that moment: whether #174 M5 has landed (read its merged refresher before M11), whether #2678 renamed the gauges, whether #159 changed the scheduled stores.
3. Start with M1 (shared scenarios and ADO SqlServer) and measure the per-flag coverage of each touched file against its manifest target before opening each pull request.
