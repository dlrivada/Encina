# Implementation Plan: `Encina.Messaging` application idempotency keys for scheduled messages, and an honest delivery guarantee

> **Issue**: [#148](https://github.com/dlrivada/Encina/issues/148)
> **Type**: Feature
> **Verified against**: origin/main `736681995` (2026-12-08); the repository targets `net11.0` (`Directory.Build.props`)
> **Complexity**: High (6 phases, a column on all 10 database providers, 10 pull requests)
> **Estimated Scope**: ~350-450 lines of production code + ~1,100-1,400 lines of tests
> **Prerequisites**: [#735](https://github.com/dlrivada/Encina/issues/735) (dispatch carries a key) and [#1222](https://github.com/dlrivada/Encina/issues/1222) (`ScheduleOptions`), both planned, neither implemented

---

## Summary

### What "exactly-once" can mean (read first)

| Claim | Can Encina give it? | Why |
|-------|--------------------|-----|
| Exactly-once **delivery or execution** of a handler | No | A crash after the side effect and before the record is written redelivers the message |
| Exactly-once **effect** on data in the same database as the deduplication record | Yes, with conditions | The inbox processed mark commits in the business transaction (ADR-048): only for requests that run inside the Transaction pattern |
| The same, with **concurrent** redeliveries | Not today | ADR-048: concurrent redeliveries are not serialized; [#2401](https://github.com/dlrivada/Encina/issues/2401) |
| Exactly-once effect on an **external system** (payment, e-mail) | No | Encina can only pass a stable key to a provider that deduplicates by it |

### What the other plans already cover

- [#1222](https://github.com/dlrivada/Encina/issues/1222): `ScheduleKey` (upsert, cancel, reschedule by key). It stops a retried **scheduling call** from creating a second row.
- [#735](https://github.com/dlrivada/Encina/issues/735): every dispatch carries `"{Id}:{ScheduledAtUtc.Ticks}"` as `IRequestContext.IdempotencyKey`, a startup check, redispatch detection. It states the guarantee as at-least-once with consumer-side deduplication.
- [#124](https://github.com/dlrivada/Encina/issues/124) (plan open in PR #4925): inbox deduplication strategies. [#2401](https://github.com/dlrivada/Encina/issues/2401): atomic claim.

### What is left, and what this plan adds

Today `IScheduledMessage` has no idempotency key. #735's key identifies a **row's occurrence**, so two rows scheduled for the same business operation (`payment-{orderId}` scheduled by two paths) are two operations to every consumer. This plan adds an optional application-supplied `IdempotencyKey` on a scheduled message, persisted on all 10 providers, that replaces the row identity in the dispatch key, and it makes the guarantee explicit in the documentation. It adds no processed-key store under the recommendations (Design Choice 1).

Affected packages: `Encina.Messaging`, the six ADO.NET and Dapper packages, `Encina.EntityFrameworkCore`, `Encina.MongoDB`, `Encina.Testing.Fakes`, `Encina.Testing.Bogus`, `Encina.Testing.FsCheck`, `Encina` (EventId range). Provider category: Database (10); Scheduling (built-in).

---

## Design Choices

<details>
<summary><strong>1. Where processed keys are recorded</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Reuse the consumer-side records (inbox or cache idempotency), as the #735 plan proposes** | No new store on 10 providers; the processed mark can commit with the business effect | A handler not marked for deduplication can run twice |
| **B) A new `IProcessedIdempotencyKeyStore` checked by the scheduler** | Covers unmarked handlers | A new table and store on 10 providers; a record written before dispatch loses the message on a crash, one written after leaves the same crash window; it does not commit with the handler's transaction |

### Chosen Option: **A — reuse** (recommended, pending the maintainer)

### Rationale

- A wins when the handlers that matter are marked `IIdempotentRequest` or `IDistributedIdempotentRequest`. B wins when unmarked handlers must be protected against sequential redelivery and a durable key history is wanted for its own sake.
- This is the same question as the #735 plan's Design Choice 1; one answer covers both. If B is chosen, this plan is revised before work starts (about eight further pull requests).

**Class:** Dilemma

</details>

<details>
<summary><strong>2. What the application's key means</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Execution time: the key replaces the row id in the dispatch key; both rows are stored and dispatched, the consumer deduplicates** | Protects against crash redelivery and double scheduling; no unique index | The second row still runs through the scheduler and appears processed |
| **B) Scheduling time: a unique index rejects a second row with the same key** | No duplicate row | Overlaps #1222's `ScheduleKey`; does nothing about redelivery; a rejected key stays blocked while the row exists |
| **C) Both** | Covers both | Two meanings behind one property |

### Chosen Option: **A — execution time** (recommended, pending the maintainer)

### Rationale

- A wins against redelivery, which #1222 does not address. B wins when callers need a refusal at scheduling time and `ScheduleKey`'s upsert is not what they want. C wins only if one name must satisfy the issue's "duplicate messages with same key are rejected" and its "same execution" at once.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Scope of the application's key inside the consumer's records</strong></summary>

The inbox table's only key is `MessageId`, with no request type or tenant ([#3437](https://github.com/dlrivada/Encina/issues/3437)), so the cached response of one request type would be returned for another that reused the text.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `sched:{hash(request type name)}:{key}` (plus `:{ticks}` when recurring)** | Two command types never share a record; a caller of another entry point cannot guess and pre-claim it | A scheduled and an HTTP execution of one operation do not deduplicate against each other; renaming the type changes the key |
| **B) The key verbatim (plus `:{ticks}`)** | Deduplicates across entry points that use the same key | Collisions across request types return the wrong cached response; an HTTP client can claim a key first |

### Chosen Option: **A — namespaced** (recommended, pending the maintainer)

### Rationale

- A wins for keys chosen per operation (`payment-{orderId}` used by two commands). B wins when the point is that the scheduled run and a manual run of the same command are one operation and keys are globally unique by construction. With A, the type name used is the stored `RequestType` (the registry name once [#1221](https://github.com/dlrivada/Encina/issues/1221) is in).

**Class:** Dilemma

</details>

<details>
<summary><strong>4. How long a key protects</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The consumer's retention applies (`InboxOptions.MessageRetentionPeriod`, 30 days by default); no scheduling setting** | One retention, one purge | A job scheduled further apart than the retention is not deduplicated |
| **B) `SchedulingOptions.IdempotencyKeyRetention` (the issue's 7 days)** | Per-purpose retention | Needs the consumer to accept a retention per call, or the new store of Design Choice 1 B |

### Chosen Option: **A — consumer retention** (recommended, pending the maintainer)

### Rationale

- A wins while no new store exists. B wins if the maintainer chooses a new store or wants scheduled keys purged faster than other inbox records. The documentation states that protection ends at purge.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Wording of the guarantee in public documentation</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) "At-least-once with consumer-side deduplication", never "exactly-once"** | True in every configuration | Differs from the issue title and from the `AGENTS.md` wording for the Inbox |
| **B) "Effectively-once" with the conditions of the table above** | Names what marked, transactional handlers get | A reader can skip the conditions |
| **C) "Exactly-once processing" with conditions, as `AGENTS.md` section 3 words the Inbox** | Matches existing text | Contradicts ADR-048's documented limits unless every condition is repeated |

### Chosen Option: **A — at-least-once with deduplication** (recommended, pending the maintainer)

### Rationale

- A wins for an audience that will act on the word; B wins if the maintainer wants the stronger transactional case named; C wins if the maintainer keeps the pattern's established name. Under A or B the documentation pull request also corrects the "exactly-once" XML remarks of `InboxPipelineBehavior`, `InboxOrchestrator` and `DistributedIdempotencyPipelineBehavior` and proposes the `AGENTS.md` line to the maintainer.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Recurring messages: one key per occurrence</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The occurrence's `ScheduledAtUtc.Ticks` is appended for a recurring message** | Each occurrence runs; its redeliveries share a key | Two recurring series with one key deduplicate only on equal instants |
| **B) One key per series** | Simple | Only the first occurrence ever runs: the series stops having effect |

### Chosen Option: **A — per occurrence**

### Rationale

- B disables recurrence: `RescheduleRecurringMessageAsync` reuses the row, so every later occurrence would be answered from the first one's record.

**Class:** Settled

**Settled by:** AGENTS.md section 3 (Scheduling is delayed/recurring messages; errors are never reported as success): under B every later occurrence reports success without running; same reasoning as the settled Design Choice 2 of the [#735](https://github.com/dlrivada/Encina/issues/735) plan

</details>

<details>
<summary><strong>7. Optional key, persisted on every provider</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Nullable column on all 10 providers; null keeps #735's key** | Opt-in; same behavior for others | Schema change on 10 providers |
| **B) Only some providers, or a key held in memory** | Less work | The key is lost at restart or on a provider |

### Chosen Option: **A — nullable column everywhere**

### Rationale

- A pending dispatch outlives the process, so the key must be stored with the row; every provider-dependent feature covers all 10.

**Class:** Settled

**Settled by:** AGENTS.md section 5 (all 10 database providers) and section 3 (features are optional)

</details>

<details>
<summary><strong>8. Key length</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) 1 to 190 characters, not whitespace-only, no control characters; column 190** | The longest composed dispatch key (`sched:`, 32-character hash, key, ticks and two separators: 249) stays within the inbox `MessageId` of 255 characters | Longer natural keys must be hashed by the caller |
| **B) Unlimited** | No rule | Fails later at the inbox insert on SQL Server and MySQL |

### Chosen Option: **A — at most 190**

### Rationale

- `MessageId` is `NVARCHAR(255)` on SQL Server and `VARCHAR(255)` on MySQL; an invalid key returns `Left(scheduling.invalid_idempotency_key)` at scheduling time. The bound holds with or without the prefix of Design Choice 3.

**Class:** Trivial

**Settled by:** AGENTS.md section 3 (validation returns `Either` with detailed errors) and the `MessageId` column of `src/Encina.ADO.SqlServer/Scripts/002_CreateInboxMessagesTable.sql` (#1222 uses the same style of rule)

</details>

---

## Implementation Phases

### Phase 1: Persist the key, ADO.NET and Dapper (PR P1 to P6)

<details>
<summary><strong>Tasks</strong></summary>

One pull request per package, ADO.NET before Dapper for the same database (the shared test schema changes with the ADO.NET one). Each changes:

1. `Scripts/004_CreateScheduledMessagesTable.sql` and the table in `Scripts/000_CreateAllTables.sql`: `IdempotencyKey` `NVARCHAR(190)` / `VARCHAR(190)` NULL (edited in place, no migration).
2. `Scheduling/ScheduledMessage.cs`: `public string? IdempotencyKey { get; set; }` (concrete member only).
3. `ScheduledMessageStoreADO.cs` or `ScheduledMessageStoreDapper.cs`: the column in the `INSERT` list and parameters; **PostgreSQL** also in the explicit `SELECT` column list of `GetDueMessagesAsync` (SqlServer and MySQL use `SELECT *`); ADO.NET also reads it in `MapToScheduledMessage`.
4. `tests/Encina.TestInfrastructure/Schemas/{Database}Schema.cs` (ADO.NET pull requests), the database's block of `AdoSchemaBuilder.cs` or `DapperSchemaBuilder.cs`, one round-trip integration test, `PublicAPI.Unshipped.txt`, manifest.

Factories are unchanged: the property is assigned after `Create`, the style #1222 recommends for `ScheduleKey` (if that plan instead changes the factory signature, follow it).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina pre-1.0, net11.0, no migrations. Issue #148 persists an optional application idempotency key.
TASK: Add the column, model property, INSERT, SELECT list (PostgreSQL) and mapper for ONE package per pull request.
KEY RULES: nullable column; async database calls with CancellationToken; shared [Collection] fixtures; a store Left is
never swallowed; at most 15 files.
REFERENCE FILES: src/Encina.ADO.PostgreSQL/Scheduling/ScheduledMessageStoreADO.cs,
src/Encina.Dapper.PostgreSQL/Scheduling/ScheduledMessageStoreDapper.cs, tests/Encina.TestInfrastructure/Schemas/PostgreSqlSchema.cs
```

</details>

### Phase 2: EF Core and MongoDB (PR P7)

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.EntityFrameworkCore/Scheduling/ScheduledMessage.cs` and `ScheduledMessageConfiguration.cs`: property with max length 190 (one configuration for SqlServer, PostgreSQL, MySQL).
2. `src/Encina.MongoDB/Scheduling/ScheduledMessage.cs`: `[BsonElement("idempotencyKey")] string? IdempotencyKey`; the store inserts and reads whole documents, so no store change and no index.
3. Round-trip integration tests (EF Core ×3, MongoDB), PublicAPI ×2, manifests ×2.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: issue #148 Phase 2.
TASK: Add the property to the EF Core entity and configuration and to the MongoDB document, with round-trip tests.
KEY RULES: shared collections EFCore-SqlServer, EFCore-PostgreSQL, EFCore-MySQL and the MongoDB collection.
REFERENCE FILES: src/Encina.EntityFrameworkCore/Scheduling/ScheduledMessageConfiguration.cs, src/Encina.MongoDB/Scheduling/ScheduledMessage.cs
```

</details>

### Phase 3: Interface member and the other implementers (PR P8)

<details>
<summary><strong>Tasks</strong></summary>

1. `Scheduling/IScheduledMessage.cs`: `string? IdempotencyKey { get; set; }` with XML docs stating scope and guarantee.
2. The other implementers in the same pull request: `Testing.Fakes/Models/FakeScheduledMessage.cs`, `Testing.Fakes/Stores/FakeScheduledMessageStore.cs` (its `AddAsync` copies fields one by one, so it must copy the key), the nested fake of `Testing.Bogus/ScheduledMessageFaker.cs`, `ArbitraryScheduledMessage` in `Testing.FsCheck/ArbitraryMessages.cs`, the two benchmark `BenchmarkEntityFactory.cs`.
3. Contract test: a stored fake and a provider message round-trip the key. PublicAPI and manifests (about 14 files).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: issue #148 Phase 3; the 8 provider classes already have the property.
TASK: Add the interface member and update every other implementer so the pull request builds alone.
KEY RULES: grep for ": IScheduledMessage" first; the fake store copy must include the key.
REFERENCE FILES: src/Encina.Testing.Fakes/Stores/FakeScheduledMessageStore.cs
```

</details>

### Phase 4: Scheduling API and dispatch key, with observability (PR P9)

<details>
<summary><strong>Tasks</strong></summary>

1. `Scheduling/ScheduleOptions.cs` and `RecurringOptions.cs` (from #1222): `string? IdempotencyKey`.
2. `Scheduling/ScheduleIdempotencyKeyValidator.cs` (new, internal): Design Choice 8; `SchedulingErrorCodes.InvalidIdempotencyKey` (`ErrorCategory.Validation`, ADR-062).
3. `SchedulerOrchestrator`: validate, assign after `Create`; for the `UpsertByKeyAsync` path of #1222 the key is one of the mutable fields (add it to the upsert of the 8 stores if #1222 shipped an explicit column list; check before starting).
4. `ScheduledDispatchKey.Compose` (from #735) gains `(requestType, applicationKey)`: with a key, `sched:{32 hex characters of SHA-256 of requestType}:{key}`, plus `:{ticks}` when recurring (Design Choices 3 and 6); without one, #735's value unchanged. `ScheduledMessageProcessor` passes the stored values.
5. Register `MessagingScheduledKeys = (14150, 14199)`; `Diagnostics/ScheduledKeyLog.cs`: 14150 key rejected (Warning, error code only), 14151 dispatch used an application key (Debug, message id only; never the key). Registry row, PublicAPI, `AssemblyRanges`. Counter `encina.messaging.scheduling.keyed_dispatches` (tenant tag only with multi-tenancy, ADR-054 D4).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: issue #148 Phase 4; #735 PR A and #1222 P12 are merged. Check 14150-14199 is free.
TASK: Add the option, validation, orchestrator assignment, dispatch key composition, log and counter.
KEY RULES: Either<EncinaError,T>; TimeProvider; the key is data of the application: never in logs, tags or error
messages; a store Left fails the operation; CRAP <= 10; at most 15 files.
REFERENCE FILES: src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs, src/Encina.Messaging/Scheduling/ScheduledMessageProcessor.cs,
docs/plans/scheduled-dispatch-idempotency-implementation-plan-735.md
```

</details>

### Phase 5: Testing (with each PR; scenario in PR P10)

<details>
<summary><strong>Tasks</strong></summary>

1. Unit: composition (with and without key, recurring, two request types, length bound of 249 for the composed value), validator, orchestrator, processor.
2. Property: for any valid key and instant the composed value is at most 255 characters; equal inputs give equal values.
3. Integration scenario `ScheduledApplicationKeyScenario` on 10 providers (shared `[Collection]` fixtures, `ClearAllDataAsync` in `InitializeAsync`): two rows with one key and an inbox-marked command run the handler once, sequentially; two occurrences of a recurring message run twice. Concurrent redelivery is #2401's test, not this one.
4. Load and benchmark `.md` justifications.

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|-----:|------:|---------:|---------:|------------:|---------------|
| `ScheduledMessageStoreADO.cs` (×3) | 0 | 10 | 0 | 0 | 90 | Existing targets; the new column is exercised by the round trip |
| `ScheduledMessageStoreDapper.cs` (×3) | 0 | 9 | 0 | 0 | 90 | Existing targets |
| `ScheduledMessage.cs` (×8) | 100 | 0 | 0 | 0 | 0 | One auto property, no parameters; set by a unit test |
| `ScheduledMessageConfiguration.cs` | 100 | 0 | 0 | 0 | 90 | Model building asserted in unit tests and used by the EF integration tests |
| `FakeScheduledMessageStore.cs` | 95 | 40 | 60 | 0 | 0 | No target today; fully drivable in memory, confirm against the measured baseline |
| `Scheduling/ScheduleIdempotencyKeyValidator.cs` | 100 | 0 | 0 | 90 | 0 | Internal without `InternalsVisibleTo` for guard tests |
| `Scheduling/SchedulerOrchestrator.cs` | 90 | 30 | 0 | 0 | 60 | Existing unit and guard; integration from the scenario |
| `Scheduling/ScheduledDispatchKey.cs` | 100 | 0 | 0 | 90 | 70 | #735 targets kept; composition is a property |
| `Diagnostics/ScheduledKeyLog.cs` | 90 | 0 | 0 | 0 | 0 | Internal, observed with a fake logger |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```text
CONTEXT: issue #148 Phase 5; tests execute real package code.
TASK: Write the unit, property, contract and 10-provider scenario tests and the justification files.
KEY RULES: FakeTimeProvider; no Thread.Sleep; targets never go down; manifest targets with justifications.
REFERENCE FILES: tests/Encina.IntegrationTests/Messaging/InboxPipelineScenario.cs, .github/coverage-manifest/Encina.Messaging.json
```

</details>

### Phase 6: Documentation (with PR P10)

<details>
<summary><strong>Tasks</strong></summary>

1. The scheduling guide: the table "What exactly-once can mean", how to choose a key, `ScheduleKey` versus `IdempotencyKey`, retention, and that a handler `Left` cached by the inbox ([#3441](https://github.com/dlrivada/Encina/issues/3441)) also blocks later rows with the same key until it is fixed.
2. Wording per Design Choice 5; ADR for the decided Dilemmas; `changelog.d/148-scheduled-idempotency-keys.added.md`; README, `docs/INVENTORY.md`, `ROADMAP.md`.
3. Build with 0 warnings; flags at target; CRAP table.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 6</strong></summary>

```text
CONTEXT: issue #148 Phase 6; follow the encina-docs skill.
TASK: Guide, XML wording, ADR, changelog, INVENTORY.
KEY RULES: never promise exactly-once execution; English only.
REFERENCE FILES: docs/architecture/adr/048-inbox-record-vs-business-transaction.md, changelog.d/README.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard | Requirement | How this feature meets it |
|----------|-------------|---------------------------|
| SPEC-000 DEC-009; SPEC-002 issue table | #148 in 1.0; minimal slice is P-20 (#1222) | This plan is the remainder |
| ADR-048 | Atomic processed mark only inside a transaction; concurrent redeliveries not serialized | The guarantee table |
| ADR-050 (Scheduling row) | Idempotent dispatch required | Satisfied by #735; unchanged |
| ADR-021, ADR-062 | Registered EventIds; error categories | 14150-14199; `Validation` |
| Idempotency-key practice (comparable products: Stripe idempotent requests, AWS Powertools Idempotency) | Caller-supplied key, bounded retention | `ScheduleOptions.IdempotencyKey` |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `ScheduledDispatchKey` (#735), `ScheduleOptions` (#1222) | planned in `src/Encina.Messaging/Scheduling/` | Extended |
| `InboxPipelineBehavior`, `InboxOrchestrator` | `src/Encina.Messaging/Inbox/` | Deduplicate by the dispatch key |
| `DistributedIdempotencyPipelineBehavior` | `src/Encina.Caching/Behaviors/` | Cache-side consumer |
| 8 scheduled stores, 6 script sets, EF configuration, Mongo document | providers | Column |
| `FakeScheduledMessageStore`, `InstrumentedScheduledMessageStore` | Fakes, OpenTelemetry | Fake copies the key; the decorator passes the object through |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` | `MessagingScheduledKeys` = **14150-14199** (14150-14151 used) | 14000-14099 claimed by the #124 and #126 plans, 14100-14149 by the #134 plan; no claim of 14150 or above found in `EventIdRanges.cs`, the block registry, `docs/plans` or open PR diffs on 2026-12-08 |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Provider source and scripts | 27 | 6 packages × (model, store, 2 scripts), EF 2, Mongo 1 |
| Messaging and testing packages | 11 | interface, options, validator, orchestrator, key, processor, log, EventIdRanges, fakes, Bogus, FsCheck |
| Test infrastructure and tests | 30 | schemas, benchmark builders, round trips, unit, property, contract, scenario, justifications |
| Metadata and documentation | 30 | PublicAPI, manifests, registry, changelog, guide, ADR, INVENTORY, README |
| **Total** | **~98** | Ten pull requests |

### Pull request split

Each builds alone, at most 15 files and 1,500 lines; counts include tests, manifests and PublicAPI.

| PR | Content | Files |
|----|---------|------:|
| P1-P6 | One ADO.NET or Dapper package each (SqlServer, PostgreSQL, MySQL; ADO.NET first) | 8 to 9 |
| P7 | EF Core and MongoDB | 12 |
| P8 | Interface member, fakes, Bogus, FsCheck, benchmarks | 14 |
| P9 | Scheduling API, key composition, log, counter, EventId range, unit and property tests | 15 |
| P10 | 10-provider scenario and documentation | 14 |

If P9 passes 15 files at pick-up (the upsert change of Phase 4 task 3), the log, counter and EventId range move to their own pull request.

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT:
Encina is pre-1.0, net11.0, C# 14, nullable enabled, no compatibility layers or migrations. Issue #148 builds on #735
(dispatch key) and #1222 (ScheduleOptions); both merged first.

IMPLEMENTATION OVERVIEW:
1. Nullable IdempotencyKey column and property on 10 providers, one pull request per ADO.NET/Dapper package.
2. IScheduledMessage member with every implementer.
3. ScheduleOptions.IdempotencyKey, validation (1..200), namespaced dispatch key, per occurrence when recurring.
4. EventIds 14150-14151, counter, 10-provider scenario, guide stating what exactly-once can and cannot mean.

KEY PATTERNS:
- Ask the maintainer Dilemmas 1 to 5 first. At-least-once execution; never claim exactly-once.
- ROP; TimeProvider; never log the key; background Left is never swallowed; CRAP <= 10.

REFERENCE FILES:
docs/plans/scheduled-dispatch-idempotency-implementation-plan-735.md,
docs/plans/scheduling-schedule-key-implementation-plan-1222.md, src/Encina.Messaging/Scheduling/,
docs/architecture/adr/048-inbox-record-vs-business-transaction.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | The cache-side consumer already exists; nothing new is cached |
| 2 | OpenTelemetry | ✅ | Counter of keyed dispatches (Phase 4) |
| 3 | Structured Logging | ✅ | EventIds 14150-14151, never the key |
| 4 | Health Checks | ❌ | No new dependency |
| 5 | Validation | ✅ | Key validated at scheduling time (Design Choice 8) |
| 6 | Resilience | ❌ | Retry policy unchanged |
| 7 | Distributed Locks | ❌ | Concurrent dispatch belongs to [#1251](https://github.com/dlrivada/Encina/issues/1251) and [#716](https://github.com/dlrivada/Encina/issues/716) |
| 8 | Transactions | ❌ | The atomic processed mark is ADR-048's, unchanged |
| 9 | Idempotency | ✅ | This feature |
| 10 | Multi-Tenancy | ✅ | The key is not composed with a tenant here; the consumer's key carries it ([#3437](https://github.com/dlrivada/Encina/issues/3437), [#2452](https://github.com/dlrivada/Encina/issues/2452)) and scheduled rows gain `TenantId` with [#739](https://github.com/dlrivada/Encina/issues/739). With multi-tenancy on, do not ship P9 before #739 and #3437: one tenant's key would deduplicate another's (fail closed) |
| 11 | Module Isolation | ⏭️ | `ModuleId` in messaging stays with [#747](https://github.com/dlrivada/Encina/issues/747) |
| 12 | Audit Trail | ❌ | A deduplicated dispatch changes no compliance state |

---

## Prerequisites & Dependencies

| Issue | Relation | Notes |
|-------|----------|-------|
| [#735](https://github.com/dlrivada/Encina/issues/735) | Blocks P9 | The dispatch context and `ScheduledDispatchKey` |
| [#1222](https://github.com/dlrivada/Encina/issues/1222) | Blocks P1 | Same stores and scripts; its `ScheduleOptions` carries the new option |
| [#2401](https://github.com/dlrivada/Encina/issues/2401) | Limits the guarantee | Concurrent redeliveries |
| [#3441](https://github.com/dlrivada/Encina/issues/3441) | Limits the guarantee | A cached transient `Left` is permanent for its key |
| [#739](https://github.com/dlrivada/Encina/issues/739), [#3437](https://github.com/dlrivada/Encina/issues/3437) | Blocks P9 for multi-tenant hosts | Tenant in the consumer's key |
| [#124](https://github.com/dlrivada/Encina/issues/124) | Related (PR #4925) | Inbox key sources and windows; the dispatch key is its "context key" |

---

## Next Steps

1. At pick-up, confirm #1222 and #735 are merged; ask the maintainer Dilemmas 1 to 5, record the answers in `## Maintainer Decisions`, run `check-plan.ps1` without `-Draft`.
2. Re-grep `IScheduledMessage` implementers and every `SELECT` column list before P1.
3. Re-check 14150-14199 before P9.
