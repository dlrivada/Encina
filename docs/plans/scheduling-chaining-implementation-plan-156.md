# Implementation Plan: Scheduled message chaining (continuations)

> **Issue**: [#156](https://github.com/dlrivada/Encina/issues/156)
> **Type**: Feature (milestone v0.18.0)
> **Complexity**: High (chain model and builder, one new column and one atomic store operation on all 10 database providers)
> **Estimated Scope**: about 600 lines of production code and 2,400 lines of tests, documentation and manifests; 16 pull requests, each at most 15 files and 1,500 changed lines
> **Family**: scheduling-2 (#151 grouping, #155 conditions, #156 chaining). #155 owns the skip path and merges first (before P13 here); this plan owns everything a chain does, including a skipped chained step.

---

## Summary

A chain schedules a first message and the messages that must follow it: when a step **succeeds**, the next one is scheduled after its delay. It is for linear sequences without shared state or compensation; those remain sagas (compensation of scheduled messages is #158).

Checked against `origin/main` (`44704e048`, 2026-12-03):

- `SchedulerOrchestrator` has `ScheduleAsync` (time or delay), `ScheduleRecurringAsync` and `CancelAsync`. There is no builder, `StartChain` or continuation property.
- `ScheduleAsync` stores `request.GetType()` and serializes with `IMessageSerializer.SerializeAsRuntimeType`, so encryption decorators apply per request.
- `CompleteDispatchedMessageAsync` marks a one-shot message processed. A `Left` from that call is only logged and the message still counts as dispatched (#4858). This plan does not copy that pattern; #4858 changes the same method and lands before P13.
- `IScheduledMessageStore` has no operation that writes two messages atomically. `ScheduledMessageStoreEF` defers writes to `SaveChangesAsync`; the ADO and Dapper stores write at once and join the scope transaction when one is active; the MongoDB store uses the session of `IMongoSessionAccessor` when present.

**What is delivered**: a chain builder, a continuation column, `MarkAsProcessedAndContinueAsync` on the 10 providers, orchestrator handling, observability and documentation.

**Not delivered**: branching or parallel continuations, compensation (#158), shared chain state, a chain query API.

**Provider category**: Database (10): ADO.NET x3, Dapper x3, EF Core x3 (SqlServer, PostgreSQL, MySQL), MongoDB.

**Affected packages**: `Encina.Messaging`, the six ADO.NET and Dapper packages, `Encina.EntityFrameworkCore`, `Encina.MongoDB`, `Encina.OpenTelemetry` (decorator), `Encina.Testing.Fakes`, `Encina.Testing.Bogus`, `Encina.Testing.FsCheck`, plus `tests/Encina.TestInfrastructure` and the benchmark projects.

---

## Design Choices

<details>
<summary><strong>1. Where the remaining steps live (Dilemma 1)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The remaining steps travel in a `ContinuationContent` column of the current row; the next row is created when the step succeeds, with an id fixed at chain creation** | One column; the due query is unchanged; a cancelled or failed step leaves nothing behind | Later steps are not rows yet, so they cannot be listed or cancelled individually; the row grows with the chain |
| **B) Persist every step as a row at creation, dormant until its predecessor succeeds (the issue's `ContinuationMessageId`)** | The whole chain is visible and editable | The due query of all 10 stores changes; dormant rows need a state, cancellation cascade and purge rules |

### Chosen Option: **A — carried continuation** (recommended, pending the maintainer)

### Rationale

- A wins for fixed linear sequences. B wins when operators must see, edit or cancel future steps. Under A the issue's `ContinuationMessageId` and `ContinuationDelay` are fields of the stored envelope, not separate properties.

</details>

<details>
<summary><strong>2. Atomicity of completing a step and creating the next (Dilemma 2)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One store operation in one transaction: SQL transaction, EF tracked changes saved together, MongoDB multi-document transaction** | No state where one write exists without the other | MongoDB needs a replica set; ten implementations manage a transaction |
| **B) One store operation that inserts the successor if absent and then marks the step processed, without a transaction** | Works on a standalone MongoDB; simple statements | The successor can run while its predecessor is still pending, and survives a predecessor that later dead-letters |

### Chosen Option: **A — one transaction** (recommended, pending the maintainer)

### Rationale

- A wins when the order guarantee matters, which is the point of a chain. B wins when standalone MongoDB must be supported. Under A a standalone MongoDB returns `Left` and the step fails visibly.

</details>

<details>
<summary><strong>3. Success is reported only with the successor persisted</strong></summary>

**Class:** Settled
**Settled by:** AGENTS.md section 3 (errors are never swallowed in background infrastructure: a `Left` from a store fails the operation).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A failure to complete a chained step is returned by the completing store method itself, and neither it nor an unreadable chain counts as success** | The chain is never cut silently | The handler runs again, so handlers must be idempotent; the EF Core method has to save inside the call |
| **B) Log it and count the step as done** | No re-run | The rest of the chain is lost and reported as success |

### Chosen Option: **A — the step fails**

### Rationale

- A deferred EF Core write would return `Right` and fail only at the batch save, outside any per-step failure handling; so the method saves before it returns. The chain data is decoded before the handler runs, so unreadable data never causes handler runs.

</details>

<details>
<summary><strong>4. A step that fails for good or is cancelled (Dilemma 3)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The chain stops; the dead letter holds the failed step only, as today, and a replay runs that step without its continuation** | No change to dead letter storage | The rest of the chain must be rescheduled by hand |
| **B) The dead letter also stores the continuation and a replay restores it** | A replayed step resumes the chain | New field in dead letter capture and replay, on top of the changes #1164 makes there |

### Chosen Option: **A — stop; replay runs one step** (recommended, pending the maintainer)

### Rationale

- A wins when a dead-lettered chain needs a human decision anyway. B wins when failures are transient outages and replay should finish the work. Cancelling a pending step deletes its row and with it the continuation, in both options.

</details>

<details>
<summary><strong>5. A step skipped by a condition of #155 (Dilemma 4)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A skipped step stops the chain** | Matches "continue after success" | Optional steps cannot be expressed |
| **B) A skipped step schedules the next one** | Optional steps work; each later step can have its own condition | Later steps run although a step they follow never did; the store operation must also write the skip reason |

### Chosen Option: **A — stop** (recommended, pending the maintainer)

### Rationale

- A wins when later steps depend on earlier effects (payment, then confirmation). B wins when steps are independent notifications.
- #155 merges first and provides `CompleteSkippedMessageAsync`, the only skip path. P13 edits it: under A it logs that the chain stopped; under B it calls `MarkAsProcessedAndContinueAsync` with a `string? skipReason` parameter, which the store pull requests then include so that skip and successor are one write.

</details>

<details>
<summary><strong>6. Recurring messages and chains (Dilemma 5)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Chains are one-time only; the builder offers no cron** | No question about overlapping runs | A nightly pipeline needs a recurring command that starts a chain |
| **B) A recurring first step starts its continuation after every run** | Nightly pipelines directly | Successor ids must be per occurrence; overlapping chains need rules |

### Chosen Option: **A — one-time only** (recommended, pending the maintainer)

### Rationale

- A wins while recurrence is still being redesigned (#133, #1222). B wins when scheduled pipelines are the main use.

</details>

<details>
<summary><strong>7. Builder API and chain length (Dilemma 6)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `orchestrator.StartChain(first, delay)`, `.ThenSchedule(next, delay)`, `.ExecuteAsync(ct)`; non-generic builder bound to its orchestrator; at most `SchedulingOptions.MaxChainLength` steps (default 10)** | Reads as the issue's usage; the stored row has a known bound | One more option |
| **B) The same API without a length limit** | Nothing to configure | A loop that builds a chain creates unbounded rows |
| **C) `ScheduleChainAsync(IReadOnlyList<ScheduledChainStep>, ct)`** | No builder type | Less readable; same limit question |

### Chosen Option: **A — builder with a limit** (recommended, pending the maintainer)

### Rationale

- A wins for chains written in code. C wins for chains built from data. B wins if long generated chains are legitimate. The issue's generic `ScheduledMessageChainBuilder<TFirst>` is not used: the type parameter carries no behavior, and `ExecuteAsync` takes no orchestrator.

</details>

<details>
<summary><strong>8. How a failed completion fails (Dilemma 7)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `MarkAsFailedAsync` with the store error code: retry count, next retry and dead letter apply** | Bounded attempts; visible per message | A store outage consumes retries |
| **B) `ProcessDueMessagesAsync` returns `Left` for the cycle after the other messages ran and were saved** | Retries are not consumed | No limit: the same handler runs every cycle while the write fails |

### Chosen Option: **A — the retry policy** (recommended, pending the maintainer)

### Rationale

- A wins because the handler has already run and unbounded re-runs are costly. B wins when failures are only outages. The answer should match the one given to #4858 and to the skip write of #155.

</details>

<details>
<summary><strong>9. Serialization of the steps</strong></summary>

**Class:** Settled
**Settled by:** #3780 (the stored payload uses the runtime type through `IMessageSerializer.SerializeAsRuntimeType`, so encryption applies) and AGENTS.md section 3 (no plaintext leak of sensitive data into logs or tags).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Each step is serialized with `IMessageSerializer` at chain creation, and the resulting string is what is stored and later run** | Encrypted types stay encrypted wherever the step is kept | A container of steps nests serialized strings |
| **B) Serialize the request objects of all steps together with `System.Text.Json`** | One serialization | Bypasses the configured serializer and its encryption |

### Chosen Option: **A — per step serialization**

### Rationale

- The stored string is the `Content` of the step's row, copied unchanged. Every later step carries the tenant and persisted context of the chain's origin whenever the row has them, so it never runs with less identity than the step before it.

</details>

<details>
<summary><strong>10. Provider scope and factories</strong></summary>

**Class:** Settled
**Settled by:** AGENTS.md section 5 (every provider-dependent feature on all 10 database providers).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The chain storage and operations on all 10 providers** | Coherent | Store work per provider |
| **B) EF Core only first** | Faster | Breaks the provider rule |

### Chosen Option: **A — all 10**

### Rationale

- `IScheduledMessageFactory.Create` keeps its signature; the orchestrator assigns the chain members after creating a message, so no provider factory changes.

</details>

---

## Implementation Phases

**Delivery order** (every pull request builds on its own; concrete store methods first, interfaces last):

| PR | Content | Files | Lines (est.) |
| --- | --- | ---: | ---: |
| P1 | Envelope, codec, error codes | 8 | 400 |
| P2, P4, P6 | ADO.SqlServer, ADO.PostgreSQL, ADO.MySQL | 10 | 300 |
| P3, P5, P7 | Dapper.SqlServer, Dapper.PostgreSQL, Dapper.MySQL | 8 | 280 |
| P8 | EF Core (3 providers) | 8 | 300 |
| P9 | MongoDB | 6 | 250 |
| P10 | `IScheduledMessage.ContinuationContent` and non-provider implementers | 13 | 120 |
| P11 | ADO and MongoDB stores use the interface member instead of the cast | 8 | 60 |
| P12 | Store interface member, decorator, fake | 11 | 350 |
| P13 | Continuation runner, completion and skip handling, logs, metric | 11 | 600 |
| P14 | Builder, `StartChain`, options, registration | 11 | 500 |
| P15 | Cycle scenarios on SqlServer, PostgreSQL and MySQL | 5 | 250 |
| P16 | Documentation and finalization | 8 | 300 |

### Phase 1: Envelope and codec (P1)

<details>
<summary>Tasks</summary>

In `src/Encina.Messaging/Scheduling/Chaining/`, namespace `Encina.Messaging.Scheduling`:

1. `ScheduledContinuation.cs`: internal sealed records `ScheduledContinuationStep(Guid Id, string RequestType, string Content, TimeSpan Delay)` and `ScheduledContinuation(IReadOnlyList<ScheduledContinuationStep> Steps)`: a flat list, so chain length never meets the JSON depth limit.
2. `ScheduledContinuationCodec.cs`: internal static; `string Serialize(ScheduledContinuation remaining)`; `Either<EncinaError, ScheduledContinuation> Deserialize(string content)`. Failure code `scheduling.invalid_continuation` (`ErrorCategory.Internal`), with a constant message.
3. `SchedulingErrorCodes`: `InvalidContinuation`, `ChainTooLong` and `InvalidChainDelay` (`Validation`), per ADR-062.
4. Unit and FsCheck round-trip tests; manifest; PublicAPI.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina issue #156, plan docs/plans/scheduling-chaining-implementation-plan-156.md. Confirm Dilemmas 1 to 7 first.
TASK: Add the continuation envelope, its codec and the error codes.
KEY RULES: ROP, never throw for bad stored data; never include payload content in errors or logs; ADR-062 categories; PublicAPI and manifest through mechanical-fixer.
REFERENCE FILES: src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs, src/Encina.Messaging/Serialization/
```

</details>

### Phase 2: ADO.NET and Dapper stores (P2 to P7)

<details>
<summary>Tasks</summary>

1. Provider `Scheduling/ScheduledMessage.cs`: `public string? ContinuationContent { get; set; }`.
2. `Scripts/004_CreateScheduledMessagesTable.sql` and `000_CreateAllTables.sql`: `ContinuationContent NVARCHAR(MAX) NULL` (SqlServer), `TEXT NULL` (PostgreSQL), `LONGTEXT NULL` (MySQL), casing as each script.
3. Store: `public async Task<Either<EncinaError, Unit>> MarkAsProcessedAndContinueAsync(Guid completedMessageId, IScheduledMessage successor, CancellationToken cancellationToken = default)`: join the scope transaction when the accessor has one; otherwise `OpenAsync` and `BeginTransactionAsync`, insert the successor, mark the step processed, commit. A duplicate successor id with the step already processed cannot occur under the transaction; any failure rolls back and returns `scheduling.continue_failed`. `AddAsync` carries the column (ADO: `(message as ScheduledMessage)?.ContinuationContent` until P11). The read path differs per provider: the three ADO stores add the assignment to `MapToScheduledMessage`; **`ADO.PostgreSQL` and `Dapper.PostgreSQL` list their columns in the due-message `SELECT`**, so both add `continuationcontent` there, otherwise the chain reads as empty and is cut while reporting success; the SqlServer and MySQL stores use `SELECT *`.
4. ADO pull requests update `tests/Encina.TestInfrastructure/Schemas/` and the benchmark schema builder of their family.
5. Integration tests with `[Collection("{ADO|Dapper}-{Db}")]`: a message stored with a continuation is read back through `GetDueMessagesAsync` with the same envelope (the same test exists for all 10 providers); both writes visible after success; a failing insert (duplicate id) leaves the step unprocessed; inside a rolled-back outer transaction neither write remains. Guard tests; PublicAPI; manifest.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Encina issue #156, plan Phase 2. One provider per pull request, ADO before Dapper of the same database.
TASK: Add the continuation column and a concrete MarkAsProcessedAndContinueAsync that writes both changes in one transaction.
KEY RULES: both SQL scripts; only async database calls with the CancellationToken; never dispose a connection or transaction the store does not own; TimeProvider; shared collection fixtures; guard tests in Encina.GuardTests.
REFERENCE FILES: src/Encina.Dapper.SqlServer/Scheduling/ScheduledMessageStoreDapper.cs, src/Encina.ADO.SqlServer/Scheduling/ScheduledMessageStoreADO.cs
```

</details>

### Phase 3: EF Core and MongoDB (P8, P9)

<details>
<summary>Tasks</summary>

1. P8: EF entity and configuration; `ScheduledMessageStoreEF.MarkAsProcessedAndContinueAsync` adds the successor, marks the step and **calls `SaveChangesAsync` before returning**, so both rows commit together (with any earlier tracked outcomes of the batch). On failure it detaches the successor, restores the step's entry and returns `Left`, so the later failure write for the step can still be saved. Integration tests on SqlServer, PostgreSQL and MySQL: a duplicate successor id returns `Left` from the method, leaves neither change, and a following `MarkAsFailedAsync` plus `SaveChangesAsync` succeeds; the read-back test.
2. P9: MongoDB document property; the method uses the ambient session when it is in a transaction, otherwise starts a session and transaction on the collection's client; a server without a replica set returns `Left`. Unit tests in `tests/Encina.UnitTests/MongoDB/Transactions/MessagingStoresSessionTests.cs`; integration tests with a replica set (`MongoDbReplicaSetFixture`, through a shared collection) and against the standalone fixture, including the read-back test.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: Encina issue #156, plan Phase 3.
TASK: Implement the atomic completion in the EF Core and MongoDB stores with their column and property.
KEY RULES: the EF method saves before it returns and cleans the tracker on failure; MongoDB sessions through IMongoSessionAccessor when present; no synchronous driver calls; shared fixtures.
REFERENCE FILES: src/Encina.EntityFrameworkCore/Scheduling/ScheduledMessageStoreEF.cs, src/Encina.MongoDB/Scheduling/ScheduledMessageStoreMongoDB.cs, tests/Encina.TestInfrastructure/Fixtures/MongoDbReplicaSetFixture.cs
```

</details>

### Phase 4: Interfaces (P10, P11, P12)

<details>
<summary>Tasks</summary>

1. P10: `string? ContinuationContent { get; set; }` on `IScheduledMessage`; `FakeScheduledMessage`, the class in `ScheduledMessageFaker.cs`, `ArbitraryScheduledMessage`, the two `BenchmarkEntityFactory.cs`.
2. P11: replace the `as ScheduledMessage` writes of the ADO stores and add `ContinuationContent = message.ContinuationContent` to the field copy in `ScheduledMessageStoreMongoDB.AddAsync`.
3. P12: `MarkAsProcessedAndContinueAsync` on `IScheduledMessageStore`, documented as atomic and as returning its own failure; `InstrumentedScheduledMessageStore` (span `encina.scheduling.continue`) and `FakeScheduledMessageStore`; unit and guard tests of both new members and contract tests.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: Encina issue #156, plan Phase 4. The 8 store pull requests are merged.
TASK: Add the interface members and update every implementer; add contract tests that call the fake and the instrumented wrapper.
KEY RULES: IScheduledMessageFactory unchanged; public API through mechanical-fixer; at most 15 files per pull request.
REFERENCE FILES: src/Encina.Messaging/Scheduling/IScheduledMessageStore.cs, src/Encina.OpenTelemetry/MessagingStores/InstrumentedScheduledMessageStore.cs, src/Encina.Testing.Fakes/Stores/FakeScheduledMessageStore.cs
```

</details>

### Phase 5: Runner, builder and scenarios (P13, P14, P15)

<details>
<summary>Tasks</summary>

1. P13: `Chaining/ScheduledContinuationRunner.cs` (internal, takes store, factory, `TimeProvider`): decodes the row's continuation before dispatch and, on success, builds the successor (fixed id, `now + delay`, remaining steps) and calls the store. The orchestrator calls it from `CompleteDispatchedMessageAsync`; a `Left` is handled per Dilemma 7 and the message does not count as dispatched. The runner also edits `CompleteSkippedMessageAsync` of #155 (Dilemma 4). This keeps the orchestrator methods at CRAP 10 or less.
2. P13: `Diagnostics/SchedulingChainLog.cs`: 11115 continuation scheduled (two ids), 11116 continuation failed (id, error code), 11117 continuation unreadable (id), 11118 chain stopped (id, error code or `skipped`). Counter `encina.scheduling.chain.continuations` tagged by outcome. Unit tests with `FakeTimeProvider`, including a failing successor insert through the orchestrator (retry count moves, not counted). P13 is inert until a chain exists.
3. P14: `Chaining/ScheduledMessageChainBuilder.cs`: public sealed; internal constructor; `ThenSchedule<TNext>(TNext request, TimeSpan? delay = null) where TNext : class`; `Task<Either<EncinaError, Guid>> ExecuteAsync(CancellationToken ct = default)` returning the first message id. Negative delay and too many steps are returned as `Left` by `ExecuteAsync`; null requests throw `ArgumentNullException`.
4. P14: `SchedulerOrchestrator.StartChain<TRequest>(TRequest first, TimeSpan? delay = null)` (no delay means due at the next cycle); `SchedulingOptions.MaxChainLength` (default 10), checked at registration (1 to 100). Unit and guard tests, DI test with `ValidateOnBuild` and `ValidateScopes`.
5. P15: `SchedulerCycleScenarios` and its three `SchedulerCycleEF*Tests.cs` wrappers: a three step chain on a real database, and one with a failing middle step.
6. Identity and other writers: the runner is a third place that creates a message. It copies every identity member that exists when P13 is written; if #739 or #1164 merges later, that change adds its member to the runner. If #1222 merges later, its upsert statements also write `ContinuationContent`. The orchestrator records these on #739, #1164 and #1222 when P13 merges.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: Encina issue #156, plan Phase 5 (P13 to P15). Envelope, stores and interfaces are merged; #4858 and the skip handling of #155 are merged.
TASK: Add the continuation runner with logs and counter, then StartChain, the builder and MaxChainLength, then the cycle scenarios.
KEY RULES: a step is processed only when its successor is persisted; no continuation after a dead letter; no EncinaError.Message or payload in logs; EventIds 11115-11118; TimeProvider only; copy tenant and context envelope to the successor if those members exist; at most 15 files per pull request; CRAP <= 10.
REFERENCE FILES: src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs, SchedulingOptions.cs, src/Encina.Messaging/MessagingServiceCollectionExtensions.cs
```

</details>

### Phase 6: Documentation and finalization (P16)

<details>
<summary>Tasks</summary>

1. `docs/features/scheduled-message-chaining.md` (usage, failure and cancel behavior, idempotent handlers, MongoDB replica set, comparison with sagas), `src/Encina.Messaging/README.md`, `docs/INVENTORY.md`, `ROADMAP.md` if affected, an ADR for the chain model (number assigned when its pull request opens).
2. `changelog.d/156-scheduled-message-chaining.added.md`.
3. Load and benchmark justification files.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT: Encina issue #156, plan Phase 6. Phases 1 to 5 are merged.
TASK: Document chaining, write the ADR, the changelog fragment and the justification files.
KEY RULES: documentation through docs-writer; no ADR number invented.
REFERENCE FILES: docs/architecture/adr/index.md, src/Encina.Messaging/README.md
```

</details>

### Per-file coverage targets

| File | unit | guard | contract | property | integration | Justification |
| --- | ---: | ---: | ---: | ---: | ---: | --- |
| `ScheduledContinuation.cs` | 0 | 0 | - | - | - | Positional internal record, no executable lines of its own |
| `ScheduledContinuationCodec.cs` | 100 | 0 | - | 70 | - | Round-trip property; internal, not reachable from guard tests |
| `ScheduledMessageChainBuilder.cs` | 100 | 60 | - | - | - | Guard tests pass null requests and bad delays |
| `ScheduledContinuationRunner.cs` | 95 | 0 | - | - | 70 | Internal; the cycle scenario runs it on a database |
| `SchedulerOrchestrator.cs` | 90 | 30 | - | - | - | Keeps the manifest targets |
| `SchedulingOptions.cs` | 100 | - | - | - | - | Defaults and setters |
| `Diagnostics/SchedulingChainLog.cs` | 90 | 0 | - | - | - | Internal source-generated methods |
| ADO and Dapper `ScheduledMessageStore*.cs` | - | 10 ADO, 9 Dapper | - | - | 90 | Keeps the manifest targets |
| `ScheduledMessageStoreEF.cs` | - | 5 | - | - | 90 | New method guard tests |
| `ScheduledMessageStoreMongoDB.cs` | 92 | 10 | - | - | 95 | Keeps the manifest targets |
| `InstrumentedScheduledMessageStore.cs` | 76 | 71 | - | - | - | Keeps the manifest targets |
| `FakeScheduledMessageStore.cs` | 80 | 40 | 5 | - | - | Contract tests drive only the new member; no contract test covers the older members today |
| `MessagingServiceCollectionExtensions.cs` | 95 | 60 | - | - | 70 | Keeps the manifest targets |

---

## Research

### Relevant Standards & Specifications

| Reference | Relevance |
|-----------|-----------|
| `AGENTS.md` sections 3, 5, 6 | ROP, errors never swallowed, async database calls, providers |
| ADR-062 | Categories of the new error codes |
| ADR-021 | EventIds inside the registered range |
| Hangfire continuations (comparable product) | A continuation runs after its parent succeeds |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `SchedulerOrchestrator` | `src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs` | Completion and failure paths |
| `IMessageSerializer` | `src/Encina.Messaging/Serialization/` | Per step payloads |
| `IDbTransactionAccessor` | `src/Encina.Messaging/Transactions/` | Join the scope transaction |
| `IMongoSessionAccessor` | `Encina.MongoDB` | Session of the scope |
| `SchedulerCycleScenarios` | `tests/Encina.IntegrationTests/Infrastructure/EntityFrameworkCore/Scheduling/` | End-to-end chain |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` (`MessagingScheduling`, 11100-11199) | **11115-11118** | Used on main: 11100-11106, 11120-11125. Held by plans: 11107-11108 (#159), 11126-11189 (#1222 family), 11190-11192 (#739). #151 takes 11109-11110, #155 takes 11111-11114. Add the registry row in P13 and re-check open plans first |

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Messaging production | 10 | 5 new |
| Provider production | 36 | Entities, stores, scripts |
| Observability and testing packages | 5 | Decorator and fakes |
| Tests and test infrastructure | 36 | Integration on 10 providers |
| Documentation, manifests, PublicAPI, changelog | 28 | |

---

## Combined AI Agent Prompts

<details>
<summary><strong>All phases</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10, pre-1.0, no backward compatibility. Rules in AGENTS.md. Issue #156, plan docs/plans/scheduling-chaining-implementation-plan-156.md. Confirm the maintainer's answers to Dilemmas 1 to 7 before starting.
IMPLEMENTATION OVERVIEW: (P1) envelope; (P2-P9) column and atomic completion on 10 providers (PostgreSQL stores list their SELECT columns; EF saves inside the method); (P10-P12) interfaces; (P13-P15) runner, builder, scenarios; (P16) docs and ADR.
KEY PATTERNS: success only with the successor persisted; continuation decoded before dispatch; per step serialization; EventIds 11115-11118; both SQL scripts; shared [Collection] fixtures; at most 15 files per pull request.
REFERENCE FILES: src/Encina.Messaging/Scheduling/, src/Encina.ADO.SqlServer/Scheduling/, src/Encina.EntityFrameworkCore/Scheduling/, src/Encina.MongoDB/Scheduling/
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | Rows are written once and read by the due query |
| 2 | OpenTelemetry | ✅ Include | Counter and store span |
| 3 | Structured Logging | ✅ Include | EventIds 11115-11118 |
| 4 | Health Checks | ❌ N/A | No new dependency |
| 5 | Validation | ✅ Include | Length, delay and envelope validation; request validation runs at dispatch as today |
| 6 | Resilience | ✅ Include | A failed completion uses the retry policy and dead letter |
| 7 | Distributed Locks | ⏭️ Defer | #716 and #1251; the fixed successor id stops a second insert |
| 8 | Transactions | ✅ Include | Atomic completion (Dilemma 2 A) |
| 9 | Idempotency | ⏭️ Defer | A retried step runs its handler again; #735 |
| 10 | Multi-Tenancy | ✅ Include | The successor copies the tenant when the row has one (#739) |
| 11 | Module Isolation | ⏭️ Defer | #747 |
| 12 | Audit Trail | ⏭️ Defer | #749 |

---

## Prerequisites & Dependencies

- #4858 and the skip handling of #155 (its P14) merge before P13. P1 to P12 have no prerequisite.
- Same files as #1222, #735, #739, #1164 (plan PR #4814), #716, #151, #155. Deliver one at a time and rebase.
- #645 (plan PR #4787) refuses scheduled messages together with sharding; chaining inherits that limit.
- #158 (compensation) builds on this chain model.

---

## Next Steps

1. The maintainer answers Dilemmas 1 to 7 when work starts.
2. Adversarial review of choices 3, 9 and 10, then the `Verified` lines.
