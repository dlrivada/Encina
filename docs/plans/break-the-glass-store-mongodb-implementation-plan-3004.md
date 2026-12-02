# Implementation Plan: Break-the-Glass Store on MongoDB, Slice S4 of #1244 Phase 5

> **Issue**: [#3004](https://github.com/dlrivada/Encina/issues/3004)
> **Type**: Feature (provider slice)
> **Parent**: [#1244](https://github.com/dlrivada/Encina/issues/1244), plan `docs/plans/break-the-glass-implementation-plan-1244.md` (Phase 5, 5d and 5e; Maintainer Decisions 28-34), decision screen `artifacts/decisions/1244-phase-5-screen.md` (P1-P33)
> **Related**: #3001 (S1, SQL Server: the pattern), #3002 (S2, PostgreSQL), #3003 (S3, MySQL)
> **Complexity**: Low-Medium (one store; the open point is what `CreateIndexes = false` does to the atomicity guarantee)
> **Estimated Scope**: ~600 lines of production code + ~700 lines of tests, in two pull requests of at most 15 files each

This plan refers to #1244 for every design decision and does not repeat or re-decide them. It adds only what a worker needs to implement the MongoDB slice.

---

## Summary

### What exists today (read on 2026-12-02, `origin/main` `c95c29853`)

- **Nothing of this slice is written**: `src/Encina.MongoDB/BreakTheGlass/` does not exist. S0 added the flag `EncinaMongoDbOptions.UseBreakTheGlassStore` (`src/Encina.MongoDB/EncinaMongoDbOptions.cs`, no effect yet; its remarks already say the store relies on a partial unique index created through `CreateIndexes`) and the collection name `EncinaMongoDbOptions.Collections.BreakTheGlassElevations` (`break_glass_elevations`).
- **Dependencies from #1244 Phases 1-4 are merged**: `IBreakTheGlassStore`, `BreakTheGlassLimits`, `BreakTheGlassErrors` (`break_glass.already_active`, `break_glass.store_failed`), `InMemoryBreakTheGlassStore` in `src/Encina.Security.BreakTheGlass/`; the shared contract `tests/Encina.ContractTests/Security/BreakTheGlass/BreakTheGlassStoreContract.cs` (linked into `Encina.IntegrationTests`). No dependency on an unmerged phase.
- **The pattern exists**: S1 SQL Server (`7622dcfd0`, `143c5f534`) and the S2 PostgreSQL ADO and Dapper stores (`dd2dbb770`) for behavior; for the MongoDB shape `src/Encina.MongoDB/Auditing/ReadAuditStoreMongoDB.cs` and `ReadAuditEntryDocument.cs` (`[BsonId]`, `[BsonRepresentation(BsonType.String)]` Guid, snake_case), `src/Encina.MongoDB/DeadLetter/DeadLetterStoreMongoDB.cs` (duplicate key through `MongoWriteException` with `ServerErrorCategory.DuplicateKey`) and `MongoDbIndexCreator` (`src/Encina.MongoDB/MongoDbIndexCreator.cs`: one entry per `Use*` flag in `FeatureIndexCreators()`).
- **`Encina.MongoDB.csproj` does not reference `Encina.Security.BreakTheGlass`** (it references `Encina.Security.Audit`), so this slice adds the project reference.
- **The index creator runs only when `CreateIndexes` is true**: `ServiceCollectionExtensions.cs` registers `MongoDbIndexCreator` under `if (!options.CreateIndexes) return;` (about line 741). The maintainer's follow-up comment on this issue (from the PR #3044 review) asks that the slice must not leave the one-effective-elevation guarantee off when `CreateIndexes = false`: create the index regardless, or fail start-up when it is missing.

### What this plan delivers

- **PR-1**: `BreakTheGlassElevationDocument`, `BreakTheGlassStoreMongoDB`, the partial unique index and the other indexes in `MongoDbIndexCreator`, the registration (flag, in-memory default removed, `TryAddScoped`), the project reference, the handling of `CreateIndexes = false` (Design Choice 1), and the tests: unit, guard, the shared contract on the MongoDB collection fixture, property integration.
- **PR-2**: the MongoDB README (documenting the index requirement) and the changelog fragment.
- Affected packages: `Encina.MongoDB`. Provider category: database (1 of the 10).
- Not delivered: the relational providers (#3001 done, #3002, #3003), logging and metrics (#1244 Phase 7).

---

## Design Choices

<details>
<summary><strong>1. What `CreateIndexes = false` does to the active-key index</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) With `UseBreakTheGlassStore` on, the break-the-glass indexes are created at start-up even when `CreateIndexes` is false (`MongoDbIndexCreator` is registered when `CreateIndexes || UseBreakTheGlassStore`; with `CreateIndexes = false` only the break-the-glass entry runs)** | The guarantee holds in every configuration with no operator step; no new type | The documented opt-out of `CreateIndexes` no longer covers this feature; an application whose database user cannot create indexes fails at start-up with the driver's error |
| **B) Keep the opt-out; a start-up check lists the collection's indexes and throws a clear `InvalidOperationException` naming the missing index and its definition when `CreateIndexes = false`, `UseBreakTheGlassStore` is on and the index is absent** | Respects the opt-out; the application's DBA creates the index with the published definition | A new hosted check and a published index definition to maintain; the operator must act before the first start |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

- Both options fail closed, so the maintainer principle of 2026-10-30 (compliance is never optional) is met either way; the difference is who owns the index. A needs no operator step and no extra file; B keeps `CreateIndexes` meaning "the application manages every index" and costs one hosted check and its tests (one more file in PR-1). The decision belongs to the maintainer because it changes what a documented option means.
- The index creator keeps its idempotent `CreateManyAsync`, so A is safe on every start.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. How MongoDB enforces one effective elevation</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A unique index on `(tenant_id, user_id, subject_id, scope)` with `partialFilterExpression { status: 0 }`, created through `MongoDbIndexCreator` keyed on `UseBreakTheGlassStore`; a null tenant is stored as an explicit `null` (a unique index treats nulls as equal), so no derived key is needed** | Same behavior as the other providers; the mechanism every other Mongo feature uses (the dead-letter unique index); strings compare binary (no collation set) so keys are case-sensitive | Atomicity depends on the index existing (Design Choice 1) |
| **B) A derived `active_key` field** | One definition across providers | A second field kept in sync on every transition (the drift risk P3 rejected) |
| **C) A lock** | No index | No database guarantee; contradicts the atomic conditional insert rule |

### Chosen Option: **A**

### Rationale

- `AddAsync` closes the stale Active rows of the key (`UpdateManyAsync` with `status = 0` and `expires_at_utc <= openedAtUtc`, set `status = Expired`, reason `expired`, `closed_at_utc` = the new `OpenedAtUtc`, `expiry_recorded_at_utc` left null) and then inserts with `InsertOneAsync`; of two concurrent inserts the index lets one through and the other fails with `MongoWriteException` of category `DuplicateKey` on the index name, which becomes `break_glass.already_active` (any other duplicate, such as the `_id`, stays `store_failed`). A blank or whitespace tenant is stored and matched as no tenant, as in the other stores. The three other indexes are the ones of plan task 2: effective `(tenant_id, user_id, subject_id, scope, status, expires_at_utc)`, review queue `(tenant_id, review_outcome, opened_at_utc)`, expiry `(status, expires_at_utc)`.

**Class:** Settled
**Settled by:** #1244 plan Phase 5 cross-provider rule and Maintainer Decisions 28-30; screen P1 (A), P2 (folded into P3; Mongo treats nulls as equal), P3, P13 (case-sensitive keys), P17 (A) and Maintainer Decision 34 only for "the index and the creator entry are keyed on `UseBreakTheGlassStore`" (`DeadLetterStoreMongoDB`'s precedent). Their sentence that `CreateIndexes = false` removes the guarantee is overridden by the maintainer's comment of 2026-10-30 on #3004 and is Design Choice 1; this row holds under both of its options (same index, same creator entry)

</details>

<details>
<summary><strong>3. Document shape and conditional updates</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `BreakTheGlassElevationDocument` with snake_case `[BsonElement]` names, the elevation id as the string `_id` (`[BsonId]`, `BsonType.String`), UTC `DateTime` timestamps (BSON Date, milliseconds), `status` and `review_outcome` as `int`; `TryCloseAsync` and `TryRecordReviewAsync` as `UpdateOneAsync` with filters on `status` and `review_outcome`, the result decided by `ModifiedCount == 1`** | Matches every Mongo store and the other providers; the contract clock starts on a whole second so millisecond precision round-trips | None |
| **B) Raw `BsonDocument`s** | No class | Loses type safety and the unit-testable mapping |

### Chosen Option: **A**

### Rationale

- The enum values are persisted and must not change; the tenant filter in every update and read matches `null` only against rows with a null tenant.

**Class:** Settled
**Settled by:** Screen P10 (`ReadAuditEntryDocument.cs`), P11, P12, P18, P19, P27, P28; #1244 plan Phase 5 task 8

</details>

<details>
<summary><strong>4. Transactions and registration</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) No transactions: every operation is a single-document or single-statement atomic write; the registration removes the in-memory default by implementation type and then `TryAddScoped<IBreakTheGlassStore, BreakTheGlassStoreMongoDB>()`, so the database store wins in any order and an application's own registration is never replaced** | Works on the standalone fixture (no transactions) and on every deployment; the same registration rule as the nine relational providers | None |
| **B) Multi-document transactions** | Stronger isolation | Needs a replica set; the fixture is standalone |

### Chosen Option: **A**

### Rationale

- Nothing here needs a multi-document transaction; stale-close then insert is safe because the stale close is idempotent and the index arbitrates the insert.

**Class:** Settled
**Settled by:** Screen P20, P21, P22 (registration), P32 (`MongoDbFixture.cs`: standalone, no transactions); plan cross-cutting row 8

</details>

<details>
<summary><strong>5. Pull request split</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) PR-1 code and tests (12 files, 13 with the index check of Design Choice 1 B), PR-2 README and changelog fragment (2 files)** | Within 15 files; each builds alone; the S1 and S2 precedent | Documentation lands after the code |
| **B) One pull request** | One merge | 14 files (15 with the index check of Design Choice 1 B): at the limit, no margin |

### Chosen Option: **A**

### Rationale

- Keeps the margin under `AGENTS.md` section 11 whichever option Design Choice 1 takes.

**Class:** Trivial
**Settled by:** `AGENTS.md` section 11 (pull request size); `dd91fa6d5` (the S1 documentation pull request)

</details>

### Register of defaults and semantics

| Id | Choice | Class | Basis |
|----|--------|-------|-------|
| C1 | Collection `break_glass_elevations` from `EncinaMongoDbOptions.Collections.BreakTheGlassElevations`; the index names reuse `UX_BreakTheGlassElevations_ActiveKey`, `IX_BreakTheGlassElevations_Effective`, `_ReviewQueue`, `_Expiry` | Settled | S0; screen P18 |
| C2 | Field lengths are enforced in core by `BreakTheGlassLimits` before the store; MongoDB has no column sizes | Settled | Screen P14 |
| C3 | No new `EncinaError` code, so no ADR-062 category work | Settled | `BreakTheGlassErrors` |
| C4 | No `[LoggerMessage]` in the store; the existing `Log.IndexesCreatedSuccessfully` of `MongoDbIndexCreator` is unchanged; no exception message is logged | Settled | Plan cross-cutting row 3, Phase 7; `AGENTS.md` section 3 |
| C5 | The store never reads the clock; every timestamp comes from the caller | Settled | `IBreakTheGlassStore`; `AGENTS.md` section 3 |
| C6 | Every method returns `Left(break_glass.store_failed)` on a provider exception; a cancelled call still cancels | Settled | Screen P28; plan Phase 5 task 6 |

---

## Implementation Phases

### Phase 1: MongoDB store, index, registration and tests (pull request PR-1)

> **Goal**: `IBreakTheGlassStore` on MongoDB, atomic, case-sensitive, with the index guaranteed according to Design Choice 1.

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.MongoDB/BreakTheGlass/BreakTheGlassElevationDocument.cs` (public sealed, `FromElevation` and `ToElevation`, XML docs) and `BreakTheGlassStoreMongoDB.cs` (public sealed, `IMongoClient` and `IOptions<EncinaMongoDbOptions>` as `ReadAuditStoreMongoDB`; all 9 methods of `IBreakTheGlassStore`; async with `CancellationToken`).
2. **Modify** `src/Encina.MongoDB/MongoDbIndexCreator.cs`: a `(_options.UseBreakTheGlassStore, CreateBreakTheGlassIndexesAsync)` entry and a static builder of the four index models (testable like `BuildDeadLetterIndexModels`).
3. **Design Choice 1** (apply the maintainer's answer; recommended A): A registers the creator when `CreateIndexes || UseBreakTheGlassStore` and, with `CreateIndexes = false`, runs only the break-the-glass entry; B adds `BreakTheGlassIndexCheck` (hosted, internal) that throws when the index is missing. Do not start this task before the answer.
4. **Modify** `src/Encina.MongoDB/ServiceCollectionExtensions.cs` (a `RegisterBreakTheGlassStore` next to `RegisterReadAuditStore`: remove `InMemoryBreakTheGlassStore` default descriptors by implementation type, then `TryAddScoped`), `src/Encina.MongoDB/Encina.MongoDB.csproj` (project reference to `Encina.Security.BreakTheGlass`), `src/Encina.MongoDB/EncinaMongoDbOptions.cs` (the remarks of `UseBreakTheGlassStore` and `CreateIndexes` state the outcome of Design Choice 1; the flag's "takes effect when the store lands" sentence goes), `.github/coverage-manifest/Encina.MongoDB.json`.
5. Tests: new `tests/Encina.UnitTests/Security/BreakTheGlass/BreakTheGlassMongoDbStoreTests.cs` (registration in both orders under `ValidateOnBuild` and `ValidateScopes`, the application's own store never overridden, flag off keeps the InMemory default, `CreateIndexes = false` behavior per the answer, the document round trip, the four index models, an unreachable server returns `store_failed`, a cancelled call throws), edited `tests/Encina.UnitTests/MongoDB/MongoDbIndexCreatorTests.cs` (the new entry runs only for the flag), new `tests/Encina.GuardTests/Security/BreakTheGlass/BreakTheGlassMongoDbStoreGuardTests.cs`, new `tests/Encina.IntegrationTests/Security/BreakTheGlass/BreakTheGlassStoreMongoDbIntegrationTests.cs` (subclass `BreakTheGlassStoreContract` on `[Collection(MongoDbCollection.Name)]` with `MongoDbFixture`, the indexes created through the real `MongoDbIndexCreator`, concurrent `AddAsync` arbitration across two store instances, null-tenant uniqueness, case-sensitive ids, and the `CreateIndexes = false` fact of Design Choice 1), edited `BreakTheGlassStorePropertyIntegrationTests.cs` (a MongoDB class).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT:
Encina (.NET 10, C# 14, pre-1.0). Issue #3004, plan docs/plans/break-the-glass-store-mongodb-implementation-plan-3004.md, phase 1.
Design and decisions P1-P33 are in docs/plans/break-the-glass-implementation-plan-1244.md (Phase 5) and artifacts/decisions/1244-phase-5-screen.md; do not re-decide them.
Design Choice 1 of the plan (CreateIndexes = false) is recommended A and pending the maintainer: apply the maintainer's answer, do not choose.

TASK:
1. Add BreakTheGlassElevationDocument and BreakTheGlassStoreMongoDB; the four indexes in MongoDbIndexCreator; the registration and the project reference.
2. Implement the CreateIndexes = false outcome as answered; update the options remarks.
3. Tests: unit, guard, contract on the MongoDB collection fixture, property integration; manifest rows with per-flag targets.

KEY RULES:
- Async with CancellationToken only; Left(break_glass.store_failed) on every provider exception; a cancelled call still cancels.
- EncinaError.Message and exception messages never reach logs; the duplicate-key classifier may read the index name, not log it.
- The database store wins over the InMemory default in any order and never removes an application registration.
- No [Obsolete], no new EventIds; index creation stays asynchronous (never the synchronous CreateOne).

REFERENCE FILES:
- src/Encina.MongoDB/Auditing/ReadAuditStoreMongoDB.cs and ReadAuditEntryDocument.cs
- src/Encina.MongoDB/DeadLetter/DeadLetterStoreMongoDB.cs (duplicate key), src/Encina.MongoDB/MongoDbIndexCreator.cs
- src/Encina.ADO.PostgreSQL/BreakTheGlass/BreakTheGlassStoreADO.cs (behavior of AddAsync, TryCloseAsync)
- tests/Encina.IntegrationTests/Security/Audit/MongoDB/ReadAuditStoreMongoDBIntegrationTests.cs
```

</details>

---

### Phase 2: Documentation and changelog (pull request PR-2)

> **Goal**: The MongoDB package documents the store and the index requirement.

<details>
<summary><strong>Tasks</strong></summary>

1. **Modify** (through `docs-writer`) `src/Encina.MongoDB/README.md`: turning on `UseBreakTheGlassStore`, the collection and the four indexes, and what `CreateIndexes = false` means for this store (per Design Choice 1).
2. **Create** (through `mechanical-fixer`) `changelog.d/3004-break-the-glass-store-mongodb.added.md`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT:
Issue #3004 plan docs/plans/break-the-glass-store-mongodb-implementation-plan-3004.md, phase 2. Phase 1 merged.

TASK:
1. Document the MongoDB break-the-glass store and the CreateIndexes outcome in the package README (docs-writer).
2. Add the changelog fragment (mechanical-fixer).

KEY RULES:
- No hand-typed coverage figures; English only; no AI attribution.

REFERENCE FILES:
- src/Encina.MongoDB/README.md, src/Encina.ADO.SqlServer/README.md (the S1 section, dd91fa6d5)
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Provision | Use in this feature |
|--------|-----------|---------------------|
| #1244 plan Phase 5 and Maintainer Decisions 28-34 | Atomic add, partial unique index on MongoDB, `UseBreakTheGlassStore`-keyed index creation | The behavior; not re-decided here |
| SPEC-002 DEC-006, `AGENTS.md` section 3 | Compliance gates fail closed | Design Choice 1; the maintainer's comment of 2026-10-30 on #3004 |
| ADR-018 | Cross-cutting evaluation | The matrix below |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `IBreakTheGlassStore`, `BreakTheGlassLimits`, `BreakTheGlassErrors` | `src/Encina.Security.BreakTheGlass/` | Contract, error codes |
| `ReadAuditStoreMongoDB`, `ReadAuditEntryDocument` | `src/Encina.MongoDB/Auditing/` | Store and document shape |
| `DeadLetterStoreMongoDB` | `src/Encina.MongoDB/DeadLetter/` | Duplicate-key classification |
| `MongoDbIndexCreator`, `RegisterReadAuditStore`, the `CreateIndexes` registration | `src/Encina.MongoDB/MongoDbIndexCreator.cs`, `src/Encina.MongoDB/ServiceCollectionExtensions.cs` | Index entry, registration |
| `EncinaMongoDbOptions.UseBreakTheGlassStore`, `Collections.BreakTheGlassElevations` | `src/Encina.MongoDB/EncinaMongoDbOptions.cs` | S0 flag and collection name |
| `BreakTheGlassStoreContract` | `tests/Encina.ContractTests/Security/BreakTheGlass/` | Shared facts |
| `MongoDbFixture`, `MongoDbCollection.Name`; `MongoDbIndexCreatorTests` | `tests/Encina.TestInfrastructure/Fixtures/MongoDbFixture.cs`, `tests/Encina.IntegrationTests/Security/Audit/MongoDB/`, `tests/Encina.UnitTests/MongoDB/` | Real MongoDB; index tests to extend |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| none | none | The store logs nothing; no `[LoggerMessage]`, nothing claimed from `docs/engineering/eventid-block-registry.md`. `SecurityBreakTheGlass` 9750-9799 belongs to the package of #1244 |

### Estimated File Count

| PR | Content | New src | Changed src | New tests | Edited tests | Manifest | Other | Files | Lines (est.) |
|----|---------|---------|-------------|-----------|--------------|----------|-------|-------|--------------|
| PR-1 | Store, index, registration, tests | 2 (+1 if Design Choice 1 is B) | 4 (`MongoDbIndexCreator.cs`, `ServiceCollectionExtensions.cs`, `EncinaMongoDbOptions.cs`, csproj) | 3 | 2 | 1 | 0 | 12 (13) | ~1,300 |
| PR-2 | README and fragment | 0 | 1 (README) | 0 | 0 | 0 | 1 (fragment) | 2 | ~70 |
| **Total** | | **2 (3)** | **5** | **3** | **2** | **1** | **1** | **14 (15)** | **~1,370** |

PR-1 files, by name: new `BreakTheGlassElevationDocument.cs`, `BreakTheGlassStoreMongoDB.cs` (and `BreakTheGlassIndexCheck.cs` for option B); changed the four above; new tests `BreakTheGlassMongoDbStoreTests.cs`, `BreakTheGlassMongoDbStoreGuardTests.cs`, `BreakTheGlassStoreMongoDbIntegrationTests.cs`; edited `MongoDbIndexCreatorTests.cs`, `BreakTheGlassStorePropertyIntegrationTests.cs`; changed `.github/coverage-manifest/Encina.MongoDB.json`. PublicAPI: no break-the-glass line exists in `PublicAPI.Unshipped.txt` of the MongoDB package and the relational slices added none; the worker confirms RS0016 stays silent for the two new public types and routes any line through `mechanical-fixer`.

Per-file per-flag targets (unit, guard, contract, property, integration; each reachable inside PR-1):

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `BreakTheGlass/BreakTheGlassStoreMongoDB.cs` | 20 | 5 | 0 | 0 | 85 | Unit covers the failure paths against an unreachable server and cancellation; guard only the argument checks (the merged relational stores are 25 / 5); integration is 85 like `ReadAuditStoreMongoDB.cs` (target 85, measured 86.27) because the nine `store_failed` catch blocks are reached by the unit flag, not by a real database; the contract and property flags run only the in-memory store, so 0 |
| `BreakTheGlass/BreakTheGlassElevationDocument.cs` | 85 | 30 | 0 | 0 | 90 | Conversion in both directions and the BSON mapping are pure and unit-tested; guard covers the null arguments of the two conversion methods; the integration contract round-trips every field |
| `MongoDbIndexCreator.cs` (manifest today 80 / 10 / 0) | 80 | 10 | 0 | 0 | 0 | Targets never go down: kept at the manifest values; the new index models are pure and unit-tested like `BuildDeadLetterIndexModels`; integration stays 0 in the manifest, so the real-creator integration test proves the unique violation without adding measured integration coverage to this file |
| `ServiceCollectionExtensions.cs` (manifest today 55 / 2 / 20) | 55 | 2 | 0 | 0 | 20 | Targets never go down: kept; the new `RegisterBreakTheGlassStore` and the creator registration are covered by the unit registration tests in both orders and by the `CreateIndexes = false` case |
| `EncinaMongoDbOptions.cs` (manifest today 95 / 65 / 85) | 95 | 65 | 0 | 0 | 85 | Targets never go down: kept; the change is XML remarks only, no executable line, so the measured values do not move |
| `BreakTheGlassIndexCheck.cs` (only if Design Choice 1 is B) | 85 | 15 | 0 | 0 | 70 | Both outcomes (index present, index missing) run in unit tests with a substituted collection; guard covers the constructor; the integration fact runs it against a database with and without the index |

Measure with the commands of `AGENTS.md` section 9 and report the measured values against these targets in the pull request.

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
You are implementing issue #3004 - break-the-glass store on MongoDB - in two pull requests.

PROJECT CONTEXT:
- Encina is a .NET 10 / C# 14 library; pre-1.0; edit source only with Edit/Write; PublicAPI, manifests and changelog through mechanical-fixer; READMEs through docs-writer.
- Design is #1244 (docs/plans/break-the-glass-implementation-plan-1244.md, Phase 5) and artifacts/decisions/1244-phase-5-screen.md.

IMPLEMENTATION OVERVIEW:
1. PR-1: document, store, indexes in MongoDbIndexCreator, registration, CreateIndexes = false outcome, tests.
2. PR-2: README and changelog fragment.

KEY PATTERNS:
- ReadAuditStoreMongoDB and DeadLetterStoreMongoDB are the Mongo patterns; the relational break-the-glass stores are the behavior reference.
- Tests execute real code on the shared MongoDbFixture collection, never a per-class fixture; guard tests for every new public method.

REFERENCE FILES:
- docs/plans/break-the-glass-implementation-plan-1244.md, docs/plans/break-the-glass-store-mongodb-implementation-plan-3004.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | A cache would extend access past the time box (#1244 row 1) |
| 2 | OpenTelemetry | ⏭️ Deferred | Spans and counters are #1244 Phase 7; the store adds none |
| 3 | Structured Logging | ⏭️ Deferred | EventIds are #1244 Phase 7; no `[LoggerMessage]` here; no message is logged |
| 4 | Health Checks | ❌ N/A | `BreakTheGlassHealthCheck` already probes `IBreakTheGlassStore` |
| 5 | Validation | ❌ N/A | Input is validated in core against `BreakTheGlassLimits` before any store call |
| 6 | Resilience | ❌ N/A | A store failure is `store_failed` and the gate denies; retry would delay a denial |
| 7 | Distributed Locks | ❌ N/A | The partial unique index arbitrates; no lock (P1) |
| 8 | Transactions | ❌ N/A | Single-document atomic operations; the standalone fixture has no transactions and none are needed (P32) |
| 9 | Idempotency | ✅ Phase 1 | A duplicate key is `already_active`; conditional updates apply once |
| 10 | Multi-Tenancy | ✅ Phase 1 | Tenant on every document and in the index; a null tenant matches only null (the fixed default tenant when tenancy is off, #1244 Phase 6) |
| 11 | Module Isolation | ❌ N/A | SPEC-002 requires no module scoping here |
| 12 | Audit Trail | ❌ N/A | The service writes the audit entries (Phase 6), not the store |

---

## Prerequisites & Dependencies

### Required Prerequisites

| Prerequisite | Status | Notes |
|-------------|--------|-------|
| #1244 Phases 1-4 (contract, `BreakTheGlassLimits`, errors, InMemory store, DI) | Merged | All named types exist in `src/Encina.Security.BreakTheGlass/` |
| S0 (the flag, the collection name, the contract class) | Merged | `EncinaMongoDbOptions.UseBreakTheGlassStore`, `Collections.BreakTheGlassElevations`, `BreakTheGlassStoreContract` |
| Answer to Design Choice 1 | maintainer | Needed before task 3 of Phase 1 |

### Recommended (Not Blocking)

| Dependency | Issue | Notes |
|-----------|-------|-------|
| Relational slices | #3002, #3003 | Independent; the contract facts are shared |

---

## Next Steps

1. Link this plan from #3004 and ask the maintainer to answer Design Choice 1 (the issue's follow-up comment asks for it to be recorded in the plan).
2. Brief PR-1 after the answer, then PR-2.
