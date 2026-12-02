# Implementation Plan: Break-the-Glass Store on PostgreSQL (ADO.NET, Dapper, EF Core), Slice S2 of #1244 Phase 5

> **Issue**: [#3002](https://github.com/dlrivada/Encina/issues/3002)
> **Type**: Feature (provider slice)
> **Parent**: [#1244](https://github.com/dlrivada/Encina/issues/1244), plan `docs/plans/break-the-glass-implementation-plan-1244.md` (Phase 5, 5a-5c and 5e; Maintainer Decisions 28-34), decision screen `artifacts/decisions/1244-phase-5-screen.md` (P1-P33)
> **Related**: #3001 (S1, SQL Server: the pattern), #3003 (S3, MySQL: shares the EF provider selection), #3004 (S4, MongoDB)
> **Complexity**: Medium (ADO and Dapper are done; the open part is the EF Core PostgreSQL model and the EF provider selection)
> **Estimated Scope**: ~600 lines of production code + ~600 lines of tests, in two remaining pull requests of at most 15 files each

This plan refers to #1244 for every design decision and does not repeat or re-decide them. It adds only what a worker needs to implement the PostgreSQL slice.

---

## Summary

### What exists today (read on 2026-12-02, `origin/main` `c95c29853`)

- **PR-1 of this slice is merged**: `dd2dbb770` (#3258, "part 1 of 2") added `BreakTheGlassStoreADO` and `BreakTheGlassStoreDapper` for PostgreSQL (`src/Encina.ADO.PostgreSQL/BreakTheGlass/`, `src/Encina.Dapper.PostgreSQL/BreakTheGlass/`), `Scripts/030_CreateBreakTheGlassElevationsTable.sql` (byte-identical in both packages) and its table in both `000_CreateAllTables.sql`, the `UseBreakTheGlassStore` registration in both `ServiceCollectionExtensions.cs` (`RemoveInMemoryDefault` then `TryAddScoped`), the `Encina.Security.BreakTheGlass` project reference, the manifest rows, and the unit, guard and integration tests (`BreakTheGlassPostgreSqlStoreTests`, `BreakTheGlassPostgreSqlStoreGuardTests`, `BreakTheGlassStorePostgreSqlIntegrationTests`). The script number is therefore 030, taken; nothing is left to number.
- **Dependencies from #1244 Phases 1-4 are merged**: `IBreakTheGlassStore`, `BreakTheGlassLimits`, `BreakTheGlassErrors` (`break_glass.already_active`, `break_glass.store_failed`), `InMemoryBreakTheGlassStore` and `AddEncinaBreakTheGlass` exist in `src/Encina.Security.BreakTheGlass/`. The flag `MessagingConfiguration.UseBreakTheGlassStore` (S0) exists. No dependency on an unmerged phase.
- **S1 is the pattern and exists in full**: SQL Server ADO and Dapper (`7622dcfd0`, #3174) and EF Core (`143c5f534`, #3231: `BreakTheGlassElevationEntity`, `BreakTheGlassElevationEntityConfiguration`, `BreakTheGlassModelBuilderExtensions.ApplyBreakTheGlassConfiguration`, `BreakTheGlassStoreEF<TContext>`, `RegisterBreakTheGlassStore<TDbContext>` in `src/Encina.EntityFrameworkCore/ServiceCollectionExtensions.cs`).
- **What is SQL Server specific in the EF code today**: the configuration (`datetime2(7)`, `Latin1_General_100_BIN2`, a computed `ActiveKey` of `HASHBYTES`), the entity's `ActiveKey` property, the store (`ActiveKeyOf` hashes in the application, `IsActiveKeyViolation` tests `SqlException` 2627 or 2601, and `ForTenant` matches the tenant with `EF.Functions.DataLength(e.TenantId) == byteLength`, a SQL Server-only trailing-space workaround, `BreakTheGlassStoreEF.cs:309`, used by `GetByIdAsync`, `TryCloseAsync`, `MarkExpiryRecordedAsync`, `TryRecordReviewAsync` and `QueryReviewQueueAsync`; it fails on Npgsql for every non-null tenant) and the registration (it registers the store for any provider with no check).

### What this plan delivers

- **PR-2 (EF Core PostgreSQL)**: the PostgreSQL model of the elevation table, a provider selection for the EF store (the constraint the maintainer left on this issue and on #3003: select the configuration and the store by provider, and fail at start-up, not at the first call, when the context's provider has no variant or the context does not apply the configuration), the PostgreSQL violation classifier, and the tests: unit, guard, the shared contract and edge facts on the `EFCore-PostgreSQL` collection, and the property integration classes of the three PostgreSQL providers (PR-1 did not add them).
- **PR-3 (documentation)**: the three package READMEs and the changelog fragment (the SQL Server precedent is `dd91fa6d5`, #3343).
- Affected packages: `Encina.EntityFrameworkCore`. Provider category: database (3 of the 10 providers; PR-1 covered 2 of them).
- Not delivered: the SQL Server and MySQL variants (#3001 done, #3003), MongoDB (#3004), logging and metrics (#1244 Phase 7).

### Shared with #3003

The EF provider selection (the dialect, the extension method, the start-up check, the registration) is one mechanism. Whichever of PR-2 here and the EF pull request of #3003 merges first builds it; the second adds only its provider variant. The files are named in the file count so that neither plan surprises the other.

---

## Design Choices

<details>
<summary><strong>1. How the EF store and model are selected by provider</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One `BreakTheGlassStoreEF<TContext>` that takes an internal dialect (key predicate, violation classifier) chosen from `Database.ProviderName`, one configuration class per provider, and a start-up check** | One store, one registration; a new provider is one dialect file and one configuration; the shipped class name and constructor shape stay | The dialect is a new internal abstraction |
| **B) One store class per provider (`BreakTheGlassStoreEFPostgreSql<TContext>`)** | No dialect | Copies about 380 lines per provider; the registration must still choose by provider |

### Chosen Option: **A**

### Rationale

- The provider-specific parts of the SQL Server store are three: the active-key predicate, the violation classifier and the tenant match (`ForTenant`, which uses `EF.Functions.DataLength`; on PostgreSQL, `varchar` comparison is exact and the tenant match is plain null-safe equality `e.TenantId == tenantId`, blank normalized to null as in the stores); everything else (conditional `ExecuteUpdateAsync`, paging, factory use, `store_failed`) is provider neutral, so B duplicates logic that must not drift.
- The constraint that fixes the outcome (start-up failure, selection by provider) is the maintainer's comment on #3002 and #3003 and `AGENTS.md` section 3 (registration completeness).

**Class:** Trivial
**Settled by:** The S1b constraint comment on #3002 and #3003; `AGENTS.md` section 3 (registration completeness)

</details>

<details>
<summary><strong>2. How the EF PostgreSQL model expresses the one-active-elevation arbiter</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A partial unique index on the four key columns with `AreNullsDistinct(false)` (`NULLS NOT DISTINCT`) and the filter `"Status" = 0` in the model; the shipped script keeps its `COALESCE("TenantId", '')` expression index** | The model alone creates a working arbiter (EnsureCreated, migrations); no change to the merged script or to PR-1 code; same index name and the same SQLSTATE 23505 | The two definitions differ on one input: `COALESCE("TenantId", '')` makes an empty-string tenant and a NULL tenant the same key, `NULLS NOT DISTINCT` keeps them different. The stores normalize a blank or whitespace tenant to NULL before any write, so `''` is never written by a store and the two are equivalent for every store write; only a raw SQL insert of `''` differs, and a parity integration fact pins that outcome (rejected by the script, accepted by the model) so it is a known, documented difference; needs PostgreSQL 15 or later (the fixture is `postgres:17-alpine`) |
| **B) A stored generated `ActiveKey` column in the script and the model, as SQL Server does** | Same shape as S1; one definition | Edits the merged script and the merged `000_CreateAllTables.sql` of both packages (4 more files) and adds a column the ADO and Dapper stores do not use |
| **C) The model carries no arbiter; the script or a raw-SQL migration creates it** | Smallest model | An application that builds the schema from the model has no atomicity guarantee: a compliance gate with a silent gap (maintainer principle of 2026-10-30, compliance is never optional) |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

- Npgsql's fluent API cannot declare an expression index (the Npgsql provider documents that expression indexes "must be added via raw SQL in migrations"), so the `COALESCE` form of the script cannot be mirrored; C leaves a gap; B reopens the settled script (P3, P7, P8) for a column nobody reads. A wins on every axis except text equality of the two definitions, which a parity integration test pins by inserting two active rows with a null tenant through both schemas.
- P2 rejected `NULLS NOT DISTINCT` as the cross-provider answer because MySQL has no such thing; here it is only the EF model's encoding on PostgreSQL, and the shipped scripts keep one mechanism per database.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Atomicity, tenant null, case sensitivity and sizes</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Follow #1244 as decided: stale-close then insert, a unique violation on the active-key index is `already_active`, a null tenant matches only null, keys compare case-sensitively (the default deterministic collation, no `UseCollation`), sizes from `BreakTheGlassLimits`** | Identical to PR-1 and to the other nine providers; the shared contract pins it | None |
| **B) Any local variation for EF** | None | Breaks provider coherence (`AGENTS.md` section 5) |

### Chosen Option: **A**

### Rationale

- The behavior is fixed by the decisions below; the only EF-specific detail is that a violation arrives as `DbUpdateException` whose inner exception is `PostgresException` with `SqlState` 23505 and `ConstraintName` `UX_BreakTheGlassElevations_ActiveKey`; any other violation (the primary key) stays `store_failed`, as in `BreakTheGlassStoreADO`.

**Class:** Settled
**Settled by:** #1244 plan Phase 5 cross-provider rule and Maintainer Decisions 28-32; screen P1 (A), P2 (folded into P3), P3 (partial unique index on PostgreSQL), P4, P5, P13 (binary or case-sensitive keys; PostgreSQL's default collation is case-sensitive), P14 (sizes from `BreakTheGlassLimits`, so the merged script uses `VARCHAR(n)`, not the `TEXT` of the issue text)

</details>

<details>
<summary><strong>4. Transaction scope and context lifetime</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) EF writes through `IDbContextFactory<TContext>`, one context per call, never `SaveChangesAsync` on the application's context; the factory is required** | A revoke or review survives a business rollback; matches ADR-048 and P6 for the ADO and Dapper stores | The application must register `AddDbContextFactory` |
| **B) The scoped `DbContext`** | No factory | A revoke rolls back with the request, so a revoked elevation is effective again (fails open) |

### Chosen Option: **A**

### Rationale

- B violates "gates fail closed"; A is the decision of the plan and of #1193 OD-9.

**Class:** Settled
**Settled by:** #1244 plan Phase 5 task 7 and Maintainer Decisions 31 and 33; screen P6 (C) and P15 (B); `docs/plans/evidential-read-audit-implementation-plan-1193.md` OD-9; ADR-048

</details>

<details>
<summary><strong>5. Pull request split and test coverage of the remaining work</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Split by the 15-file rule: PR-2 EF code and tests, PR-3 READMEs and fragment (4 files); if Design Choice 2 is B, its script change (4 files: the `030` script and `000_CreateAllTables.sql` of both packages) is a pull request of its own before PR-2** | Every pull request is at most 15 files under every option of Design Choice 2 (PR-2 is 14 files under option A; under option B it is the same 14 and the script pull request is 4); each builds alone; follows the S1 precedent | Documentation lands after the code |
| **B) One pull request with the documentation** | One merge | 18 files under option A of Design Choice 2, over the limit |

### Chosen Option: **A**

### Rationale

- `AGENTS.md` section 11 limits a worker's pull request to 15 files and 1,500 lines; tests stay in the PR of the code they cover. The row states the split by rule, so it does not depend on the answer to Design Choice 2.

**Class:** Trivial
**Settled by:** `AGENTS.md` section 11 (pull request size)

</details>

### Register of defaults and semantics

| Id | Choice | Class | Basis |
|----|--------|-------|-------|
| C1 | Script number 030 is already taken and merged by PR-1; PR-2 and PR-3 add no script | Settled | `dd2dbb770`; screen P7, P8 |
| C2 | Timestamps in the EF entity stay UTC `DateTime` (the entity of S1); on PostgreSQL the column type is `timestamp with time zone`; Npgsql requires `Kind = Utc`, which the store already sets | Trivial | Merged script (`TIMESTAMPTZ`); screen P11 |
| C3 | No new `EncinaError` code, so no ADR-062 category work; the store uses `break_glass.already_active` and `break_glass.store_failed` | Settled | `BreakTheGlassErrors`; plan Phase 5 task 6 |
| C4 | The start-up check throws `InvalidOperationException` naming the provider name and the missing configuration, never an `EncinaError.Message`; it runs as a hosted service so `ValidateOnStart` semantics hold in a host | Trivial | `AGENTS.md` section 3 |
| C5 | No `[LoggerMessage]`: the stores log nothing (S1 and PR-1 log nothing); the start-up check reports by exception only | Settled | Plan cross-cutting row 3, Phase 7 |
| C6 | Load and benchmark tests are justified for the whole of Phase 5 in the #1244 Test Matrix (rare access; contention covered by the concurrent `AddAsync` fact); this slice adds no justification file | Settled | #1244 plan Test Matrix; `AGENTS.md` section 9 |

---

## Implementation Phases

### Phase 1: EF Core PostgreSQL store and provider selection (pull request PR-2)

> **Goal**: `BreakTheGlassStoreEF<TContext>` works on PostgreSQL, and a host with an unsupported provider or a missing model fails at start-up.

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.EntityFrameworkCore/BreakTheGlass/BreakTheGlassElevationEntityConfigurationPostgreSql.cs` (`IEntityTypeConfiguration<BreakTheGlassElevationEntity>`): table `BreakTheGlassElevations`, the 16 columns of the merged script (`timestamp with time zone`, `HasMaxLength` from `BreakTheGlassLimits`, `Status` and `ReviewOutcome` as `int`), `builder.Ignore(x => x.ActiveKey)`, the unique index of Design Choice 2 named `UX_BreakTheGlassElevations_ActiveKey`, and the review-queue and expiry indexes with the names of the script. Quoted PascalCase is the EF default on Npgsql.
2. **Create** the internal dialect: `src/Encina.EntityFrameworkCore/BreakTheGlass/BreakTheGlassEfDialect.cs` (the interface and the SQL Server implementation, moved out of the store) and `BreakTheGlassEfPostgreSqlDialect.cs` (one file per provider, as #3003 does for MySQL). The dialect owns three things: the active-key predicate (PostgreSQL: `Status == Active && (TenantId ?? "") == tenantKey && UserId == ... && SubjectId == ... && Scope == ...`, translated by EF to the script's `COALESCE`; SQL Server keeps the `ActiveKey` comparison), `IsActiveKeyViolation`, and the tenant match used by `ForTenant` (SQL Server keeps `EF.Functions.DataLength`; PostgreSQL uses plain `e.TenantId == tenantId`). **Modify** `BreakTheGlassStoreEF.cs` so `ForTenant`, the key predicate and the classifier come from the dialect; the constructor keeps the factory as its only public parameter and takes the dialect from the context's provider on first use.
3. **Modify** `BreakTheGlassModelBuilderExtensions.cs`: `ApplyBreakTheGlassConfiguration` selects the configuration by the context's provider (recommended shape: an overload taking `DatabaseFacade`, called as `modelBuilder.ApplyBreakTheGlassConfiguration(Database)`; no compatibility alias of the old zero-argument form, so the two existing SQL Server test contexts change).
4. **Create** a hosted start-up check (`BreakTheGlassStoreStartupCheck<TContext>`, internal) registered by `RegisterBreakTheGlassStore<TDbContext>` in `src/Encina.EntityFrameworkCore/ServiceCollectionExtensions.cs` with `TryAddEnumerable`: it creates one context from the factory and throws when the provider has no dialect or the model has no `BreakTheGlassElevationEntity`.
5. **Modify** `.github/coverage-manifest/Encina.EntityFrameworkCore.json` (the file rows of the file count; a changelog is in PR-3).
6. Tests: see the file count. Unit tests build the Npgsql model without a database, the start-up check against SQLite (a provider with no variant) and against a context that does not apply the configuration, the classifier with a `PostgresException` (public constructor) and without, the tenant match of every tenant-scoped method with a non-null tenant (the case `DataLength` would break), and the registration in both orders under `ValidateOnBuild` and `ValidateScopes`. The integration class subclasses `BreakTheGlassStoreContract` on `[Collection("EFCore-PostgreSQL")]` with `EFCorePostgreSqlFixture`, creates the table from the shipped script of `Encina.ADO.PostgreSQL` through `ShippedSqlScript`, and adds a parity fact that a second null-tenant active insert fails with `already_active` on a table built from the script and on one built from the model (plus the `''` versus NULL fact of Design Choice 2), and a fact that the start-up check passes on the real PostgreSQL context (the test behind the integration target of that file; it lives in this same integration file).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT:
Encina (.NET 10, C# 14, pre-1.0). Issue #3002, plan docs/plans/break-the-glass-store-postgresql-implementation-plan-3002.md, phase 1.
Design and decisions P1-P33 are in docs/plans/break-the-glass-implementation-plan-1244.md (Phase 5) and artifacts/decisions/1244-phase-5-screen.md; do not re-decide them.
Phase 5 PR-1 (ADO and Dapper PostgreSQL) is merged (dd2dbb770). The SQL Server EF store (143c5f534) is the pattern.

TASK:
1. Add the PostgreSQL EF configuration, the internal dialect (SQL Server and PostgreSQL), and make BreakTheGlassStoreEF use it.
2. Make ApplyBreakTheGlassConfiguration select by provider; update the two SQL Server test contexts that call it.
3. Add the hosted start-up check and register it from RegisterBreakTheGlassStore; keep the database store winning over the in-memory default in any order.
4. Tests: unit, guard, contract-on-PostgreSQL integration with the shared collection fixture, property integration classes for ADO, Dapper and EF PostgreSQL; manifest rows with per-flag targets.

KEY RULES:
- Async with CancellationToken only; every method returns Left(break_glass.store_failed) on provider exceptions; a cancelled call still cancels.
- EncinaError.Message and exception messages never reach logs; the classifier may read the constraint name, not log it.
- No [Obsolete], no compatibility overload, no new EventIds.
- Dilemma 2 is recommended A and pending the maintainer: do not start the model before it is answered.

REFERENCE FILES:
- src/Encina.EntityFrameworkCore/BreakTheGlass/BreakTheGlassStoreEF.cs and BreakTheGlassElevationEntityConfiguration.cs
- src/Encina.ADO.PostgreSQL/BreakTheGlass/BreakTheGlassStoreADO.cs and Scripts/030_CreateBreakTheGlassElevationsTable.sql
- tests/Encina.IntegrationTests/Security/BreakTheGlass/BreakTheGlassStoreEFSqlServerIntegrationTests.cs
- tests/Encina.UnitTests/Security/BreakTheGlass/BreakTheGlassStoreEFTests.cs
```

</details>

---

### Phase 2: Documentation and changelog (pull request PR-3)

> **Goal**: The three PostgreSQL packages document the store; the user-visible change has its fragment.

<details>
<summary><strong>Tasks</strong></summary>

1. **Modify** (through `docs-writer`) `src/Encina.ADO.PostgreSQL/README.md`, `src/Encina.Dapper.PostgreSQL/README.md` and `src/Encina.EntityFrameworkCore/README.md`: how to turn on `UseBreakTheGlassStore`, the table script, the factory requirement of the EF store, and the PostgreSQL 15 or later note if Design Choice 2 is A.
2. **Create** (through `mechanical-fixer`) `changelog.d/3002-break-the-glass-store-postgresql.added.md`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT:
Issue #3002 plan docs/plans/break-the-glass-store-postgresql-implementation-plan-3002.md, phase 2. Phase 1 merged.

TASK:
1. Document the PostgreSQL break-the-glass store in the three package READMEs (docs-writer).
2. Add the changelog fragment (mechanical-fixer).

KEY RULES:
- No hand-typed coverage figures; English only; no AI attribution.

REFERENCE FILES:
- src/Encina.ADO.SqlServer/README.md (the S1 section, dd91fa6d5)
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Provision | Use in this feature |
|--------|-----------|---------------------|
| #1244 plan Phase 5 and Maintainer Decisions 28-34 | Cross-provider atomic add, binary keys, `DbLease.IndependentAsync`, `BreakTheGlassLimits`, factory required | The behavior; not re-decided here |
| SPEC-002 DEC-006, `AGENTS.md` section 3 | Compliance gates fail closed | The start-up failure and Design Choice 2 option C rejected |
| ADR-048 | Independent connection for writes that must survive a rollback | EF uses its own context |
| ADR-018 | Cross-cutting evaluation | The matrix below |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `IBreakTheGlassStore`, `BreakTheGlassLimits`, `BreakTheGlassErrors` | `src/Encina.Security.BreakTheGlass/` | Contract, sizes, error codes |
| `BreakTheGlassStoreEF<TContext>`, `BreakTheGlassElevationEntity`, `BreakTheGlassModelBuilderExtensions` | `src/Encina.EntityFrameworkCore/BreakTheGlass/` | Pattern to generalize |
| `RegisterBreakTheGlassStore<TDbContext>` | `src/Encina.EntityFrameworkCore/ServiceCollectionExtensions.cs` | Registration to extend |
| `BreakTheGlassStoreADO`, script 030 | `src/Encina.ADO.PostgreSQL/` | The shipped table and the classifier shape |
| `BreakTheGlassStoreContract` | `tests/Encina.ContractTests/Security/BreakTheGlass/` (linked into `Encina.IntegrationTests`) | Shared facts |
| `EFCorePostgreSqlFixture`, collection `EFCore-PostgreSQL` | `tests/Encina.TestInfrastructure/Fixtures/EntityFrameworkCore/`, `tests/Encina.IntegrationTests/Infrastructure/EntityFrameworkCore/Collections.cs` | Real database |
| `ShippedSqlScript`, `PostgreSqlSessionTimeZone` | `tests/Encina.IntegrationTests/Security/Audit/`, `.../Messaging/DeadLetter/` | Script from the package; non-UTC session fact |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| none | none | The stores log nothing; no `[LoggerMessage]`, nothing claimed from `docs/engineering/eventid-block-registry.md`. `SecurityBreakTheGlass` 9750-9799 belongs to the package of #1244 |

### Estimated File Count

| PR | Content | New src | Changed src | New tests | Edited tests | Manifest | Other | Files | Lines (est.) |
|----|---------|---------|-------------|-----------|--------------|----------|-------|-------|--------------|
| PR-1 | ADO and Dapper (merged, #3258) | 2 | 5 | 3 | 0 | 2 | 3 (scripts) | 15 | ~1,500 |
| PR-2 | EF Core PostgreSQL | 4 | 3 | 2 | 4 | 1 | 0 | 14 | ~1,150 |
| PR-3 | READMEs and fragment | 0 | 3 (READMEs) | 0 | 0 | 0 | 1 (fragment) | 4 | ~120 |
| **Remaining** | | **4** | **6** | **2** | **4** | **1** | **1** | **18** | **~1,270** |

If Design Choice 2 is B, a pull request before PR-2 changes the `030` script and `000_CreateAllTables.sql` of both packages (4 files); PR-2 is unchanged at 14.

PR-2 files, by name: new `BreakTheGlassElevationEntityConfigurationPostgreSql.cs`, `BreakTheGlassEfDialect.cs`, `BreakTheGlassEfPostgreSqlDialect.cs`, `BreakTheGlassStoreStartupCheck.cs`; changed `BreakTheGlassStoreEF.cs`, `BreakTheGlassModelBuilderExtensions.cs`, `src/Encina.EntityFrameworkCore/ServiceCollectionExtensions.cs`; new tests `BreakTheGlassStoreEFPostgreSqlTests.cs` (unit) and `BreakTheGlassStoreEFPostgreSqlIntegrationTests.cs`; edited tests `BreakTheGlassStoreEFTests.cs` (provider selection, start-up check, registration order), `BreakTheGlassStoreGuardTests.cs` (extension and start-up check arguments), `BreakTheGlassStoreEFSqlServerIntegrationTests.cs` (the context calls the new extension shape), `BreakTheGlassStorePropertyIntegrationTests.cs` (the three PostgreSQL classes); changed `.github/coverage-manifest/Encina.EntityFrameworkCore.json`. No csproj change (Npgsql EF Core and the BreakTheGlass reference are already in `Encina.EntityFrameworkCore.csproj`), no `PublicAPI.Unshipped.txt` line today (S1 added none; the worker confirms RS0016 stays silent and routes any line through `mechanical-fixer`).

Per-file per-flag targets (unit, guard, contract, property, integration; each reachable inside PR-2):

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `BreakTheGlassElevationEntityConfigurationPostgreSql.cs` | 80 | 3 | 0 | 0 | 90 | The unit test builds the Npgsql model and checks table, columns, lengths and indexes; the one guard-reachable line is `Configure(null)`; the contract and property flags run only the in-memory store, so 0; the contract facts and the parity fact run through it on a real PostgreSQL |
| `BreakTheGlassEfDialect.cs` (interface and SQL Server implementation) | 90 | 0 | 0 | 0 | 90 | The SQL Server predicates, `DataLength` tenant match and classifier move here unchanged; unit tests cover the pure parts, the existing SQL Server integration contract exercises the rest; internal, no argument checks, so guard 0 |
| `BreakTheGlassEfPostgreSqlDialect.cs` | 90 | 0 | 0 | 0 | 85 | Pure predicates and a classifier tested with real `PostgresException` and `DbUpdateException` values; the integration contract exercises the PostgreSQL predicate and tenant match; internal type with no argument checks, so guard 0 |
| `BreakTheGlassStoreStartupCheck.cs` | 85 | 15 | 0 | 0 | 60 | Every branch (supported provider, no dialect on SQLite, missing entity, missing factory) runs in unit tests; guard covers the constructor arguments; integration starts it against the real PostgreSQL context |
| `BreakTheGlassStoreEF.cs` (existing 25 / 5 / 90) | 30 | 5 | 0 | 0 | 90 | Targets never go down: unit rises by the dialect selection tests, guard and integration keep their value (the SQL needs a database) |
| `BreakTheGlassModelBuilderExtensions.cs` (existing 90 / 30) | 90 | 30 | 0 | 0 | 0 | The selection by provider name is reached by unit tests for both providers; the guard test covers the null arguments; integration reaches it only through contexts that unit tests already cover |

Measure with the commands of `AGENTS.md` section 9 and report the measured values against these targets in the pull request.

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
You are implementing issue #3002 - break-the-glass store on PostgreSQL - the EF Core part and the documentation (ADO.NET and Dapper are merged).

PROJECT CONTEXT:
- Encina is a .NET 10 / C# 14 library; pre-1.0; edit source only with Edit/Write; PublicAPI, manifests and changelog through mechanical-fixer; READMEs through docs-writer.
- Design is #1244 (docs/plans/break-the-glass-implementation-plan-1244.md, Phase 5) and artifacts/decisions/1244-phase-5-screen.md.

IMPLEMENTATION OVERVIEW:
1. PR-2: PostgreSQL EF configuration, internal dialect, store and extension select by provider, start-up check, tests, manifest.
2. PR-3: three READMEs and the changelog fragment.

KEY PATTERNS:
- The SQL Server EF store (143c5f534) is the pattern; the ADO PostgreSQL store is the PostgreSQL SQL and classifier reference.
- Tests execute real code: integration on the EFCore-PostgreSQL collection, never a per-class fixture; guard tests for every new public method.

REFERENCE FILES:
- docs/plans/break-the-glass-implementation-plan-1244.md, docs/plans/break-the-glass-store-postgresql-implementation-plan-3002.md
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
| 7 | Distributed Locks | ❌ N/A | The unique index arbitrates; no lock (P1) |
| 8 | Transactions | ✅ Phase 1 | EF writes through its own context from the factory (P15, ADR-048) |
| 9 | Idempotency | ✅ Phase 1 | A unique violation is `already_active`; conditional updates apply once |
| 10 | Multi-Tenancy | ✅ Phase 1 | Tenant on every row; a null tenant matches only null (the fixed default tenant when tenancy is off, #1244 Phase 6) |
| 11 | Module Isolation | ❌ N/A | SPEC-002 requires no module scoping here |
| 12 | Audit Trail | ❌ N/A | The service writes the audit entries (Phase 6), not the store |

---

## Prerequisites & Dependencies

### Required Prerequisites

| Prerequisite | Status | Notes |
|-------------|--------|-------|
| #1244 Phases 1-4 (contract, `BreakTheGlassLimits`, errors, InMemory store, DI) | Merged | All named types exist in `src/Encina.Security.BreakTheGlass/` |
| S0 (the flags, the contract class, the Mongo collection name) | Merged | `MessagingConfiguration.UseBreakTheGlassStore`, `BreakTheGlassStoreContract` |
| PR-1 of this issue | Merged (#3258) | Script 030 and the ADO and Dapper stores |

### Recommended (Not Blocking)

| Dependency | Issue | Notes |
|-----------|-------|-------|
| EF pull request of S3 | #3003 | Shares the provider selection; whichever merges first builds it |
| Answer to Design Choice 2 | maintainer | Needed before the PostgreSQL model is written |

---

## Next Steps

1. Link this plan from #3002 and ask the maintainer to answer Design Choice 2 when the issue is picked up.
2. Brief PR-2 (13 files) after the answer, then PR-3; coordinate the shared EF files with #3003.
