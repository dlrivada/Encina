# Implementation Plan: Scheduled message compensation (undo)

> **Issue**: [#158](https://github.com/dlrivada/Encina/issues/158)
> **Type**: Feature (milestone v0.18.0)
> **Complexity**: High (one envelope column and one atomic store member on all 10 database providers, a new failure branch in the orchestrator)
> **Estimated Scope**: about 500 lines of production code and 2,300 lines of tests, documentation and manifests; 13 pull requests, each at most 15 files and 1,500 changed lines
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

- A wins when the undo must never race the original. B wins when standalone MongoDB must be supported. Under A a standalone MongoDB returns `Left`, so the original keeps running until it succeeds or the deployment is fixed; the documentation and the log state it. Same question as Dilemma 2 of #156; answer them together.

</details>

<details>
<summary><strong>3. A compensation that cannot be scheduled is never dropped</strong></summary>

**Class:** Settled
**Settled by:** AGENTS.md section 3 (a `Left` from a store inside an orchestrator fails the operation and is never swallowed).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A retryable `Left` leaves the original not dead-lettered, so the next cycle runs it and tries again; an unreadable envelope (can never succeed) records the dead letter and logs an error** | Nothing is lost silently, following the existing dead letter capture ordering | The handler runs again |
| **B) Record the dead letter and log the failed compensation** | No re-run | The undo is silently lost |

### Chosen Option: **A — keep it due**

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

---

## Implementation Phases

**Delivery order** (every pull request builds on its own; concrete members first, interfaces last):

| PR | Content | Files | Lines (est.) |
| --- | --- | ---: | ---: |
| P1 | Envelope, codec, error codes | 8 | 350 |
| P2-P7 | ADO and Dapper, one provider each | 10 ADO, 8 Dapper | 320 |
| P8, P9 | EF Core, MongoDB | 8, 6 | 300 |
| P10 | `IScheduledMessage.CompensationContent` and non-provider implementers | 12 | 200 |
| P11 | Store interface member, decorator, fake | 10 | 300 |
| P12 | API, runner, orchestrator, logs, counter | 14 | 1,100 |
| P13 | Documentation and finalization | 8 | 300 |

### Phase 1: Envelope and codec (P1)

<details>
<summary>Tasks</summary>

In `src/Encina.Messaging/Scheduling/Compensation/`, namespace `Encina.Messaging.Scheduling`:

1. `ScheduledCompensation.cs`: internal sealed record `(Guid Id, string RequestType, string Content)`.
2. `ScheduledCompensationCodec.cs`: internal static; `string Serialize(ScheduledCompensation value)`; `Either<EncinaError, ScheduledCompensation> Deserialize(string content)`; failure code `scheduling.invalid_compensation` (`ErrorCategory.Internal`) with a constant message. If #156 merged, reuse its envelope helpers instead of a second codec.
3. `SchedulingErrorCodes`: `InvalidCompensation`, `CompensationFailed` (ADR-062).
4. Unit and FsCheck round-trip tests; manifest; PublicAPI.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina issue #158, plan docs/plans/scheduling-compensation-implementation-plan-158.md. Confirm Dilemmas 1 to 8 first; the persisted dead letter of #157 must be merged.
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
3. Store: `public Task<Either<EncinaError, Unit>> MarkAsDeadLetteredAndCompensateAsync(Guid failedMessageId, string errorMessage, IScheduledMessage compensation, CancellationToken cancellationToken = default)`: join the scope transaction when the accessor has one, otherwise `OpenAsync` and `BeginTransactionAsync`; insert the compensation, record the dead letter exactly as `MarkAsDeadLetteredAsync` (#157), commit. A failure rolls back and returns `scheduling.compensation_failed`. `AddAsync` and the reader mapping carry the column.
4. ADO pull requests update `tests/Encina.TestInfrastructure/Schemas/` and the benchmark schema builder.
5. Integration tests with `[Collection("{ADO|Dapper}-{Db}")]`: both writes visible after success; a duplicate compensation id leaves the original not dead-lettered; a rolled-back outer transaction keeps neither. Guard tests; PublicAPI; manifest.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Encina issue #158, plan Phase 2. One provider per pull request, ADO before Dapper of the same database.
TASK: Add the column and a concrete MarkAsDeadLetteredAndCompensateAsync that writes both changes in one transaction.
KEY RULES: both SQL scripts; only async database calls with the CancellationToken; never dispose a connection or transaction the store does not own; TimeProvider; shared fixtures; guard tests in Encina.GuardTests.
REFERENCE FILES: src/Encina.Dapper.SqlServer/Scheduling/ScheduledMessageStoreDapper.cs, src/Encina.ADO.SqlServer/Scheduling/ScheduledMessageStoreADO.cs
```

</details>

### Phase 3: EF Core and MongoDB (P8, P9)

<details>
<summary>Tasks</summary>

1. P8: entity property and mapping; `ScheduledMessageStoreEF.MarkAsDeadLetteredAndCompensateAsync` adds the compensation and changes the original in the tracker, so the batch `SaveChangesAsync` commits both; tests on SqlServer, PostgreSQL and MySQL, including a failed save leaving neither.
2. P9: document property; the method uses the ambient session when it is in a transaction, otherwise starts one; a server without a replica set returns `Left`. Tests with `MongoDbReplicaSetFixture` and the standalone fixture, through shared collections.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: Encina issue #158, plan Phase 3.
TASK: Implement the atomic operation in the EF Core and MongoDB stores with their column and property.
KEY RULES: EF commits only through SaveChangesAsync; MongoDB sessions through IMongoSessionAccessor when present; shared fixtures.
REFERENCE FILES: src/Encina.EntityFrameworkCore/Scheduling/ScheduledMessageStoreEF.cs, src/Encina.MongoDB/Scheduling/ScheduledMessageStoreMongoDB.cs, tests/Encina.TestInfrastructure/Fixtures/MongoDbReplicaSetFixture.cs
```

</details>

### Phase 4: Interfaces (P10, P11)

<details>
<summary>Tasks</summary>

1. P10: `string? CompensationContent { get; set; }` on `IScheduledMessage`; the model fakes, `ArbitraryScheduledMessage` and the two `BenchmarkEntityFactory.cs`.
2. P11: `MarkAsDeadLetteredAndCompensateAsync` on `IScheduledMessageStore`, documented as atomic; `InstrumentedScheduledMessageStore` (span `encina.scheduling.compensate`) and `FakeScheduledMessageStore`; contract tests.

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

### Phase 5: API and orchestrator (P12)

<details>
<summary>Tasks</summary>

1. `SchedulerOrchestrator.ScheduleWithCompensationAsync<TRequest, TCompensation>(TRequest request, TCompensation compensation, DateTime executeAt, CancellationToken ct = default)` and a `TimeSpan delay` overload, both `where : class`, returning the message id; the compensation id is fixed here.
2. `Compensation/ScheduledCompensationRunner.cs` (internal; store, factory, `TimeProvider`): on a dead letter of a one-time row with `CompensationContent`, builds the compensation row (fixed id, due now, the copied content) and calls the store. `MarkAsFailedAsync` calls it after the dead letter capture; otherwise `MarkAsDeadLetteredAsync` as before. Handling of `Left` and of an unreadable envelope follows choice 3. This keeps orchestrator methods at CRAP 10 or less.
3. `Diagnostics/SchedulingCompensationLog.cs`: 11197 compensation scheduled (two ids), 11198 compensation not scheduled (id, error code), 11199 compensation unreadable (id). Counter `encina.scheduling.compensations` tagged `outcome`.
4. Unit tests with `FakeTimeProvider`, guard tests, DI test, a `SchedulerCycleScenarios` case: fail until dead letter, then the compensation runs.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: Encina issue #158, plan Phase 5. Envelope, stores and interfaces are merged.
TASK: Add ScheduleWithCompensationAsync, the runner, logs and counter.
KEY RULES: never a dead letter without the compensation row when it can still be scheduled; capture before the dead letter; no EncinaError.Message or payload in logs; EventIds 11197-11199; TimeProvider only; CRAP <= 10.
REFERENCE FILES: src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs, src/Encina.Messaging/MessagingServiceCollectionExtensions.cs
```

</details>

### Phase 6: Documentation and finalization (P13)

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
| `FakeScheduledMessageStore.cs` | 80 | 40 | 60 | - | - | Contract tests drive the new member |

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
PROJECT CONTEXT: Encina, .NET 10, pre-1.0, no backward compatibility. Rules in AGENTS.md. Issue #158, plan docs/plans/scheduling-compensation-implementation-plan-158.md. Confirm Dilemmas 1 to 8; the persisted dead letter of #157 is a prerequisite.
IMPLEMENTATION OVERVIEW: (P1) envelope; (P2-P9) column and atomic operation on 10 providers; (P10-P11) interfaces; (P12) API and orchestrator; (P13) docs and ADR.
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

- **Hard**: the persisted dead letter of the #157 plan (its P2 to P11, or the early dead letter bug fix). Without it a dead letter is not a one-time event.
- #156: a chain stops when a step dead-letters (its Dilemma 3); this feature then runs that step's compensation only. A row may carry both envelopes; the successful path ignores `CompensationContent`. Chain builder support for per-step compensation is a follow-up.
- #155: a skip never compensates; a failing condition is a failure (choice 5). #151: grouped members keep their own outcome, so each compensates alone.
- Same files as #1222, #735, #739, #1164 (plan PR #4814), #716, #1967, #4858. Deliver one at a time and rebase.
- #645 (plan PR #4787) refuses scheduled messages with sharding; compensation inherits that limit.

---

## Next Steps

1. The maintainer answers Dilemmas 1 to 8 when work starts.
2. Adversarial review of choices 3, 10, 11 and 12, then the `Verified` lines.
