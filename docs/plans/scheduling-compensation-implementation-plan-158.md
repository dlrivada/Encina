# Implementation Plan: Scheduled message compensation (undo)

> **Issue**: [#158](https://github.com/dlrivada/Encina/issues/158)
> **Type**: Feature (milestone v0.18.0)
> **Complexity**: High (one envelope column and one atomic store member on all 10 database providers, a new failure branch in the orchestrator)
> **Estimated Scope**: about 500 lines of production code and 2,300 lines of tests, documentation and manifests; 15 pull requests, each at most 15 files and 1,500 changed lines
> **Family**: scheduling-2 (#151 grouping, #155 conditions, #156 chaining, #157 retry strategies, #158 compensation)

---

## Summary

A message can be scheduled with a **compensation**: a second request that is scheduled when the first one has failed for good (dead letter). It is for single-message undo; multi-step workflows stay sagas.

Checked against `origin/main` (`d8d526bdd`, 2026-12-04):

- No compensation member, column, type or API exists in scheduling.
- A message is dead-lettered in `SchedulerOrchestrator.MarkAsFailedAsync`, when `IScheduledMessageRetryPolicy.Compute` returns `IsDeadLettered`. The dead letter capture runs first; a retryable capture failure leaves the row untouched so it runs again.
- `IsDeadLettered` is not persisted today (only `NextRetryAtUtc = null` and the retry count). Compensation needs a dead letter that happens exactly once, so this plan requires the persisted dead letter of the #157 plan.
- `IScheduledMessageStore` has no operation that writes two rows atomically. `ScheduledMessageStoreEF` commits in `SaveChangesAsync`; ADO and Dapper write at once and join the scope transaction; MongoDB uses the session of `IMongoSessionAccessor`.
- The dispatcher accepts any `IRequest<TResponse>` or `INotification`, so the issue's `where TRequest : IRequest<Unit>` constraint is narrower than the scheduler.
- Cancelling deletes the row; a recurring message that exhausts its retries stops being due.

**What is delivered**: `ScheduleWithCompensationAsync`, an envelope column, an atomic dead-letter-and-compensate store member on the 10 providers, orchestrator handling, observability and documentation.

**Not delivered**: compensation of a compensation, compensations of earlier steps of a chain (that is a saga), a compensation query API.

**Provider category**: Database (10): ADO.NET x3, Dapper x3, EF Core x3 (SqlServer, PostgreSQL, MySQL), MongoDB.

**Affected packages**: `Encina.Messaging`, the six ADO.NET and Dapper packages, `Encina.EntityFrameworkCore`, `Encina.MongoDB`, `Encina.OpenTelemetry` (decorator), `Encina.Testing.Fakes`, `Encina.Testing.Bogus`, `Encina.Testing.FsCheck`.

---

## Design Choices

<details>
<summary><strong>1. Where the compensation is kept and how it runs (Dilemma 1)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One `CompensationContent` envelope column on the original row; at dead letter a new row is scheduled for the compensation** | The due query is unchanged; the compensation gets normal retries, dead letter and metrics | Its state is read from a second row |
| **B) The issue's design: `CompensationPayload`, `CompensationType` and `CompensationStatus` on the row, which becomes due again to run the compensation** | One row shows everything | The due query of all 10 stores, the retry counter and the dead letter must serve two requests on one row |
| **C) Create a dormant compensation row at scheduling time and activate it at dead letter** | The compensation is visible early | Dormant rows need a state, cancellation cascade and purge rules |

### Chosen Option: **A — envelope, new row** (recommended, pending the maintainer)

### Rationale

- A wins when the compensation should behave like any scheduled message. B wins when operators must see one record per business operation. C wins when compensations must be listed before they are needed.

</details>

<details>
<summary><strong>2. Atomicity of the dead letter and the compensation (Dilemma 2)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One store operation in one transaction: SQL transaction, EF changes saved together, MongoDB multi-document transaction** | Never a dead letter without its compensation, or the reverse | MongoDB needs a replica set; ten implementations manage a transaction |
| **B) Insert the compensation row if absent (fixed id), then record the dead letter, without a transaction** | Works on a standalone MongoDB; simple | The compensation can run while the original is not yet marked; the original may run again meanwhile |

### Chosen Option: **A — one transaction** (recommended, pending the maintainer)

### Rationale

- A wins when the undo must never race the original. B wins when standalone MongoDB must be supported. Under A a standalone MongoDB cannot deliver a compensation, so it is refused at scheduling (choice 14). Under B the refusal member of choice 14 is not needed. Same question as Dilemma 2 of #156; answer them together.

</details>

<details>
<summary><strong>3. A compensation that cannot be scheduled is never lost silently</strong></summary>

**Class:** Settled
**Settled by:** AGENTS.md section 3 (a `Left` from a store inside an orchestrator fails the operation and is never swallowed).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A retryable `Left` never records the dead letter without the compensation and is never reported as success (#4858); an unreadable envelope (can never succeed) records the dead letter with `ErrorMessage` = `scheduling.invalid_compensation` and logs an error** | The loss is either prevented or durably recorded on the row | The write must be tried again (choice 15) |
| **B) Record the dead letter and only log the failed compensation** | No re-run | The undo is lost without a durable record |

### Chosen Option: **A — never lose it silently**

### Rationale

- B reports a finished failure while the compensation never exists. Handlers of compensated messages must be idempotent; the docs say so.

</details>

<details>
<summary><strong>4. Retries of the compensation (Dilemma 3)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) An ordinary scheduled message: the retry policy of its type (#157), then dead letter** | One behavior; transient failures of the undo are retried | The undo may run late |
| **B) One attempt, then dead letter** | Failures surface at once | A transient outage leaves the operation undone |

### Chosen Option: **A — normal retries** (recommended, pending the maintainer)

### Rationale

- A wins for refunds and releases against remote services. B wins when a repeated undo is dangerous and a person must decide. Both move an exhausted compensation to the dead letter queue (issue task "Handle compensation failures").

</details>

<details>
<summary><strong>5. Which failures trigger it (Dilemma 4)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Every dead letter of the message, including unknown type, deserialization failure or a failing condition (#155)** | Whatever was reserved at scheduling time is released | A handler that never ran is "undone" |
| **B) Only when the handler ran and returned a failure** | Undo only after an attempt | A message that cannot be read keeps its side effects |

### Chosen Option: **A — every dead letter** (recommended, pending the maintainer)

### Rationale

- A wins when the compensation releases something taken before scheduling. B wins when it reverses effects of the handler. A skipped message (#155) is not a failure and never triggers in either.

</details>

<details>
<summary><strong>6. Recurring and cancelled messages (Dilemma 5)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One-time messages only; the recurring API takes no compensation; cancel compensates nothing** | No question of which occurrence is undone | Cancelling a reservation needs an explicit command |
| **B) A recurring message that dead-letters also compensates** | Covers periodic jobs | Earlier successful runs are not undone, which can surprise |
| **C) Cancelling also runs the compensation** | One call releases everything | `CancelAsync` gets side effects |

### Chosen Option: **A — one-time, dead letter only** (recommended, pending the maintainer)

### Rationale

- A wins while recurrence is being redesigned (#133, #1222). B wins when recurring jobs reserve resources. C wins when cancellation means "undo the operation".

</details>

<details>
<summary><strong>7. Public API (Dilemma 6)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `ScheduleWithCompensationAsync(request, compensation, executeAt or delay)` on `SchedulerOrchestrator`, constraints `where : class`** | Small and consistent with `ScheduleAsync` | A compensation cannot be attached to other APIs |
| **B) A also with `IScheduledMessageWithCompensation<TRequest, TCompensation>` (the issue's interface)** | A request can carry its own undo | A second way to express the same thing |

### Chosen Option: **A — orchestrator method** (recommended, pending the maintainer)

### Rationale

- A wins when the undo depends on the call site. B wins when the request type always defines its undo.

</details>

<details>
<summary><strong>8. Visibility of the compensation (Dilemma 7)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) No status column: the compensation row has a fixed id stored in the envelope; logs, counter and rows show its state** | No extra write | Needs the id to correlate |
| **B) A `CompensationStatus` column (`None`, `Pending`, `Executed`, `Failed`) updated on the original** | Query one row | A second write when the compensation ends, on all providers |

### Chosen Option: **A — derive from the row** (recommended, pending the maintainer)

### Rationale

- A wins for operations that follow logs and metrics. B wins when a user interface lists operations with their undo state.

</details>

<details>
<summary><strong>9. Replaying the dead letter of a compensated message (Dilemma 8)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Capture as today; document that a replay repeats an operation that was undone** | No change to the queue | An operator can redo a refunded payment |
| **B) Mark the captured dead letter as compensated and refuse replay without an explicit force flag** | Prevents the accident | New field in dead letter capture and replay (also changed by #1164) |

### Chosen Option: **A — document** (recommended, pending the maintainer)

### Rationale

- A wins when replays are reviewed by people who read the runbook. B wins when replays are automated or in bulk.

</details>

<details>
<summary><strong>10. The original failure is still recorded</strong></summary>

**Class:** Settled
**Settled by:** AGENTS.md section 3 (a failed operation ends in retry or dead letter; compensation does not turn it into a success).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The original is captured and dead-lettered whether or not the compensation succeeds** | Failures stay visible | Two entries for one incident if the compensation also fails |
| **B) Drop the original once compensated** | Fewer entries | The failure disappears |

### Chosen Option: **A — keep it**

### Rationale

- B hides a failure.

</details>

<details>
<summary><strong>11. Serialization</strong></summary>

**Class:** Settled
**Settled by:** #3780 (the payload uses the runtime type through `IMessageSerializer.SerializeAsRuntimeType`, so encryption applies) and AGENTS.md section 3 (no plaintext leak into logs).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The compensation is serialized with `IMessageSerializer` at scheduling; the row's `Content` copies the string** | Encrypted types stay encrypted | The envelope nests a string |
| **B) Serialize the object with `System.Text.Json` inside the envelope** | Simpler | Bypasses encryption |

### Chosen Option: **A — serializer**

### Rationale

- The compensation row copies tenant and persisted context of the original when those members exist (#739, #1164).

</details>

<details>
<summary><strong>12. Provider scope</strong></summary>

**Class:** Settled
**Settled by:** AGENTS.md section 5 (every provider-dependent feature on all 10 database providers).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Column and operation on all 10** | Coherent | Eight store pull requests |
| **B) EF Core first** | Faster | Breaks the provider rule |

### Chosen Option: **A — all 10**

### Rationale

- `IScheduledMessageFactory.Create` keeps its signature; the orchestrator sets `CompensationContent` after creating the message.

</details>

<details>
<summary><strong>13. A repeated compensation write succeeds without a duplicate</strong></summary>

**Class:** Settled
**Settled by:** AGENTS.md sections 3 and 6 (function 9, idempotency: a duplicate must not fail the operation forever).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Repeating the write succeeds: the compensation is made pending once, never twice, and the dead letter is recorded if not already recorded** | The operation can be repeated safely | The second attempt adds nothing |
| **B) A duplicate is an error that rolls both writes back** | Simple insert | Every later cycle fails the same way and runs the handler again, forever |

### Chosen Option: **A — idempotent**

### Rationale

- A repeated write happens after a revived row (#146) or a lost commit acknowledgement. What "made pending once" means follows Dilemma 1: under its option A a row with the fixed id that exists counts as scheduled; under B the status is set only if not already set; under C the dormant row is activated if it is still dormant. The phases below describe option A. Giving a revived message a second compensation would need a new id and belongs to whatever adds revival.

</details>

<details>
<summary><strong>14. A compensation is accepted only where it can be delivered</strong></summary>

**Class:** Settled
**Settled by:** AGENTS.md section 3 (a `Left` is never swallowed and fails the operation; here the operation that cannot be carried out is the scheduling of the compensation).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `ScheduleWithCompensationAsync` asks the store and returns `Left` when the deployment cannot perform the write** | The problem appears at scheduling, before any side effect | One more store member |
| **B) Accept it and, at dead-letter time, record the dead letter with a durable error code and no compensation (as choice 3 does for an unreadable envelope)** | No new member; no repeated handler runs | Accepts an undo already known to be undeliverable: the caller believes it exists |
| **C) Accept it and keep retrying the write** | No new member | A permanent failure treated as retryable: the failing handler (a payment, for example) runs on every poll |

### Chosen Option: **A — refuse at scheduling**

### Rationale

- B and C tell the caller that a compensation was scheduled when it cannot be. With a transaction (Dilemma 2 A) a standalone MongoDB is the deployment that cannot; `MongoSessionAccessor` already classifies it. Without a transaction every deployment can and the check always succeeds.

</details>

<details>
<summary><strong>15. How a failed compensation write is tried again (Dilemma 9)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Leave the row untouched; it is due again at the next `ProcessingInterval`, as a failed dead letter capture is today** | No new member or state | No growing backoff: the handler runs again every interval while the store keeps failing |
| **B) Postpone the row with a growing `NextRetryAtUtc` without counting a retry (new store member)** | The handler runs less often during an outage | Ten more implementations; the handler still runs again |
| **C) Persist "compensation pending" and retry only the write, never the handler (new column and path)** | No repeated side effects | The largest change; a second state machine on the row |

### Chosen Option: **A — next interval** (recommended, pending the maintainer)

### Rationale

- A wins when store failures are short and handlers are idempotent. B wins when outages are long. C wins when the handler's side effects must not repeat. B and C add provider pull requests like Phase 2.
- The same applies to any store `Left` on the failure path today: there is no backoff.

</details>

---

## Implementation Phases

**Delivery order** (every pull request builds on its own; concrete members first, interfaces last):

| PR | Content | Files | Lines (est.) |
| --- | --- | ---: | ---: |
| P1 | Envelope, codec, error codes | 8 | 350 |
| P2-P7 | ADO and Dapper, one provider each | 11 ADO, 10 Dapper | 350 |
| P8, P9 | EF Core, MongoDB | 9, 8 | 350 |
| P10 | `IScheduledMessage.CompensationContent`, non-provider implementers, fake store copy | 14 | 250 |
| P11, P12 | `AddAsync` writes through the interface member: ADO and MongoDB, then Dapper | 12, 9 | 200 |
| P13 | Store interface members, decorator, fake | 11 | 350 |
| P14 | API, runner, orchestrator, logs, counter | 14 | 1,100 |
| P15 | Documentation and finalization | 8 | 300 |

#157's persisted dead letter (it closes #4876) and the #4858 fix merge before P2.

**Implementers and callers per interface change** (searched in `src/` and `tests/`; test substitutes compile unchanged):

| PR | Change | Must compile or be edited in that PR |
| --- | --- | --- |
| P10 | `IScheduledMessage` gains `CompensationContent` | Eight provider entities (property added in P2 to P9); both `FakeScheduledMessage` classes (`Testing.Fakes`, `Testing.Bogus`), `ArbitraryScheduledMessage`, two `BenchmarkScheduledMessage`; no caller changes |
| P13 | `IScheduledMessageStore` gains two members | Eight provider stores (done), `InstrumentedScheduledMessageStore`, `FakeScheduledMessageStore`; no other implementer exists |
| P14 | Optional constructor parameter on `SchedulerOrchestrator` | Only the PublicAPI line: the container path and the eight test files that construct it compile unchanged |

### Phase 1: Envelope and codec (P1)

<details>
<summary>Tasks</summary>

In `src/Encina.Messaging/Scheduling/Compensation/`, namespace `Encina.Messaging.Scheduling`:

1. `ScheduledCompensation.cs`: internal sealed record `(Guid Id, string RequestType, string Content)`.
2. `ScheduledCompensationCodec.cs`: internal static; `string Serialize(ScheduledCompensation value)`; `Either<EncinaError, ScheduledCompensation> Deserialize(string content)`; failure code `scheduling.invalid_compensation` (`ErrorCategory.Internal`) with a constant message. If #156 merged, reuse its envelope helpers instead of a second codec.
3. `SchedulingErrorCodes`: `InvalidCompensation`, `CompensationFailed`, `CompensationUnavailable` (ADR-062).
4. Unit and FsCheck round-trip tests; manifest; PublicAPI.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina issue #158, plan docs/plans/scheduling-compensation-implementation-plan-158.md. Confirm Dilemmas 1 to 9 first; the persisted dead letter (#4876) and the #4858 fix must be merged.
TASK: Add the compensation envelope, its codec and error codes.
KEY RULES: never throw for bad stored data; never put payload content in errors or logs; ADR-062 categories; PublicAPI and manifest through mechanical-fixer.
REFERENCE FILES: src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs, src/Encina.Messaging/Serialization/
```

</details>

### Phase 2: ADO.NET and Dapper stores (P2 to P7)

<details>
<summary>Tasks</summary>

1. `Scheduling/ScheduledMessage.cs`: `public string? CompensationContent { get; set; }`.
2. `Scripts/004_CreateScheduledMessagesTable.sql` and `000_CreateAllTables.sql`: `CompensationContent` nullable large text (`NVARCHAR(MAX)`, `TEXT`, `LONGTEXT`, casing as each script).
3. Column lists. SQL Server and MySQL select `*`; the ADO mappers read the column. **PostgreSQL lists columns**: add `compensationcontent` to the `SELECT` of `Encina.ADO.PostgreSQL` (and to `MapToScheduledMessage`) and of `Encina.Dapper.PostgreSQL`, in the existing overload and in the #157 overload. A missing column in Dapper is silent and would lose the undo.
4. `AddAsync` writes the column. Before P10 the interface has no member, so ADO adds the parameter as `(message as ScheduledMessage)?.CompensationContent`; Dapper, which passes `message` itself today, passes an explicit parameter object with the same cast.
5. Store: `public Task<Either<EncinaError, Unit>> MarkAsDeadLetteredAndCompensateAsync(Guid failedMessageId, string errorMessage, IScheduledMessage compensation, CancellationToken cancellationToken = default)`: when the accessor has a transaction, join it, otherwise `OpenAsync` and `BeginTransactionAsync`. Insert the compensation only if its id is absent (`IF NOT EXISTS` on SQL Server, `ON CONFLICT DO NOTHING` on PostgreSQL, `ON DUPLICATE KEY UPDATE Id = Id` on MySQL), record the dead letter as `MarkAsDeadLetteredAsync` does (#157) only if not already dead-lettered, and commit. On failure return `scheduling.compensation_failed`; roll back only a transaction the store opened (a joined one belongs to its owner and, on PostgreSQL, is unusable until the owner rolls it back).
6. `public Task<Either<EncinaError, Unit>> EnsureCompensationSupportedAsync(CancellationToken cancellationToken = default)`: success for every SQL provider.
7. ADO pull requests update `tests/Encina.TestInfrastructure/Schemas/` and `AdoSchemaBuilder.cs`; Dapper pull requests update `DapperSchemaBuilder.cs`.
8. Integration tests with `[Collection("{ADO|Dapper}-{Db}")]`: **add a message with a compensation, read it with `GetDueMessagesAsync` and find the content**; both writes visible after success; a second call with the same ids succeeds and adds nothing; a rolled-back outer transaction keeps neither. Guard tests; PublicAPI; manifest.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Encina issue #158, plan Phase 2. One provider per pull request, ADO before Dapper of the same database.
TASK: Add the column, write and read it, and add concrete MarkAsDeadLetteredAndCompensateAsync and EnsureCompensationSupportedAsync.
KEY RULES: both SQL scripts; PostgreSQL SELECT lists include the column; the write is idempotent; only async database calls with the CancellationToken; never roll back or dispose what the store does not own; TimeProvider; shared fixtures; guard tests in Encina.GuardTests.
REFERENCE FILES: src/Encina.Dapper.SqlServer/Scheduling/ScheduledMessageStoreDapper.cs, src/Encina.ADO.SqlServer/Scheduling/ScheduledMessageStoreADO.cs
```

</details>

### Phase 3: EF Core and MongoDB (P8, P9)

<details>
<summary>Tasks</summary>

1. P8: entity property and mapping (`AddAsync` already requires the EF entity). `MarkAsDeadLetteredAndCompensateAsync` adds the compensation if its id is absent and changes the original if not already dead-lettered; one `SaveChangesAsync` commits both atomically. The member alone is not a commit: the caller (the runner of P14) uses it in **its own DI scope**, so its own `DbContext`, and calls `SaveChangesAsync` there. A failed save therefore cannot lose other messages' outcomes or leave a tracked entity in the batch context, and success is reported only after the save returns `Right`. `EnsureCompensationSupportedAsync` succeeds. Tests on SqlServer, PostgreSQL and MySQL: round trip through `GetDueMessagesAsync`; a failed save leaves neither; a second message's pending outcome in another context still saves.
2. P9: document property; the member takes a lease from `IMongoSessionAccessor.BeginOrJoinAsync`, upserts the compensation with `$setOnInsert` (a duplicate-key error would abort the transaction), records the dead letter, and commits when it owns the lease. `EnsureCompensationSupportedAsync` pings, reads `MongoSessionAccessor.EffectiveClusterType` and returns `Left` (`TransactionErrors.NotSupportedCode`) for a standalone or still unknown deployment. Tests use `[Collection(MongoDbReplicaSetCollection.Name)]` (it exists in `Infrastructure/MongoDB/ReadWriteSeparation/`) and `[Collection("MongoDB")]` for the standalone refusal, plus the round trip.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: Encina issue #158, plan Phase 3.
TASK: Implement the atomic operation in the EF Core and MongoDB stores with their column and property.
KEY RULES: EF commits only through SaveChangesAsync; the write is idempotent; MongoDB transactions through IMongoSessionAccessor; standalone is refused; shared fixtures.
REFERENCE FILES: src/Encina.EntityFrameworkCore/Scheduling/ScheduledMessageStoreEF.cs, src/Encina.MongoDB/Scheduling/ScheduledMessageStoreMongoDB.cs, src/Encina.MongoDB/ (MongoSessionAccessor.cs), tests/Encina.IntegrationTests/Infrastructure/MongoDB/ReadWriteSeparation/MongoDbReplicaSetCollection.cs
```

</details>

### Phase 4: Interfaces (P10 to P13)

<details>
<summary>Tasks</summary>

1. P10: `string? CompensationContent { get; set; }` on `IScheduledMessage`; `FakeScheduledMessage` (including `Clone`), the field-by-field copy in `FakeScheduledMessageStore.AddAsync`, `ScheduledMessageFaker`, `ArbitraryScheduledMessage` and the two `BenchmarkEntityFactory.cs`.
2. P11 and P12: replace the `as ScheduledMessage` cast in the six ADO and Dapper `AddAsync` with `message.CompensationContent`, and add the field to the copy in `ScheduledMessageStoreMongoDB.AddAsync`; a test adds a foreign `IScheduledMessage` implementation and reads the content back.
3. P13: `MarkAsDeadLetteredAndCompensateAsync` and `EnsureCompensationSupportedAsync` on `IScheduledMessageStore`, documented (atomic and idempotent; durable only after `SaveChangesAsync`); `InstrumentedScheduledMessageStore` (span `encina.scheduling.compensate`) and `FakeScheduledMessageStore`; contract tests.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: Encina issue #158, plan Phase 4. The 8 store pull requests are merged.
TASK: Add the interface members and update every implementer; contract tests call the fake and the wrapper.
KEY RULES: IScheduledMessageFactory unchanged; public API through mechanical-fixer; at most 15 files per pull request.
REFERENCE FILES: src/Encina.Messaging/Scheduling/IScheduledMessageStore.cs, src/Encina.OpenTelemetry/MessagingStores/InstrumentedScheduledMessageStore.cs, src/Encina.Testing.Fakes/Stores/FakeScheduledMessageStore.cs
```

</details>

### Phase 5: API and orchestrator (P14)

<details>
<summary>Tasks</summary>

1. `SchedulerOrchestrator.ScheduleWithCompensationAsync<TRequest, TCompensation>(TRequest request, TCompensation compensation, DateTime executeAt, CancellationToken ct = default)` and a `TimeSpan delay` overload, both `where : class`, returning the message id; the compensation id is fixed here. Both first call `EnsureCompensationSupportedAsync` and return its `Left` (choice 14).
2. How the scope factory arrives: `SchedulerOrchestrator` gains an optional last constructor parameter `IServiceScopeFactory? scopeFactory = null`, as `deadLetterCapture` is optional today. The container supplies it (the registration `AddScoped<SchedulerOrchestrator>` is unchanged), and the existing constructions in the eight test files compile unchanged. A required parameter would break them and push P14 over 15 files. **A null factory fails closed**: `ScheduleWithCompensationAsync` returns `Left` (`scheduling.compensation_unavailable`, `ErrorCategory.Internal`), and a due row that carries `CompensationContent` and is about to be dead-lettered is **not** dead-lettered: it stays untouched, 11198 is logged with that code and the failure is reported as for any other compensation `Left`. Only a hand-built orchestrator can reach this. PublicAPI changes the constructor line; unit and guard tests cover both null paths.
3. `Compensation/ScheduledCompensationRunner.cs` (internal; `IServiceScopeFactory`, factory, `TimeProvider`): on a dead letter of a one-time row with `CompensationContent`, builds the compensation row (fixed id, due now, the copied content), then **in its own scope** calls the member and `SaveChangesAsync`. It logs and counts success only after both return `Right`. `MarkAsFailedAsync` calls it after the dead letter capture; otherwise `MarkAsDeadLetteredAsync` as before. A `Left` is reported as the #4858 fix defines, never as success, and the row is retried per choice 15; an unreadable envelope follows choice 3. This keeps orchestrator methods at CRAP 10 or less.
4. `Diagnostics/SchedulingCompensationLog.cs`: 11197 compensation scheduled (two ids), 11198 compensation not scheduled (id, error code), 11199 compensation unreadable (id). Counter `encina.scheduling.compensations` tagged `outcome`.
5. Unit tests with `FakeTimeProvider` (including a failed save with a second message in the batch: the other outcome is kept and no success is logged), guard tests, DI test with `ValidateOnBuild` and `ValidateScopes`, a `SchedulerCycleScenarios` case: fail until dead letter, then the compensation runs.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: Encina issue #158, plan Phase 5. Envelope, stores and interfaces are merged.
TASK: Add ScheduleWithCompensationAsync, the runner, logs and counter.
KEY RULES: never a dead letter without the compensation row when it can still be scheduled; the scope factory is an optional constructor parameter and a null one fails closed; success only after the commit, in the runner's own scope (#4858); refuse unsupported deployments; capture before the dead letter; no EncinaError.Message or payload in logs; EventIds 11197-11199; TimeProvider only; CRAP <= 10.
REFERENCE FILES: src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs, src/Encina.Messaging/MessagingServiceCollectionExtensions.cs
```

</details>

### Phase 6: Documentation and finalization (P15)

<details>
<summary>Tasks</summary>

1. `docs/features/scheduled-message-compensation.md` (usage, idempotent handlers, replay warning, MongoDB replica set, comparison with sagas), `src/Encina.Messaging/README.md`, `docs/INVENTORY.md`, ADR (number assigned when opened).
2. `changelog.d/158-scheduled-message-compensation.added.md`; load and benchmark justification files.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT: Encina issue #158, plan Phase 6.
TASK: Document compensation, write the ADR, the changelog fragment and justification files.
KEY RULES: documentation through docs-writer; no ADR number invented.
REFERENCE FILES: docs/architecture/adr/index.md, src/Encina.Messaging/README.md
```

</details>

### Per-file coverage targets

| File | unit | guard | contract | property | integration | Justification |
| --- | ---: | ---: | ---: | ---: | ---: | --- |
| `ScheduledCompensation.cs` | 0 | 0 | - | - | - | Positional internal record, no executable lines of its own |
| `ScheduledCompensationCodec.cs` | 100 | 0 | - | 70 | - | Round-trip property; internal |
| `ScheduledCompensationRunner.cs` | 95 | 0 | - | - | 70 | Internal; the cycle scenario runs it on a database |
| `SchedulerOrchestrator.cs` | 90 | 30 | - | - | - | Keeps the manifest targets |
| `Diagnostics/SchedulingCompensationLog.cs` | 90 | 0 | - | - | - | Internal source-generated methods |
| ADO and Dapper `ScheduledMessageStore*.cs` | - | 10 ADO, 9 Dapper | - | - | 90 | Keeps the manifest targets |
| `ScheduledMessageStoreEF.cs` | - | 5 | - | - | 90 | New member guard tests |
| `ScheduledMessageStoreMongoDB.cs` | 92 | 10 | - | - | 95 | Keeps the manifest targets |
| `InstrumentedScheduledMessageStore.cs` | 76 | 71 | - | - | - | Keeps the manifest targets |
| `FakeScheduledMessageStore.cs` | 80 | 40 | 60 | - | - | Contract tests drive the new members |
| Provider `ScheduledMessage.cs` (8) | 90 | 0 | - | - | - | One auto property; nothing for guard tests |
| `ScheduledMessageConfiguration.cs` | 90 | 0 | - | - | - | Mapping run by the model build; no argument check |
| `FakeScheduledMessage.cs` | 90 | 0 | - | - | - | Property and `Clone`; no parameters |
| `ScheduledMessageFaker.cs` | 95 | 28 | - | - | - | Keeps the manifest targets |
| `ArbitraryMessages.cs` | 70 | 0 | - | - | - | One property on the scheduled message type |
| `SchedulingErrorCodes` (in `SchedulerOrchestrator.cs`) | - | - | - | - | - | Constants, covered by the orchestrator row |

No DI registration changes: the container already supplies `IServiceScopeFactory`, and the orchestrator creates the runner.

---

## Research

### Relevant Standards & Specifications

| Reference | Relevance |
|-----------|-----------|
| Compensating Transaction pattern (Microsoft architecture guide) | Undo is a new action, idempotent, may fail |
| `AGENTS.md` sections 3, 5, 6 | ROP, errors never swallowed, providers |
| ADR-021, ADR-062 | EventIds and error categories |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `SchedulerOrchestrator.MarkAsFailedAsync` | `src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs` | Dead letter path |
| `DeadLetterSourceCapture` | `src/Encina.Messaging/DeadLetter/` | Unchanged capture of the original |
| `IMessageSerializer` | `src/Encina.Messaging/Serialization/` | Payload of the compensation |
| `IDbTransactionAccessor` | `src/Encina.Messaging/Transactions/` | Join the scope transaction |
| `IMongoSessionAccessor` | `Encina.MongoDB` | Session of the scope |
| `SchedulerCycleScenarios` | `tests/Encina.IntegrationTests/Infrastructure/EntityFrameworkCore/Scheduling/` | End-to-end scenario |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` (`MessagingScheduling`, 11100-11199) | **11197-11199** | Used on main: 11100-11106, 11120-11125. Held by plans: 11107-11108 (#159), 11109-11118 (#151, #155, #156), 11126-11189 (#1222 family), 11190-11192 (#739), 11193-11194 (#749), 11195-11196 (#157). Add the registry row in P12 and re-check open plans first |

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Messaging production | 8 | 4 new |
| Provider production | 36 | Entities, stores, scripts |
| Observability and testing packages | 5 | Decorator and fakes |
| Tests and test infrastructure | 34 | Integration on 10 providers |
| Documentation, manifests, PublicAPI, changelog | 28 | |

---

## Combined AI Agent Prompts

<details>
<summary><strong>All phases</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10, pre-1.0, no backward compatibility. Rules in AGENTS.md. Issue #158, plan docs/plans/scheduling-compensation-implementation-plan-158.md. Confirm Dilemmas 1 to 9; the persisted dead letter of #157 (closes #4876) and the #4858 fix are prerequisites.
IMPLEMENTATION OVERVIEW: (P1) envelope; (P2-P9) column and atomic idempotent operation on 10 providers; (P10-P13) interfaces; (P14) API and orchestrator; (P15) docs and ADR.
KEY PATTERNS: a compensation is scheduled with the dead letter or not dead-lettered yet; per-step serialization; EventIds 11197-11199; both SQL scripts; shared [Collection] fixtures; at most 15 files per pull request.
REFERENCE FILES: src/Encina.Messaging/Scheduling/, src/Encina.ADO.SqlServer/Scheduling/, src/Encina.EntityFrameworkCore/Scheduling/, src/Encina.MongoDB/Scheduling/
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | Rows are written once and read by the due query |
| 2 | OpenTelemetry | ✅ Include | Counter and store span |
| 3 | Structured Logging | ✅ Include | EventIds 11197-11199 |
| 4 | Health Checks | ⏭️ Defer | #2138 counts dead letters; no new dependency |
| 5 | Validation | ✅ Include | Null and delay arguments; the request is validated at dispatch as today |
| 6 | Resilience | ✅ Include | The compensation uses the retry policy and dead letter |
| 7 | Distributed Locks | ⏭️ Defer | #716 and #1251; the fixed id stops a second insert |
| 8 | Transactions | ✅ Include | Atomic dead letter and compensation (Dilemma 2 A) |
| 9 | Idempotency | ⏭️ Defer | A retried original runs its handler again; #735 |
| 10 | Multi-Tenancy | ✅ Include | The compensation row copies the tenant when it exists (#739) |
| 11 | Module Isolation | ⏭️ Defer | #747 |
| 12 | Audit Trail | ⏭️ Defer | #749 |

---

## Prerequisites & Dependencies

- **Hard**: the persisted dead letter that closes #4876 (the #157 plan's P2 to P12, or its stand-alone alternative). Without it a dead letter is not a one-time event.
- **Hard**: #4858 (a store `Left` reported as success) is fixed first; the runner follows its reporting.
- The issue's acceptance items name `CompensationPayload`, `CompensationType` and `CompensationStatus`; they are rewritten once Dilemmas 1 and 7 are answered.
- #156: a chain stops when a step dead-letters (its Dilemma 3); this feature then runs that step's compensation only. A row may carry both envelopes; the successful path ignores `CompensationContent`. Chain builder support for per-step compensation is a follow-up.
- #155: a skip never compensates; a failing condition is a failure (choice 5). #151: grouped members keep their own outcome, so each compensates alone.
- Same files as #1222, #735, #739, #1164 (plan PR #4814), #716, #1967, #4858. Deliver one at a time and rebase.
- #645 (plan PR #4787) refuses scheduled messages with sharding; compensation inherits that limit.

---

## Next Steps

1. The maintainer answers Dilemmas 1 to 9 when work starts, and the issue's acceptance items are updated.
2. Adversarial review of choices 3 and 10 to 14, then the `Verified` lines.
