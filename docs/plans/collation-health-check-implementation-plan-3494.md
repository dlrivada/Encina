# Implementation Plan: Health check for string columns with a non-binary collation

> **Issue**: [#3494](https://github.com/dlrivada/Encina/issues/3494) (follows [#3150](https://github.com/dlrivada/Encina/issues/3150), EPIC [#3148](https://github.com/dlrivada/Encina/issues/3148))
> **Type**: Feature (labels: `enhancement`, `area-database`, `area-health-checks`, `area-repository`, `p1-recommended`)
> **Milestone**: v0.14.0 — Hardening
> **Depends on**: #3150 implementation (hard prerequisite, not started: none of its verifiers or the `Repository.CollationNotOrdinal` code is in `src/` yet; only its plan is merged)
> **Complexity**: Medium-High (4 phases, 9 pull requests)

**Premise corrections against today's code**

1. The verifiers the issue reuses (`StringColumnCollationVerifier`, the EF model check, the Mongo collection check) do not exist yet; this plan starts after #3150 Phases 1 to 6.
2. `services.AddHealthChecks().AddEncinaStringCollationCheck()` does not match the repository convention: provider packages do not reference the ASP.NET health check builder. They register `IEncinaHealthCheck` services, and `Encina.AspNetCore`'s `AddEncinaHealthChecks()` exposes them.
3. ADO.NET and Dapper repository registrations capture the mapping in a closure or register it as a generic `IEntityMapping<TEntity, TId>`, which cannot be enumerated with `GetServices`. The check needs its own target list.
4. A repository is not the only data path: `UnitOfWorkEF.Repository<TEntity, TId>()` serves any entity of the `DbContext`, and the ADO.NET, Dapper and MongoDB units of work resolve mappings or options that the application may register by hand.
5. The EF Core model check of #3150 reads model metadata, not the live catalog, and the issue asks for the same status on the same schema in every family. The two cannot both hold, so EF Core also reads the catalog (design choice 8).
6. A verifier that caches its verdict (as #3150 plans) must be bypassed: a probe reads the current state.

---

## Summary

One opt-in `IEncinaHealthCheck` per provider package reports, before the first request, whether the string columns the application can reach through Encina have the collation that #3150 requires. It reports `Healthy` only when at least one target was verified and none was left unverified. Everything else is `Unhealthy`, with a reason code and counts only.

**Scope**: about 1000 lines of production code and 2200 of tests. **Affected packages**: `Encina.ADO.{SqlServer,PostgreSQL,MySQL}`, `Encina.Dapper.{SqlServer,PostgreSQL,MySQL}`, `Encina.EntityFrameworkCore`, `Encina.MongoDB`. **Provider category**: Database (10).

### Provider matrix

| Provider | What is verified | Source of truth |
|----------|------------------|-----------------|
| ADO-SqlServer, Dapper-SqlServer | string column collation is binary (`_BIN`, `_BIN2`) | `sys.columns` |
| ADO-MySQL, Dapper-MySQL | collation ends in `_bin` | `information_schema.COLUMNS` |
| ADO-PostgreSQL, Dapper-PostgreSQL | no nondeterministic collation | `pg_collation` |
| EFCore-SqlServer, EFCore-MySQL | the model declares a binary collation and the live column has one (EF-MySQL integration tests skipped, #2086) | EF model and live catalog |
| EFCore-PostgreSQL | the live column has no nondeterministic collation | `pg_collation` |
| EF Core with any other `Database.ProviderName` | nothing can be verified: `Unhealthy` | none |
| MongoDB | collection collation is simple | `listCollections` |

---

## Design Choices

<details>
<summary><strong>1. Reuse the #3150 verifiers through an uncached inspection that returns counts</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Add an internal uncached inspection to each verifier that returns the number of columns inspected and not ordinal; the first-use path uses it and keeps its cache** | One definition of "binary" per package; the probe reads the current state | A small change to #3150 code |
| **B) A second implementation of the catalog query in the health check** | No change to the verifier | Two definitions that can disagree |
| **C) Call the cached verifier** | Smallest | A drift after the first verdict is never seen |

### Chosen Option: **A**

### Rationale

The issue names the verifier as the single source of truth and requires the current state to be read. The verifier's first-use `Either` reports one column; the health check needs counts, so the inspection returns both. This applies to the EF model check too (`Repository/OrdinalStringCollation.cs` changes). EF Core has no live catalog reader to reuse, so design choice 8 adds one.

Class: Settled
Settled by: #3494 ("the check reuses the verifier of #3150"; a health probe must read the current state)

</details>

<details>
<summary><strong>2. What the check verifies: everything an Encina data path can reach through the container</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Union of the targets recorded by every `Add*Repository` method and of what a unit of work can serve: ADO.NET and Dapper, the `IEntityMapping<,>` descriptors; MongoDB, the `MongoDbRepositoryOptions<,>` descriptors; EF Core, every entity type of the `DbContext` model when `IUnitOfWork` is registered** | A unit of work and a hand-registered mapping are covered | Reflection over closed generic descriptors; with a unit of work, EF Core also verifies entity types no repository queries (Encina's own messaging tables included) |
| **B) Only the targets recorded by `Add*Repository`** | Simple | A unit-of-work or hand-registered entity is never seen and the check still reads `Healthy` |
| **C) The application lists the tables** | No plumbing | A forgotten table is reported healthy |

### Chosen Option: **A**

### Rationale

B and C report `Healthy` for tables never verified. The check receives the `IServiceCollection` at registration and reads its descriptors on the first probe, so registration order does not matter. One limit remains under any option: a repository the application builds itself with a mapping it never puts in the container is invisible to a container-based check. The documentation says so, and `targets_checked` shows how many targets the verdict covers.

Class: Settled
Settled by: AGENTS.md section 3 (gates fail closed; registration completeness, proven by a DI test)

</details>

<details>
<summary><strong>3. Result semantics: <code>Healthy</code> only when something was verified and nothing was left unverified</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Unhealthy` for a non-ordinal column, a missing table or column, an unreadable catalog, a timeout, an unverifiable target, an unsupported provider or no target at all; data holds codes and counts** | An unknown state is never `Healthy`; no message or name leaks | An application where nothing can be verified is permanently `Unhealthy` after opting in |
| **B) `Degraded` for the unverified cases** | Softer during an outage | A readiness probe keeps an unverified instance in rotation |
| **C) `Healthy` for an empty target list, with `targets_checked = 0`** | No failure for an application without targets | Nothing was verified and the probe says healthy |

### Chosen Option: **A**

### Rationale

The data keys are always the same: `error_code`, `targets_checked`, `targets_failed`, `targets_unverified`, `columns_failed`. The check catches its own exceptions (a caller cancellation excepted), so the keys are present on every failure; `EncinaHealthCheck` alone would return a result without data. `error_code` is empty when `Healthy`, otherwise the first that applies of `Repository.CollationNotOrdinal`, `catalog_unreadable` (also adds `exception_type`), `probe_timeout`, `provider_not_supported`, `targets_unverified`, `nothing_verified`. A MongoDB collection that does not exist yet counts as verified: it is created with the simple collation, which is ordinal.

Class: Settled
Settled by: AGENTS.md section 3 (fail closed; `EncinaError.Message` never reaches health results); #3494

</details>

<details>
<summary><strong>4. Query on each probe, bounded by the health check timeout</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Read the catalog on every probe within `ProviderHealthCheckOptions.Timeout`, in a scope disposed after the probe** | Current state; a repaired schema recovers at once | One catalog query per target per probe |
| **B) Cache the verdict for a period** | Fewer queries | A stale `Healthy` after a drift |

### Chosen Option: **A**

### Rationale

The issue requires the current state. The application sets the probe period.

Class: Settled
Settled by: #3494 (Cross-Cutting row 1: a health probe must read the current state)

</details>

<details>
<summary><strong>5. Naming and registration shape</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `StringCollationHealthCheck : EncinaHealthCheck` with `DefaultName` (for example `encina-collation-ado-sqlserver`) and a static tag array, registered as `IEncinaHealthCheck`** | Same shape as every provider check; `AddEncinaHealthChecks()` exposes it | None |
| **B) An ASP.NET `IHealthCheck` in the provider package** | Direct builder syntax | A new framework reference in eight packages |

### Chosen Option: **A**

### Rationale

Tags are `encina`, `database`, the engine name and `ready`, as `MongoDbHealthCheck` uses. Registration is idempotent, so two calls add one check.

Class: Trivial
Settled by: AGENTS.md section 6, function 4; the convention of the provider checks (`services.AddSingleton<IEncinaHealthCheck, SqlServerHealthCheck>()` in `src/Encina.ADO.SqlServer/ServiceCollectionExtensions.cs`)

</details>

<details>
<summary><strong>6. Opt-in method or automatic with the repository</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Explicit `services.AddEncinaStringCollationHealthCheck()` per package** | Pay for what you use: no probe queries unless asked | A forgotten call leaves drift to the first request (EF Core drift is then not seen at all) |
| **B) Registered automatically by `AddEncinaRepository`, switched off by an option** | No application with repositories is unprotected | Adds catalog queries to every readiness probe; a new option is needed to switch it off; under choice 7 A every sharded or database-per-tenant application turns permanently `Unhealthy` until it finds that option |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

ADO.NET, Dapper and MongoDB repositories already refuse a non-binary column on first use, so for them the check is an earlier signal, not the gate.

Class: Dilemma

</details>

<details>
<summary><strong>7. Sharded and database-per-tenant deployments</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Verify the default database only; count every shard-only entity and every tenant database as unverified** | One database per probe: bounded cost; no topology or tenant access | A sharded or database-per-tenant application is permanently `Unhealthy`, so it cannot use the check as a readiness probe |
| **B) Also verify every shard and every tenant database (`ITenantStore.GetAllTenantsAsync`)** | Such applications can read `Healthy` truthfully and drift is found before traffic | Probe cost grows with shards and tenants; the check needs the shard topology and the tenant connection factory in each package |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

Under both options an unverified database is never `Healthy` (choice 3). The check detects the cases from the container: a closed `IFunctionalShardedRepository<,>` descriptor marks its entity as unverified under A (its mapping is not queried on the default database unless a non-sharded registration also names it); a registered `ITenantStore` is asked for its tenants, and each one with `TenantIsolationStrategy.DatabasePerTenant` and its own connection string is one unverified target under A. This matters because with `RequireTenant = false` and a `DefaultConnectionString` the probe would otherwise read the default database and say `Healthy`. A tenant store that fails is `catalog_unreadable`. Shared-schema and schema-per-tenant tenancy use the default database and are not affected. The documentation says not to register the check, or under choice 6 B to switch it off, where A leaves it permanently `Unhealthy`. B wins for a database-per-tenant application that wants this readiness signal.

Class: Dilemma

</details>

<details>
<summary><strong>8. EF Core: the model check and the live catalog</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The model check of #3150 only** | As the issue's solution text states; no database call | `Healthy` while the live column is non-binary (migration not applied, column altered); EF Core PostgreSQL has nothing to check and is always `Healthy`; ADO.NET says `Unhealthy` for the same schema |
| **B) The model check and a live catalog read through the `DbContext` connection** | Same status as the other families for the same schema; drift is seen; a model that would make the repository return `Left` is also reported | A catalog query and a "binary" predicate duplicated in `Encina.EntityFrameworkCore`, which references no ADO.NET package |
| **C) The live catalog only** | One query | `Healthy` while the repository answers `Left` because the model declares no binary collation |
| **D) Model only, never `Healthy` ("not verified")** | Honest and cheap | The EF check can never pass |

### Chosen Option: **B**

### Rationale

A reports `Healthy` for a state it did not verify and C for a repository that cannot run, so both fail the fail-closed rule; D and A break the issue's requirement that every family returns the same status for the same schema. `Healthy` therefore needs both the model check and the live read to pass. The issue's reuse rule (choice 1) still holds for the model check; the duplicated predicate is pinned by the per-package integration case "same drifted column, `Unhealthy`".

Class: Settled
Settled by: AGENTS.md section 3 (gates fail closed); #3494 (Test Matrix: every family returns the same status for the same schema)

</details>

---

## Implementation Phases

Nine pull requests, each building alone, each at most 15 files and 1500 changed lines: one per package (8), then one closing pull request. A package's check starts after its #3150 verifier is merged. Each package pull request carries its own contract test and targets.

### Phase 1: ADO.NET and Dapper (6 pull requests, one package each, 13 to 14 files each)

<details>
<summary>Tasks</summary>

1. New `src/<package>/Repository/StringColumnTarget.cs` (internal sealed record: table name, string column names).
2. New `src/<package>/Health/StringColumnTargetSource.cs` (internal): the recorded targets, plus the closed `IEntityMapping<,>` descriptors of the captured `IServiceCollection` (resolved and read once by reflection, cached per type), plus the unverified targets of choice 7 (`IFunctionalShardedRepository<,>` descriptors and database-per-tenant tenants of `ITenantStore`).
3. `Repository/StringColumnCollationVerifier.cs` (from #3150): add the internal uncached inspection returning inspected and not-ordinal counts; the cached path uses it. A missing table or column is a `Left`.
4. New `src/<package>/Health/StringCollationHealthCheck.cs` (public sealed): `DefaultName`, tags, constructor `(IServiceProvider, ProviderHealthCheckOptions?)`; creates a scope, resolves `IDbConnection`, opens with `OpenAsync`, inspects each target within `Timeout`, applies choice 3, disposes the scope.
5. `ServiceCollectionExtensions.cs`: `AddEncinaStringCollationHealthCheck()` and a target in `AddEncinaRepository` and `AddEncinaReadRepository`; `Tenancy/TenancyServiceCollectionExtensions.cs`: a target in the tenant-aware registrations. Sharding registrations are not edited.
6. `PublicAPI.Unshipped.txt`, coverage manifest; changelog fragment `changelog.d/3494-collation-health-check.added.md` in the first pull request.
7. Tests: unit (`StringCollationHealthCheckTests` with a faked connection: every `error_code`, no target, a hand-registered mapping, a sharded descriptor, a database-per-tenant tenant; DI test with `ValidateOnBuild` and `ValidateScopes`, one case per registration method), guard (constructor, registration method, one healthy and one unhealthy probe), integration `StringCollationHealthCheckTests` in the shared `[Collection("ADO-SqlServer")]` (and the five siblings): binary column `Healthy`, case-insensitive column `Unhealthy` (nondeterministic for PostgreSQL), dropped table `Unhealthy`, an altered column recovers; contract `tests/Encina.ContractTests/Database/StringCollationHealthCheck<Provider>ContractTests.cs` over a shared base (added by the first pull request) that asserts the same status and data keys for no target, a failing target, an unverified target and a thrown query.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: #3150 has added StringColumnCollationVerifier (internal) to this package. Repository registrations: AddEncinaRepository, AddEncinaReadRepository, AddTenantAwareRepository, AddTenantAwareReadRepository. UnitOfWork resolves IEntityMapping<TEntity,TId> from DI.
TASK: In ONE package, add the target record, the target source, the uncached inspection, StringCollationHealthCheck, the registration method, the targets in every non-sharded registration, unit, guard, integration and contract tests, PublicAPI and manifest.
KEY RULES: Healthy only when targets_checked > 0 and nothing is unverified; same data keys on every path; catch exceptions inside the check (not caller cancellation); async database calls with CancellationToken (never Open()); no table, column, message or exception text in the result; scope per probe; CRAP <= 10; integration tests only through the shared Collection fixture with ClearAllDataAsync.
REFERENCE FILES: Health/*HealthCheck.cs of the package; src/Encina.Messaging/Health/EncinaHealthCheck.cs; ServiceCollectionExtensions.cs; Tenancy/TenancyServiceCollectionExtensions.cs; UnitOfWork/UnitOfWork*.cs; src/Encina.Tenancy/Abstractions/ITenantStore.cs; docs/plans/specification-string-comparison-implementation-plan-3150.md.
```

</details>

---

### Phase 2: EF Core and MongoDB (2 pull requests, about 14 files each)

<details>
<summary>Tasks</summary>

1. EF Core: new `Health/StringCollationHealthCheck.cs`, `Health/StringColumnTargetSource.cs`, `Health/ColumnCollationCatalog.cs` (internal: `sys.columns`, `information_schema.COLUMNS` or `pg_collation` through the `DbContext` connection, chosen by `Database.ProviderName`) and an internal `StringCollationEntity` record. The registrations `AddEncinaRepository`, `AddEncinaReadRepository`, `AddEncinaSoftDeleteRepository` and `AddEncinaTemporalRepository` record the entity type; with `IUnitOfWork` registered the targets are all entity types of the model. `Repository/OrdinalStringCollation.cs` (from #3150): the uncached model inspection with counts. Unsupported provider: `provider_not_supported`.
2. EF Core tests: unit, guard, contract, integration in `[Collection("EFCore-SqlServer")]` and `[Collection("EFCore-PostgreSQL")]` (model declares binary but the column was altered: `Unhealthy`; PostgreSQL nondeterministic column: `Unhealthy`; unit of work serving an entity with no repository registration); EFCore-MySQL integration skipped with the reason of #2086.
3. MongoDB: new `Health/StringCollationHealthCheck.cs`, `Health/StringColumnTargetSource.cs` (recorded targets plus `MongoDbRepositoryOptions<,>` descriptors, plus the unverified targets of choice 7) and the target record (collection name); `AddEncinaRepository`, `AddEncinaReadRepository`, `AddEncinaSoftDeleteRepository` and the two tenant-aware registrations add targets; `CollectionCollationVerifier` (from #3150) gets the uncached inspection. Unit, guard, contract and integration tests with the MongoDB collection fixture.
4. Both: `PublicAPI.Unshipped.txt`, manifest, DI test.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Phase 1 shows the shape of StringCollationHealthCheck. #3150 added OrdinalStringCollation (EF model check) and CollectionCollationVerifier (MongoDB). UnitOfWorkEF serves any DbSet of the DbContext.
TASK: One pull request per package.
KEY RULES: same data keys and error codes as Phase 1; EF Core is Healthy only when both the model check and the live catalog pass; an unknown Database.ProviderName is Unhealthy; do not unskip EF MySQL; async calls with CancellationToken.
REFERENCE FILES: src/Encina.EntityFrameworkCore/ServiceCollectionExtensions.cs; src/Encina.EntityFrameworkCore/UnitOfWork/UnitOfWorkEF.cs; src/Encina.MongoDB/ServiceCollectionExtensions.cs; src/Encina.MongoDB/Health/MongoDbHealthCheck.cs.
```

</details>

---

### Phase 3: Load and benchmark justifications (closing pull request)

<details>
<summary>Tasks</summary>

1. `tests/Encina.LoadTests/Repository/StringCollationHealthCheck.md` and `tests/Encina.BenchmarkTests/Repository/StringCollationHealthCheck.md` (not concurrent, not a hot path).

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: All eight checks are merged with their contract tests.
TASK: Add the two justification files.
KEY RULES: justification files use the AGENTS.md section 9 template.
REFERENCE FILES: AGENTS.md section 9.
```

</details>

---

### Phase 4: Documentation, targets and finalization (same closing pull request as Phase 3, 3 files)

<details>
<summary>Tasks</summary>

1. Via `docs-writer`: a section of the feature page `docs/features/specification-string-comparison.md` that #3150 Phase 10 creates (registration, statuses, `error_code` values, the invisible hand-built repository, limits of choices 7 and 8).
2. `dotnet build --configuration Release` with 0 warnings; `coverage-report.cs` against the targets below.

**Per-file, per-flag targets** (each set by the package pull request that creates or touches the file, with its tests; current manifest in brackets):

| File | Targets after this plan | Justification |
|------|-------------------------|---------------|
| `Health/StringCollationHealthCheck.cs` (new, 6 ADO/Dapper packages and MongoDB) | unit 90, guard 60, contract 50, integration 80 | Unit covers every status; guard probes once healthy and once unhealthy; the contract test of the same pull request runs it; real databases prove the verdicts |
| `Health/StringCollationHealthCheck.cs` (EF Core) | unit 90, guard 60, contract 50, integration 60 | MySQL integration is skipped (#2086) |
| `Health/StringColumnTargetSource.cs` (new) | unit 95, guard 0, integration 60 | Internal type with no public parameters; unit tests build each descriptor case |
| `Health/ColumnCollationCatalog.cs` (EF Core, new) | unit 70, guard 0, integration 60 | Query text and result mapping are unit tested; real databases run the queries, MySQL skipped |
| `Repository/StringColumnTarget.cs`, `StringCollationEntity` (new records) | unit 100, guard 0 | Records without checked parameters |
| `Repository/StringColumnCollationVerifier.cs`, `CollectionCollationVerifier.cs` [targets of the #3150 plan: unit 90, guard 80, integration 80] | unit 90, guard 80, integration 80 | The inspection is the path both the repository and the check run |
| `Repository/OrdinalStringCollation.cs` [targets of the #3150 plan: unit 90, guard 90, integration 70] | unit 90, guard 90, integration 70 | The model inspection is run by the repository and the check |
| `ServiceCollectionExtensions.cs` [ADO SqlServer unit 55, guard 55, integration 40; ADO PostgreSQL and MySQL unit 60, guard 55, integration 40] | same numbers | New lines are executed by the DI and guard tests |
| `ServiceCollectionExtensions.cs` [Dapper SqlServer unit 52, guard 5; Dapper PostgreSQL and MySQL unit 60, guard 5] | unit 52 (SqlServer) or 60, guard 5 | Registration lines run in unit DI tests; the guard test covers the new argument check |
| `ServiceCollectionExtensions.cs` [EF unit 64, guard 60, integration 40; MongoDB unit 55, guard 2, integration 20] | same numbers | Same reason |
| `Tenancy/TenancyServiceCollectionExtensions.cs` [ADO unit 90, integration 35; Dapper unit 90, guard 25; MongoDB unit 85, guard 5, integration 0] | same numbers | One target line per tenant registration, run by the existing and new unit DI tests |

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: Phases 1-2 merged; Phase 3 is in this pull request.
TASK: Document the check and verify per-flag coverage and CRAP.
KEY RULES: docs through docs-writer; changelog through mechanical-fixer; no hand-typed coverage figures.
REFERENCE FILES: .github/coverage-manifest/*.json; docs/features/specification-string-comparison.md.
```

</details>

---

## Research

### Standards and specifications

| Source | Relevance |
|--------|-----------|
| #3150 plan, design choice 4 and Phases 1-6 | What binary means per engine and where it is verified |
| ADR-046 | Required binary collation |
| AGENTS.md section 5 | All 10 database providers |

### Existing Encina infrastructure to leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `EncinaHealthCheck`, `IEncinaHealthCheck` | `src/Encina.Messaging/Health/` | Base class |
| `ProviderHealthCheckOptions` | same | Name, tags, timeout |
| `AddEncinaHealthChecks()` | `src/Encina.AspNetCore/Health/HealthCheckBuilderExtensions.cs` | Exposes the check to ASP.NET Core |
| `ITenantStore.GetAllTenantsAsync`, `TenantIsolationStrategy` | `src/Encina.Tenancy/Abstractions/` | Database-per-tenant detection |
| `IFunctionalShardedRepository<,>` | `src/Encina/Sharding/` | Sharded entity detection |
| Verifiers of #3150 | provider packages (not yet written) | Definition of "ordinal" |
| Shared collection fixtures | `tests/Encina.IntegrationTests` | Real databases |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| none | none | No `[LoggerMessage]`: the health framework reports the result; no range needed (ADR-021) |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| New production files | 25 | check, target source and record in 8 packages, plus the EF catalog reader |
| Modified production files | ~30 | registrations, verifiers, `OrdinalStringCollation.cs` |
| Tests | ~43 | unit, guard, integration, contract per package; one contract base; two justifications |
| PublicAPI, manifests, docs, changelog | ~18 | across the 9 pull requests |

---

## Combined AI Agent Prompts

<details>
<summary>Full combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina, .NET 10 / C# 14. #3150 makes string comparison ordinal and adds a per-package verifier that fails repositories closed on a non-binary column.

IMPLEMENTATION OVERVIEW: one opt-in StringCollationHealthCheck per provider package (6 ADO/Dapper, EF Core, MongoDB). Targets are the recorded repository registrations plus what a unit of work can serve; sharded entities and database-per-tenant databases are detected. EF Core checks the model and the live catalog. Then justifications and docs.

KEY PATTERNS: Healthy only when something was verified and nothing was left unverified; fixed data keys and error codes; no names or messages; async database calls with CancellationToken; scope per probe; shared Collection fixtures; per-file per-flag targets of Phase 4; one package per pull request; choices 6 and 7 are Dilemmas the maintainer answers before briefing; start only after #3150 Phases 1-6.

REFERENCE FILES: docs/plans/specification-string-comparison-implementation-plan-3150.md; src/Encina.Messaging/Health/*.cs; src/*/ServiceCollectionExtensions.cs; src/*/Tenancy/TenancyServiceCollectionExtensions.cs; src/*/UnitOfWork/*.cs.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | A probe reads the current state |
| 2 | OpenTelemetry | ❌ | The health framework reports the result |
| 3 | Structured Logging | ❌ | No new log message |
| 4 | Health Checks | ✅ | This feature |
| 5 | Validation | ❌ | No input |
| 6 | Resilience | ❌ | A probe fails fast within its timeout; the orchestrator retries |
| 7 | Distributed Locks | ❌ | Read only |
| 8 | Transactions | ❌ | Read-only catalog query |
| 9 | Idempotency | ❌ | No message received |
| 10 | Multi-Tenancy | ✅ | A case-insensitive `TenantId` column is among the verified columns; database-per-tenant databases are never reported as verified unless they were read (choice 7) |
| 11 | Module Isolation | ❌ | Schema level |
| 12 | Audit Trail | ❌ | No state change |

---

## Prerequisites & Dependencies

| Item | State | Effect |
|------|-------|--------|
| #3150 Phase 1 (error code `Repository.CollationNotOrdinal`) and Phases 2-6 (verifiers) | not started | Hard prerequisite. If the maintainer answers #3150 design choice 4 with declare-only (D), there is no verifier to reuse and this plan must be revised; with startup verification (C) the check overlaps it |
| #3150 Phase 10 (page `docs/features/specification-string-comparison.md`) | not started, merged last in #3150 | Needed by the closing pull request only |
| #3149 conformance suite | open | Needed by #3150, not by this plan |
| #2086 EF Core MySQL integration tests | open | EF-MySQL proven by unit tests |

## Next Steps

1. Adversarial review of this plan; the maintainer answers choices 6 and 7 when work starts.
2. After each #3150 provider pull request merges, brief that package's health check.
