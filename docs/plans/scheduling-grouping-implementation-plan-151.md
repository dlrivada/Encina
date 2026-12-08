# Implementation Plan: Scheduled message grouping and batching

> **Issue**: [#151](https://github.com/dlrivada/Encina/issues/151)
> **Type**: Feature (milestone v0.18.0)
> **Complexity**: Medium (one new column on all 10 database providers, a group dispatch path in the orchestrator and the processor, no new store query)
> **Estimated Scope**: about 350 lines of production code and 1,500 lines of tests, documentation and manifests; 14 pull requests, each at most 15 files and 1,500 changed lines
> **Family**: scheduling-2 (#151 grouping, #155 conditions, #156 chaining)

---

## Summary

A scheduled message gets an optional **group key**. When grouping is enabled, the due messages of one cycle that share a key are dispatched together: consecutively, in one dependency-injection scope of their own, so that scoped resources (a `DbContext`, an SMTP session) are shared inside the group and not leaked to other groups.

Checked against `origin/main` (`44704e048`, 2026-12-03):

- Nothing exists: no `GroupKey`, `EnableGrouping`, `MaxMessagesPerGroup` or `ScheduleWithGroupAsync`.
- `IScheduledMessageStore.GetDueMessagesAsync(int batchSize, int maxRetries, ct)` returns `Either<EncinaError, IEnumerable<IScheduledMessage>>`; the stores order by `ScheduledAtUtc`.
- `SchedulerOrchestrator.ProcessDueMessagesAsync` takes a dispatch callback and processes the fetched list one message at a time; each outcome is written per message and `SaveChangesAsync` runs once per batch.
- `ScheduledMessageProcessor.ProcessOnceAsync` creates **one scope per cycle** and resolves `SchedulerOrchestrator` and `IScheduledMessageDispatcher` from it, so today every message of a batch already shares the cycle scope. Grouping therefore adds isolation **between** groups; sharing inside a group exists today by accident, not by contract.
- The issue's "about 30% throughput increase" has no benchmark behind it. This plan adds one and states no figure.

**What is delivered**: a `GroupKey` property and column on the 10 providers, `SchedulingOptions.EnableGrouping` (off by default) and `MaxMessagesPerGroup`, a group-aware processing path, and an API to schedule with a key.

**Not delivered**: bulk marking of outcomes, a batch handler contract (#302, #339), cross-cycle group fill, and per-tenant fairness.

**Provider category**: Database (10): ADO.NET x3, Dapper x3, EF Core x3 (SqlServer, PostgreSQL, MySQL), MongoDB.

**Affected packages**: `Encina.Messaging`, the six ADO.NET and Dapper packages, `Encina.EntityFrameworkCore`, `Encina.MongoDB`, `Encina.Testing.Fakes`, `Encina.Testing.Bogus`, `Encina.Testing.FsCheck`, plus `tests/Encina.TestInfrastructure` and the benchmark projects. `Encina.OpenTelemetry` is not affected (no new store member).

---

## Design Choices

<details>
<summary><strong>1. How groups are formed (Dilemma 1)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Group the fetched due batch inside `SchedulerOrchestrator`; the store is unchanged apart from the column** | No new query in 10 providers; the store still decides which messages are fetched; works with the existing batch limit | A key whose members exceed the batch window is split across cycles; dispatch no longer follows the store order (for A1, B1, A2 it runs A1, A2, B1), so a later priority order can be overtaken (Dilemma 7) |
| **B) A new `GetDueMessagesGroupedAsync` store method (the issue's sketch)** | The store can return whole groups | A new query in every provider and in the decorator and fake; must repeat the due filter and every later change to it |
| **C) Fetch the batch, then a second query per key to fill each group** | Whole groups with a simple first query | One extra round trip per key, which works against the throughput goal |

### Chosen Option: **A — group the fetched batch** (recommended, pending the maintainer)

### Rationale

- A wins when due messages of one key arrive close together (a campaign, a nightly report run). B wins when one key can have far more due messages than the batch and must be consumed whole. C wins when groups are rare and large.
- Under A the acceptance item "Add `GetDueMessagesGroupedAsync`" is not delivered; choosing B adds six store pull requests like Phase 2.

</details>

<details>
<summary><strong>2. What a group shares (Dilemma 2)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One DI scope per group (identity: tenant of the row when it has one, plus key); members dispatched one after another in it** | Scoped services are shared inside the group and released between groups; once rows carry a tenant (#739), tenants never share a group scope; handlers need no change | More scope creations than today when keys are many; members share scoped state, including a failed member's unsaved changes (Dilemma 6); until #739, two tenants using the same key share a group scope |
| **B) Only reorder the batch so members are contiguous; keep the cycle scope** | Smallest change | No resource or tenant boundary: every message and tenant shares the cycle scope, as today |
| **C) A batch handler contract receiving all requests of a group at once (same identity as A)** | Real bulk operations (one SQL statement, one mail session) | A new handler contract that overlaps #302 (batch handlers) and #339 (batch command processing) |

### Chosen Option: **A — a scope per group** (recommended, pending the maintainer)

### Rationale

- A wins when the shared resource is a scoped service. B wins when only ordering matters. C wins when the work is only worth batching if one handler sees all items; it should then be built on #302.
- Today the row has no tenant, so no tenant boundary holds before #739, under any option. The grouping identity of A is built in one method, where the tenant column is added when it lands. A multi-tenant application either does not enable grouping before #739 or puts the tenant in its key; delivering the group path (P12) after #739 is the other way to close the window, and the documentation states which applies.
- Under A and C handlers no longer share the scheduled store's `DbContext` (the store stays in the cycle scope). Today the batch `SaveChangesAsync` also persists a handler's unsaved tracked changes; in a group scope they are dropped at disposal while the message is still marked processed. The documentation states that handlers save their own changes, and a test pins the behavior.

</details>

<details>
<summary><strong>3. Failure semantics of a group (Dilemma 3)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Each member keeps its own outcome: success, retry or dead letter, as today** | No new semantics; one bad message does not block the others; a failure is recorded per row | A group is not atomic |
| **B) One database transaction per group, committed only when every member succeeds** | All-or-nothing for handlers that write to the same database | Cannot roll back mail, HTTP or broker calls; one failing member repeats the others; needs a transaction contract across the ADO, Dapper, EF Core and MongoDB paths |
| **C) Stop at the first failure and leave the remaining members due** | Preserves order inside a key | A poisoned message delays its group until it dead-letters |

### Chosen Option: **A — per message outcome** (recommended, pending the maintainer)

### Rationale

- A wins when members are independent (e-mails, reports). B wins when handlers only write to the application database and must be atomic. C wins when members must apply in order.

</details>

<details>
<summary><strong>4. Interaction of BatchSize and MaxMessagesPerGroup (Dilemma 4)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `BatchSize` limits the fetch; a group larger than `MaxMessagesPerGroup` is split into chunks, each with its own scope, all in the same cycle** | Nothing waits longer than today; bounds what one scope holds | A key may occupy a whole batch |
| **B) `MaxMessagesPerGroup` caps a key per cycle; the overflow stays due** | One key cannot occupy a whole batch | Fetched rows are left unprocessed; the same rows head the next fetch and can starve other keys |

### Chosen Option: **A — chunks** (recommended, pending the maintainer)

### Rationale

- A wins when the limit protects the scope's memory and session length. B wins when it is meant as fairness between keys, which then needs a fetch that skips saturated keys.

</details>

<details>
<summary><strong>5. API to set the key (Dilemma 5)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A `GroupKey` property on the `ScheduleOptions` and `RecurringOptions` records of #1222** | One place for per-call settings (key, group, later priority); composes with the delay and `DateTimeOffset` overloads | Waits for #1222 |
| **B) `ScheduleWithGroupAsync(request, executeAt, groupKey, ct)` on `SchedulerOrchestrator`** | Independent of #1222; matches the issue text | A second method family; does not combine with other per-call settings |
| **C) The same method as an extension method (the issue's task)** | Keeps the orchestrator surface small | Needs a public way to set the key before `AddAsync`, so the orchestrator changes anyway |

### Chosen Option: **A — `ScheduleOptions.GroupKey`** (recommended, pending the maintainer)

### Rationale

- A wins when several per-call settings are used together; B wins when #151 must ship before #1222; C wins if the orchestrator gains a general per-call hook. Under A the acceptance item `ScheduleWithGroupAsync` is not delivered, and #1222's upsert-by-key statements must also write `GroupKey` (whichever of the two merges second adds it, with its test). Under B or C, Phase 5 adds the method instead of the property.

</details>

<details>
<summary><strong>6. A failed member and the shared group scope (Dilemma 6)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Dispose the group scope after a failed member (`Left` or exception) and open a new one for the remaining members** | A failed member's tracked but unsaved changes cannot be committed by the next member's `SaveChanges` | The shared resource is reopened after each failure |
| **B) Keep the scope and document the risk** | One session per group whatever happens | A failed member's changes can be committed by a later member |

### Chosen Option: **A — a new scope after a failure** (recommended, pending the maintainer)

### Rationale

- A wins when handlers write through a tracking `DbContext`. B wins when the shared resource is expensive to open and handlers keep no unit of work. The cycle scope has the same exposure today for every batch; this Dilemma covers only the group path and only applies under Dilemma 2 A or C.

</details>

<details>
<summary><strong>7. Order of dispatch when grouping (Dilemma 7)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Adjacency first: each group, and each message without a key, is one unit; units run in the order of their first member in the store result** | All fetched members of a key run together; one scope per group chunk | Later members of a key overtake other messages, including unkeyed ones and ones of higher priority |
| **B) Store order first: only consecutive members of the same key share a scope** | No message is ever overtaken; priority order holds | Interleaved keys give many small groups, down to no grouping at all |

### Chosen Option: **A — adjacency first** (recommended, pending the maintainer)

### Rationale

- "Messages without a key keep their position" and "members of one key are adjacent" cannot both hold (A1, U, A2). A wins when sharing the scope is the point of the key; B wins when due order or priority must be exact. Under A an unkeyed message keeps its position relative to the first member of each group, not its absolute index.

</details>

<details>
<summary><strong>8. Opt-in and invalid keys</strong></summary>

**Class:** Settled
**Settled by:** AGENTS.md section 1 (pay-for-what-you-use: every feature opt-in), section 3 (ROP, validation returns `Either`) and ADR-062 (`Validation` category).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `EnableGrouping` is `false`; an invalid key (blank, too long) is a `Left` at scheduling time, and invalid option values fail at registration** | Today's behavior is unchanged unless asked; errors surface where they are made | One flag to set |
| **B) Grouping on whenever a key is present; invalid keys truncated** | No flag | Behavior changes without consent; truncation merges different keys |

### Chosen Option: **A — off by default, reject invalid input**

### Rationale

- A stored key with grouping off is kept and ignored. The key is at most 128 characters and compared ordinally in memory; no query filters on it, so the column needs no special collation. The key can contain personal data, so it is never logged or tagged.

</details>

<details>
<summary><strong>9. Provider scope and factories</strong></summary>

**Class:** Settled
**Settled by:** AGENTS.md section 5 (every provider-dependent feature on all 10 database providers).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The column, property and round-trip test on all 10 providers** | Coherent; switching provider keeps the behavior | Eight store pull requests |
| **B) EF Core only first** | Faster | Breaks the provider rule |

### Chosen Option: **A — all 10**

### Rationale

- `IScheduledMessageFactory.Create` keeps its signature: the orchestrator assigns `GroupKey` on the created message, so no provider factory changes. A contract test creates a message with each provider factory and asserts the property round-trips.

</details>

---

## Implementation Phases

**Delivery order** (every pull request builds on its own):

| PR | Content | Files | Lines (est.) |
| --- | --- | ---: | ---: |
| P1, P3, P5 | ADO.SqlServer, ADO.PostgreSQL, ADO.MySQL: property, column, scripts, store write and read, integration test | 9 | 160 |
| P2, P4, P6 | Dapper.SqlServer, Dapper.PostgreSQL, Dapper.MySQL | 7 | 130 |
| P7 | EF Core (3 providers) | 8 | 200 |
| P8 | MongoDB | 5 | 100 |
| P9 | `IScheduledMessage.GroupKey` and non-provider implementers | 14 | 120 |
| P10 | ADO and MongoDB stores use the interface member instead of the cast | 8 | 60 |
| P11 | Options, partition, scheduling API, error code | 12 | 450 |
| P12 | Group execution in orchestrator and processor, log, metric | 12 | 550 |
| P13 | Cycle scenarios on SqlServer, PostgreSQL and MySQL | 4 | 200 |
| P14 | Documentation, benchmark, changelog | 8 | 350 |

### Phase 1: ADO.NET providers (P1, P3, P5)

<details>
<summary>Tasks</summary>

1. `src/Encina.ADO.{Db}/Scheduling/ScheduledMessage.cs`: `public string? GroupKey { get; set; }`.
2. `src/Encina.ADO.{Db}/Scripts/004_CreateScheduledMessagesTable.sql` and `000_CreateAllTables.sql`: `GroupKey NVARCHAR(128) NULL` (SqlServer), `groupkey VARCHAR(128) NULL` in the casing the script uses (PostgreSQL), `VARCHAR(128) COLLATE utf8mb4_bin NULL` (MySQL).
3. `Scheduling/ScheduledMessageStoreADO.cs`: add the column to the `INSERT` and its parameter in `AddAsync`, and the assignment in `MapToScheduledMessage` (all three ADO stores map by hand). `ADO.PostgreSQL` also lists its columns in the due-message `SELECT` of `GetDueMessagesAsync`: add `groupkey` there (SqlServer and MySQL use `SELECT *`). Until P9 adds the interface member, write it with `(message as ScheduledMessage)?.GroupKey`.
4. Test schema: `tests/Encina.TestInfrastructure/Schemas/{SqlServer|PostgreSql|MySql}Schema.cs` and `tests/Encina.BenchmarkTests/Encina.ADO.Benchmarks/Infrastructure/AdoSchemaBuilder.cs`.
5. `PublicAPI.Unshipped.txt`, the package coverage manifest, `tests/Encina.IntegrationTests/ADO/{Db}/Scheduling/ScheduledMessageStoreADOTests.cs` (with key and with null: add, then read back through `GetDueMessagesAsync`).

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina issue #151, plan docs/plans/scheduling-grouping-implementation-plan-151.md. One database per pull request.
TASK: Add the nullable GroupKey column and property to Encina.ADO.{Db} and write and read it in ScheduledMessageStoreADO.
KEY RULES: update 004 and 000_CreateAllTables.sql together; async database calls with the CancellationToken; integration test through the shared [Collection("ADO-{Db}")] fixture; PublicAPI and manifest through mechanical-fixer; targets never go down.
REFERENCE FILES: src/Encina.ADO.SqlServer/Scheduling/ScheduledMessageStoreADO.cs, src/Encina.ADO.SqlServer/Scripts/004_CreateScheduledMessagesTable.sql, tests/Encina.IntegrationTests/ADO/SqlServer/Scheduling/ScheduledMessageStoreADOTests.cs
```

</details>

### Phase 2: Dapper providers (P2, P4, P6)

<details>
<summary>Tasks</summary>

1. `src/Encina.Dapper.{Db}/Scheduling/ScheduledMessage.cs`: the same property.
2. `Scripts/004_CreateScheduledMessagesTable.sql` and `000_CreateAllTables.sql`: the same column as Phase 1 for that database.
3. `Scheduling/ScheduledMessageStoreDapper.cs`: add `GroupKey` to the `INSERT` column and value lists. SqlServer and MySQL read with `SELECT *`; **Dapper.PostgreSQL lists its columns** in `GetDueMessagesAsync`, so add `groupkey` to that `SELECT` or the key is written and never read.
4. `PublicAPI.Unshipped.txt`, manifest, `tests/Encina.IntegrationTests/Dapper/{Db}/Scheduling/ScheduledMessageStoreDapperTests.cs` (read back through `GetDueMessagesAsync`); the Dapper benchmark schema builder in P2.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Encina issue #151, plan Phase 2. The ADO pull request of the same database is merged (shared test schema already has the column).
TASK: Add GroupKey to Encina.Dapper.{Db}: property, both SQL scripts, INSERT statement.
KEY RULES: both scripts; shared [Collection("Dapper-{Db}")] fixture; no per-class fixtures; PublicAPI and manifest through mechanical-fixer.
REFERENCE FILES: src/Encina.Dapper.SqlServer/Scheduling/ScheduledMessageStoreDapper.cs, tests/Encina.IntegrationTests/Dapper/SqlServer/Scheduling/ScheduledMessageStoreDapperTests.cs
```

</details>

### Phase 3: EF Core, MongoDB and the interface (P7 to P10)

<details>
<summary>Tasks</summary>

1. P7: `ScheduledMessage.cs`, `ScheduledMessageConfiguration.cs` (`HasMaxLength(128)`), PublicAPI, manifest, and the three per-database EF tests (`Infrastructure/EntityFrameworkCore/{SqlServer|PostgreSQL|MySQL}/Scheduling/`) plus `tests/Encina.TestInfrastructure/EFCore/ScheduledMessageStoreEFTestsBase.cs`.
2. P8: `src/Encina.MongoDB/Scheduling/ScheduledMessage.cs`, PublicAPI, manifest, `Infrastructure/MongoDB/Stores/ScheduledMessageStoreMongoDBIntegrationTests.cs` (read back through `GetDueMessagesAsync`).
3. P9: `string? GroupKey { get; set; }` on `IScheduledMessage`; `FakeScheduledMessage` (the property and its line in `Clone()`), the field copy in `FakeScheduledMessageStore.AddAsync`, the class in `ScheduledMessageFaker.cs`, `ArbitraryScheduledMessage`, the two `BenchmarkEntityFactory.cs` classes; the factory contract test and a unit test that the fake store keeps `GroupKey` for a foreign implementation and in `Clone()`.
4. P10: replace the `as ScheduledMessage` writes of the three ADO stores with `message.GroupKey`, and add `GroupKey = message.GroupKey` to the field copy in `ScheduledMessageStoreMongoDB.AddAsync`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: Encina issue #151, plan Phase 3. P1 to P6 are merged.
TASK: Add GroupKey to the EF Core entity and the MongoDB document, then to IScheduledMessage and every remaining implementer.
KEY RULES: IScheduledMessageFactory.Create keeps its signature; integration tests on SqlServer, PostgreSQL and MySQL through the shared EFCore collections, and on MongoDB; public API through mechanical-fixer; at most 15 files per pull request.
REFERENCE FILES: src/Encina.EntityFrameworkCore/Scheduling/ScheduledMessageConfiguration.cs, src/Encina.MongoDB/Scheduling/ScheduledMessageStoreMongoDB.cs, src/Encina.Messaging/Scheduling/IScheduledMessage.cs
```

</details>

### Phase 4: Group processing (P11, P12, P13)

P11 holds tasks 1 to 3, the `ScheduledMessageGrouping` unit and property tests, the orchestrator scheduling tests, the guard tests and the DI test. P12 holds tasks 4 to 7 with their unit and guard tests. P13 holds the cycle scenarios.

<details>
<summary>Tasks</summary>

1. `SchedulingOptions`: `bool EnableGrouping` (default `false`), `int MaxMessagesPerGroup` (default 100; values below 1 rejected with `ArgumentOutOfRangeException` by `RegisterScheduling`, before the options singleton is added).
2. `ScheduleOptions.GroupKey` and `RecurringOptions.GroupKey` (Dilemma 5 A): validated in the orchestrator, `Left` `scheduling.invalid_group_key` (`ErrorCategory.Validation`); assigned to the created message.
3. New `Scheduling/ScheduledMessageGrouping.cs` (internal static): `IReadOnlyList<ScheduledGroup> Partition(IReadOnlyList<IScheduledMessage> due, int maxPerGroup)`. Per Dilemma 7 A, each group and each message without a key is one unit; units are ordered by their first member in the store result; order inside a group is the store order. Adjacency of one key takes precedence over an unkeyed message's absolute position.
4. New `Scheduling/IScheduledGroupExecution.cs`: public `interface IScheduledGroupExecution : IAsyncDisposable { ValueTask<Either<EncinaError, Unit>> DispatchAsync(IScheduledMessage message, Type requestType, object request, CancellationToken ct); }`.
5. `SchedulerOrchestrator`: new overload `ProcessDueMessagesAsync(callback, Func<IScheduledGroupExecution> beginGroup, ct)`; it uses `beginGroup` only when `EnableGrouping` is on. Each member still runs through `TryProcessMessageAsync`, so retries, dead letters and recurring rescheduling are unchanged. A failure creating a group execution is not a failed attempt of its members: the members not yet dispatched are left due, with no store write and no retry consumed. A failure creating or disposing an execution is logged, the other units still run and their outcomes are saved, and `ProcessDueMessagesAsync` then returns `Left` `scheduling.group_execution_failed` (`ErrorCategory.Internal`), so the cycle never reports success. Members already dispatched keep their outcomes. A scope that always fails is retried every cycle and stays visible through that `Left`. A failed member ends the current execution and the next member gets a new one (Dilemma 6 A). `SaveChangesAsync` still runs once per batch.
6. `ScheduledMessageProcessor`: implements the group execution with `_serviceProvider.CreateAsyncScope()`; the orchestrator and the store stay in the cycle scope. One private method of the processor runs a message against a given scope's services and is used by both the ungrouped and the grouped path, so that the context restore of #1164 and the conditions of #155 wrap both alike. If #155 merged first, the execution's `DispatchAsync` returns its `ScheduledDispatchOutcome`; if #151 merged first, #155 changes this interface together with the orchestrator callback.
7. Logs and metrics: `Diagnostics/SchedulingGroupingLog.cs` (11109 `ScheduledGroupStarted`, Debug, member count only; 11110 `ScheduledGroupFailed`, Error, error code or `ForLogging()`), a `encina.scheduling.group.size` histogram on `SchedulingProcessorMetrics`, no key and no tenant tag.
8. Tests: `ScheduledMessageGroupingTests` (unit and FsCheck: every message appears exactly once, chunk size bound, order inside a group and between units), orchestrator and processor unit tests with `FakeTimeProvider` (including a scope creation failure: no `MarkAsFailedAsync`, members still due, `Left` returned), guard tests, a DI test with `ValidateOnBuild` and `ValidateScopes`, a test that a failed member's unsaved tracked change is not committed by the next member.
9. P13: `SchedulerCycleScenarios` and its three `SchedulerCycleEF{SqlServer,PostgreSql,MySql}Tests.cs` wrappers: two groups use different `DbContext` instances, and the failed-member case on a real database.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: Encina issue #151, plan Phase 4 (three pull requests, P11 to P13, each at most 15 files). GroupKey exists on the 10 providers and on IScheduledMessage; #1222 provides ScheduleOptions.
TASK: Add EnableGrouping and MaxMessagesPerGroup, partition the due batch, and dispatch each group in its own DI scope.
KEY RULES: grouping off keeps today's path byte for byte; a Left is never swallowed; cancellation propagates after saving outcomes; keys are never logged or tagged; EventIds 11109-11110 inside MessagingScheduling; TimeProvider only; CRAP <= 10 (put the group loop in its own methods); compose with the dispatcher signature of #735 and the restorer of #1164 if they are merged.
REFERENCE FILES: src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs, ScheduledMessageProcessor.cs, SchedulingOptions.cs, src/Encina.Messaging/MessagingServiceCollectionExtensions.cs, tests/Encina.IntegrationTests/Infrastructure/EntityFrameworkCore/Scheduling/SchedulerCycleScenarios.cs
```

</details>

### Phase 5: Documentation, benchmark and finalization (P14)

<details>
<summary>Tasks</summary>

1. Benchmark `tests/Encina.BenchmarkTests` (Messaging): partition cost and a grouped against ungrouped cycle with the fake store, run through `BenchmarkSwitcher`; results under `artifacts/performance/`.
2. `docs/features/scheduled-message-grouping.md`, `src/Encina.Messaging/README.md`, `docs/INVENTORY.md`, `ROADMAP.md` if the v0.18.0 row changes.
3. `changelog.d/151-scheduled-message-grouping.added.md`.
4. Load test justification `tests/Encina.LoadTests/Messaging/ScheduledGrouping.md` (the cycle is single-threaded).
5. Open a follow-up for bulk outcome marking if the benchmark shows store round trips dominate.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: Encina issue #151, plan Phase 5. Phases 1 to 4 are merged.
TASK: Document grouping, add the benchmark and the load test justification, add the changelog fragment.
KEY RULES: documentation through docs-writer; no throughput figure typed by hand; state that a group is not a transaction (Dilemma 3 A).
REFERENCE FILES: src/Encina.Messaging/README.md, changelog.d/README.md
```

</details>

### Per-file coverage targets

| File | unit | guard | integration | Justification |
| --- | ---: | ---: | ---: | --- |
| `ScheduledMessageGrouping.cs` | 100 | 30 | - | Pure logic; guard tests pass null and a limit below 1 |
| `IScheduledGroupExecution.cs` | 0 | 0 | - | Interface only, no executable code |
| `SchedulerOrchestrator.cs` | 90 | 30 | - | Keeps the manifest targets; guard tests call the new overload with null delegates |
| `ScheduledMessageProcessor.cs` | 85 | 15 | - | The group scope runs in processor unit tests; no integration test runs the hosted processor, and the manifest has no integration obligation for it |
| `SchedulingOptions.cs` | 100 | - | - | Defaults and setters |
| `Diagnostics/SchedulingGroupingLog.cs` | 90 | 0 | - | Source-generated methods called by the unit tests; internal, not reachable from guard tests |
| ADO and Dapper `ScheduledMessageStore*.cs` | - | 10 ADO, 9 Dapper | 90 | Keeps the manifest targets; round-trip covers the new column |
| `ScheduledMessageStoreMongoDB.cs` | 92 | 10 | 95 | Keeps the manifest targets |
| Provider `ScheduledMessage.cs` and `ScheduledMessageConfiguration.cs` | 90 | 0 | - | Properties only; no parameters to guard |
| `FakeScheduledMessageStore.cs` | 80 | 40 | - | The field copy is driven by unit tests; guard tests call `AddAsync` |
| `MessagingServiceCollectionExtensions.cs` | 95 | 60 | 70 | Keeps the manifest targets; option validation tested at registration |

---

## Research

### Relevant Standards & Specifications

| Reference | Relevance |
|-----------|-----------|
| `AGENTS.md` sections 3, 5, 6 | ROP, errors never swallowed, 10 providers, cross-cutting check |
| ADR-062 | `Validation` category of the new error code |
| ADR-054 D3, D4 | Meter names, no tenant tag without tenancy |
| ADR-021 | EventIds inside the registered range |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `SchedulerOrchestrator` | `src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs` | Per-message outcome logic reused per member |
| `ScheduledMessageProcessor` | same folder | Creates the group scopes |
| `IScheduledMessageDispatcher` | same folder | Resolved from the group scope |
| `SchedulingProcessorMetrics` | `src/Encina.Messaging/Diagnostics/` | Group size histogram |
| `SchedulerCycleScenarios` | `tests/Encina.IntegrationTests/Infrastructure/EntityFrameworkCore/Scheduling/` | End-to-end cycle on a real database |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` (`MessagingScheduling`, 11100-11199) | **11109-11110** | Used on main: 11100-11106, 11120-11125. #159 holds 11107-11108 (its plan's 2307-2308 after the #4007 move), #1222/#146/#150/#133/#147 hold 11126-11189, #739 holds 11190-11192. #155 takes 11111-11114 and #156 takes 11115-11118. Add the row to `docs/engineering/eventid-block-registry.md` in P12; re-check open plans first |

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Messaging production | 8 | 3 new |
| Provider production | 34 | Entities, stores, scripts |
| Testing packages | 3 | Fakes, Bogus, FsCheck |
| Tests and test infrastructure | 30 | Integration on 10 providers |
| Documentation, manifests, PublicAPI, changelog | 25 | |

---

## Combined AI Agent Prompts

<details>
<summary><strong>All phases</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10, pre-1.0, no backward compatibility. Rules in AGENTS.md. Issue #151, plan docs/plans/scheduling-grouping-implementation-plan-151.md. Confirm the maintainer's answers to Dilemmas 1 to 7 before starting.
IMPLEMENTATION OVERVIEW: (P1-P6) GroupKey column and property on ADO.NET and Dapper (PostgreSQL stores list their SELECT columns); (P7-P10) EF Core, MongoDB, then IScheduledMessage; (P11-P13) options, partition, per-group DI scope, cycle scenarios; (P14) docs and benchmark.
KEY PATTERNS: Either everywhere; per-message outcomes unchanged; keys never logged; EventIds 11109-11110; both SQL scripts per provider; shared [Collection] fixtures; at most 15 files per pull request.
REFERENCE FILES: src/Encina.Messaging/Scheduling/, src/Encina.ADO.SqlServer/Scheduling/, tests/Encina.IntegrationTests/Infrastructure/EntityFrameworkCore/Scheduling/
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | The due set changes every cycle; nothing to cache |
| 2 | OpenTelemetry | ✅ Include | Group size histogram (Phase 4); spans belong to #152 |
| 3 | Structured Logging | ✅ Include | EventIds 11109-11110 |
| 4 | Health Checks | ❌ N/A | No new dependency; `SchedulingHealthCheck` unchanged |
| 5 | Validation | ✅ Include | Key and option validation |
| 6 | Resilience | ❌ N/A | No external call; retries stay per message |
| 7 | Distributed Locks | ⏭️ Defer | The cycle lock of #716 covers groups unchanged |
| 8 | Transactions | ❌ N/A | A group is not a transaction under Dilemma 3 A; B would add it here |
| 9 | Idempotency | ⏭️ Defer | #735 gives each member its own key; grouping does not change it |
| 10 | Multi-Tenancy | ✅ Include | Tenant is part of the group identity (Dilemma 2 A or C); the boundary holds only once #739 adds the column |
| 11 | Module Isolation | ⏭️ Defer | The row has no `ModuleId`; #747 adds it and then joins the group identity |
| 12 | Audit Trail | ⏭️ Defer | Processing audit is #749 |

---

## Prerequisites & Dependencies

- #1222 (`ScheduleOptions`) for P11 under Dilemma 5 A. P1 to P10 do not need it.
- #4858 (a store `Left` on an outcome write still counts as success) should land before P12, which edits the same orchestrator methods; grouping adds no new outcome write.
- Open plans that touch the same files: #1222, #735 (dispatcher signature), #1164 (context envelope and restore in the processor, plan PR #4814), #739, #716, #147/#301 (order of the due fetch). Whoever merges second rebases; the store `INSERT` and `SELECT` lists collect each column.
- No dependency on #155 or #156; the three touch `SchedulerOrchestrator.ProcessDueMessagesAsync`, so they are delivered one at a time.

---

## Next Steps

1. The maintainer answers Dilemmas 1 to 7 when work starts.
2. Adversarial review of choices 8 and 9, then the `Verified` lines.
3. Brief P1 once the decisions are recorded.
