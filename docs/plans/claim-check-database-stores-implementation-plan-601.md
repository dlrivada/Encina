# Implementation Plan: Claim Check Database Stores (10 Providers, MongoDB GridFS)

> **Issue**: [#601](https://github.com/dlrivada/Encina/issues/601) (`[FEATURE] IClaimCheckStore: Database Implementations`)
> **Type**: Feature
> **Complexity**: High (one store contract on 10 database providers, 10 pull requests)
> **Estimated Scope**: ~2,600 lines of production code and SQL, ~5,000 lines of tests
> **Parent plans**: #599 (`claim-check-implementation-plan-599.md`, contract) and #122 (`claim-check-implementation-plan-122.md`, cleanup, ADR)

---

## Summary

Database-backed implementations of the `IClaimCheckStore` contract of #599: ADO.NET, Dapper and EF Core on SQL Server, PostgreSQL and MySQL, and MongoDB GridFS. SQLite and Oracle are out of the matrix (ADR-024, ADR-009). The phases below apply **only if Dilemma D1 is answered with option B**; with option A this issue is closed and nothing is built.

### Boundary: what this plan does not own

| Piece | Owner | This plan |
|-------|-------|-----------|
| `IClaimCheckStore`, `ClaimCheckReference`, `ClaimCheckMetadata`, `ClaimCheckErrors`, claim id and tenant segment | #599 | consumes them, adds no error code |
| `IClaimCheckService`, `ClaimCheckService`, `UseClaimCheck`, `ClaimCheckOptions`, `ClaimCheckStartupCheck`, in-memory store | #599 | consumes `ClaimCheckOptions.MaxPayloadBytes` |
| `ClaimCheckHealthCheck`, activity source, metrics, `ClaimCheckLog` | #599 | no new health check, span, metric or EventId |
| `ClaimCheckStoreContract` (contract test base) | #599 | one subclass per store |
| `IExpiringClaimCheckStore`, `ClaimCheckCleanupProcessor`, payload deletion points, the ADR | #122 | implements the interface only |
| Redis store, adapter over `IBlobStore` | #122 | none |
| `IBlobStore` and its file system, S3 and Azure Blob providers | #1239 | none; they hold no database provider |
| Cloud blob claim check stores | #600 | none |

No open pull request plans claim check database stores (checked with `gh pr list --search "claim check"` on 2026-12-11). Nothing named `ClaimCheck` exists in `src/` on `main` at `3a6b170cb`.

### Prerequisites (merge order)

1. #599 pull requests 1 (value types), 2 (`IClaimCheckStore`, contract test base) and 5 (registration, start-up check, health check).
2. The #122 pull request that adds `IExpiringClaimCheckStore`.

### Scope

- **Affected packages**: `Encina.Messaging` (two small shared files), `Encina.ADO.{SqlServer,PostgreSQL,MySQL}`, `Encina.Dapper.{SqlServer,PostgreSQL,MySQL}`, `Encina.EntityFrameworkCore`, `Encina.MongoDB`.
- **Provider category**: Database (10), AGENTS.md §5. Tests use real databases through the shared `[Collection]` fixtures.
- **Estimated files**: about 25 production files and scripts created, about 45 tests and test-support files.

---

## Design Choices

D1 to D5 are the Dilemmas of the issue and keep its numbers. D6 is a further choice found while planning.

<details>
<summary><strong>D1. Do database stores ship in 1.0, or do the parent plan and <code>IBlobStore</code> already cover the need</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) No database stores; this issue is closed.** The need is covered by the stores of #122, among them the adapter over `IBlobStore` (#1239) whose file system provider serves an on-premise share or volume | No 10-provider matrix; no large objects in the transactional database | A deployment with neither a share nor a blob service has no durable store |
| **B) Stores for the 10 database providers** | Works wherever the application already has a database | Ten implementations and their tests; database growth and backup size |

### Chosen Option: **A — no database stores** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. A wins when a share, volume or blob service is available to every deployment the library targets. B wins for an on-premise application that can run none of them. `IBlobStore` has no database provider, so #1239 does not cover B by itself. The #122 plan (its choice 4) asks the same question and recommends A; the answer is recorded once. The rest of this plan describes B so that it is ready if chosen.

</details>

<details>
<summary><strong>D2. Is the claim written atomically with the message</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The store joins the ambient connection and transaction of the message** | No orphan payload when the outbox row and the claim share a database | The store must be scoped, while `ClaimCheckService` of #599 is a singleton that resolves the keyed store: #599 needs a change; longer transactions holding large payloads |
| **B) The store opens its own scope and connection per operation; orphans are reclaimed by expiry** | A singleton store, safe under `ValidateScopes`; same behaviour for every backend; never flushes the caller's `DbContext` | Orphans until expiry; with the no-TTL default of #599 choice 7 they stay until deleted |

### Chosen Option: **B — own scope and connection** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. B wins when claims may live in another database and every backend must behave alike (the model of the #122 plan). A wins when the claim shares the message's database and no orphan payload is acceptable. The orchestrator never calls `SaveChangesAsync`, so under A the commit owner is whoever commits the outbox write, not the store.

If the answer is A: the store becomes scoped and takes `IDbConnection`, `IMongoClient` session or `DbContext` directly, #599's `ClaimCheckService` must resolve the store from the caller's scope, and each integration test class gains a rollback test.

</details>

<details>
<summary><strong>D3. How very large payloads are stored</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One row with one binary column, bounded by `ClaimCheckOptions.MaxPayloadBytes`** | One table, one statement | Driver buffering; server limits (MySQL `max_allowed_packet`, PostgreSQL `bytea` 1 GB) |
| **B) A chunk table for the relational providers (GridFS already chunks)** | Bounded memory; no per-statement size limit | A second table, more statements and cleanup on 9 providers |

### Chosen Option: **A — one binary column** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. A wins for moderate payloads. B wins for payloads near the server limits or when memory must stay bounded. Under A, a payload above `MaxPayloadBytes` is `Left(claimcheck.payload_too_large)`, and a payload above a server limit is `Left(claimcheck.store_failed)`; MySQL's default `max_allowed_packet` (64 MB) is below the 100 MiB default of #599 choice 8, so the README states the setting.

</details>

<details>
<summary><strong>D4. Do the tables carry tenant and module columns</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The tenant travels only in the claim id (the #599 segment); no `ModuleId`** | Every store has the same shape; no contract change | No tenant column to query or protect with row-level security |
| **B) `TenantId` and `ModuleId` columns with indexes** (precedent #737) | Per-tenant queries, cleanup and row-level security in the database | Schema and contract differ from the blob and Redis stores |

### Chosen Option: **A — tenant in the id only** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. A wins when claims are read only through the service. B wins when per-tenant cleanup or row-level security must be enforced in the database. Under B each script gains two nullable columns and an index, and the store reads `IRequestContextAccessor` as #599 choice 9 does.

</details>

<details>
<summary><strong>D5. How expiry is enforced</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The cleanup processor of #122 calls `IExpiringClaimCheckStore.PurgeExpiredAsync` on all 10 providers** | One behaviour across providers; testable with `FakeTimeProvider` | A loop that must run |
| **B) A MongoDB TTL index for MongoDB, the processor for the relational providers** | No loop for MongoDB-only applications | Two mechanisms; a TTL index on `fs.files` leaves the chunks behind |

### Chosen Option: **A — the processor** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. A wins when behaviour must match across providers. B wins when MongoDB is the only store in use and orphan chunks are handled separately.

</details>

<details>
<summary><strong>D6. How an application picks a database store</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) An explicit extension per provider, `AddEncinaClaimCheckStore{Provider}()`** | The outbox provider and the claim store backend are chosen independently | One more line of configuration |
| **B) The provider's `AddEncina*` registers the store when `UseClaimCheck` is set** | No extra call | Forces the outbox database on the claim store and, with `TryAdd`, silently beats a blob store registered later |

### Chosen Option: **A — explicit registration**

### Rationale

**Class:** Settled. **Settled by:** AGENTS.md §3 (a database store wins over the in-memory default in any registration order without overriding the application's own registration; B overrides a later application registration) and #599 choice 6 (a store is registered explicitly, never implicitly).

</details>

Taken from the cited rules, with no further choice: `Either` results with a missing payload as `Left(claimcheck.not_found)` and delete of a missing id as `Right` (AGENTS.md §3); asynchronous database calls with a `CancellationToken`; `TimeProvider`; names `ClaimCheckStoreADO`, `ClaimCheckStoreDapper`, `ClaimCheckStoreEF`, `ClaimCheckStoreMongoDB` in a `ClaimCheck/` folder (AGENTS.md §4); shared `[Collection]` fixtures (AGENTS.md §9). Streaming and the stored SHA-256 follow #599 choice 2 and the integrity rule of its service, whatever the maintainer answers there.

---

## Implementation Phases

Each phase is one pull request that compiles and passes alone, with at most 15 files and 1,500 changed lines. Every non-zero guard target names a guard test in the same pull request.

| PR | Content | Files | Est. lines |
|----|---------|-------|-----------|
| 1 | Shared helpers in `Encina.Messaging` | 9 | ~550 |
| 2 | ADO.NET SQL Server | 14 | ~1,100 |
| 3 | Dapper SQL Server | 12 | ~900 |
| 4 | ADO.NET PostgreSQL | 14 | ~1,100 |
| 5 | Dapper PostgreSQL | 12 | ~900 |
| 6 | ADO.NET MySQL | 14 | ~1,100 |
| 7 | Dapper MySQL | 12 | ~900 |
| 8 | EF Core (one package, three databases) | 15 | ~1,200 |
| 9 | MongoDB GridFS | 12 | ~900 |
| 10 | Documentation and justifications | 4 | ~300 |

### Phase 1: Shared registration and payload helpers (PR 1)

<details>
<summary><strong>Tasks</strong></summary>

Files (9):

1. `src/Encina.Messaging/ClaimCheck/ClaimCheckPayload.cs`: `public static ValueTask<Either<EncinaError, ClaimCheckPayloadBuffer>> ReadAsync(Stream payload, int maxBytes, CancellationToken cancellationToken)`; the buffer holds the bytes and the lower-case hex SHA-256; above `maxBytes` it returns `claimcheck.payload_too_large` without reading further; an `OperationCanceledException` propagates (ADR-052). One place for the cap and the hash instead of ten.
2. `src/Encina.Messaging/ClaimCheck/ClaimCheckStoreRegistration.cs`: `public static IServiceCollection AddEncinaClaimCheckStore<TStore>(this IServiceCollection services) where TStore : class, IClaimCheckStore`. Removes only a keyed `"default"` descriptor whose implementation type is `InMemoryClaimCheckStore`, then `TryAddKeyedSingleton`; also forwards `IExpiringClaimCheckStore` when `TStore` implements it, in the way the #122 registration resolves it.
3. `src/Encina.Messaging/PublicAPI.Unshipped.txt`.
4. `tests/Encina.UnitTests/Messaging/ClaimCheck/ClaimCheckStoreRegistrationTests.cs`: database store before and after the in-memory registration; an application registration wins; `ValidateOnBuild` and `ValidateScopes`.
5. `tests/Encina.GuardTests/Messaging/ClaimCheck/ClaimCheckStoreSupportGuardTests.cs`: null `services`, null `payload`, `maxBytes` of zero or less.
6. `tests/Encina.IntegrationTests/Encina.IntegrationTests.csproj`: `Compile Include` of the #599 `ClaimCheckStoreContract.cs`, as the dead letter and break-the-glass contracts are linked today.
7. `.github/coverage-manifest/Encina.Messaging.json`.
8. `changelog.d/601-claim-check-database-stores.added.md`.
9. `tests/Encina.PropertyTests/Messaging/ClaimCheck/ClaimCheckPayloadProperties.cs`: for any payload within the cap, the buffer holds the same bytes and their SHA-256.

| File | unit | guard | property | Justification |
|------|:----:|:-----:|:--------:|---------------|
| `ClaimCheck/ClaimCheckPayload.cs` | 95 | 40 | 80 | Pure stream logic reachable without a database; the property test runs random payloads |
| `ClaimCheck/ClaimCheckStoreRegistration.cs` | 100 | 30 | 0 | Registration only; guard covers the null check; no invariant to generate |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```
CONTEXT: Encina issue #601. #599 added src/Encina.Messaging/ClaimCheck/ (IClaimCheckStore, ClaimCheckErrors,
InMemoryClaimCheckStore registered as keyed "default" with TryAdd).
TASK: Add ClaimCheckPayload.ReadAsync (bounded read plus SHA-256) and AddEncinaClaimCheckStore<TStore>, with the
tests, PublicAPI lines, manifest targets, changelog fragment and the contract Compile Include listed in the plan.
KEY RULES: Either results; cancellation propagates; never remove an application's own registration; DI test with
ValidateOnBuild and ValidateScopes; zero warnings.
REFERENCE FILES: src/Encina.Messaging/MessagingServiceCollectionExtensions.cs;
tests/Encina.IntegrationTests/Encina.IntegrationTests.csproj (linked contracts);
docs/plans/claim-check-database-stores-implementation-plan-601.md.
```

</details>

### Phase 2: ADO.NET stores (PR 2 SQL Server, PR 4 PostgreSQL, PR 6 MySQL)

<details>
<summary><strong>Tasks</strong></summary>

Files per pull request (14), for provider `P`:

1. `src/Encina.ADO.P/ClaimCheck/ClaimCheckStoreADO.cs`: `public sealed class ClaimCheckStoreADO : IClaimCheckStore, IExpiringClaimCheckStore`; constructor `(IServiceScopeFactory scopeFactory, IOptions<ClaimCheckOptions> options, TimeProvider timeProvider)`. Each operation creates an async scope, resolves `IDbConnection`, opens it with `OpenAsync` and disposes the scope (D2 B).
2. `src/Encina.ADO.P/ClaimCheck/ClaimCheckServiceCollectionExtensions.cs`: `AddEncinaClaimCheckStoreADO{P}()`.
3. `src/Encina.ADO.P/Scripts/NNN_CreateClaimChecksTable.sql`, `NNN` being the next free number at implementation time (031 is already claimed by three open plans).
4. `src/Encina.ADO.P/PublicAPI.Unshipped.txt`.
5. `.github/coverage-manifest/Encina.ADO.P.json`.
6. `tests/Encina.UnitTests/ADO/P/ClaimCheck/ClaimCheckStoreADOTests.cs`: parameters, `Left` mapping, cancellation, DI with `ValidateOnBuild` and `ValidateScopes`.
7. `tests/Encina.GuardTests/ADO/P/ClaimCheck/ClaimCheckStoreADOGuardTests.cs`: constructor, extension and every method argument.
8. `tests/Encina.ContractTests/ADO/P/ClaimCheck/ClaimCheckStoreADOContractTests.cs`: contract behaviour reachable with a faulting connection (as the outbox store contract tests do).
9. `tests/Encina.PropertyTests/ADO/P/ClaimCheck/ClaimCheckStoreADOProperties.cs`: for any payload and metadata, the bound parameters carry the same bytes, size and SHA-256.
10. `tests/Encina.IntegrationTests/ADO/P/ClaimCheck/ClaimCheckStoreADOTests.cs`: `[Collection("ADO-P")]`, `[Trait("Category", "Integration")]`, `[Trait("Database", "P")]`, `ClearAllDataAsync()` in `InitializeAsync()`; the full `ClaimCheckStoreContract`, expiry and purge, a payload above the cap, two tenants.
11. `tests/Encina.TestInfrastructure/Schemas/{P}Schema.cs`: create and clear `ClaimChecks`.
12. `tests/Encina.TestInfrastructure/Fixtures/{P}Fixture.cs`: call the schema method.
13. `src/Encina.ADO.P/README.md`.
14. `changelog.d/601-claim-check-database-stores.added.md`.

SQL per database:

| Concern | SQL Server | PostgreSQL | MySQL |
|---------|-----------|------------|-------|
| Payload column | `VARBINARY(MAX)` | `BYTEA` | `LONGBLOB` |
| Identifiers | `PascalCase` | lower-case | backticks |
| Id column | `NVARCHAR(450)` | `VARCHAR(450)` | `VARCHAR(450)` ascii |
| Purge batch | `DELETE TOP (@n)` | `DELETE ... WHERE id IN (SELECT ... LIMIT @n)` | `DELETE ... LIMIT @n` |

Columns: `Id`, `Payload`, `ContentType`, `CorrelationId`, `SizeBytes`, `Sha256`, `CreatedAtUtc`, `ExpiresAtUtc`, with indexes on `CorrelationId` and `ExpiresAtUtc`; the tags of `ClaimCheckMetadata` are not stored unless #599's contract returns them. The id column is 450 characters, not the 64 of the issue's sketch: the #599 tenant segment is the Base64 of the tenant id, so 450 holds a tenant id of up to 312 UTF-8 bytes; a longer one is `Left(claimcheck.store_failed)`, never truncated.

Behaviour: retrieve and exists filter on `ExpiresAtUtc IS NULL OR ExpiresAtUtc > @now`, `@now` from `TimeProvider`; a missing or expired row is `claimcheck.not_found`; every driver exception maps to `claimcheck.store_failed` or `claimcheck.retrieve_failed` carrying the exception type only. The connection is the one the application registers; database-per-tenant routing and module permissions (`ModuleAwareConnectionFactory`) apply to it as they do to the outbox, and the README says the table needs the same grants.

Per-file targets (new store file):

| unit | guard | contract | property | integration | Justification |
|:----:|:-----:|:--------:|:--------:|:-----------:|---------------|
| 35 | 10 | 40 | 20 | 85 | Raw SQL needs a real database for success paths; the other flags reach argument checks, parameter binding and failure mapping |

The registration extension file: unit 100, guard 30, others 0 (registration only). Existing targets stay unchanged.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```
CONTEXT: Encina issue #601, one ADO.NET provider package. #599 contract, #122 IExpiringClaimCheckStore and the
Phase 1 helpers (ClaimCheckPayload, AddEncinaClaimCheckStore<TStore>) are on main.
TASK: Add ClaimCheckStoreADO, its registration extension, the DDL script, tests of five flags, test schema and
fixture changes, README, PublicAPI, manifest and changelog bullet, as listed in Phase 2 of the plan.
KEY RULES: singleton store with a scope per operation; OpenAsync and *Async with CancellationToken; TimeProvider
only; Either results, never EncinaError.Message or exception messages in errors or logs; no new EventId; shared
[Collection] fixture, never a per-class one.
REFERENCE FILES: src/Encina.ADO.SqlServer/Outbox/OutboxStoreADO.cs, Scripts/029_CreateDeadLetterMessagesTable.sql,
ServiceCollectionExtensions.cs; tests/Encina.ContractTests/Messaging/Outbox/OutboxStoreContractImplementations.cs.
```

</details>

### Phase 3: Dapper stores (PR 3 SQL Server, PR 5 PostgreSQL, PR 7 MySQL)

<details>
<summary><strong>Tasks</strong></summary>

Each Dapper pull request follows the ADO.NET one of the same database and reuses its table, SQL shape and test schema, so it has 12 files: `ClaimCheckStoreDapper.cs` (`IClaimCheckStore`, `IExpiringClaimCheckStore`, `CommandDefinition` with the `CancellationToken`), the registration extension (`AddEncinaClaimCheckStoreDapper{P}()`), the same-numbered DDL script, PublicAPI, manifest, unit, guard, contract, property and integration tests under `Dapper/P/ClaimCheck/` (`[Collection("Dapper-P")]`), README and changelog bullet. Targets and justifications as in Phase 2.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```
CONTEXT: Encina issue #601, one Dapper provider package; the ADO.NET store of the same database is on main.
TASK: Add ClaimCheckStoreDapper with the files listed in Phase 3, using the same table and the same behaviour.
KEY RULES: CommandDefinition with CancellationToken; TimeProvider; shared Dapper-<Database> fixture.
REFERENCE FILES: src/Encina.Dapper.SqlServer/Outbox/OutboxStoreDapper.cs and the ADO.NET ClaimCheckStoreADO.
```

</details>

### Phase 4: EF Core store (PR 8)

<details>
<summary><strong>Tasks</strong></summary>

Files (15), under `src/Encina.EntityFrameworkCore/ClaimCheck/` and tests:

1. `ClaimCheckEntry.cs` (entity).
2. `ClaimCheckEntryConfiguration.cs : IEntityTypeConfiguration<ClaimCheckEntry>` (as `OutboxMessageConfiguration`; the library ships no migration, the application adds it to its own context).
3. `ClaimCheckStoreEF.cs`: scope per operation resolving `DbContext`, `AsNoTracking` reads, `ExecuteDeleteAsync` for delete and purge. EF Core materializes the `byte[]`, bounded by `MaxPayloadBytes` (D3 A).
4. `ClaimCheckServiceCollectionExtensions.cs`: `AddEncinaClaimCheckStoreEntityFrameworkCore()`.
5. `PublicAPI.Unshipped.txt`; 6. `.github/coverage-manifest/Encina.EntityFrameworkCore.json`.
7. Unit tests; 8. Guard tests (store, configuration, extension); 9. Contract tests; 10. Property tests.
11. A shared integration test base with its test `DbContext`; 12. to 14. one class per database in `[Collection("EFCore-SqlServer")]`, `[Collection("EFCore-PostgreSQL")]`, `[Collection("EFCore-MySQL")]`, creating the table through `EnsureSchemaCreatedAsync<TContext>()` and deleting its rows in `InitializeAsync()`.
15. `changelog.d` fragment. The package README moves to PR 10.

| File | unit | guard | contract | property | integration | Justification |
|------|:----:|:-----:|:--------:|:--------:|:-----------:|---------------|
| `ClaimCheckStoreEF.cs` | 60 | 10 | 40 | 20 | 85 | The EF in-memory provider is not used for relational delete paths; real databases prove them |
| `ClaimCheckEntryConfiguration.cs` | 100 | 30 | 0 | 0 | 90 | Model configuration; guard covers the null builder |
| `ClaimCheckEntry.cs` | 100 | 0 | 0 | 0 | 90 | Auto-properties only: no parameter for a guard test |
| registration extension | 100 | 30 | 0 | 0 | 0 | Registration only |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```
CONTEXT: Encina issue #601, Encina.EntityFrameworkCore (one package for SQL Server, PostgreSQL and MySQL).
TASK: Add ClaimCheckEntry, its configuration, ClaimCheckStoreEF, the registration and the tests of Phase 4.
KEY RULES: never use or save the caller's DbContext change tracker (own scope per operation, D2 B); TimeProvider;
integration tests on the three EFCore collections.
REFERENCE FILES: src/Encina.EntityFrameworkCore/Outbox/OutboxStoreEF.cs, OutboxMessageConfiguration.cs;
tests/Encina.TestInfrastructure/Fixtures/EntityFrameworkCore/EFCoreSchema.cs.
```

</details>

### Phase 5: MongoDB GridFS store (PR 9)

<details>
<summary><strong>Tasks</strong></summary>

Files (12): `src/Encina.MongoDB/ClaimCheck/ClaimCheckStoreMongoDB.cs`; `ClaimCheckServiceCollectionExtensions.cs` (`AddEncinaClaimCheckStoreMongoDB(bucketName)`, default bucket `claimchecks`, database from `EncinaMongoDbOptions`, singleton `IMongoClient`); PublicAPI; manifest; unit, guard, contract and property tests; integration test with the existing MongoDB collection fixture; README; changelog bullet; `Encina.MongoDB` index setup for `metadata.expiresAtUtc` in `MongoDbIndexCreator.cs`.

- The claim id is the GridFS file id (`IGridFSBucket<string>`; verify the overloads of MongoDB.Driver 3.12.0 at implementation).
- Upload streams through `UploadFromStreamAsync`; content type, correlation id, SHA-256 and `expiresAtUtc` go in the file metadata.
- A missing or expired file is `claimcheck.not_found`; delete of a missing id is `Right`.
- Purge selects expired file ids up to `batchSize` and calls `DeleteAsync` on each, which removes the chunks (D5 A).
- Targets: unit 50, guard 10, contract 40, property 15, integration 85 (the driver calls need a real server); extension unit 100, guard 30.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```
CONTEXT: Encina issue #601, Encina.MongoDB.
TASK: Add ClaimCheckStoreMongoDB over GridFS with the registration, index and tests of Phase 5.
KEY RULES: stream, do not buffer; TimeProvider; CancellationToken; shared MongoDB collection fixture.
REFERENCE FILES: src/Encina.MongoDB/Outbox/OutboxStoreMongoDB.cs, MongoDbIndexCreator.cs.
```

</details>

### Phase 6: Documentation and justifications (PR 10)

<details>
<summary><strong>Tasks</strong></summary>

Files (4): `docs/features/claim-check.md` (database stores section: registration, scripts, `max_allowed_packet`, expiry; written by `docs-writer`); `src/Encina.EntityFrameworkCore/README.md`; `tests/Encina.LoadTests/ClaimCheck/DatabaseClaimCheckStores.md` and `tests/Encina.BenchmarkTests/ClaimCheck/DatabaseClaimCheckStores.md` (justifications: each claim id is written once and throughput is bound by the driver). The D1 and D2 answers are recorded in the ADR that #122 owns; its number is assigned when the ADR pull request opens.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 6</strong></summary>

```
CONTEXT: Encina issue #601, all stores merged.
TASK: Document the database claim check stores and write the two justification files named in Phase 6.
KEY RULES: encina-docs skill; no hand-typed figures; state the provider coverage.
REFERENCE FILES: docs/features/claim-check.md, AGENTS.md section 9 (justification file format).
```

</details>

---

## Research

### Relevant Standards and Specifications

| Source | Relevance |
|--------|-----------|
| Enterprise Integration Patterns, Claim Check | Payload outside the message, reference inside |
| AGENTS.md §3, §4, §5, §9 | Errors, naming, the 10 providers, per-flag tests |
| ADR-009, ADR-024 | Oracle and SQLite out of the matrix |
| ADR-052 | Cancellation propagates |
| ADR-054 | Telemetry names and tenant tags, applied by #599's telemetry |
| ADR-062 | Error categories belong to #599's `claimcheck.*` factories; no new code here |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| Outbox stores | `src/Encina.{ADO,Dapper}.*/Outbox/`, `src/Encina.EntityFrameworkCore/Outbox/`, `src/Encina.MongoDB/Outbox/` | Style for SQL, mapping and errors |
| Scripts | `src/Encina.{ADO,Dapper}.*/Scripts/` | DDL conventions |
| Database fixtures and schemas | `tests/Encina.TestInfrastructure/` | Shared collections |
| Linked store contracts | `tests/Encina.IntegrationTests/Encina.IntegrationTests.csproj` | Run the #599 contract on real databases |
| `ClaimCheckHealthCheck` | #599 | Probes the registered store, so database connectivity is covered |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| The eight packages of this plan | none | The stores return `Left` with a `claimcheck.*` code and do not log; #599's service logs it with its own ids. `PurgeExpiredAsync` failures are logged by #122's processor. |

### Estimated File Count

| Category | Count |
|----------|-------|
| Production C# | ~20 |
| SQL scripts | 6 |
| Tests (unit, guard, contract, property, integration) | ~45 |
| Test support (schemas, fixtures, csproj) | ~13 |
| Manifests, PublicAPI, README, changelog, docs | ~30 edits across the pull requests |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Combined prompt for all phases</strong></summary>

```
PROJECT CONTEXT: Encina, .NET 10, ROP (Either<EncinaError, T>), 10 database providers, per-flag coverage.
IMPLEMENTATION OVERVIEW: issue #601, only if D1 is answered with database stores. Phase 1 shared helpers in
Encina.Messaging; phases 2 and 3 one ADO.NET and one Dapper pull request per database; phase 4 EF Core; phase 5
MongoDB GridFS; phase 6 documentation. #599 owns the contract, service, telemetry and health check; #122 owns
IExpiringClaimCheckStore, the cleanup processor and the ADR.
KEY PATTERNS: AddEncinaClaimCheckStore<TStore>; singleton store with a scope per operation; TimeProvider; async
calls with CancellationToken; shared [Collection] fixtures; no new EventId, error code or health check.
REFERENCE FILES: docs/plans/claim-check-database-stores-implementation-plan-601.md,
docs/plans/claim-check-implementation-plan-599.md, docs/plans/claim-check-implementation-plan-122.md.
Read the issue and the maintainer's answers to D1-D5 before starting.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ⏭️ | Follow-up opened by the orchestrator per the plans of #599 and #122; no store caches |
| 2 | OpenTelemetry | ✅ | #599's spans and counters wrap the store calls; database instrumentation stays with #721-#728 |
| 3 | Structured Logging | ✅ | #599's log messages record the `claimcheck.*` code; no new ids |
| 4 | Health Checks | ✅ | `ClaimCheckHealthCheck` (#599) probes the registered database store; integration test per provider |
| 5 | Validation | ✅ | Argument guards and the `MaxPayloadBytes` cap; payload content stays opaque |
| 6 | Resilience | ❌ | A failed store call is a `Left` that the outbox retry already handles; no second retry loop in the store |
| 7 | Distributed Locks | ❌ | A claim id is written once and purge is an idempotent delete |
| 8 | Transactions | ✅ | None under D2 B (orphans expire); D2 A changes Phase 2 to 5 as stated there |
| 9 | Idempotency | ❌ | Each store call creates a new id; delete is idempotent |
| 10 | Multi-Tenancy | ✅ | #599 tenant segment in the id, tenant required fail-closed by the service; two-tenant integration test; columns only under D4 B |
| 11 | Module Isolation | ❌ | SPEC-002 requires no module scoping of claim checks; `ModuleId` stays with #747 (columns only under D4 B) |
| 12 | Audit Trail | ⏭️ | Follow-up opened by the orchestrator per the plans of #599 and #122 |

---

## Next Steps

1. The maintainer answers D1; with option A, close #601.
2. With option B, answer D2 to D5 and record them under `## Maintainer Decisions`.
3. Merge the prerequisites of #599 and #122, then PR 1 to PR 10 in order.
