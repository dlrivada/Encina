# Implementation Plan: Health check for string columns with a non-binary collation

> **Issue**: [#3494](https://github.com/dlrivada/Encina/issues/3494) (follows [#3150](https://github.com/dlrivada/Encina/issues/3150), EPIC [#3148](https://github.com/dlrivada/Encina/issues/3148))
> **Type**: Feature (labels: `enhancement`, `area-database`, `area-health-checks`, `area-repository`, `p1-recommended`)
> **Milestone**: v0.14.0 — Hardening
> **Depends on**: #3150 implementation (hard prerequisite, not started: none of its verifiers or the `Repository.CollationNotOrdinal` code is in `src/` yet; only its plan is merged)
> **Complexity**: Medium (4 phases, 9 pull requests)

**Premise corrections against today's code**

1. The verifiers the issue reuses (`StringColumnCollationVerifier`, the EF model check, the Mongo collection check) do not exist yet; this plan starts after #3150 Phases 2 to 6.
2. `services.AddHealthChecks().AddEncinaStringCollationCheck()` does not match the repository convention: provider packages do not reference the ASP.NET health check builder. They register `IEncinaHealthCheck` services, and `Encina.AspNetCore`'s `AddEncinaHealthChecks()` exposes them.
3. ADO.NET and Dapper repository registrations capture the mapping in a closure or register it as a generic `IEntityMapping<TEntity, TId>`, which cannot be enumerated. The check needs its own registry of what to verify.
4. The EF Core model check of #3150 reads model metadata, not the live catalog, so for EF Core it cannot detect schema drift (design choice 8).
5. A verifier that caches its verdict (as #3150 plans) must be bypassed: a probe reads the current state.

---

## Summary

One opt-in `IEncinaHealthCheck` per provider package reports, before the first request, whether the string columns of the registered repository entities have the collation that #3150 requires. It reports `Healthy` only when every target was verified, and `Unhealthy` otherwise, with an error code and counts only.

**Scope**: about 700 lines of production code and 1800 of tests. **Affected packages**: `Encina.ADO.{SqlServer,PostgreSQL,MySQL}`, `Encina.Dapper.{SqlServer,PostgreSQL,MySQL}`, `Encina.EntityFrameworkCore`, `Encina.MongoDB`. **Provider category**: Database (10).

### Provider matrix

| Provider | What is verified | Source of truth |
|----------|------------------|-----------------|
| ADO-SqlServer, Dapper-SqlServer | string column collation is binary (`_BIN`, `_BIN2`) | `sys.columns` |
| ADO-MySQL, Dapper-MySQL | collation ends in `_bin` | `information_schema.COLUMNS` |
| ADO-PostgreSQL, Dapper-PostgreSQL | no nondeterministic collation | `pg_collation` |
| EFCore-SqlServer, EFCore-MySQL | mapped string properties declare a binary collation (EF-MySQL integration tests skipped, #2086) | EF model (design choice 8) |
| EFCore-PostgreSQL | nothing to verify: `Healthy` without a query | #3150 plan |
| MongoDB | collection collation is simple | `listCollections` |

---

## Design Choices

<details>
<summary><strong>1. Reuse the #3150 verifiers through an uncached inspection that returns counts</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Add an internal uncached `InspectAsync` to each verifier that returns the number of columns inspected and not ordinal; the first-use path uses it and keeps its cache** | One definition of "binary" per engine; the probe reads the current state | A small change to #3150 code |
| **B) A second implementation of the catalog query in the health check** | No change to the verifier | Two definitions that can disagree |
| **C) Call the cached verifier** | Smallest | A drift after the first verdict is never seen |

### Chosen Option: **A**

### Rationale

The issue names the verifier as the single source of truth and requires the current state to be read. The verifier's first-use `Either` reports one column; the health check needs counts, so the inspection returns both.

Class: Settled
Settled by: #3494 ("the check reuses the verifier of #3150"; a health probe must read the current state)

</details>

<details>
<summary><strong>2. How the check knows what to verify: one registry entry per repository registration</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Each `Add*Repository` method also adds a non-generic singleton target (table or collection name and string columns; for EF Core the entity type)** | Explicit; enumerable with `GetServices<T>()`; works in any registration order | Every registration method changes |
| **B) Scan the `IServiceCollection` for `IEntityMapping<,>` descriptors** | No registration change | `AddEncinaRepository` in ADO SqlServer and MySQL registers no mapping; reflection over descriptors |
| **C) The application lists the tables** | No plumbing | A forgotten table is reported healthy |

### Chosen Option: **A**

### Rationale

The check must not report `Healthy` for a table it never saw. A DI test per registration method proves that each one adds its target.

Class: Settled
Settled by: AGENTS.md section 3 (registration completeness, proven by a DI test)

</details>

<details>
<summary><strong>3. Result semantics: <code>Unhealthy</code> for anything not verified as ordinal; code and counts only</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Unhealthy` when a column is not ordinal, a table or column is missing, or the catalog cannot be read; data holds `error_code`, `targets_checked`, `targets_failed`, `columns_failed`** | An unknown state is never `Healthy`; no message or name leaks | The operator reads the repository `Left` or the database to find the column |
| **B) `Degraded` for an unreadable catalog** | Softer during a database outage | A readiness probe keeps an unverified instance in rotation |
| **C) Include table and column names and the error message** | Faster diagnosis | `EncinaError.Message` must not reach health results |

### Chosen Option: **A**

### Rationale

The acceptance criterion asks for `Unhealthy` on a case-insensitive column. A registry with no targets is `Healthy` with `targets_checked = 0`, which the data shows. A MongoDB collection that does not exist yet is not "missing": it will be created with the simple collation, which is ordinal.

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

The issue requires the current state. A probe that exceeds the timeout is `Unhealthy`. The application sets the probe period.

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

Tags are `encina`, `database`, the engine name and `ready`. Methods are `TryAddEnumerable` so two calls add one check.

Class: Settled
Settled by: AGENTS.md section 6, function 4 (`IEncinaHealthCheck`)

</details>

<details>
<summary><strong>6. Opt-in method or automatic with the repository</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Explicit `services.AddEncinaStringCollationHealthCheck()` per package** | Pay for what you use: no probe queries unless asked | A forgotten call leaves drift to the first request |
| **B) Registered automatically by `AddEncinaRepository`, switched off by an option** | No application with repositories is unprotected | Adds catalog queries to every readiness probe; a repository-only application has no `MessagingConfiguration.ProviderHealthCheck` to turn it off, so a new option is needed |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

The repository already refuses a non-binary column on first use, so the check is an earlier signal, not the gate.

Class: Dilemma

</details>

<details>
<summary><strong>7. Sharded and database-per-tenant deployments</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Verify the application's default connection (or database) only; sharded registrations add no target** | Simple and correct for single-database and shared-schema tenancy | Shards and per-tenant databases are found on first use only |
| **B) Also enumerate every shard of the topology** | Finds a drifted shard before traffic | Probe cost grows with shards; needs the topology in each package; per-tenant databases still need a tenant list |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

A sharded table does not exist on the default connection, so adding its target under A would report a false `Unhealthy`. A database-per-tenant application whose default scope has no connection reads `Unhealthy`; the documentation says not to register the check there.

Class: Dilemma

</details>

<details>
<summary><strong>8. EF Core: model check only, or also the live catalog</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The model check of #3150 (`IProperty.GetCollation()`)** | As the issue states; one source of truth; no database call | A column altered in the database is not seen: the result describes the model |
| **B) Additionally read the catalog through the `DbContext` connection per engine** | Detects drift in EF applications too | A second verification implementation in `Encina.EntityFrameworkCore`, against the reuse rule of choice 1 |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

The model check is what EF repositories enforce. Under A the acceptance criterion "a case-insensitive column is `Unhealthy`" means, for EF Core, a model that does not declare a binary collation; the documentation states the limit.

Class: Dilemma

</details>

---

## Implementation Phases

Nine pull requests, each building alone, each at most 15 files and 1500 changed lines. Order follows the #3150 provider pull requests: a package's check starts after its verifier is merged.

### Phase 1: ADO.NET and Dapper (6 pull requests, one package each, about 11 files each)

<details>
<summary>Tasks</summary>

1. New `src/<package>/Repository/StringColumnTarget.cs` (internal sealed record: table name, string column names).
2. `Repository/StringColumnCollationVerifier.cs` (from #3150): add the internal uncached inspection returning `(inspected, notOrdinal)`; the cached path uses it. A missing table or column is a `Left`.
3. New `src/<package>/Health/StringCollationHealthCheck.cs` (public sealed): `DefaultName`, tags, constructor `(IServiceProvider, ProviderHealthCheckOptions?)`; creates a scope, resolves `IDbConnection` and the targets, opens with `OpenAsync`, inspects each within `Timeout`, disposes the scope.
4. `ServiceCollectionExtensions.cs`: `AddEncinaStringCollationHealthCheck()` (per choice 6) and a target in `AddEncinaRepository` and `AddEncinaReadRepository`; `Tenancy/TenancyServiceCollectionExtensions.cs`: the same in the tenant-aware registrations. Sharded registrations add none (choice 7).
5. `PublicAPI.Unshipped.txt`, coverage manifest; changelog fragment `changelog.d/3494-collation-health-check.added.md` in the first pull request.
6. Tests: unit (`StringCollationHealthCheckTests` with a faked connection; DI test with `ValidateOnBuild` and `ValidateScopes`, one case per registration method), guard (constructor, registration method, one healthy and one unhealthy probe), integration `StringCollationHealthCheckTests` in the shared `[Collection("ADO-SqlServer")]` (and the five siblings): binary column `Healthy`, case-insensitive column `Unhealthy` (nondeterministic for PostgreSQL), dropped table `Unhealthy`, an altered column recovers.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: #3150 has added StringColumnCollationVerifier (internal) to this package. Repository registrations: AddEncinaRepository, AddEncinaReadRepository, AddTenantAwareRepository, AddTenantAwareReadRepository.
TASK: In ONE package, add the target record, the uncached inspection, StringCollationHealthCheck, the registration method, the targets in every non-sharded registration, tests, PublicAPI and manifest.
KEY RULES: async database calls with CancellationToken (never Open()); no table, column, message or exception text in the result; Unhealthy for every unverified state; DefaultName and static tags; scope per probe; CRAP <= 10; integration tests only through the shared Collection fixture with ClearAllDataAsync.
REFERENCE FILES: Health/*HealthCheck.cs of the package; src/Encina.Messaging/Health/EncinaHealthCheck.cs; ServiceCollectionExtensions.cs; Tenancy/TenancyServiceCollectionExtensions.cs; docs/plans/specification-string-comparison-implementation-plan-3150.md.
```

</details>

---

### Phase 2: EF Core and MongoDB (2 pull requests)

<details>
<summary>Tasks</summary>

1. EF Core (about 10 files): new `Health/StringCollationHealthCheck.cs` and an internal `StringCollationEntity` record; the registrations `AddEncinaRepository`, `AddEncinaReadRepository`, `AddEncinaSoftDeleteRepository` and `AddEncinaTemporalRepository` record the entity type; the check resolves `DbContext` in a scope and runs the #3150 model check over those types, counting failing properties (PostgreSQL: `Healthy` without a query). Integration tests in `[Collection("EFCore-SqlServer")]` and `[Collection("EFCore-PostgreSQL")]`; EFCore-MySQL skipped with the reason of #2086.
2. MongoDB (about 11 files): new `Health/StringCollationHealthCheck.cs` and target record (collection name); `AddEncinaRepository`, `AddEncinaReadRepository`, `AddEncinaSoftDeleteRepository` and the two tenant-aware registrations add targets; the #3150 `CollectionCollationVerifier` gets the uncached inspection (a missing collection has no collation and is `Healthy`: MongoDB creates it with the simple collation). Integration tests with the MongoDB collection fixture.
3. Both: `PublicAPI.Unshipped.txt`, manifest, unit and guard tests, DI test.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Phase 1 shows the shape of StringCollationHealthCheck. #3150 added OrdinalStringCollation (EF model check) and CollectionCollationVerifier (MongoDB).
TASK: One pull request per package; register targets in every non-sharded repository registration.
KEY RULES: same result data keys as Phase 1; EF PostgreSQL is Healthy without a database call; do not unskip EF MySQL; async calls with CancellationToken.
REFERENCE FILES: src/Encina.EntityFrameworkCore/ServiceCollectionExtensions.cs; src/Encina.MongoDB/ServiceCollectionExtensions.cs; src/Encina.MongoDB/Health/MongoDbHealthCheck.cs.
```

</details>

---

### Phase 3: Cross-provider contract and justifications (last pull request)

<details>
<summary>Tasks</summary>

1. `tests/Encina.ContractTests/Database/StringCollationHealthCheckContractTests.cs`: every package's check gives the same status and data keys for an equivalent faked or empty schema (empty registry `Healthy`, failing target `Unhealthy`, thrown query `Unhealthy`).
2. `tests/Encina.LoadTests/Repository/StringCollationHealthCheck.md` and `tests/Encina.BenchmarkTests/Repository/StringCollationHealthCheck.md` (not concurrent, not a hot path).
3. The eight coverage manifests gain the `contract` target of the health check file, which only this contract test can reach.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: All eight checks are merged.
TASK: Add the contract test and the two justification files.
KEY RULES: instantiate the real checks; no reflection-only assertions; justification files use the AGENTS.md section 9 template.
REFERENCE FILES: tests/Encina.ContractTests; AGENTS.md section 9.
```

</details>

---

### Phase 4: Documentation, targets and finalization (same last pull request as Phase 3, 12 files in total)

<details>
<summary>Tasks</summary>

1. Via `docs-writer`: a section of the #3150 feature page `docs/features/specification-string-comparison.md` (registration, statuses, data keys, limits of choices 7 and 8).
2. `dotnet build --configuration Release` with 0 warnings; `coverage-report.cs` against the targets below.

**Per-file, per-flag targets** (each set by the pull request that creates or touches the file, with its tests, except the `contract` targets, which the last pull request adds with the contract test; current manifest in brackets):

| File | Targets after this plan | Justification |
|------|-------------------------|---------------|
| `Health/StringCollationHealthCheck.cs` (new, 6 ADO/Dapper packages and MongoDB) | unit 90, guard 60, contract 50, integration 80 | Unit covers every status; guard probes once healthy and once unhealthy; the contract test runs it; real databases prove the verdicts |
| `Health/StringCollationHealthCheck.cs` (EF Core) | unit 95, guard 60, contract 50, integration 60 | Model check is unit testable; MySQL integration is skipped (#2086) |
| `Repository/StringColumnTarget.cs`, `StringCollationEntity` (new records) | unit 100, guard 0 | Records without checked parameters, constructed by the registrations |
| `Repository/StringColumnCollationVerifier.cs`, `CollectionCollationVerifier.cs` [targets of the #3150 plan: unit 90, guard 80, integration 80] | unit 90, guard 80, integration 80 | The inspection is the path both the repository and the check run |
| `ServiceCollectionExtensions.cs` [ADO SqlServer unit 55, guard 55, integration 40; ADO PostgreSQL and MySQL unit 60, guard 55, integration 40] | same numbers | New lines are executed by the DI and guard tests of the pull request |
| `ServiceCollectionExtensions.cs` [Dapper SqlServer unit 52, guard 5; Dapper PostgreSQL and MySQL unit 60, guard 5] | unit 52 or 60, guard 5 | Registration lines run in unit DI tests; the guard test covers the new argument check |
| `ServiceCollectionExtensions.cs` [EF unit 64, guard 60, integration 40; MongoDB unit 55, guard 2, integration 20] | same numbers | Same reason |
| `Tenancy/TenancyServiceCollectionExtensions.cs` [ADO unit 90, integration 35; Dapper unit 90, guard 25; MongoDB unit 85, guard 5, integration 0] | same numbers | One target line per tenant registration, run by the existing and new unit DI tests |

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: Phases 1-3 merged.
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
| #3150 plan, design choice 4 and Phases 2-6 | What binary means per engine and where it is verified |
| ADR-046 | Required binary collation |
| AGENTS.md section 5 | All 10 database providers |

### Existing Encina infrastructure to leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `EncinaHealthCheck`, `IEncinaHealthCheck` | `src/Encina.Messaging/Health/` | Base class (turns exceptions into `Unhealthy` with the type only) |
| `ProviderHealthCheckOptions` | same | Name, tags, timeout |
| `AddEncinaHealthChecks()` | `src/Encina.AspNetCore/Health/HealthCheckBuilderExtensions.cs` | Exposes the check to ASP.NET Core |
| Verifiers of #3150 | provider packages (not yet written) | Single definition of "ordinal" |
| Shared collection fixtures | `tests/Encina.IntegrationTests` | Real databases |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| none | none | No `[LoggerMessage]`: the health framework reports the result; no range needed (ADR-021) |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| New production files | 16 | a check and a target record in 8 packages |
| Modified production files | ~30 | registrations and verifiers |
| Tests | ~34 | unit, guard, integration per package; one contract test; two justifications |
| PublicAPI, manifests, docs, changelog | ~18 | across the 9 pull requests |

---

## Combined AI Agent Prompts

<details>
<summary>Full combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina, .NET 10 / C# 14. #3150 makes string comparison ordinal and adds a per-package verifier that fails repositories closed on a non-binary column.

IMPLEMENTATION OVERVIEW: one opt-in StringCollationHealthCheck per provider package (6 ADO/Dapper, EF Core, MongoDB), fed by a registry that every non-sharded repository registration fills, reading the current state through the #3150 verifier; a contract test, justifications and docs.

KEY PATTERNS: Unhealthy for anything not verified; error code and counts only; async database calls with CancellationToken; scope per probe; shared Collection fixtures; per-file per-flag targets of Phase 4; one package per pull request; choices 6, 7 and 8 are Dilemmas the maintainer answers before briefing; start only after #3150 Phases 2-6.

REFERENCE FILES: docs/plans/specification-string-comparison-implementation-plan-3150.md; src/Encina.Messaging/Health/*.cs; src/*/ServiceCollectionExtensions.cs; src/*/Tenancy/TenancyServiceCollectionExtensions.cs.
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
| 10 | Multi-Tenancy | ✅ | A case-insensitive `TenantId` column is among the verified columns; database-per-tenant limit in choice 7 |
| 11 | Module Isolation | ❌ | Schema level |
| 12 | Audit Trail | ❌ | No state change |

---

## Prerequisites & Dependencies

| Item | State | Effect |
|------|-------|--------|
| #3150 implementation, Phases 2-6 | not started | Hard prerequisite. If the maintainer answers #3150 design choice 4 with declare-only (D), there is no verifier to reuse and this plan must be revised; with startup verification (C) the check overlaps it |
| #3149 conformance suite | open | Needed by #3150, not by this plan |
| #2086 EF Core MySQL integration tests | open | EF-MySQL proven by unit tests |

## Next Steps

1. Adversarial review of this plan; the maintainer answers choices 6, 7 and 8 when work starts.
2. After each #3150 provider pull request merges, brief that package's health check.
