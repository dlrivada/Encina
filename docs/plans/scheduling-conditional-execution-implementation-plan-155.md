# Implementation Plan: Scheduled message conditional execution

> **Issue**: [#155](https://github.com/dlrivada/Encina/issues/155)
> **Type**: Feature (milestone v0.18.0)
> **Complexity**: Medium (condition contract and evaluator, a skip outcome, one new column and one new store member on all 10 database providers)
> **Estimated Scope**: about 450 lines of production code and 1,900 lines of tests, documentation and manifests; 16 pull requests, each at most 15 files and 1,500 changed lines
> **Family**: scheduling-2 (#151 grouping, #155 conditions, #156 chaining). This plan owns the **skip outcome** and its single hook (`CompleteSkippedMessageAsync`); it merges before the orchestrator work of #156, which owns what a skipped chain step does.

---

## Summary

A scheduled message can be checked just before it runs. A registered **condition** answers whether the message is still relevant; if not, the message is **skipped** with a reason code instead of dispatched.

Checked against `origin/main` (`44704e048`, 2026-12-03):

- No `IScheduledMessageCondition`, skip operation or skip reason exists.
- `ScheduledMessageStatus` does **not** exist. `IScheduledMessage` derives its state from `ProcessedAtUtc`, `ErrorMessage`, `RetryCount` and `NextRetryAtUtc`.
- `IScheduledMessageStore` has seven members, all returning `Task<Either<EncinaError, T>>`: `AddAsync`, `GetDueMessagesAsync`, `MarkAsProcessedAsync`, `MarkAsFailedAsync`, `RescheduleRecurringMessageAsync`, `CancelAsync`, `SaveChangesAsync`.
- `SchedulerOrchestrator.DispatchMessageAsync` resolves the type, deserializes, then calls the dispatch callback. The condition goes between the last two.
- Scheduled requests are any class that is an `IRequest<TResponse>` or `INotification` (`CompiledExpressionScheduledMessageDispatcher`), so the issue's `where TRequest : IRequest<Unit>` constraint is too narrow.

**What is delivered**: the condition contracts, an evaluator resolved from the processing scope, a persisted skip reason with `MarkAsSkippedAsync` on the 10 providers, observability and documentation.

**Not delivered**: a status enum (Dilemma 3), statistics of skipped messages (#159 owns statistics; see Next Steps), conditions for the outbox or sagas.

**Provider category**: Database (10): ADO.NET x3, Dapper x3, EF Core x3 (SqlServer, PostgreSQL, MySQL), MongoDB.

**Affected packages**: `Encina.Messaging`, the six ADO.NET and Dapper packages, `Encina.EntityFrameworkCore`, `Encina.MongoDB`, `Encina.OpenTelemetry` (decorator), `Encina.Testing.Fakes`, `Encina.Testing.Bogus`, `Encina.Testing.FsCheck`, plus `tests/Encina.TestInfrastructure` and the benchmark projects.

---

## Design Choices

<details>
<summary><strong>1. What happens when a condition cannot decide</strong></summary>

**Class:** Settled
**Settled by:** AGENTS.md section 3 (errors are never swallowed in background infrastructure; a `Left` fails the operation) and ROP (`Either<EncinaError, T>`).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A `Left` or an exception from a condition fails the message through the retry policy and dead letter** | The failure is visible and retried; nothing runs unchecked | A permanently broken condition dead-letters its messages |
| **B) Skip when the condition fails** | Nothing runs unchecked | Reports a failure as a completed, skipped message |
| **C) Run when the condition fails** | The work is not lost | Swallows the error and runs what the condition may have forbidden |

### Chosen Option: **A — fail the message**

### Rationale

- B and C report success for a failed operation, which the cited rule forbids. The contract returns `Either`, not `bool`, for the same reason: a `bool` cannot say "I could not decide". Cancellation propagates and records nothing.

</details>

<details>
<summary><strong>2. How the condition states a skip and its reason (Dilemma 2)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Return `Either<EncinaError, ScheduledConditionDecision>`; a skip carries a reason code (`[a-z0-9._-]`, at most 100 characters)** | Bounded values, safe to persist, log and aggregate | No free explanation |
| **B) The same type with a free-text reason, persisted but never logged or tagged** | Readable for operators | The text can carry personal data into a table that is kept after processing |
| **C) Return `Either<EncinaError, bool>`; the stored reason is the condition type name** | Smallest contract | One condition cannot give two different reasons |

### Chosen Option: **A — a reason code** (recommended, pending the maintainer)

### Rationale

- A wins when skips are audited and counted. B wins when operators read rows directly and the application guarantees the text has no personal data. C wins when each condition has exactly one reason.

</details>

<details>
<summary><strong>3. How a skip is persisted (Dilemma 3)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A nullable `SkipReason` column; `MarkAsSkippedAsync` sets it together with `ProcessedAtUtc`** | One column; the due query is unchanged; state stays derived from columns as today | "Skipped" is the combination of two columns |
| **B) A `ScheduledMessageStatus` enum column plus `SkipReason` (the issue's sketch)** | One explicit state | A second source of truth beside the timestamps; every write path of 10 stores must keep it, including those added by other plans |
| **C) Delete the row (as `CancelAsync` does) and only log the skip** | No schema change | No record of what was skipped or why |

### Chosen Option: **A — one `SkipReason` column** (recommended, pending the maintainer)

### Rationale

- A wins for a minimal change that keeps a queryable record. B wins if the maintainer wants a status model for all scheduled messages; it should then be its own issue. C wins when skips need no record. Under A the acceptance item "add `Skipped` to `ScheduledMessageStatus`" is not delivered.

</details>

<details>
<summary><strong>4. A skipped recurring message (Dilemma 4)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Skip this occurrence only and reschedule the next one** | The series survives a temporary condition | A series that can never run again keeps being evaluated |
| **B) End the series (mark processed with the skip reason)** | A dead series stops | A temporary condition destroys the schedule |
| **C) The condition chooses: skip occurrence or end series** | Both behaviors | A second decision value for every condition author to understand |

### Chosen Option: **A — skip the occurrence** (recommended, pending the maintainer)

### Rationale

- A wins for temporary states (stock back, account paused). B wins when a false answer is permanent (order cancelled for a recurring reminder). C wins when both kinds exist for recurring messages. Under A an occurrence skip is recorded in logs and metrics only: `RescheduleRecurringMessageAsync` returns the row to the pending state and no store call is added.

</details>

<details>
<summary><strong>5. Several conditions for one message (Dilemma 5)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) All must say execute; evaluated in registration order; the first skip or `Left` stops** | Conditions compose; a module can add one without editing another | The reason shown depends on registration order |
| **B) At most one condition per request type, enforced at startup** | Unambiguous | Composition must be written by hand |
| **C) Execute when any says execute** | Useful for alternative permissions | One permissive condition silently overrides a restrictive one |

### Chosen Option: **A — all must allow** (recommended, pending the maintainer)

### Rationale

- A wins when modules contribute independent checks. B wins when an application wants one owner per message type. C wins only for alternative-eligibility rules.

</details>

<details>
<summary><strong>6. Shape of the two interfaces (Dilemma 6)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Two independent interfaces: `IScheduledMessageCondition` (every message, receives `IScheduledMessage`) and `IScheduledMessageCondition<TRequest>` (receives the request)** | Each implementer writes one method | No common base type |
| **B) The generic one inherits the other (the issue's sketch)** | One collection | Typed conditions must also implement the untyped method |
| **C) Only the typed interface** | Smallest surface | No cross-cutting condition (for example a tenant switched off); the acceptance item for the untyped interface is dropped |

### Chosen Option: **A — two independent interfaces** (recommended, pending the maintainer)

### Rationale

- A wins when both kinds are used. B wins if the maintainer wants the issue's hierarchy. C wins if no global condition is expected. In every option the generic constraint is `where TRequest : class`, matching `ScheduleAsync<TRequest>`.

</details>

<details>
<summary><strong>7. Where conditions are evaluated (Dilemma 7)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) In the scheduled dispatch path: inside the dispatch callback, before the dispatcher; the callback returns an outcome that `SchedulerOrchestrator` records** | Only scheduled executions are affected; the skip is a first-class outcome | Not applied to direct `Send`; the callback signature changes; an application that drives the orchestrator itself must call the evaluator |
| **B) A pipeline behavior that returns a special error code the orchestrator turns into a skip** | Same checks for direct and scheduled calls; no signature change | A business skip travels as a `Left`; direct callers see an error |

### Chosen Option: **A — in the scheduled dispatch path** (recommended, pending the maintainer)

### Rationale

- A wins when staleness is a property of delayed work; the orchestrator still owns the outcome, as the issue asks. B wins when the same rule must also guard direct calls.

</details>

<details>
<summary><strong>8. How a failed outcome write of a skip fails (Dilemma 8)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A `Left` from `MarkAsSkippedAsync` goes to `MarkAsFailedAsync`: retry count, next retry and dead letter apply** | Bounded attempts; visible per message | A message that should be skipped can end as a dead letter |
| **B) `ProcessDueMessagesAsync` returns `Left` for the cycle after the other messages ran and were saved** | The message keeps its state and is skipped once the store recovers | No retry limit: a permanently failing row is evaluated every cycle |

### Chosen Option: **A — the retry policy** (recommended, pending the maintainer)

### Rationale

- A wins when a row can fail by itself (data error). B wins when failures are store outages. In both the skip is never counted as success (AGENTS.md section 3). The answer should match the one given to #4858 for the other outcome writes.
- EF Core defers the write, as for every outcome today: its failure appears at the batch `SaveChangesAsync`, which makes `ProcessDueMessagesAsync` return `Left` and the message is evaluated again. Changing when EF outcome writes are saved belongs to #4858.

</details>

<details>
<summary><strong>9. Context and scope of a condition</strong></summary>

**Class:** Settled
**Settled by:** AGENTS.md section 3 (compliance and security gates fail closed: a check without tenant or principal context must not decide as if it had it).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A condition runs in the same DI scope and the same request context as the handler of that message** | It sees the tenant and actor the handler sees, including a context restored for the message | Evaluation has to sit inside whatever wraps the dispatch |
| **B) Conditions run before the dispatch is wrapped, in the cycle scope** | Simple | Once #1164 restores identity around the dispatch, a condition reads data with no tenant or actor |

### Chosen Option: **A — same scope and context as the handler**

### Rationale

- The restore of #1164 wraps the processor's dispatch callback. This plan owns the one processor method that runs a message (conditions, then dispatcher) against a given scope; whatever restores context wraps that whole method (Phase 5).

</details>

<details>
<summary><strong>10. Opt-in and provider scope</strong></summary>

**Class:** Settled
**Settled by:** AGENTS.md section 1 (pay-for-what-you-use) and section 5 (every provider-dependent feature on all 10 database providers).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Active only for types with a registered condition; the same behavior on all 10 database providers** | No flag, no cost when unused; coherent | Store work per provider |
| **B) A global switch, or EF Core only first** | Smaller or explicit | A forgotten switch silently disables registered checks; breaks the provider rule |

### Chosen Option: **A — registration is the opt-in, all providers**

### Rationale

- With no condition registered the dispatch path is unchanged. `IScheduledMessageFactory.Create` keeps its signature: a new message has no skip reason, so no provider factory changes.

</details>

---

## Implementation Phases

**Delivery order** (every pull request builds on its own; store members are concrete first, the interface last):

| PR | Content | Files | Lines (est.) |
| --- | --- | ---: | ---: |
| P1 | Contracts, decision type, evaluator | 9 | 500 |
| P2, P4, P6 | ADO.SqlServer, ADO.PostgreSQL, ADO.MySQL: column, scripts, `MarkAsSkippedAsync` | 10 | 200 |
| P3, P5, P7 | Dapper.SqlServer, Dapper.PostgreSQL, Dapper.MySQL | 8 | 180 |
| P8 | EF Core (3 providers) | 9 | 250 |
| P9 | MongoDB | 7 | 180 |
| P10 | `IScheduledMessage.SkipReason`, non-provider implementers | 13 | 120 |
| P11 | ADO and MongoDB stores use the interface member instead of the cast | 8 | 60 |
| P12 | `IScheduledMessageStore.MarkAsSkippedAsync`, decorator, fake | 11 | 300 |
| P13 | `ScheduledDispatchOutcome` and the new callback signature with its callers | 14 | 250 |
| P14 | Skip handling in the orchestrator, logs, metrics | 9 | 450 |
| P15 | Evaluation in the processor, registration, cycle scenarios | 11 | 500 |
| P16 | Documentation and finalization | 7 | 250 |

### Phase 1: Contracts and evaluator (P1)

<details>
<summary>Tasks</summary>

All in `src/Encina.Messaging/Scheduling/Conditions/`, namespace `Encina.Messaging.Scheduling`:

1. `ScheduledConditionDecision.cs`: sealed record with `static ScheduledConditionDecision Execute { get; }`, `static ScheduledConditionDecision Skip(string reasonCode)`, `bool ShouldExecute`, `string? SkipReason`. `Skip` throws `ArgumentException` on a null, blank, too long or badly formed code (a programming error).
2. `IScheduledMessageCondition.cs`: `ValueTask<Either<EncinaError, ScheduledConditionDecision>> EvaluateAsync(IScheduledMessage message, CancellationToken ct);`
3. `IScheduledMessageConditionOfT.cs`: `IScheduledMessageCondition<in TRequest> where TRequest : class` with `EvaluateAsync(TRequest request, CancellationToken ct)`.
4. `IScheduledMessageConditionEvaluator.cs` and `ScheduledMessageConditionEvaluator.cs`: constructor `(IServiceProvider scopedProvider)`; `EvaluateAsync(IScheduledMessage message, Type requestType, object request, CancellationToken ct)`. Global conditions first, then typed ones for the exact runtime type, in registration order; a cached compiled delegate per request type, as `CompiledExpressionScheduledMessageDispatcher` does. No registered condition returns `Execute`.
5. Unit tests (order, short circuit, `Left`, no condition), guard tests, `PublicAPI.Unshipped.txt`, manifest.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina issue #155, plan docs/plans/scheduling-conditional-execution-implementation-plan-155.md. Confirm Dilemmas 2, 5 and 6 first.
TASK: Add the condition interfaces, ScheduledConditionDecision and the evaluator in Encina.Messaging.
KEY RULES: ROP, Either on every evaluation; no reflection invoke on the hot path; XML docs with examples; guard tests in Encina.GuardTests; PublicAPI and manifest through mechanical-fixer.
REFERENCE FILES: src/Encina.Messaging/Scheduling/CompiledExpressionScheduledMessageDispatcher.cs, IScheduledMessageDispatcher.cs
```

</details>

### Phase 2: ADO.NET and Dapper stores (P2 to P7)

<details>
<summary>Tasks</summary>

1. Provider `Scheduling/ScheduledMessage.cs`: `public string? SkipReason { get; set; }`.
2. `Scripts/004_CreateScheduledMessagesTable.sql` and `000_CreateAllTables.sql`: `SkipReason NVARCHAR(100) NULL` / `VARCHAR(100) NULL`, in the casing each script uses.
3. Store: `public async Task<Either<EncinaError, Unit>> MarkAsSkippedAsync(Guid messageId, string reasonCode, CancellationToken cancellationToken = default)`: one `UPDATE` setting `SkipReason`, `ProcessedAtUtc` and `LastExecutedAtUtc` from `TimeProvider`, clearing `ErrorMessage` and `NextRetryAtUtc`; the same argument checks as `MarkAsFailedAsync`; error code `scheduling.mark_skipped_failed` with `ErrorCategory` per ADR-062. `AddAsync` carries the column (ADO: `(message as ScheduledMessage)?.SkipReason` until P11). The read path differs per provider: the three ADO stores add the assignment to `MapToScheduledMessage`; **`ADO.PostgreSQL` and `Dapper.PostgreSQL` list their columns in the due-message `SELECT`**, so both add `skipreason` there; the SqlServer and MySQL stores use `SELECT *`.
4. ADO pull requests also update the test schema in `tests/Encina.TestInfrastructure/Schemas/` (and `AdoSchemaBuilder.cs` or `DapperSchemaBuilder.cs`).
5. Integration tests through `[Collection("{ADO|Dapper}-{Db}")]`: skipped message is not due again and keeps its reason; a due message stored with a reason is read back through `GetDueMessagesAsync` with it; unknown id succeeds; guard tests for the two parameters; PublicAPI and manifest.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Encina issue #155, plan Phase 2. One provider per pull request, ADO before Dapper of the same database.
TASK: Add the SkipReason column, property and a concrete MarkAsSkippedAsync to the store.
KEY RULES: both SQL scripts; async calls with CancellationToken; TimeProvider; enlist in the scope transaction as the other store methods do; shared collection fixtures; guard tests in Encina.GuardTests.
REFERENCE FILES: src/Encina.Dapper.SqlServer/Scheduling/ScheduledMessageStoreDapper.cs, tests/Encina.IntegrationTests/Dapper/SqlServer/Scheduling/ScheduledMessageStoreDapperTests.cs
```

</details>

### Phase 3: EF Core, MongoDB and the contracts (P8 to P12)

<details>
<summary>Tasks</summary>

1. P8: EF entity, `ScheduledMessageConfiguration` (`HasMaxLength(100)`), `ScheduledMessageStoreEF.MarkAsSkippedAsync` (tracked change, saved by `SaveChangesAsync`); integration tests on the three EF databases; guard tests.
2. P9: MongoDB document property and `ScheduledMessageStoreMongoDB.MarkAsSkippedAsync` (`UpdateOneInSessionAsync`); unit tests in `tests/Encina.UnitTests/MongoDB/Transactions/MessagingStoresSessionTests.cs`, guard and integration tests.
3. P10: `string? SkipReason { get; set; }` on `IScheduledMessage`; `FakeScheduledMessage`, the class in `ScheduledMessageFaker.cs`, `ArbitraryScheduledMessage`, the two `BenchmarkEntityFactory.cs`.
4. P11: replace the `as ScheduledMessage` writes of the ADO stores and add `SkipReason = message.SkipReason` to the field copy in `ScheduledMessageStoreMongoDB.AddAsync`.
5. P12: `MarkAsSkippedAsync` on `IScheduledMessageStore` with XML docs ("`Right` also when the id does not exist, as the other mark methods"); `InstrumentedScheduledMessageStore` (span `encina.scheduling.skip`) and `FakeScheduledMessageStore`; unit and guard tests of both new members and a contract test over them.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: Encina issue #155, plan Phase 3. P2 to P7 are merged.
TASK: Add the EF Core and MongoDB implementations, then the interface members on IScheduledMessage and IScheduledMessageStore with all implementers.
KEY RULES: EF defers writes to SaveChangesAsync; MongoDB uses the session accessor; integration tests on real databases; public API through mechanical-fixer; at most 15 files per pull request.
REFERENCE FILES: src/Encina.EntityFrameworkCore/Scheduling/ScheduledMessageStoreEF.cs, src/Encina.MongoDB/Scheduling/ScheduledMessageStoreMongoDB.cs, src/Encina.OpenTelemetry/MessagingStores/InstrumentedScheduledMessageStore.cs
```

</details>

### Phase 4: Dispatch outcome and skip handling (P13, P14)

<details>
<summary>Tasks</summary>

1. P13: new `Scheduling/ScheduledDispatchOutcome.cs` (sealed record, `static ScheduledDispatchOutcome Dispatched`). The callback of `SchedulerOrchestrator.ProcessDueMessagesAsync` becomes `Func<IScheduledMessage, Type, object, CancellationToken, ValueTask<Either<EncinaError, ScheduledDispatchOutcome>>>` (replaced, no overload). Update `ScheduledMessageProcessor` and the callers in `SchedulerOrchestratorTests`, `SchedulerOrchestratorGuardTests`, `DeadLetterSourcesCaptureTests`, `ErrorMessageLeakTests`, `StorePayloadEncryptionTests`, `SchedulerCycleScenarios`, `DeadLetterSourcesEndToEndScenario` and the example in `ScheduledMessageProcessorLoadTests.md`. If #151 merged first, `IScheduledGroupExecution.DispatchAsync` changes here too. No behavior change.
2. P14: add `ScheduledDispatchOutcome.Skipped(string reasonCode)` and one method, `SchedulerOrchestrator.CompleteSkippedMessageAsync`, **the single hook of the skip path**:
   - one-shot → `_store.MarkAsSkippedAsync`; a `Left` goes to `MarkAsFailedAsync` with the store error code (Dilemma 8 A) and is never counted.
   - recurring → `HandleRecurringMessageAsync`, whose swallowed `Left`s are #4858: #4858 merges before P14.
   - a skip does not count in the dispatched total.
3. `Diagnostics/SchedulingConditionLog.cs`: 11111 skipped (message id, reason code, Information), 11112 condition failed (message id, error code, Warning, logged by the processor), 11113 recurring occurrence skipped (message id, reason code, Information), 11114 skip not persisted (message id, error code, Error).
4. Metrics: counter `encina.scheduling.condition.skipped` (tag: request type; the reason code is not a tag, its cardinality is the application's) on `SchedulingProcessorMetrics`.
5. Unit tests with `FakeTimeProvider` for every branch, including a `Left` from `MarkAsSkippedAsync` (retry count moves, not counted) and from the recurring reschedule.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: Encina issue #155, plan Phase 4 (P13, then P14). Store interface members are merged; #4858 is merged before P14.
TASK: Replace the dispatch callback result with ScheduledDispatchOutcome, then handle the Skipped outcome in CompleteSkippedMessageAsync with its logs and counter.
KEY RULES: a store Left is never counted as success; no EncinaError.Message in logs or storage; EventIds 11111-11114 inside MessagingScheduling; at most 15 files per pull request; CRAP <= 10.
REFERENCE FILES: src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs, ScheduledMessageProcessor.cs, src/Encina.Messaging/Diagnostics/SchedulingProcessorMetrics.cs
```

</details>

### Phase 5: Evaluation in the processor (P15)

<details>
<summary>Tasks</summary>

1. `ScheduledMessageProcessor`: one private method `RunMessageAsync(IServiceProvider scope, IScheduledMessage message, Type requestType, object request, CancellationToken ct)` used as the dispatch callback. It resolves `IScheduledMessageConditionEvaluator` and `IScheduledMessageDispatcher` from `scope` (the cycle scope, or the group scope of #151): a `Left` from the evaluator is returned (retry policy and dead letter), a skip returns `Skipped`, otherwise it dispatches. Exceptions reach the existing safety net of `TryProcessMessageAsync`.
2. Context restore: this method is the unit that the restore of #1164 (its pull request for the scheduled processor) wraps as a whole. If that is merged first, P15 puts the evaluation inside the restored work and adds a test that a condition sees the stored tenant and actor. If P15 merges first, the orchestrator records this requirement and test on #1164.
3. `MessagingServiceCollectionExtensions.RegisterScheduling`: `TryAddScoped<IScheduledMessageConditionEvaluator>(sp => new ScheduledMessageConditionEvaluator(sp))`. Conditions are registered by the application with `AddScoped`. DI test with `ValidateOnBuild` and `ValidateScopes`, with a condition depending on a scoped service.
4. Processor unit and guard tests; `SchedulerCycleScenarios` and its three `SchedulerCycleEF*Tests.cs` wrappers: a skipped message on a real database is not dispatched in the next cycle.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: Encina issue #155, plan Phase 5. Phase 4 is merged.
TASK: Evaluate conditions inside the processor's dispatch method and register the evaluator.
KEY RULES: never dispatch a message whose condition failed or skipped; conditions run in the same scope and request context as the handler; at most 15 files; CRAP <= 10.
REFERENCE FILES: src/Encina.Messaging/Scheduling/ScheduledMessageProcessor.cs, src/Encina.Messaging/MessagingServiceCollectionExtensions.cs, docs/plans/background-request-context-implementation-plan-1164.md
```

</details>

### Phase 6: Documentation and finalization (P16)

<details>
<summary>Tasks</summary>

1. `docs/features/scheduled-message-conditions.md` (contract, failure behavior, recurring behavior, idempotency of conditions), `src/Encina.Messaging/README.md`, `docs/INVENTORY.md`, `ROADMAP.md` if affected.
2. `changelog.d/155-scheduled-message-conditions.added.md`.
3. Load and benchmark justification files (`.md`): evaluation is one call per due message inside a sequential cycle.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT: Encina issue #155, plan Phase 6. Phases 1 to 5 are merged.
TASK: Document conditional execution and add the changelog fragment and justification files.
KEY RULES: documentation through docs-writer; state that a condition and the handler are not atomic (the state can change between them).
REFERENCE FILES: src/Encina.Messaging/README.md, changelog.d/README.md
```

</details>

### Per-file coverage targets

| File | unit | guard | contract | integration | Justification |
| --- | ---: | ---: | ---: | ---: | --- |
| `ScheduledConditionDecision.cs` | 100 | 80 | - | - | Guard tests drive every invalid code |
| `ScheduledMessageConditionEvaluator.cs` | 95 | 40 | 80 | - | Contract tests pin order and short circuit; guard tests pass null arguments |
| Three condition interfaces | 0 | 0 | 0 | - | No executable code |
| `SchedulerOrchestrator.cs` | 90 | 30 | - | - | Keeps the manifest targets |
| `ScheduledDispatchOutcome.cs` | 100 | 40 | - | - | Guard tests pass an invalid reason code to `Skipped` |
| `ScheduledMessageProcessor.cs` | 85 | 15 | - | - | Condition and dispatch paths run in processor unit tests |
| `MessagingServiceCollectionExtensions.cs` | 95 | 60 | - | 70 | Keeps the manifest targets |
| `Diagnostics/SchedulingConditionLog.cs` | 90 | 0 | - | - | Internal source-generated methods, not reachable from guard tests |
| ADO and Dapper `ScheduledMessageStore*.cs` | - | 10 ADO, 9 Dapper | - | 90 | Keeps the manifest targets; new method has guard and integration tests |
| `ScheduledMessageStoreEF.cs` | - | 5 | - | 90 | Guard tests call the new method with an empty id and blank code |
| `ScheduledMessageStoreMongoDB.cs` | 92 | 10 | - | 95 | Keeps the manifest targets |
| `InstrumentedScheduledMessageStore.cs` | 76 | 71 | - | - | Keeps the manifest targets; the new member has unit and guard tests |
| `FakeScheduledMessageStore.cs` | 80 | 40 | - | - | Unit and guard tests call the new method |
| Provider `ScheduledMessage.cs`, `ScheduledMessageConfiguration.cs` | 90 | 0 | - | - | Properties only |

---

## Research

### Relevant Standards & Specifications

| Reference | Relevance |
|-----------|-----------|
| `AGENTS.md` sections 3, 5, 6 | ROP, errors never swallowed, 10 providers, cross-cutting check |
| ADR-001, ADR-006 | Either results |
| ADR-062 | Error categories of the new codes |
| ADR-021 | EventIds inside the registered range |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `SchedulerOrchestrator` | `src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs` | Evaluation point and outcomes |
| `CompiledExpressionScheduledMessageDispatcher` | same folder | Cached typed delegate pattern |
| `IScheduledMessageRetryPolicy`, `DeadLetterSourceCapture` | `src/Encina.Messaging/` | Failure path of a condition |
| `SchedulingProcessorMetrics` | `src/Encina.Messaging/Diagnostics/` | Skip counter |
| `SchedulerCycleScenarios` | `tests/Encina.IntegrationTests/Infrastructure/EntityFrameworkCore/Scheduling/` | End-to-end cycle |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` (`MessagingScheduling`, 11100-11199) | **11111-11114** | Used on main: 11100-11106, 11120-11125. Held by plans: 11107-11108 (#159), 11126-11189 (#1222 family), 11190-11192 (#739). #151 takes 11109-11110, #156 takes 11115-11118. Add the registry row in P14 and re-check open plans first |

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Messaging production | 10 | 6 new |
| Provider production | 36 | Entities, stores, scripts |
| Observability and testing packages | 5 | Decorator and fakes |
| Tests and test infrastructure | 34 | Integration on 10 providers |
| Documentation, manifests, PublicAPI, changelog | 26 | |

---

## Combined AI Agent Prompts

<details>
<summary><strong>All phases</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10, pre-1.0, no backward compatibility. Rules in AGENTS.md. Issue #155, plan docs/plans/scheduling-conditional-execution-implementation-plan-155.md. Confirm the maintainer's answers to Dilemmas 2 to 8 before starting.
IMPLEMENTATION OVERVIEW: (P1) contracts and evaluator; (P2-P9) SkipReason column and MarkAsSkippedAsync on 10 providers (PostgreSQL stores list their SELECT columns); (P10-P12) interface members; (P13-P14) dispatch outcome and the skip hook; (P15) evaluation in the processor; (P16) docs.
KEY PATTERNS: a condition Left fails the message; skips never dispatch; reason codes only; EventIds 11111-11114; both SQL scripts; shared [Collection] fixtures; at most 15 files per pull request.
REFERENCE FILES: src/Encina.Messaging/Scheduling/, src/Encina.ADO.SqlServer/Scheduling/, src/Encina.EntityFrameworkCore/Scheduling/
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | A condition checks current state; the application may cache inside it |
| 2 | OpenTelemetry | ✅ Include | Skip counter and store span |
| 3 | Structured Logging | ✅ Include | EventIds 11111-11114 |
| 4 | Health Checks | ❌ N/A | No new dependency |
| 5 | Validation | ✅ Include | Reason code format validated |
| 6 | Resilience | ✅ Include | A failing condition uses the existing retry policy and dead letter |
| 7 | Distributed Locks | ⏭️ Defer | The cycle lock of #716 covers evaluation |
| 8 | Transactions | ❌ N/A | One single-row write per outcome; condition and handler are not atomic, documented |
| 9 | Idempotency | ⏭️ Defer | A re-run evaluates again; #735 covers duplicate dispatch |
| 10 | Multi-Tenancy | ⏭️ Defer | Tenant restore at dispatch is #739 and #1164; conditions then run under it |
| 11 | Module Isolation | ⏭️ Defer | #747 |
| 12 | Audit Trail | ⏭️ Defer | #749; the skip reason is the evidence it can record |

---

## Prerequisites & Dependencies

- #4858 (a store `Left` on an outcome write still counts as success) merges before P14: the skip of a recurring message goes through `HandleRecurringMessageAsync`.
- #1164's scheduled-processor change is not a prerequisite; Phase 5 task 2 says who adds the restored-context test in each order.
- P1 to P13 have no prerequisite.
- Same files as #1222, #735, #739, #1164 (plan PR #4814), #716, #151 and #156. Deliver one at a time and rebase.
- #156 starts its orchestrator work after P14. This plan owns the skip path; #156 owns what a skipped chain step does and edits `CompleteSkippedMessageAsync` for it.

---

## Next Steps

1. The maintainer answers Dilemmas 2 to 8 when work starts.
2. Adversarial review of choices 1, 9 and 10, then the `Verified` lines.
3. Open a follow-up so the statistics of #159 count skipped messages separately.
