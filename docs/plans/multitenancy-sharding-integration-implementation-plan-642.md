# Implementation Plan: Multi-Tenancy + Sharding Integration (Tenant-Aware Shard Routing)

> **Issue**: [#642](https://github.com/dlrivada/Encina/issues/642)
> **Type**: Feature
> **Complexity**: High (10 database providers, 16 pull requests)
> **Estimated Scope**: ~1,700 lines of production code + ~4,000 lines of tests, in pull requests of at most 15 files and 1500 lines
> **Related plans** (cited by issue number): #596 (persistent tenant catalog), #1257 (tenant scope primitive), #711 (tenant connection cache), #752 (tenancy and sharding configuration audit), #643 (per-shard resilience), #645 (shard-aware outbox and inbox, which consumes this plan's router)

---

## Summary

Join the two existing subsystems, tenancy (`Encina.Tenancy`) and sharding (`Encina.Sharding`), so that the tenant decides the shard: pooled tenants are routed over a set of shared shards, dedicated tenants have a shard of their own, and the assignment can change at runtime without a restart.

**What the code does today (`origin/main` `11eac770c`).**

- `IShardRouter` (`src/Encina/Sharding/IShardRouter.cs`) is synchronous: `GetShardId(string)`, `GetShardIds(CompoundShardKey)`, `GetAllShardIds()`, `GetShardConnectionString(string)`. `AddEncinaSharding<TEntity>(Action<ShardingOptions<TEntity>>)` returns `IServiceCollection` and registers the router with `TryAddSingleton`.
- The ambient tenant is `IRequestContext.TenantId`, read in tenancy packages through `ITenantProvider.GetCurrentTenantId()`. `ITenantStore` is read-only; `InMemoryTenantStore` is its only implementation. `ITenantResolver` lives in `Encina.Tenancy.AspNetCore` and only resolves HTTP requests.
- `IShardDirectoryStore` is synchronous and in-memory; `DirectoryShardRouter` falls back to a default shard for unknown keys, which a tenant router must never do.
- `IShardedConnectionFactory` and `IShardedConnectionFactory<TConnection>` are implemented by the three ADO.NET packages; the Dapper sharding registrations resolve `IShardedConnectionFactory` but register none. EF Core has `IShardedDbContextFactory<TContext>`, MongoDB has `IShardedMongoCollectionFactory`.

**Corrections to the issue text.** The provider matrix has 10 providers (`AGENTS.md` section 5), not 13: SQLite is out. The issue's `.WithTenantRouting(...)` chain cannot exist because `AddEncinaSharding<T>` returns `IServiceCollection`. The issue's `IShardedTenantConnectionFactory.GetConnectionAsync(tenantId, shardId)` would let a caller pass a shard that is not the tenant's, so this plan takes only the tenant (Design Choice 7).

**Not in scope**: the shard-aware outbox and inbox (#645); moving tenant data between shards (the application supplies it through a migrator port); per-shard resilience (#643); audit of assignment changes (#752).

**Affected packages**: `Encina` (one small `ShardingOptions<TEntity>` addition, one EventId range), `Encina.Tenancy`, `Encina.ADO.SqlServer|PostgreSQL|MySQL`, `Encina.Dapper.SqlServer|PostgreSQL|MySQL`, `Encina.EntityFrameworkCore`, `Encina.MongoDB`.

**Provider category**: Database (10): ADO.NET x3, Dapper x3, EF Core x3, MongoDB.

---

## Design Choices

<details>
<summary><strong>1. Package placement</strong></summary>

**Class:** Trivial
**Settled by:** `AGENTS.md` section 1 (pay-for-what-you-use) and the existing layout: types that combine tenancy with data access already live in `Encina.Tenancy` (`TenantConnectionFactoryBase<TConnection>`), which already references `Encina` where sharding lives

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Encina.Tenancy`, folder `Sharding/`** | No new package; the core stays free of tenant types; providers already reference `Encina.Tenancy` | An application that only wants tenant routing takes `Encina.Tenancy` (it already needs it for `ITenantStore`) |
| **B) Core `Encina`** | Next to the routers | The core cannot see `ITenantStore` or `ITenantProvider` |
| **C) New package `Encina.Tenancy.Sharding`** | Isolated | Sharding is in the core, so the package would add no dependency to isolate |

### Chosen Option: **A — `Encina.Tenancy.Sharding` namespace inside `Encina.Tenancy`**

### Rationale

- The package already holds the tenant abstractions and nothing new has to be referenced.

</details>

<details>
<summary><strong>2. The tenant router is the application's IShardRouter</strong></summary>

**Class:** Settled
**Settled by:** #642 (proposed `ITenantShardRouter : IShardRouter` and the property "same tenant, same shard always"); `AGENTS.md` section 3 (a gate that has two answers for one tenant can write to the wrong database)

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `ITenantShardRouter : IShardRouter`; `GetShardId(shardKey)` treats the key as the tenant id** | The sharded repositories of all 10 providers, `ShardedDbContextFactory<TContext>` and `ShardedConnectionFactory` honor dedicated assignments with no change | Entities must use the tenant id as shard key (or as the first compound component) |
| **B) A separate tenant routing service used only by new factories** | The existing router stays as it is | The repositories keep hashing the tenant id and ignore dedicated assignments: one tenant, two shards |

### Chosen Option: **A — one router**

### Rationale

- With B a dedicated tenant's repository writes go to a pooled shard while its factory connections go to the dedicated one. Only A gives one answer.
- Entities of a tenant-sharded application implement `IShardable` returning `TenantId` (or mark it `[ShardKey]`). For a compound key the tenant is `Components[0]`, so the router overrides `GetShardId(CompoundShardKey)` and `GetShardIds(CompoundShardKey)`: the interface defaults would hash `key.ToString()` and return every shard.
- One tenant router per application, over one topology. Further entity types bind to it with `AddEncinaShardedEntity<TEntity>()` (core), which registers `IShardRouter<TEntity>` over the registered `IShardRouter`. A second `AddEncinaSharding<TOther>` call would hash `TOther` with its own router and ignore dedicated tenants, so startup fails when more than one `ShardTopology` is registered.

</details>

<details>
<summary><strong>3. Where the tenant-to-shard assignments live (Dilemma D1)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A new optional port `ITenantShardAssignmentStore` with its own `TenantShardAssignments` table or collection on the 10 providers; without a registered store only the configured assignments apply (Design Choice 10)** | Independent of #596 (not built yet); only promoted and migrating tenants have a row; works with any `ITenantStore`, including a custom one | A second tenant table; 10 more store classes |
| **B) Columns on the `Tenants` catalog of #596** | One tenant table; one store per provider | Cannot start until #596 is implemented; a custom `ITenantStore` cannot carry an assignment |
| **C) Static configuration only** | No persistence | No runtime promotion without redeployment, which the issue rejects |

### Chosen Option: **A — a dedicated assignment port** (recommended, pending the maintainer)

### Rationale

- A wins when the application has its own tenant catalog, or when this feature must ship before #596. B wins when the maintainer wants one tenant record and accepts the dependency. C wins for a fixed set of dedicated tenants that never changes.
- Under B the port stays, the #596 store classes implement it, and pull requests 6 to 14 become edits of those classes.
- Under C there is no port, no runtime promotion (Design Choice 8 does not apply) and pull requests 5 to 14 are dropped.
- The port returns `Either` on every member (`AGENTS.md` section 3), and `SaveAsync`/`DeleteAsync` take the expected `Version`, so two nodes cannot both change one assignment. Its contract requires a store that is durable and shared by every replica; Encina ships no in-memory implementation outside the tests.
- The store connection is a mandatory registration argument (a catalog connection factory), never the request's connection: the router needs the answer before any shard is known.

</details>

<details>
<summary><strong>4. A synchronous router over asynchronous data (Dilemma D2)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) An in-memory snapshot (`TenantShardMap`) of tenant ids and assignments, loaded at start and refreshed by a background service; older than `MaxStaleness` it denies** | No change to `IShardRouter`; routing costs a dictionary lookup | A change is visible after at most one refresh interval; a new tenant waits one interval |
| **B) Make `IShardRouter` asynchronous** | Always current; pre-1.0 allows the break | Changes every router, repository and factory on 10 providers, a far larger change than this feature |
| **C) Block on the store inside `GetShardId`** | Always current, small | Synchronous database calls are forbidden (`AGENTS.md` section 3) |

### Chosen Option: **A — a refreshed snapshot** (recommended, pending the maintainer)

### Rationale

- A wins when assignments change rarely, which is the promotion case. B wins when tenants are provisioned and used within seconds. C is not a valid option.
- Defaults: `RefreshInterval` 30 seconds, `MaxStaleness` 2 minutes; `MaxStaleness` must be at least `RefreshInterval` (validated at registration). Time comes from `TimeProvider`.
- A failed refresh keeps the last good snapshot until `MaxStaleness`, is logged by error code and never stops the loop (`AGENTS.md` section 3, background loops).
- A snapshot is stamped with the time its read started, so a slow read never looks newer than a write made while it ran. The refresh service stamps with the DI `TimeProvider` and the snapshot carries that same clock, so the router (built at registration, outside DI) compares one clock.
- No snapshot, or one older than `MaxStaleness`, denies with `tenancy.shard_map_unavailable` (`Internal`, ADR-062 R4: the cause is a store failure or a start that has not completed).

</details>

<details>
<summary><strong>5. Missing tenant, unknown tenant, unavailable map</strong></summary>

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (compliance and security gates fail closed when context is missing or a lookup fails); `TenantConnectionFactoryBase<TConnection>` already returns `TenancyErrors.TenantRequired()` and `TenancyErrors.TenantNotFound()`

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Left` in every case; no default shard** | A tenant's data can never land in another place by accident | A request with no tenant cannot touch a shard |
| **B) Hash the unknown key into the pooled ring** | New tenants work before the next refresh | A typo or a forged header creates data under a tenant that does not exist |

### Chosen Option: **A — fail closed**

### Rationale

- The rule holds whatever Dilemma D2 decides: a lookup that cannot answer denies.
- Codes (ADR-062): no tenant uses `tenancy.tenant_required` (`InvalidRequest`); unknown tenant `tenancy.tenant_not_found` (`NotFound`); an assignment that names a shard which is not dedicated, or two tenants on one dedicated shard, `tenancy.shard_assignment_invalid` (`Internal`, R1) for those tenants. No code of this plan uses `FailedPrecondition` (R2, until #3420).

</details>

<details>
<summary><strong>6. Dedicated shards are outside the pooled ring and hold one tenant</strong></summary>

**Class:** Settled
**Settled by:** #642 (test matrix: "dedicated tenants never share"; "hash routing for pooled tenants, dedicated shard for VIP tenants")

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `TenantShardingOptions` declares the dedicated shard ids; the pooled router is built over the other shards only** | The property holds by construction; promotion does not move pooled tenants | Turning a pooled shard into a dedicated one reshuffles pooled tenants (resharding, outside this feature) |
| **B) One ring over all shards plus overrides** | Less configuration | Pooled tenants hash onto the dedicated shard |

### Chosen Option: **A — a separate pooled topology**

### Rationale

- The pooled strategy is a factory (`Func<ShardTopology, IShardRouter>`, default `HashShardRouter`), so range or directory routing stays available without a new strategy enum.

</details>

<details>
<summary><strong>7. Connection factories: one composition per access style</strong></summary>

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (provider coherence: providers share the abstraction and differ only in implementation; every line serves a current purpose)

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Generic classes that compose the tenant router with the existing sharded factories: `TenantShardConnectionFactory` and `TenantShardConnectionFactory<TConnection>` (ADO.NET and Dapper), `TenantShardDbContextFactory<TContext>` (EF Core) in `Encina.Tenancy`; `TenantShardMongoCollectionFactory` in `Encina.MongoDB`** | One implementation per access style, tested on all 10 providers | Dapper applications register the ADO.NET sharded factory of the same database |
| **B) Ten `ShardedTenantConnectionFactory` classes** | Matches the issue's table | Nine copies of the same three lines |

### Chosen Option: **A — composition**

### Rationale

- `IShardedConnectionFactory` and `IShardedDbContextFactory<TContext>` already hide the provider.
- The current tenant comes from `ITenantProvider`; there is no overload that takes a shard id.

</details>

<details>
<summary><strong>8. Runtime promotion (Dilemma D3)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A `Migrating` state: write it, wait `MaxStaleness` so that every node denies the tenant, run the application's `ITenantShardMigrator`, then write `Active` on the target** | No node can write to the old shard after the copy starts, apart from requests already in flight | The tenant is unavailable during the move; the application must supply a migrator |
| **B) Write the new assignment and call a hook afterwards (the issue's `OnTenantPromoted`)** | Simple, no downtime | Requests reach an empty target before the data arrives; stale nodes keep writing to the source |
| **C) No promotion API in this feature; operators edit the store** | Smallest | The issue's acceptance criterion "runtime promotion without restart" is not met |

### Chosen Option: **A — state machine with a migrator port** (recommended, pending the maintainer)

### Rationale

- A wins when losing or splitting tenant data is unacceptable. B wins when the application replicates data continuously and only flips the pointer. C wins if promotion is a rare manual operation.
- With no durable store registered, promotion and demotion return `tenancy.shard_assignment_store_missing` (`Internal`); with no `ITenantShardMigrator`, `tenancy.shard_migrator_missing` (`Internal`). Neither writes anything, so a move is never recorded only in one process: restarts and other replicas read the same row.
- A tenant in `Migrating` is denied with `tenancy.tenant_migrating` (`Conflict`, R2: an operation in progress). A target that is not a declared dedicated shard is `tenancy.shard_not_dedicated` (`Internal`). A configured tenant (Design Choice 10) is `tenancy.shard_assignment_static` (`Conflict`).
- The node that migrates owns a lease: it bumps the row's `Version` and `UpdatedAtUtc` every third of `MigrationLease` and cancels its migrator when a bump conflicts. `ResumeAsync` takes over a `Migrating` row only when `UpdatedAtUtc` is older than `MigrationLease`, by first bumping `Version`; two callers cannot both take it. The migrator must honor cancellation and be idempotent, because a paused node can outlive its lease.
- A migrator `Left` restores the previous assignment. A concurrent change returns `tenancy.shard_assignment_conflict` (`Conflict`).
- Every replica must run with the same `MaxStaleness`; the documentation states it.
- A relies on Dilemma D1 (a store: A or B) and describes D2-A. Under D2-B there is no snapshot and the wait step is dropped.
- The migrator contract states what it must move: the tenant's entity rows, and its outbox and inbox rows when #645 is in use (pending outbox rows drained or copied, inbox deduplication rows copied).

</details>

<details>
<summary><strong>9. A tenant with its own connection string under tenant sharding</strong></summary>

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (fail closed on ambiguous context); the shard topology is the only source of connection strings for a shard (`ShardTopology.GetConnectionString`)

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Left` `tenancy.shard_conflicting_connection` (`Internal`) when the tenant has `TenantInfo.HasDedicatedDatabase`** | No silent choice between two databases | A database-per-tenant tenant must be modeled as a dedicated shard |
| **B) Prefer the tenant's connection string** | Mixed models work | The shard-routed repositories ignore it: two databases for one tenant |

### Chosen Option: **A — reject the combination**

### Rationale

- A dedicated shard is how a tenant gets a database of its own under sharding.

</details>

<details>
<summary><strong>10. Configured dedicated tenants and the stored assignments (Dilemma D4)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `AddDedicatedTenant` entries are merged into every snapshot, whatever store is registered; they cannot change at runtime; a stored row that disagrees denies that tenant** | A configured tenant can never fall into the pooled ring because a store is empty or replaced; one source per tenant | Promoting or demoting a configured tenant needs a configuration change |
| **B) Entries are written to the store at startup as ordinary rows** | Configured tenants can be moved at runtime | Needs a store; after a demotion the entry must be remembered as removed or it comes back on the next start; replicas race to seed |

### Chosen Option: **A — configuration is merged and read-only** (recommended, pending the maintainer)

### Rationale

- A wins when the configured list is the fixed set of premium tenants; B wins when configuration is only the initial state.
- Under both, a configured shard is a declared dedicated shard. Under A a tenant removed from configuration with no stored row is routed to the pooled ring, so removing an entry is a data move and the runbook says so; a conflicting row is `tenancy.shard_assignment_invalid`.
- Each provider pull request has an integration case: a configured dedicated tenant with the database store registered and empty lands on its dedicated shard.

</details>

---

## Implementation Phases

The ten phases map to 16 pull requests. Order: Phase 1, then Phase 2, then Phases 3 and 5 to 8 in any order, then Phases 4, 9 and 10. Within a database, the ADO.NET pull request precedes the Dapper one (it adds the test schema). Every pull request builds alone.

### Phase 1: Router, map and assignment port (pull request 1)

<details>
<summary>Tasks</summary>

New in `src/Encina.Tenancy/Sharding/` (namespace `Encina.Tenancy.Sharding`):

1. `ITenantShardRouter : IShardRouter`: `Either<EncinaError, TenantShardInfo> GetTenantShard(string tenantId)`.
2. `TenantShardInfo(string TenantId, string ShardId, bool IsDedicated)` (same file as 1).
3. `TenantShardAssignment(string TenantId, string ShardId, string? TargetShardId, TenantShardAssignmentState State, long Version, DateTime UpdatedAtUtc)` with enum `TenantShardAssignmentState { Active, Migrating }` (same file).
4. `ITenantShardAssignmentStore`: `GetAllAsync(ct)`, `SaveAsync(assignment, expectedVersion, ct)` (0 inserts), `DeleteAsync(tenantId, expectedVersion, ct)`, all `Task<Either<EncinaError, ...>>`.
5. `TenantShardingOptions`: `DedicateShard(shardId)`, `AddDedicatedTenant(tenantId, shardId)`, `PooledRouterFactory`, `RefreshInterval`, `MaxStaleness`, `MigrationLease`.
6. `TenantShardMap`: `Publish(tenants, storedAssignments, TimeProvider clock, DateTimeOffset readStartedAtUtc)` merges the configured entries (Design Choice 10), swaps atomically and keeps the clock; before the first publish it denies.
7. `TenantShardRouter(ShardTopology, TenantShardingOptions, TenantShardMap)`, with the two compound-key overrides of Design Choice 2.
8. `TenantShardingErrors` (the codes of Design Choices 4, 5, 8 and 9).
9. `PublicAPI.Unshipped.txt`, `Encina.Tenancy.json`, unit tests (router, map merge), guard tests, FsCheck property tests (determinism; a dedicated shard never receives another tenant), changelog fragment `642-tenant-shard-routing.added.md`. 14 files.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT
Issue #642, plan docs/plans/multitenancy-sharding-integration-implementation-plan-642.md. Encina is .NET 10, C# 14, nullable, ROP.
Sharding lives in src/Encina/Sharding; tenancy in src/Encina.Tenancy.
TASK
Implement the Phase 1 task list: ITenantShardRouter, TenantShardRouter, TenantShardMap, the assignment port, options and errors.
KEY RULES
Never fall back to a default shard. Dedicated shards are excluded from the pooled ShardTopology.
Configured dedicated tenants are in every snapshot, whatever the store returns. No FailedPrecondition (ADR-062 R2).
Errors use EncinaErrors.Create with an ADR-062 category. TimeProvider only. No [Obsolete].
Guard tests go in tests/Encina.GuardTests. Targets in the manifest as listed in the plan. At most 15 files and 1500 lines.
REFERENCE FILES
src/Encina/Sharding/IShardRouter.cs, Routing/HashShardRouter.cs, ShardTopology.cs
src/Encina.Tenancy/TenancyErrors.cs, Data/TenantConnectionFactoryBase.cs
```

</details>

### Phase 2: Telemetry, registration, refresh and health (pull requests 2 and 3)

<details>
<summary>Tasks</summary>

Pull request 2 holds items 4 and 6 with their unit tests, PublicAPI and manifest (10 files). Pull request 3 holds items 1, 2, 3, 5 and 7 (14 files).

1. `Sharding/TenantShardMapRefreshService : BackgroundService` (`PeriodicTimer`, per-iteration catch; first load awaited in `StartAsync`): notes the read start, reads `ITenantStore.GetAllTenantsAsync` and, when registered, `ITenantShardAssignmentStore.GetAllAsync`, marks tenants with `HasDedicatedDatabase` as conflicting, publishes with the injected `TimeProvider`; at start it fails when more than one `ShardTopology` is registered (Design Choice 2).
2. `Sharding/TenantShardingServiceCollectionExtensions.AddEncinaTenantSharding<TEntity>(this IServiceCollection, Action<ShardingOptions<TEntity>>, Action<TenantShardingOptions>)`: throws `InvalidOperationException` when an `IShardRouter` is already registered or a routing strategy was set on the sharding options; calls `UseCustomRouting` and `AddEncinaSharding<TEntity>`; registers the map, the router as `ITenantShardRouter` (same instance as `IShardRouter`) and the refresh service. It works without a prior `AddEncinaTenancy`: it `TryAdd`s `TenancyOptions`, the in-memory `ITenantStore`, `MultiTenancyMarker`, `IRequestContextAccessor` and `ITenantProvider`.
3. `src/Encina/Sharding/Configuration/ShardingOptions.cs` (public `bool HasRoutingStrategy`) and `ShardingServiceCollectionExtensions.AddEncinaShardedEntity<TEntity>()`.
4. `Sharding/TenantShardingLog.cs` (`[LoggerMessage]`, 13000-13004), static instruments in `Sharding/TenantShardingMetrics.cs` on the `Encina` meter (`encina.tenancy.shard.routes` tagged `strategy` and `outcome`, `encina.tenancy.shard.refresh.duration` unit `s`) and a span `encina.tenancy.route_to_shard` in `TenancyActivitySource`; `TenantShardRouter.cs` is edited to record the counter and the span (static, because the router is built outside DI); the tenant tag follows ADR-054 D4 (the #2676 helper when it has merged).
5. `Sharding/TenantShardMapHealthCheck` (name `encina-tenant-shard-map`, unhealthy when the snapshot is older than `MaxStaleness`, degraded when any assignment is invalid). Shard reachability stays with the existing `IShardedDatabaseHealthMonitor`.
6. EventId range `TenancySharding = (13000, 13049)` in `EventIdRanges.cs`, the two registry tables and `EncinaEventIdAllocationTests`.
7. PublicAPI (two packages), manifests (`Encina.Tenancy`, `Encina`), unit tests (including two entity types routing one tenant to one shard), DI test (`ValidateOnBuild`, `ValidateScopes`, with and without `AddEncinaTenancy`, in both orders), guard tests.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT
Plan #642, Phase 1 is merged. The router reads a snapshot; this phase fills it and registers everything.
TASK
Implement the Phase 2 task list as its two pull requests, telemetry and EventIds first.
KEY RULES
Register the EventId range before using an id; re-read docs/engineering/eventid-block-registry.md and take the next free slot if 13000 was taken.
A refresh failure keeps the last snapshot, logs the error code only (ForLogging for exceptions) and keeps the loop running.
Never log EncinaError.Message or a connection string. A DI test builds the provider with ValidateOnBuild and ValidateScopes.
REFERENCE FILES
src/Encina/Sharding/ShardingServiceCollectionExtensions.cs, src/Encina.Tenancy/ServiceCollectionExtensions.cs
src/Encina.Tenancy/Diagnostics/TenancyActivitySource.cs, Health/TenantHealthCheck.cs, src/Encina/Diagnostics/EventIdRanges.cs
```

</details>

### Phase 3: Tenant-aware factories (pull request 4)

<details>
<summary>Tasks</summary>

1. `Sharding/ITenantShardConnectionFactory` and `TenantShardConnectionFactory` over `ITenantProvider`, `ITenantShardRouter`, `IShardedConnectionFactory`: `Task<Either<EncinaError, IDbConnection>> GetConnectionAsync(CancellationToken)`.
2. `ITenantShardConnectionFactory<TConnection>` and `TenantShardConnectionFactory<TConnection>` over `IShardedConnectionFactory<TConnection>`.
3. `ITenantShardDbContextFactory<TContext>` and `TenantShardDbContextFactory<TContext>` over `IShardedDbContextFactory<TContext>`.
4. Registration extensions `AddEncinaTenantShardFactories()`, PublicAPI, manifest, unit tests, contract tests, guard tests, DI test, changelog. 11 files.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT
Plan #642. The sharded factories already exist per provider; compose them with ITenantShardRouter.
TASK
Implement the Phase 3 task list.
KEY RULES
No method takes a shard id. No tenant returns tenancy.tenant_required. Async only.
REFERENCE FILES
src/Encina/Sharding/Data/IShardedConnectionFactory.cs, IShardedDbContextFactory.cs
src/Encina.Tenancy/Data/TenantConnectionFactoryBase.cs
```

</details>

### Phase 4: Promotion and demotion (pull request 5)

<details>
<summary>Tasks</summary>

1. `Sharding/ITenantShardMigrator`: `Task<Either<EncinaError, Unit>> MigrateAsync(string tenantId, string sourceShardId, string targetShardId, CancellationToken)`.
2. `Sharding/ITenantShardPromotionService` and `TenantShardPromotionService(TenantShardingOptions, TimeProvider, ITenantShardAssignmentStore? store = null, ITenantShardMigrator? migrator = null, ...)`: `PromoteAsync(tenantId, dedicatedShardId, ct)`, `DemoteAsync(tenantId, ct)`, `ResumeAsync(tenantId, ct)`, following Design Choice 8 (wait `MaxStaleness`, lease renewal, both with `TimeProvider`). `PromoteAsync` on a `Migrating` row returns `tenancy.tenant_migrating`.
3. Log ids 13005-13008, counter `encina.tenancy.shard.migrations` (`outcome`), registration, PublicAPI, manifest, unit tests with `FakeTimeProvider` (missing store, lease loss, two resumers), property test of the state machine, guard tests, changelog. 11 files.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT
Plan #642, Design Choice 8 (maintainer answer required before this phase).
TASK
Implement the promotion service and migrator port as specified in Phase 4.
KEY RULES
A migrator Left restores the previous assignment and is returned unchanged; never report success after a Left.
Use expectedVersion on every write. No Thread.Sleep in tests.
REFERENCE FILES
src/Encina.Tenancy/Sharding/ (Phase 1 and 2 files)
```

</details>

### Phase 5: Assignment stores, ADO.NET (pull requests 6, 7, 8: one per database)

<details>
<summary>Tasks</summary>

Per package (`Encina.ADO.SqlServer`, `PostgreSQL`, `MySQL`):

1. `Tenancy/TenantShardAssignmentStoreADO.cs` (namespace `Encina.ADO.{Db}.Tenancy`).
2. `Scripts/{next free number}_CreateTenantShardAssignmentsTable.sql` and the same table in `000_CreateAllTables.sql`: `TenantId` (primary key, binary collation on SQL Server and MySQL), `ShardId`, `TargetShardId` null, `State`, `Version`, `UpdatedAtUtc`.
3. `Tenancy/TenantShardingServiceCollectionExtensions.AddEncinaTenantShardAssignmentStoreADO(Func<IServiceProvider, DbConnection> catalogConnectionFactory)`: `TryAdd`, in any order relative to `AddEncinaTenantSharding`, never replacing an application registration.
4. `tests/Encina.TestInfrastructure/Schemas/{SqlServer|PostgreSql|MySql}Schema.cs`: create and clear the new table.
5. PublicAPI, manifest, unit, guard, integration (`[Collection("ADO-{Db}")]`, conflict on a stale version), end-to-end routing test (`[Collection("Sharding-ADO-{Db}")]`: pooled, promoted and configured dedicated tenant land on the right shards), DI test, changelog. 13 files.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT
Plan #642. ITenantShardAssignmentStore is in Encina.Tenancy.
TASK
Implement the ADO.NET store for one database, with script, registration and tests.
KEY RULES
Async database calls with CancellationToken; UPDATE ... WHERE Version = @ExpectedVersion; zero rows is tenancy.shard_assignment_conflict.
Validate table names with SqlIdentifierValidator. Shared [Collection] fixtures only.
REFERENCE FILES
src/Encina.ADO.SqlServer/DeadLetter/DeadLetterStoreADO.cs, Scripts/, ServiceCollectionExtensions.cs (RemoveInMemoryDefault)
tests/Encina.IntegrationTests/Sharding/Collections.cs
```

</details>

### Phase 6: Assignment stores, Dapper (pull requests 9, 10, 11)

<details>
<summary>Tasks</summary>

Same shape as Phase 5 in `Encina.Dapper.{Db}`: `Tenancy/TenantShardAssignmentStoreDapper.cs`, script, `AddEncinaTenantShardAssignmentStoreDapper`, tests in `Dapper-{Db}` and `Sharding-Dapper-{Db}`. The test schema comes from the ADO.NET pull request. 12 files each.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT
Plan #642. The ADO.NET stores of Phase 5 are the model.
TASK
Implement the Dapper store for one database.
KEY RULES
CommandDefinition with the CancellationToken. Dapper sharding registers no IShardedConnectionFactory: the end-to-end test registers the ADO.NET one of the same database.
REFERENCE FILES
src/Encina.Dapper.SqlServer/DeadLetter/DeadLetterStoreDapper.cs, Sharding/ShardingServiceCollectionExtensions.cs
```

</details>

### Phase 7: Assignment store, EF Core (pull requests 12 and 13)

<details>
<summary>Tasks</summary>

1. `Tenancy/TenantShardAssignmentRecord.cs`, `TenantShardAssignmentRecordConfiguration.cs` (`Version` as concurrency token), `TenantShardAssignmentStoreEF.cs`.
2. `Tenancy/TenantShardingServiceCollectionExtensions.cs`: `AddEncinaTenantShardAssignmentStoreEF<TCatalogContext>()`.
3. Pull request 12: PublicAPI, manifest, three store integration classes (`EFCore-SqlServer`, `-PostgreSQL`, `-MySQL`), unit, guard, DI test, changelog. 13 files.
4. Pull request 13: three end-to-end routing classes in `[Collection("Sharding-EFCore-SqlServer")]`, `-PostgreSQL` and `-MySQL`, whose fixtures hold several shards. 3 files.

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT
Plan #642. One EF Core store serves SQL Server, PostgreSQL and MySQL.
TASK
Implement the EF Core store, configuration, registration and tests.
KEY RULES
The catalog context is a separate type argument, never the sharded context. DbUpdateConcurrencyException becomes tenancy.shard_assignment_conflict.
REFERENCE FILES
src/Encina.EntityFrameworkCore/DeadLetter/DeadLetterStoreEF.cs, DeadLetterMessageConfiguration.cs
```

</details>

### Phase 8: MongoDB store and collection factory (pull request 14)

<details>
<summary>Tasks</summary>

1. `Tenancy/TenantShardAssignmentStoreMongoDB.cs` and its document class (unique `_id` = tenant id, version filter on replace).
2. `Sharding/TenantShardMongoCollectionFactory.cs` over `IShardedMongoCollectionFactory`.
3. Registration, PublicAPI, manifest, unit, guard, integration (`MongoDB` and `Sharding-MongoDB`), DI test, changelog. 11 files.

</details>

<details>
<summary>Prompt for AI Agents — Phase 8</summary>

```text
CONTEXT
Plan #642. MongoDB supports application-level sharding (one client per shard) and native mongos.
TASK
Implement the MongoDB store and the tenant collection factory.
KEY RULES
Tenant sharding requires application-level mode: registration throws InvalidOperationException in native mongos mode.
REFERENCE FILES
src/Encina.MongoDB/Sharding/ShardedMongoCollectionFactory.cs, DeadLetter/DeadLetterStoreMongoDB.cs
```

</details>

### Phase 9: Load, benchmark and cross-cutting verification (pull request 15)

<details>
<summary>Tasks</summary>

1. `tests/Encina.LoadTests`: concurrent routing for 100+ tenants while the snapshot is swapped and a tenant is promoted.
2. `tests/Encina.BenchmarkTests`: `GetTenantShard` pooled versus dedicated versus plain `HashShardRouter` (`BenchmarkSwitcher`, materialized results).
3. Run the architecture tests and `coverage-report.cs`; no production change. 3 files.

</details>

<details>
<summary>Prompt for AI Agents — Phase 9</summary>

```text
CONTEXT
Plan #642; all production code is merged.
TASK
Add the load test and the benchmark.
KEY RULES
Outputs under artifacts/. No Thread.Sleep. BenchmarkSwitcher.FromAssembly.
REFERENCE FILES
tests/Encina.LoadTests, tests/Encina.BenchmarkTests
```

</details>

### Phase 10: Documentation (pull request 16)

<details>
<summary>Tasks</summary>

1. `docs/features/multitenancy-sharding.md` (hybrid routing, promotion runbook, migrator contract, Mermaid routing diagram), `Encina.Tenancy` README, `docs/INVENTORY.md`, `ROADMAP.md` if the milestone line changes; written by `docs-writer`.
2. ADR for the tenant routing model (snapshot, fail closed, promotion states); number assigned when the ADR pull request opens.
3. Build and test verification: `dotnet build --configuration Release` with 0 warnings; every flag reaches its manifest target.

</details>

<details>
<summary>Prompt for AI Agents — Phase 10</summary>

```text
CONTEXT
Plan #642; the feature is merged.
TASK
Document it with the encina-docs skill.
KEY RULES
One Diataxis quadrant per page, verified identifiers, no hand-typed figures, no emojis.
REFERENCE FILES
.claude/skills/encina-docs/SKILL.md, src/Encina.Tenancy/Sharding/
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Relevance |
|--------|-----------|
| `AGENTS.md` section 3 | Fail closed, `TimeProvider`, async database calls, registration completeness, store wins in any order |
| `AGENTS.md` section 5 | 10 database providers |
| SPEC-002 DEC-009 (b), REQ-061, AC-043 | Tenant isolation of stores added for 1.0 |
| ADR-054 D3, D4 | Instrument names, tenant tag only when multi-tenancy is on |
| ADR-062 | Error category of every new code |
| ADR-018, ADR-021 | Cross-cutting check, EventId ranges |
| Azure Elastic Database shard map manager, Citus tenant isolation, Vitess vindexes | Comparable products named in the issue: a directory for isolated tenants over a hashed pool |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `IShardRouter`, `ShardTopology`, `HashShardRouter` | `src/Encina/Sharding/` | Base of the tenant router and pooled ring |
| `AddEncinaSharding<TEntity>`, `ShardingOptions<TEntity>.UseCustomRouting` | `src/Encina/Sharding/` | Registration |
| `IShardedConnectionFactory`, `IShardedDbContextFactory<TContext>`, `IShardedMongoCollectionFactory` | core and providers | Composed by the factories |
| `ITenantStore`, `ITenantProvider`, `TenancyErrors`, `MultiTenancyMarker` | `Encina.Tenancy`, core | Tenant catalog, ambient tenant, errors, tenancy signal |
| `TenancyMetrics`, `TenancyActivitySource` | `src/Encina.Tenancy/Diagnostics/` | Telemetry (already on the `Encina` meter and the `Encina.Tenancy` source) |
| `ShardedSqlServerFixture` and siblings, `Sharding-*` collections | `tests/Encina.IntegrationTests/Sharding/` | End-to-end tests |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Tenancy` | new `TenancySharding` 13000-13049 | Core and messaging area. Under the #4790 rule the 12000-12999 tail is filled first; every 50-id slot from 12200 to 12999 is claimed by a plan on `main`, so the first free slot is 13000. 13000-13004 Phase 2, 13005-13008 Phase 4. No other claim in the registry, `src/`, `docs/plans` or open pull request diffs on 2026-12-03; re-check before registering |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| 1 core router | 14 | `ITenantShardRouter.cs`, `TenantShardAssignment.cs`, `ITenantShardAssignmentStore.cs`, `TenantShardingOptions.cs`, `TenantShardMap.cs`, `TenantShardRouter.cs`, `TenantShardingErrors.cs`, `PublicAPI.Unshipped.txt`, `Encina.Tenancy.json`, `TenantShardRouterTests`, `TenantShardMapTests`, `TenantShardRouterGuardTests`, `TenantShardRouterProperties`, changelog |
| 2 telemetry and EventIds | 10 | `TenantShardingLog.cs`, `TenantShardingMetrics.cs`, `TenancyActivitySource.cs`, `TenantShardRouter.cs`, `EventIdRanges.cs`, registry page, `EncinaEventIdAllocationTests.cs`, `Encina` PublicAPI, `Encina.Tenancy.json`, `TenantShardingTelemetryTests` |
| 3 registration and refresh | 14 | `TenantShardMapRefreshService.cs`, `TenantShardingServiceCollectionExtensions.cs`, `TenantShardMapHealthCheck.cs`, `ShardingOptions.cs`, `ShardingServiceCollectionExtensions.cs`, two PublicAPI, two manifests, refresh and registration tests, `TenantShardingDiTests`, guard tests |
| 4 factories | 11 | The files of Phase 3 |
| 5 promotion | 11 | `ITenantShardMigrator.cs`, `ITenantShardPromotionService.cs`, `TenantShardPromotionService.cs`, registration, log, PublicAPI, manifest, unit, property, guard, changelog |
| 6-8 ADO.NET | 13 each | Phase 5 list |
| 9-11 Dapper | 12 each | Phase 6 list |
| 12, 13 EF Core | 13, 3 | Phase 7 list |
| 14 MongoDB | 11 | `TenantShardAssignmentStoreMongoDB.cs`, document, `TenantShardMongoCollectionFactory.cs`, registration, PublicAPI, manifest, unit, guard, integration, DI test, changelog |
| 15 load and benchmark | 3 | |
| 16 documentation | 5 | |

### Coverage targets (per file, set in the same pull request)

| File | unit | guard | integration | Justification (manifest numbers on `11eac770c`) |
|------|------|-------|-------------|---------------------------------------------------|
| `Encina.Tenancy/Sharding/TenantShardRouter.cs`, `TenantShardMap.cs` | 95 | 25 | n/a | Pure logic; `HashShardRouter` is at unit 98, guard 30. Guard reaches constructors and argument checks |
| `Sharding/TenantShardPromotionService.cs` | 95 | 20 | n/a | Every branch is reachable with fakes; package guard target is 15 |
| `Sharding/TenantShardingErrors.cs` | 100 | 0 | n/a | Factory methods with no parameters, as `TenancyErrors.cs` (100 / 0) |
| `Sharding/TenantShardingMetrics.cs`, `Diagnostics/TenancyActivitySource.cs` (modified) | 90 | 0 | n/a | `TenancyActivitySource.cs` is unit 90; no reference-type parameters to guard in static recorders |
| `Diagnostics/EventIdRanges.cs` (modified) | 95 | 0 | n/a | Its entry is unit 95; constants only |
| `Sharding/TenantShardingOptions.cs`, records | 100 | 20 | n/a | Follows `TenantInfo` (100 / 20) |
| `Sharding/TenantShard*Factory*.cs` | 100 | 20 | n/a | Thin composition |
| `Sharding/*ServiceCollectionExtensions.cs` (tenancy and `ShardingServiceCollectionExtensions.cs`) | 95 | 50 | n/a | `ServiceCollectionExtensions.cs` of `Encina.Tenancy` is unit 95, guard 70; registration guard clauses are reachable |
| `TenantShardMapRefreshService.cs`, `TenantShardMapHealthCheck.cs` | 95 | 15 | n/a | Guard tests reach the constructor checks only; as `DeadLetterCleanupProcessor.cs` (guard 14) |
| `Sharding/TenantShardingLog.cs` | 0 | 0 | n/a | Generated logger code, as `TenancyLog.cs` (0 / 0) |
| `ShardingOptions.cs` (modified) | 70 | 20 | n/a | No per-file entry today; the entry is added with the `Encina` package targets (unit 70, guard 20) and the new property is unit tested |
| `TenantShardAssignmentStoreADO.cs`, `...Dapper.cs` (x6) | 90 | 8 | 90 | As `DeadLetterStoreADO` / `DeadLetterStoreDapper` (95 / 8 / 92) minus the provider conflict path that only a real database reaches |
| `TenantShardAssignmentStoreEF.cs`, configuration, record | 95 | 5 | 90 | `DeadLetterStoreEF` is at 100 / 8 / 90 |
| `TenantShardAssignmentStoreMongoDB.cs`, `TenantShardMongoCollectionFactory.cs` | 90 | 8 | 80 | `DeadLetterStoreMongoDB` is at 100 / 8 / 80 |
| Provider `Tenancy/TenantShardingServiceCollectionExtensions.cs` (x8) | 90 | 40 | 40 | `ServiceCollectionExtensions.cs` in the ADO packages is at unit 55-60, guard 55, integration 40; a new small file is reachable more fully by unit tests |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT
Encina: .NET 10 mediator and data library, pre-1.0, ROP with Either<EncinaError, T>, 10 database providers.

IMPLEMENTATION OVERVIEW
Issue #642, plan docs/plans/multitenancy-sharding-integration-implementation-plan-642.md. Tenant-aware shard routing in Encina.Tenancy.Sharding:
ITenantShardRouter (an IShardRouter) over a refreshed snapshot, pooled ring plus dedicated shards, optional assignment store on 10 providers,
tenant factories composed over the sharded factories, promotion with a leased Migrating state. Sixteen pull requests, phases 1 to 10 in the plan's order.

KEY PATTERNS
Fail closed (no default shard); configured dedicated tenants in every snapshot; TimeProvider; async database calls; expected-version writes;
no in-memory assignment store; no FailedPrecondition; EventIds 13000-13049 registered first; no EncinaError.Message in logs;
per-file coverage targets from the plan; guard tests in Encina.GuardTests.
Maintainer Dilemmas D1 (storage), D2 (snapshot), D3 (promotion) and D4 (configured entries) must be answered before the worker brief.

REFERENCE FILES
src/Encina/Sharding/, src/Encina.Tenancy/, src/Encina.ADO.SqlServer/DeadLetter/, tests/Encina.IntegrationTests/Sharding/Collections.cs
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ✅ | The routing snapshot is the cache (Phase 1 and 2); no `ICacheProvider`, a routing decision must not depend on a network cache |
| 2 | OpenTelemetry | ✅ | Span, counters and histogram in Phases 2 and 4 |
| 3 | Structured Logging | ✅ | `TenantShardingLog`, range 13000-13049 |
| 4 | Health Checks | ✅ | `TenantShardMapHealthCheck`; shard reachability reuses `IShardedDatabaseHealthMonitor` |
| 5 | Validation | ✅ | Options and assignment validation (dedicated shard exists, one tenant per dedicated shard) |
| 6 | Resilience | ⏭️ | Per-shard resilience is #643 (open) |
| 7 | Distributed Locks | ❌ | Concurrent changes are resolved by the expected version; a running migration holds a lease on its row (Design Choice 8) |
| 8 | Transactions | ❌ | Each assignment write is a single atomic statement; data movement belongs to the application's migrator |
| 9 | Idempotency | ✅ | `ResumeAsync` takes over an expired `Migrating` row; the migrator is idempotent |
| 10 | Multi-Tenancy | ✅ | The feature itself |
| 11 | Module Isolation | ❌ | Shard placement is per tenant, not per module |
| 12 | Audit Trail | ⏭️ | Audit of tenancy and sharding configuration changes is #752 (open); the promotion service is its call site |

---

## Prerequisites & Dependencies

- No blocking prerequisite under Dilemma D1 option A. Under option B, #596 must merge first.
- #645 consumes `ITenantShardRouter`: this plan merges its pull requests 1 to 3 before #645's tenant resolver pull request. This plan needs nothing from #645.
- Advisable, not required: #2676 (tenant telemetry helper), #1257 (tenant scope primitive and the reserved `default` tenant, which must be a registered tenant to be routable).

---

## Next Steps

1. Maintainer answers Dilemmas D1 to D4 when work on #642 starts; add `## Maintainer Decisions`.
2. Adversarial review sets the `Verified` lines of the Settled choices.
3. Brief one worker per pull request, in the order of Implementation Phases.
