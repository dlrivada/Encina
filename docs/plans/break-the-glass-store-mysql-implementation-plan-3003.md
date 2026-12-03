# Implementation Plan: Break-the-Glass Store on MySQL (ADO.NET, Dapper, EF Core), Slice S3 of #1244 Phase 5

> **Issue**: [#3003](https://github.com/dlrivada/Encina/issues/3003)
> **Type**: Feature (provider slice)
> **Parent**: [#1244](https://github.com/dlrivada/Encina/issues/1244), plan `docs/plans/break-the-glass-implementation-plan-1244.md` (Phase 5, 5a-5c and 5e; Maintainer Decisions 28-34), decision screen `artifacts/decisions/1244-phase-5-screen.md` (P1-P33)
> **Related**: #3001 (S1, SQL Server: the pattern), #3002 (S2, PostgreSQL: shares the EF provider selection), #3004 (S4, MongoDB)
> **Complexity**: Medium (three stores on one new schema mechanism, and an EF model that CI cannot run)
> **Estimated Scope**: ~1,000 lines of production code + ~1,000 lines of tests, in three pull requests of at most 15 files each

This plan refers to #1244 for every design decision and does not repeat or re-decide them. It adds only what a worker needs to implement the MySQL slice.

---

## Summary

### What exists today (read on 2026-12-02, `origin/main` `c95c29853`)

- **Nothing of this slice is written**: `src/Encina.ADO.MySQL/BreakTheGlass/` and `src/Encina.Dapper.MySQL/BreakTheGlass/` do not exist; the last script of both packages is `029_CreateDeadLetterMessagesTable.sql`, so the next number is **030** (re-check with `Get-ChildItem src/Encina.ADO.MySQL/Scripts` on the day of branching: open pull requests can take it; the PostgreSQL and SQL Server packages already hold their 030).
- **Dependencies from #1244 Phases 1-4 are merged**: `IBreakTheGlassStore`, `BreakTheGlassLimits`, `BreakTheGlassErrors` (`break_glass.already_active`, `break_glass.store_failed`), `InMemoryBreakTheGlassStore` in `src/Encina.Security.BreakTheGlass/`; the flag `MessagingConfiguration.UseBreakTheGlassStore` (S0); the shared contract `tests/Encina.ContractTests/Security/BreakTheGlass/BreakTheGlassStoreContract.cs` (linked into `Encina.IntegrationTests`). No dependency on an unmerged phase.
- **The pattern exists in full**: S1 SQL Server (`7622dcfd0` ADO and Dapper, `143c5f534` EF Core) and the S2 ADO and Dapper PostgreSQL stores (`dd2dbb770`); the MySQL registration pattern is the read-audit one in `src/Encina.ADO.MySQL/ServiceCollectionExtensions.cs` (the `UseReadAuditStore` block: `RemoveInMemoryDefault` then `TryAddScoped`). Neither MySQL csproj references `Encina.Security.BreakTheGlass` yet.
- **The EF code is SQL Server specific today** (`BreakTheGlassElevationEntityConfiguration`: `datetime2(7)`, `Latin1_General_100_BIN2`, `HASHBYTES`; `BreakTheGlassStoreEF.IsActiveKeyViolation` tests `SqlException`; the registration has no provider check). The constraint the maintainer left on this issue and on #3002: select the configuration and the store by provider, and fail at start-up when the provider has no variant or the model is not applied.
- **The EF MySQL provider cannot run in CI**: `Encina.EntityFrameworkCore.csproj` references no MySQL EF provider (Pomelo 9.0.0 is pinned in `Directory.Packages.props` and does not support EF Core 10) and `EFCoreMySqlFixture.IsAvailable` is `false`, so EF MySQL integration tests skip (screen P31).

### What this plan delivers

- **M1 (ADO.NET MySQL)**: `BreakTheGlassStoreADO`, script 030 and its block in `000_CreateAllTables.sql`, the registration, unit, guard, integration and property integration tests, the package README.
- **M2 (Dapper MySQL)**: the same for Dapper; the script is byte-identical to M1's.
- **M3 (EF Core MySQL)**: the MySQL model, the MySQL dialect for the EF store, the provider selection if #3002 has not merged first, the EF README and the changelog fragment.
- Affected packages: `Encina.ADO.MySQL`, `Encina.Dapper.MySQL`, `Encina.EntityFrameworkCore`. Provider category: database (3 of the 10).
- Not delivered: SQL Server and PostgreSQL (#3001 done, #3002), MongoDB (#3004), logging and metrics (#1244 Phase 7).

### Shared with #3002

The EF provider selection (internal dialect, `ApplyBreakTheGlassConfiguration` by provider, the start-up check, the registration) is one mechanism designed in the plan of #3002 (Design Choice 1 there). Whichever EF pull request merges first builds it; the second adds only its provider variant. The MySQL dialect lives in its own new file (`BreakTheGlassEfMySqlDialect.cs`) so that the per-file targets of the shared file are not mixed.

---

## Design Choices

<details>
<summary><strong>1. How MySQL enforces one effective elevation without a partial index</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A generated column `ActiveKey` that is `NULL` unless `Status = 0`, with a plain unique index (NULLs are distinct in MySQL)** | The invariant lives in the schema; `TryClose` only updates `Status`; the key cannot drift; the script runs on a fresh database in the existing `SchemaScripts` tests | No generated column exists in any other script; the EF mapping is untested while Pomelo lacks EF Core 10 |
| **B) An application-maintained nullable key column** | Same shape on every provider | A bug or a bypassing writer leaves the key set on a closed row and blocks reopening |
| **C) `GET_LOCK`** | No column | Session-scoped; no database guarantee; contradicts the atomic conditional insert rule |

### Chosen Option: **A**

### Rationale

- This is the decision recorded as Maintainer Decision 30 (P3 = generated column). Implementation details that follow from it and need no decision: `ActiveKey` is `STORED`; the expression is `CASE WHEN Status = 0 THEN UNHEX(SHA2(CONCAT(COALESCE(TenantId, ''), <separator>, UserId, <separator>, SubjectId, <separator>, Scope), 256)) END` (`BINARY(32)`, so the EF entity's existing `byte[]? ActiveKey` is reused), the separator is the `CHAR(31)` unit separator of the SQL Server script (the issue text shows `'|'`, which is ambiguous: `("a|b","c")` and `("a","b|c")` would hash alike; the plan's cross-provider rule requires "a separator or length prefix" so that distinct tuples differ, and the S1 script comment gives the `("a","bc")` versus `("ab","c")` case), the unique index is `UX_BreakTheGlassElevations_ActiveKey`, the generated column and its index need MySQL 5.7 or later (the version floor itself is part of Design Choice 2, not decided here), and a violation is MySQL error 1062 (`MySqlErrorCode.DuplicateKeyEntry`) on that index; a duplicate on the primary key stays `store_failed`.

**Class:** Settled
**Settled by:** #1244 plan Phase 5 cross-provider rule and Maintainer Decisions 28-30; screen P1 (A), P2 (folded into P3), P3 (B), P4, P5

</details>

<details>
<summary><strong>2. Collation, lookups and trailing spaces</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Keep `utf8mb4_bin` on the key columns (the dead-letter precedent, works on MySQL 5.7); close the PAD SPACE gap in the queries: the effective-elevation lookup compares the generated key (exact bytes), and every tenant comparison adds a length check (`TenantId = @t AND CHAR_LENGTH(TenantId) = CHAR_LENGTH(@t)`; EF `e.TenantId == t && e.TenantId.Length == t.Length`), the MySQL counterpart of the SQL Server `DATALENGTH` check in `BreakTheGlassStoreEF.ForTenant`; the tenant-scoped methods (`GetByIdAsync`, `TryCloseAsync`, `TryRecordReviewAsync`, `MarkExpiryRecordedAsync`, `QueryReviewQueueAsync`, `PurgeAsync`) all go through that tenant predicate** | Same behavior as the other providers on MySQL 5.7 and later; no schema difference from the dead-letter scripts | Each tenant predicate carries a second condition and must stay in sync across ADO, Dapper and EF; the lookup repeats the expression of the script, with a "must match" comment |
| **B) `utf8mb4_0900_bin` (NO PAD) on the key columns** | Exact comparisons by column everywhere; plain `=` predicates; nothing to keep in sync | MySQL 8.0 and later only: it raises the version floor from 5.7 (EOL since 2023; the fixture is `mysql:9.1`) and departs from the dead-letter scripts; the floor is not registered in #1244 either way |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

- Neither P13 nor P1 covers the lookup form, PAD SPACE or the version floor (P13 says only "binary collations as the dead-letter scripts"), so this is a choice. Tenant ids are not rejected at the validation layer instead because the tenant comes from `IRequestContext.TenantId`, outside `BreakTheGlassRequestValidator`. A wins on staying with the dead-letter precedent and on 5.7; B wins on simplicity if the maintainer sets the floor at MySQL 8.0. The shared contract does not pin trailing spaces; the worker adds one fact for the key and one for the tenant filter (review queue and by-id methods) to the MySQL integration tests, not to the shared contract.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Transaction scope and the EF context lifetime</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) ADO and Dapper run every method through `DbLease.IndependentAsync` (ADR-048); EF writes through `IDbContextFactory<TContext>` with one context per call; the factory is required** | A revoke or review survives a business rollback; MySQL has the same shared-connection transaction problem as SQL Server | A second pooled connection while a transaction is open; the application registers `AddDbContextFactory` |
| **B) Enlist in the business transaction or use the scoped `DbContext`** | No extra connection | A revoke rolls back with the request: a revoked elevation is effective again (fails open) |

### Chosen Option: **A**

### Rationale

- B violates "gates fail closed" (`AGENTS.md` section 3).

**Class:** Settled
**Settled by:** #1244 plan Phase 5 task 7 and Maintainer Decisions 31 and 33; screen P6 (C) and P15 (B); ADR-048; `docs/plans/evidential-read-audit-implementation-plan-1193.md` OD-9

</details>

<details>
<summary><strong>4. What proves the EF MySQL model while the provider cannot run</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The MySQL configuration uses only relational-core calls (`HasColumnType`, `UseCollation`, `HasComputedColumnSql(..., stored: true)`, `HasIndex`); unit tests build a relational model with the SQL Server conventions available to the test project and assert those annotations; the integration class exists and skips through `EFCoreMySqlFixture`; the ADO and Dapper integration tests prove the script and the arbiter on a real MySQL** | Nothing unrunnable is claimed; the SQL is proven by the stores that share the script | The EF-specific mapping and the classifier's positive path are proven only by unit tests until Pomelo supports EF Core 10 |
| **B) Add Pomelo 9.0.0 to run EF MySQL tests** | Real EF MySQL | Not compatible with EF Core 10 (the reason the fixture is off); a package the library must not take |

### Chosen Option: **A**

### Rationale

- The residual risk is recorded in the screen (P31) and accepted there. The classifier recognizes the duplicate key through `DbException.SqlState` `23000` together with the index name in the message (read, never logged), so a unit test double derived from `DbException` exercises the positive path without `MySqlException`'s internal constructors.

**Class:** Settled
**Settled by:** Screen P31 (`EFCoreMySqlFixture.IsAvailable => false`, residual risk stated) and P32; `tests/Encina.TestInfrastructure/Fixtures/EntityFrameworkCore/EFCoreMySqlFixture.cs`

</details>

<details>
<summary><strong>5. Pull request split</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) M1 ADO, M2 Dapper, M3 EF with the changelog fragment** | The PostgreSQL ADO plus Dapper pull request reached 15 files and 1,499 lines, so two MySQL stores plus tests would not fit; each PR builds alone and carries its tests | Three pull requests |
| **B) ADO and Dapper in one** | Fewer pull requests | At or over the 1,500-line limit |

### Chosen Option: **A**

### Rationale

- `AGENTS.md` section 11 limits a worker's pull request to 15 files and 1,500 lines. M1 and M2 each edit the same unit, guard, integration and property test files (M1 creates them for ADO, M2 extends them for Dapper).

**Class:** Trivial
**Settled by:** `AGENTS.md` section 11 (pull request size); `dd2dbb770` stat (15 files, 1,499 lines)

</details>

### Register of defaults and semantics

| Id | Choice | Class | Basis |
|----|--------|-------|-------|
| C1 | Script number 030 in both MySQL packages, byte-identical; re-verify before writing | Settled | Screen P7, P8; plan Phase 5 task 3 |
| C2 | Columns: `ElevationId CHAR(36)`, `TenantId VARCHAR(128)`, `UserId`, `SubjectId`, `Scope`, `ReviewedByUserId`, `CloseReason` `VARCHAR(256)`, `Justification` and `ReviewNote` `VARCHAR(2000)` (the sizes of `BreakTheGlassLimits`), timestamps `DATETIME(6)` UTC, `Status` and `ReviewOutcome` `INT`; `ENGINE=InnoDB`, charset `utf8mb4` | Settled | Screen P11, P14; `BreakTheGlassLimits` |
| C3 | The three indexes `IX_BreakTheGlassElevations_Effective`, `_ReviewQueue`, `_Expiry` of plan task 2 are created as in the other scripts; backtick quoting | Settled | Plan Phase 5 task 2, `AGENTS.md` section 5 |
| C4 | `000_CreateAllTables.sql` gets the same DDL with a pointer comment, in both packages | Settled | Screen P8; `dd2dbb770` |
| C5 | No new `EncinaError` code, so no ADR-062 category work | Settled | `BreakTheGlassErrors` |
| C6 | No `[LoggerMessage]`: the stores log nothing; the start-up check reports by exception only | Settled | Plan cross-cutting row 3, Phase 7 |
| C7 | The EF registration, when the provider has no variant, throws at start-up with the provider name, never an error message | Trivial | The constraint comment; `AGENTS.md` section 3 |

---

## Implementation Phases

### Phase 1: ADO.NET MySQL (pull request M1)

> **Goal**: `IBreakTheGlassStore` on MySQL through ADO.NET, atomic, case-sensitive, surviving a business rollback.

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.ADO.MySQL/BreakTheGlass/BreakTheGlassStoreADO.cs` after `src/Encina.ADO.PostgreSQL/BreakTheGlass/BreakTheGlassStoreADO.cs` (same structure and method set, MySQL dialect: backticks, `LIMIT @n`, `0/1`, `DATETIME(6)` UTC, `MySqlConnector` `MySqlException` with `ErrorCode == MySqlErrorCode.DuplicateKeyEntry` and the index name in the message mapping to `already_active`; every method through `DbLease.IndependentAsync`; `store_failed` on every other provider exception; a cancelled call still cancels).
2. **Create** `src/Encina.ADO.MySQL/Scripts/030_CreateBreakTheGlassElevationsTable.sql` (Design Choice 1 and 2, C2, C3) and **modify** `000_CreateAllTables.sql`.
3. **Modify** `src/Encina.ADO.MySQL/ServiceCollectionExtensions.cs` (a `UseBreakTheGlassStore` block next to `UseReadAuditStore`) and `Encina.ADO.MySQL.csproj` (project reference to `Encina.Security.BreakTheGlass`).
4. **Modify** `.github/coverage-manifest/Encina.ADO.MySQL.json`; README through `docs-writer`.
5. Tests (new): `tests/Encina.UnitTests/Security/BreakTheGlass/BreakTheGlassMySqlStoreTests.cs` (registration in both orders under `ValidateOnBuild` and `ValidateScopes`, the application's own store never overridden, flag off keeps the InMemory default, an unusable connection returns `store_failed`, a cancelled call throws), `tests/Encina.GuardTests/Security/BreakTheGlass/BreakTheGlassMySqlStoreGuardTests.cs`, `tests/Encina.IntegrationTests/Security/BreakTheGlass/BreakTheGlassStoreMySqlIntegrationTests.cs` (subclass `BreakTheGlassStoreContract` on `[Collection("ADO-MySQL")]` with `MySqlFixture`, the table from the shipped script through `ShippedSqlScript`, a business-transaction fact like `BreakTheGlassPostgreSqlSchema.BusinessTransactionOn`, the trailing-space and the concurrent `AddAsync` facts), edited `BreakTheGlassStorePropertyIntegrationTests.cs` (ADO MySQL class).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT:
Encina (.NET 10, C# 14, pre-1.0). Issue #3003, plan docs/plans/break-the-glass-store-mysql-implementation-plan-3003.md, phase 1.
Design and decisions P1-P33 are in docs/plans/break-the-glass-implementation-plan-1244.md (Phase 5) and artifacts/decisions/1244-phase-5-screen.md; do not re-decide them.
The PostgreSQL ADO store (dd2dbb770) is the pattern; MySQL has no partial index, so the arbiter is a generated column (Maintainer Decision 30).

TASK:
1. Add BreakTheGlassStoreADO for MySQL, script 030 and the 000 block, the registration and the project reference.
2. Add the unit, guard, integration and property integration tests with the shared collection fixture; manifest rows with per-flag targets.

KEY RULES:
- Async with CancellationToken only; DbLease.IndependentAsync on every method; Left(break_glass.store_failed) on every other provider exception.
- Parameters only; EncinaError.Message and exception messages never reach logs.
- Re-check the script number against src/Encina.ADO.MySQL/Scripts before writing.
- No [Obsolete], no new EventIds.

REFERENCE FILES:
- src/Encina.ADO.PostgreSQL/BreakTheGlass/BreakTheGlassStoreADO.cs, src/Encina.ADO.SqlServer/Scripts/030_CreateBreakTheGlassElevationsTable.sql
- src/Encina.ADO.MySQL/Scripts/029_CreateDeadLetterMessagesTable.sql (utf8mb4_bin, unique index, 1062 mapping)
- tests/Encina.IntegrationTests/Security/BreakTheGlass/BreakTheGlassStorePostgreSqlIntegrationTests.cs
```

</details>

---

### Phase 2: Dapper MySQL (pull request M2)

> **Goal**: The same store on Dapper, with a byte-identical script.

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.Dapper.MySQL/BreakTheGlass/BreakTheGlassStoreDapper.cs` (logic identical to M1, Dapper data access), `src/Encina.Dapper.MySQL/Scripts/030_CreateBreakTheGlassElevationsTable.sql` (byte-identical; verify with `Get-FileHash`) and the block in `000_CreateAllTables.sql`.
2. **Modify** `src/Encina.Dapper.MySQL/ServiceCollectionExtensions.cs`, `Encina.Dapper.MySQL.csproj`, `.github/coverage-manifest/Encina.Dapper.MySQL.json`; README through `docs-writer`.
3. Tests (edit the M1 files): the Dapper cases in `BreakTheGlassMySqlStoreTests.cs`, `BreakTheGlassMySqlStoreGuardTests.cs`, `BreakTheGlassStoreMySqlIntegrationTests.cs` (`[Collection("Dapper-MySQL")]`), `BreakTheGlassStorePropertyIntegrationTests.cs`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT:
Issue #3003 plan docs/plans/break-the-glass-store-mysql-implementation-plan-3003.md, phase 2. M1 (ADO MySQL) merged.

TASK:
1. Add BreakTheGlassStoreDapper for MySQL mirroring the ADO store, the byte-identical script, the 000 block, registration, csproj reference, manifest.
2. Extend the M1 test files with the Dapper cases on the Dapper-MySQL collection.

KEY RULES:
- The script must be byte-identical to the ADO one; DbLease.IndependentAsync on every method; Left(break_glass.store_failed) on provider exceptions.

REFERENCE FILES:
- src/Encina.Dapper.PostgreSQL/BreakTheGlass/BreakTheGlassStoreDapper.cs
- src/Encina.ADO.MySQL/BreakTheGlass/BreakTheGlassStoreADO.cs (M1)
```

</details>

---

### Phase 3: EF Core MySQL and changelog (pull request M3)

> **Goal**: The EF store works on MySQL where the provider can run it, and a host with a provider or a model it cannot serve fails at start-up.

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.EntityFrameworkCore/BreakTheGlass/BreakTheGlassElevationEntityConfigurationMySql.cs` (table, the 16 columns of the script, `HasColumnType("datetime(6)")`, `UseCollation("utf8mb4_bin")` on the key columns, `ActiveKey` as `HasComputedColumnSql(<the script expression>, stored: true)` with `binary(32)`, the unique index with `HasFilter(null)`, the review-queue and expiry indexes) and `src/Encina.EntityFrameworkCore/BreakTheGlass/BreakTheGlassEfMySqlDialect.cs` (key predicate on `ActiveKey` hashed over UTF-8 with the unit separator, and the classifier of Design Choice 4).
2. **Provider selection**: if the EF pull request of #3002 has merged, register the MySQL dialect and configuration in it (`BreakTheGlassModelBuilderExtensions.cs`, `BreakTheGlassStoreEF.cs`, `src/Encina.EntityFrameworkCore/ServiceCollectionExtensions.cs`); if not, build the mechanism first as the separate pull request M3a, exactly as #3002 Design Choice 1 describes (internal dialect including the tenant match, `ApplyBreakTheGlassConfiguration` by provider with the two SQL Server test contexts updated, a hosted start-up check), and #3002 then adds only its variant. The MySQL provider name is matched as the string `Pomelo.EntityFrameworkCore.MySql` (no package reference).
3. **Modify** `.github/coverage-manifest/Encina.EntityFrameworkCore.json`; the EF README through `docs-writer`; **create** `changelog.d/3003-break-the-glass-store-mysql.added.md` through `mechanical-fixer`.
4. Tests: new `tests/Encina.UnitTests/Security/BreakTheGlass/BreakTheGlassStoreEFMySqlTests.cs` (the annotations of the model, the dialect predicate hash against a fixed vector, the classifier with a `DbException` double), new `tests/Encina.IntegrationTests/Security/BreakTheGlass/BreakTheGlassStoreEFMySqlIntegrationTests.cs` (the contract on `[Collection("EFCore-MySQL")]`; skips through `EFCoreMySqlFixture`), edited `BreakTheGlassStorePropertyIntegrationTests.cs` and `BreakTheGlassStoreGuardTests.cs`, edited `BreakTheGlassStoreEFTests.cs` (registration and start-up check with the MySQL provider name).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT:
Issue #3003 plan docs/plans/break-the-glass-store-mysql-implementation-plan-3003.md, phase 3. M1 and M2 merged; check whether the EF pull request of #3002 has merged (it owns the provider selection).

TASK:
1. Add the MySQL EF configuration and dialect; wire them into the provider selection (build the selection per #3002 Design Choice 1 only if it is not on main).
2. Tests: unit (model annotations, hash vector, classifier), the skipped EF MySQL integration class, guard and registration edits; manifest, README, changelog fragment.

KEY RULES:
- No MySQL EF package reference: the EF MySQL provider (Pomelo) does not support EF Core 10; use relational-core calls only.
- Start-up failure, not first-call failure, for an unsupported provider or a model without the configuration.
- EncinaError.Message and exception messages never reach logs.

REFERENCE FILES:
- src/Encina.EntityFrameworkCore/BreakTheGlass/BreakTheGlassElevationEntityConfiguration.cs (SQL Server) and BreakTheGlassStoreEF.cs
- tests/Encina.TestInfrastructure/Fixtures/EntityFrameworkCore/EFCoreMySqlFixture.cs
- docs/plans/break-the-glass-store-postgresql-implementation-plan-3002.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Provision | Use in this feature |
|--------|-----------|---------------------|
| #1244 plan Phase 5 and Maintainer Decisions 28-34 | Atomic add, generated column on MySQL, binary keys, `DbLease.IndependentAsync`, factory required | The behavior; not re-decided here |
| SPEC-002 DEC-006, `AGENTS.md` section 3 | Compliance gates fail closed | The start-up failure; the `IndependentAsync` choice |
| ADR-048 | Independent connection for writes that must survive a rollback | ADO, Dapper and EF |
| ADR-018 | Cross-cutting evaluation | The matrix below |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `IBreakTheGlassStore`, `BreakTheGlassLimits`, `BreakTheGlassErrors` | `src/Encina.Security.BreakTheGlass/` | Contract, sizes, error codes |
| PostgreSQL stores and script | `src/Encina.ADO.PostgreSQL/BreakTheGlass/`, `src/Encina.Dapper.PostgreSQL/BreakTheGlass/` | Structure to copy |
| SQL Server script and EF code | `src/Encina.ADO.SqlServer/Scripts/030_*.sql`, `src/Encina.EntityFrameworkCore/BreakTheGlass/` | Active-key shape, separator, EF pattern |
| `029_CreateDeadLetterMessagesTable.sql` | `src/Encina.ADO.MySQL/Scripts/` | `utf8mb4_bin`, unique index, error 1062 |
| `RemoveInMemoryDefault`, the `UseReadAuditStore` block | `src/Encina.ADO.MySQL/ServiceCollectionExtensions.cs`, `src/Encina.Dapper.MySQL/ServiceCollectionExtensions.cs` | Registration |
| `BreakTheGlassStoreContract` | `tests/Encina.ContractTests/Security/BreakTheGlass/` | Shared facts |
| `MySqlFixture`, collections `ADO-MySQL`, `Dapper-MySQL`, `EFCore-MySQL`; `ShippedSqlScript`; `MySqlSchemaScriptsIntegrationTests` | `tests/Encina.TestInfrastructure/Fixtures/`, `tests/Encina.IntegrationTests/` | Real MySQL, script from the package, fresh-database script run |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| none | none | The stores log nothing; no `[LoggerMessage]`, nothing claimed from `docs/engineering/eventid-block-registry.md`. `SecurityBreakTheGlass` 9750-9799 belongs to the package of #1244 |

### Estimated File Count

| PR | Content | New src | Changed src | New tests | Edited tests | Manifest | Other | Files | Lines (est.) |
|----|---------|---------|-------------|-----------|--------------|----------|-------|-------|--------------|
| M1 | ADO MySQL | 1 | 4 (`000`, registration, csproj, README) | 3 | 1 | 1 | 1 (script) | 11 | ~900 |
| M2 | Dapper MySQL | 1 | 4 | 0 | 4 | 1 | 1 (script) | 11 | ~850 |
| M3 | EF MySQL | 2 (config, dialect) | 4 (extension, store, registration, README) | 2 | 3 | 1 | 1 (fragment) | 13 | ~850 |
| **Total** | | **4** | **12** | **5** | **8** | **3** | **3** | **35** | **~2,600** |

M3 is 13 files when the EF pull request of #3002 has merged first. When it has not, the provider selection would add three more files (the new `BreakTheGlassEfDialect.cs` with its SQL Server implementation, the start-up check, and the edit of the SQL Server integration test context), 16 in all, over the limit; that case is pre-declared as **M3a** (the provider selection mechanism of #3002 Design Choice 1, with its own tests and manifest rows, at most 15 files) followed by M3 (the MySQL variant, 13 files). The dialect also owns the tenant match (Design Choice 2, option A). PublicAPI: no break-the-glass line exists in the three packages' `PublicAPI.Unshipped.txt` today and S1 and PR-1 of #3002 added none; the worker confirms RS0016 stays silent and routes any line through `mechanical-fixer`.

Per-file per-flag targets (unit, guard, contract, property, integration; each reachable inside the PR that sets it):

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `Encina.ADO.MySQL/BreakTheGlass/BreakTheGlassStoreADO.cs` | 25 | 5 | 0 | 0 | 95 | The merged PostgreSQL ADO and Dapper rows are 25 / 5 / 95: unit covers registration and the failure paths, guard only the argument checks, the SQL runs only against a real MySQL; the contract and property flags run only the in-memory store, so 0 |
| `Encina.Dapper.MySQL/BreakTheGlass/BreakTheGlassStoreDapper.cs` | 25 | 5 | 0 | 0 | 95 | Same reasons as the ADO store |
| `BreakTheGlassElevationEntityConfigurationMySql.cs` | 80 | 3 | 0 | 0 | 0 | The unit test asserts every mapped annotation; guard is `Configure(null)` only; integration is 0 because the EF MySQL provider cannot run in CI (screen P31, `EFCoreMySqlFixture.IsAvailable` is false) |
| `BreakTheGlassEfMySqlDialect.cs` | 90 | 0 | 0 | 0 | 0 | Pure predicate, hash and classifier covered by unit tests with a fixed vector and a `DbException` double; internal type with no argument checks, so guard 0; integration is 0 for the same reason as the configuration |
| `BreakTheGlassStoreEF.cs`, `BreakTheGlassModelBuilderExtensions.cs`, EF `ServiceCollectionExtensions.cs` | existing | existing | 0 | 0 | existing | Targets never go down; the MySQL branches add unit tests only |

Measure with the commands of `AGENTS.md` section 9 and report the measured values against these targets in each pull request.

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
You are implementing issue #3003 - break-the-glass store on MySQL - in three pull requests.

PROJECT CONTEXT:
- Encina is a .NET 10 / C# 14 library; pre-1.0; edit source only with Edit/Write; PublicAPI, manifests and changelog through mechanical-fixer; READMEs through docs-writer.
- Design is #1244 (docs/plans/break-the-glass-implementation-plan-1244.md, Phase 5) and artifacts/decisions/1244-phase-5-screen.md.

IMPLEMENTATION OVERVIEW:
1. M1: ADO MySQL store, script 030, registration, tests.
2. M2: Dapper MySQL store, byte-identical script, registration, tests.
3. M3: EF MySQL configuration and dialect on the provider selection of #3002, tests, README, changelog fragment.

KEY PATTERNS:
- The PostgreSQL stores and the SQL Server EF store are the patterns; the MySQL arbiter is a generated column; lookups use the key, not the columns.
- Tests execute real code on the shared collection fixtures (ADO-MySQL, Dapper-MySQL); EF MySQL integration skips by design.

REFERENCE FILES:
- docs/plans/break-the-glass-implementation-plan-1244.md, docs/plans/break-the-glass-store-mysql-implementation-plan-3003.md, docs/plans/break-the-glass-store-postgresql-implementation-plan-3002.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | A cache would extend access past the time box (#1244 row 1) |
| 2 | OpenTelemetry | ⏭️ Deferred | Spans and counters are #1244 Phase 7; the stores add none |
| 3 | Structured Logging | ⏭️ Deferred | EventIds are #1244 Phase 7; no `[LoggerMessage]` here; no message is logged |
| 4 | Health Checks | ❌ N/A | `BreakTheGlassHealthCheck` already probes `IBreakTheGlassStore` |
| 5 | Validation | ❌ N/A | Input is validated in core against `BreakTheGlassLimits` before any store call |
| 6 | Resilience | ❌ N/A | A store failure is `store_failed` and the gate denies; retry would delay a denial |
| 7 | Distributed Locks | ❌ N/A | The generated-column unique index arbitrates; no lock (P1, P3) |
| 8 | Transactions | ✅ Phases 1-3 | `DbLease.IndependentAsync` on ADO and Dapper; EF writes through its own context (P6, P15, ADR-048) |
| 9 | Idempotency | ✅ Phases 1-3 | Error 1062 on the active key is `already_active`; conditional updates apply once |
| 10 | Multi-Tenancy | ✅ Phases 1-3 | Tenant on every row and folded into the key; a no-tenant row is stored with a NULL tenant (a blank tenant is normalized to NULL before any write) and the key folds NULL to the empty string, so only another no-tenant row collides with it (the fixed default tenant when tenancy is off, #1244 Phase 6) |
| 11 | Module Isolation | ❌ N/A | SPEC-002 requires no module scoping here |
| 12 | Audit Trail | ❌ N/A | The service writes the audit entries (Phase 6), not the store |

---

## Prerequisites & Dependencies

### Required Prerequisites

| Prerequisite | Status | Notes |
|-------------|--------|-------|
| #1244 Phases 1-4 (contract, `BreakTheGlassLimits`, errors, InMemory store, DI) | Merged | All named types exist in `src/Encina.Security.BreakTheGlass/` |
| S0 (the flags, the contract class) | Merged | `MessagingConfiguration.UseBreakTheGlassStore`, `BreakTheGlassStoreContract` |
| S1 (SQL Server) and PR-1 of #3002 | Merged | The pattern |

### Recommended (Not Blocking)

| Dependency | Issue | Notes |
|-----------|-------|-------|
| EF pull request of S2 | #3002 | Owns the provider selection; M3 builds it only if it is not on main |

---

## Next Steps

1. Link this plan from #3003; the decisions are settled, so M1 can be briefed at once.
2. Brief M1, then M2, then M3 after checking whether the EF pull request of #3002 has merged; re-verify the script number the day each is branched.
