# Implementation Plan: Distributed cache for routing slip state lookups

> **Issue**: [#701](https://github.com/dlrivada/Encina/issues/701)
> **Type**: Feature
> **Complexity**: Medium (5 phases, 4 pull requests of 8, 13, 14 and 3 files)
> **Estimated Scope**: about 350 lines of production code, about 900 lines of tests
> **Milestone**: v0.18.0 - Integration & Platform Capabilities (caching, messaging)

## Summary

The issue asks for `CachingRoutingSlipStoreDecorator`: a cache-aside `GetAsync(routingSlipId)` and a write-through `UpdateAsync`, "the same decorator pattern as Saga and Choreography stores", on the claim that every step reads the current state.

Re-checked against `origin/main` (04ff8106a), this is a **wait plan**:

1. **There is nothing to decorate.** `IRoutingSlipStore` (`src/Encina.Messaging/RoutingSlip/IRoutingSlipStore.cs`) has no implementation and no registration in `src/`; `RegisterRoutingSlips` adds only `RoutingSlipOptions` and `IRoutingSlipRunner`. The stores are #590 (the 10 database providers) and #591 (Marten), both open and planned. #590 changes the interface (its Design Choice 2, `Either`), adds `Version`, `TenantId` and `ModuleId` to the state (also #762) and wires the runner to the store. **No pull request of this plan starts before #590 is merged**, and member names, files and counts are re-verified then. If #590 is answered with option B of its Design Choice 6 (reuse `ISagaStore`, message headers or a workflow engine), `IRoutingSlipStore` goes away and #701 is closed or re-planned.
2. **The premise "each step reads current state" is false.** `RoutingSlipRunner` runs all steps inline in one call and holds the state in memory; under the #590 plan it writes through the store and reads nothing back, and its recovery processor uses `GetStuckAsync` and `GetExpiredAsync`, which must never be cached. The only repeated reader of `GetAsync` is a status view (dashboard, support endpoint) of the application.
3. **A write-path decorator is unsafe.** A cached state handed to a mutating caller is a shared or detached object; an EF Core store accepts only its own tracked entity.

The plan therefore applies the pattern of the sibling plans #696 and #699: a read-only status port, a caching reader for it, and an **evicting** decorator on the store (Design Choice 1, a Dilemma). It reuses the foundation of #695 (`StoreCacheKey`, `StoreCachingRegistration`, `StoreCacheTelemetry`, `StoreCacheLog` 350-353, `StoreCacheErrors`), which is not on `main` either.

**Affected packages:** `Encina.Messaging` (port, default, one registration line), `Encina.Caching` (reader, decorator, entry, options, registration). No provider package changes.

**Provider category**: Caching (8) through `ICacheProvider` only: Memory, Hybrid, Redis, Valkey, Dragonfly, Garnet, KeyDB, and Memcached when #277 lands. Nothing provider specific enters the abstractions. The decorated stores are Database (10): ADO.NET x3, Dapper x3, EF Core x3, MongoDB; the integration scenario runs against all ten. The issue's "13 providers" counts SQLite, which is outside the matrix (ADR-024, AGENTS.md section 5).

## Design Choices

<details>
<summary><strong>1. Scope and timing</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) The issue as written: a decorator serving `GetAsync` and writing through** | Matches the acceptance list | A caller that reads, changes and updates gets stale or detached copies; write-through publishes a state before a commit; the runner does not read, so the hot path gains nothing |
| **B) A read-only status port with a caching reader, an evicting decorator on every write; after #590** | Safe with every provider; same shape as #696 and #699 | One more public interface; no gain until the application reads status |
| **C) Close the issue until #590 exists and a measured read load is shown** | No code without a consumer | Delays a pattern that is cheap once #696 exists |
### Chosen Option: **B - status reads only, after #590** (recommended, pending the maintainer)
### Rationale
- A wins only if the maintainer wants `GetAsync` cached for application code that never writes the returned object back; C wins if status polling of slips is not expected.
- "Write-through" becomes evict on write; "time-dependent queries bypass cache" holds unchanged.
- Class: Dilemma
</details>
<details>
<summary><strong>2. What the reader returns and what is cached</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) An internal immutable `CachedRoutingSlipEntry` of plain values; a hit returns a fresh `CachedRoutingSlipState : IRoutingSlipState`** | No shared instance; serializer independent | One more copy type |
| **B) Cache the store's state object** | No copy type | A provider type (an EF tracking entity) in a shared cache, mutated by concurrent callers |
### Chosen Option: **A - copy-on-read entry**
### Rationale
- The port returns what `IRoutingSlipStore.GetAsync` returns (an `Either` with an `Option` under the #590 recommendation, a nullable `Task` otherwise), so this choice holds under every answer to the #590 Dilemmas.
- **Class:** Settled
- **Settled by:** AGENTS.md section 3, "Provider coherence": abstractions carry no provider-specific code, so a store's state type cannot go into the shared cache; `src/Encina.Messaging/RoutingSlip/IRoutingSlipState.cs` has settable members, so a shared instance would be mutated by callers.
</details>
<details>
<summary><strong>3. What is never cached</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) `GetStuckAsync` and `GetExpiredAsync` pass through** | The recovery processor never acts on a stale list | Every scan reaches the store |
| **B) Cache the stuck and expired lists with a short TTL** | Fewer scans | A slip already taken over is resumed or compensated again |
### Chosen Option: **A - pass through**
### Rationale
- **Class:** Settled
- **Settled by:** the acceptance of #701 ("Time-dependent queries bypass cache") and the contract of `GetStuckAsync` and `GetExpiredAsync` in `IRoutingSlipStore.cs` (selection depends on the current time).
</details>
<details>
<summary><strong>4. TTL, size and eviction points</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) `Duration` 5 s, `TerminalDuration` 1 h for `Completed` and `Compensated` only; the non-terminal TTL capped by `TimeoutAtUtc` minus now; `MaxCachedStateLength` 65536 characters (`Data` + `Itinerary` + `ActivityLog`, above it the entry is skipped); a "not found" result is not cached; evict after a `Right` from `AddAsync` and `UpdateAsync`, and again after a `Right` from `SaveChangesAsync` for the ids the scope touched** | The durations and size of #696; the second point covers a #590 answer where the runner commits with `SaveChangesAsync` | A commit outside the decorated store evicts nothing; the bound is then the TTL |
| **B) One short TTL for every status** | Smallest staleness | A finished slip is re-read every few seconds |
| **C) Pub/sub eviction across instances** | Fast convergence for Memory and Hybrid | A new channel per store, not offered by every provider |
### Chosen Option: **A - the durations of #696, timeout cap on non-terminal states only** (recommended, pending the maintainer)
### Rationale
- Time comes from the injected `TimeProvider`. `Failed`, `TimedOut` and `Compensating` use the short TTL (a recovery pass can still change them). A cap at or below zero skips the write. Unlike #696, which caps both TTLs by `TimeoutAtUtc`, a terminal slip stays cached past its timeout. A "not found" result is not cached because the slip may be added a moment later.
- Memory and Hybrid (L1) hold entries per process: an eviction on instance A does not clear instance B, so there the staleness bound is the TTL. The documentation states this.
- B wins when terminal views are rare; C wins when views must converge in under a second. Asked together with #696 Design Choice 3.
- Class: Dilemma
</details>
<details>
<summary><strong>5. Tenant and module in the key</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) Key qualified by the ambient tenant (`IRequestContextAccessor`) and, if #590 gives a module source, module; `StoreCacheKey` with kind `routing-slip`; a state is cached only when its `TenantId` (and `ModuleId`) equals the ambient value (both absent counts as equal only without tenancy), else it is returned uncached (`skipped`, `tenant_mismatch`); when tenancy is enabled and no tenant resolves, the reader skips the cache (`skipped`, `no_tenant`), reads the store and never builds a tenant-less key, as in #699; writes evict the key built from the written state's own values** | A hit never serves another tenant's state, also with a missing context; the eviction key is exact whatever context the writer runs in | A cross-tenant admin view is never cached |
| **B) Key by the slip id only (a `Guid` is unique)** | Simple | The cache serves any tenant that knows an id, and keys are outside the `{prefix}:t:{tenant}:` namespace that a tenant purge removes |
| **C) Do not cache when tenancy is enabled** | No key work | Useless in multi-tenant applications |
### Chosen Option: **A - tenant- and module-qualified key** (recommended, pending the maintainer)
### Rationale
- B wins if the maintainer judges that the cache should mirror exactly what the store returns (#590 does not filter `GetAsync` by tenant); C wins if the context dependency is unwanted. Asked together with #699 Design Choice 6.
- The recovery processor restores the tenant from the row (#590 Design Choice 9), so its writes evict the same key. "Tenancy is enabled" means the `MultiTenancyMarker` registered by `AddEncinaTenancy` is present (optional constructor parameter of the reader), the test `QueryCachingPipelineBehavior` already uses.
- Class: Dilemma
</details>
<details>
<summary><strong>6. Cache failure on the read path</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) Fall through to the store, count and log by exception type (`ForLogging()`); under `CachingOptions.ThrowOnCacheErrors` the reader returns `Left store_cache.failed` (`Internal`), or rethrows if the contract stayed `Task`** | A cache outage never breaks a status view | The loud mode is opt-in |
| **B) Always fail on a cache error** | A broken cache is noticed at once | A Redis outage breaks every status view |
### Chosen Option: **A - fall through, strict switch fails** (recommended, pending the maintainer)
### Rationale
- A `Left` from the store is returned unchanged and never cached in both options. This is the same question as #695 Design Choice 6; its answer applies here.
- Class: Dilemma
</details>
<details>
<summary><strong>7. Eviction failure and fill-after-eviction race</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) A failing eviction after a successful write is counted and logged and never turned into a `Left` or exception, also under the strict switch; a miss that fills after the eviction is an accepted window bounded by the TTL** | A committed write is never reported as failed, so the runner never compensates committed work | Bounded staleness after a cache outage or race |
| **B) Fail the write under the strict switch** | Strict everywhere | Under #590 an infrastructure `Left` makes the runner compensate a step that was persisted |
| **C) A per-key generation checked by the fill** | Closes the race | A generation per key and an extra cache call per read |
### Chosen Option: **A - never fail a committed write** (recommended, pending the maintainer)
### Rationale
- Under A the eviction does not use the caller's token, so a cancellation after the commit neither skips it nor makes the write look failed. It has its own timeout token (`EvictionTimeout`, default 2 s, from `TimeProvider`), and the wait is bounded by the same time even if the provider ignores the token; a timeout counts as an eviction failure.
- B wins for an application with idempotent steps that prefers a loud failure; C wins when views must never show a state older than the last write. Asked together with #699 Design Choice 9.
- Class: Dilemma
</details>
<details>
<summary><strong>8. Payload and retention in the cache</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) Cache the state as the row holds it (`Data`, `Itinerary`, `ActivityLog`, `ErrorMessage`); document that slips with personal data must not use the cache and that a copy can outlive an erasure by up to the TTL; eviction by data subject in #5056 (linked to #2407)** | The view equals the store | Plaintext personal data and error text in a shared cache for up to an hour |
| **B) Cache status fields only and read the payloads from the store** | No payload in the cache | The database read remains; two reads per snapshot |
| **C) A per-`SlipType` exclusion list** | Mixed applications cache only safe slips | A list the application must keep correct |
### Chosen Option: **A - cache as stored, documented, with the erasure follow-up** (recommended, pending the maintainer)
### Rationale
- B wins when readers need only a badge; C when one application mixes sensitive and plain slips. Asked together with #696 Design Choice 8.
- Class: Dilemma
</details>
<details>
<summary><strong>9. Placement and registration</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) `AddEncinaRoutingSlipCaching(Action<RoutingSlipCachingOptions>?)` in `Encina.Caching`; it throws when no `IRoutingSlipStore` is registered and decorates the store and the status port with `StoreCachingRegistration`** | Same behaviour as #695, #696 and #699 | Must be called after the provider registration |
| **B) A flag on `RoutingSlipOptions` in Messaging** | The issue's style | Messaging cannot reference `Encina.Caching` |
### Chosen Option: **A - extension in `Encina.Caching`**
### Rationale
- **Class:** Trivial
- **Settled by:** AGENTS.md section 3 (registration completeness proven by a DI test with `ValidateOnBuild` and `ValidateScopes`) and the project reference direction (`Encina.Caching` references `Encina.Messaging`). The call-order mechanism is #695 Design Choice 2 and follows its answer.
</details>

## Implementation Phases

### Phase 1: Status-reader port in Encina.Messaging (pull request 1, after #590)

<details>
<summary><strong>Tasks</strong></summary>

PR 1 holds exactly these 8 files:

| # | File | Change |
|---|------|--------|
| 1 | `src/Encina.Messaging/RoutingSlip/IRoutingSlipStatusReader.cs` | new (public; `GetAsync(Guid, CancellationToken)` with the return type of `IRoutingSlipStore.GetAsync`) |
| 2 | `src/Encina.Messaging/RoutingSlip/StoreRoutingSlipStatusReader.cs` | new (internal; delegates to the store) |
| 3 | `src/Encina.Messaging/MessagingServiceCollectionExtensions.cs` | modify (`RegisterRoutingSlips`) |
| 4 | `src/Encina.Messaging/PublicAPI.Unshipped.txt` | modify |
| 5 | `tests/Encina.UnitTests/Messaging/RoutingSlip/RoutingSlipStatusReaderTests.cs` | new |
| 6 | `tests/Encina.UnitTests/Messaging/RoutingSlip/RoutingSlipStatusReaderRegistrationTests.cs` | new |
| 7 | `tests/Encina.ContractTests/Messaging/RoutingSlip/RoutingSlipStatusReaderContractTests.cs` | new (abstract base and default-reader class, over `FakeRoutingSlipStore` of #590) |
| 8 | `.github/coverage-manifest/Encina.Messaging.json` | modify |

The default is registered with `TryAddScoped<IRoutingSlipStatusReader>(sp => new StoreRoutingSlipStatusReader(sp.GetRequiredService<IRoutingSlipStore>()))`, so `ValidateOnBuild` does not change the startup behaviour of #590 for a host without a store. The DI test registers a store and builds with `ValidateOnBuild` and `ValidateScopes`; a replaced reader wins.

</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```
CONTEXT: Encina (.NET 10, pre-1.0). #701 caches only a read-only routing slip status view. #590 merged the stores, the Either contract and FakeRoutingSlipStore (verify names against src).
TASK: Add IRoutingSlipStatusReader and StoreRoutingSlipStatusReader, register the default by factory in RegisterRoutingSlips, write unit, DI and contract tests, record PublicAPI lines and manifest targets (Phase 4 table).
KEY RULES: XML docs on public members; zero warnings; CRAP at most 10; no write path uses the port; never swallow a Left.
REFERENCE FILES: src/Encina.Messaging/RoutingSlip/IRoutingSlipStore.cs, MessagingServiceCollectionExtensions.cs, ISagaStatusReader of #696.
```

</details>

### Phase 2: Caching reader and evicting decorator (pull request 2, after #695)

<details>
<summary><strong>Tasks</strong></summary>

PR 2 holds exactly these 13 files:

| # | File | Change |
|---|------|--------|
| 1 | `src/Encina.Caching/MessagingStores/CachingRoutingSlipStatusReader.cs` | new (internal sealed) |
| 2 | `src/Encina.Caching/MessagingStores/EvictingRoutingSlipStoreDecorator.cs` | new (internal sealed) |
| 3 | `src/Encina.Caching/MessagingStores/CachedRoutingSlipEntry.cs` | new (entry and `CachedRoutingSlipState`) |
| 4 | `src/Encina.Caching/MessagingStores/RoutingSlipCachingOptions.cs` | new (public) |
| 5 | `src/Encina.Caching/MessagingStores/StoreCachingServiceCollectionExtensions.cs` | modify (adds `AddEncinaRoutingSlipCaching`) |
| 6 | `src/Encina.Caching/PublicAPI.Unshipped.txt` | modify |
| 7 | `tests/Encina.UnitTests/Caching/MessagingStores/CachingRoutingSlipStatusReaderTests.cs` | new |
| 8 | `tests/Encina.UnitTests/Caching/MessagingStores/EvictingRoutingSlipStoreDecoratorTests.cs` | new |
| 9 | `tests/Encina.UnitTests/Caching/MessagingStores/RoutingSlipCachingRegistrationTests.cs` | new (DI, `ValidateOnBuild` and `ValidateScopes`, with `InstrumentedRoutingSlipStore` of #590 before and after the cache) |
| 10 | `tests/Encina.GuardTests/Caching/StoreCachingGuardTests.cs` | modify |
| 11 | `tests/Encina.ContractTests/Messaging/RoutingSlip/CachingRoutingSlipStatusReaderContractTests.cs` | new (derived from the PR 1 base, Memory cache) |
| 12 | `.github/coverage-manifest/Encina.Caching.json` | modify |
| 13 | `changelog.d/701-routing-slip-state-cache.added.md` | new |

Tasks:

1. **Reader** (`inner`, `ICacheProvider`, `IRequestContextAccessor`, options, `CachingOptions`, `TimeProvider`, `StoreCacheTelemetry`, logger, optional `MultiTenancyMarker`): hit returns a fresh copy; miss calls the inner reader, returns `Left` and `None` untouched, and caches a found state under the rules of Design Choices 4 and 5.
2. **Decorator** (`: IRoutingSlipStore`): every member delegates; writes evict as in Design Choices 4 and 7; `Left` is returned unchanged and evicts nothing; `GetStuckAsync`, `GetExpiredAsync` (Design Choice 3) and `GetAsync` (Design Choice 1) make no cache call; the caller's state object is passed to the store as it is.
3. **Options** (including `EvictionTimeout`) with positive-value setters. **Extension**: guards `services`; `TryAddSingleton` of `StoreCacheTelemetry`, `TimeProvider.System` and `IRequestContextAccessor` (`RequestContextAccessor`); `Decorate` for the store and the port; throws when no store is registered. `ICacheProvider` is a documented prerequisite.
4. **Unit tests**: hit, miss, TTL per status, `TimeoutAtUtc` cap and skipped write; `None`, `Left`, oversized never cached; copy independent; `System.Text.Json` round trip of the entry; tenant and module match and mismatch, missing context, tenancy on with no tenant makes no cache call, two tenants give two keys; eviction runs although the caller token is cancelled after the write; a hung eviction ends at `EvictionTimeout` (fake clock) and the write still returns `Right`; every write evicts (also after `SaveChangesAsync`), not after `Left`; concurrency `Left` returned unchanged; failing eviction never fails the write (also strict); throwing cache falls through, strict returns `Left`; interleaved miss and write asserts the answer to Design Choice 7.
5. **Guard tests**: null `services` throws, null `configure` is valid, options setters. Internal decorators have guard target 0.

</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```
CONTEXT: #701. PR 1 added IRoutingSlipStatusReader; #695 added StoreCacheKey, StoreCachingRegistration, StoreCacheTelemetry, StoreCacheLog (350-353) and StoreCacheErrors in src/Encina.Caching/MessagingStores.
TASK: Create the reader, evicting decorator, entry, options and AddEncinaRoutingSlipCaching; write the unit, guard, DI and contract tests; PublicAPI, manifest and changelog.
KEY RULES: Only the status port is served from the cache; null and Left never cached; fresh copy per hit; no key, id or payload in logs or tags; exceptions through ForLogging(); TimeProvider only; no scoped service in a singleton; Design Choices 1 and 4-8 as the Maintainer Decisions section records; zero warnings; CRAP at most 10.
REFERENCE FILES: src/Encina.Messaging/RoutingSlip, src/Encina.Caching/MessagingStores, src/Encina.Caching/Abstractions/ICacheProvider.cs, .github/coverage-manifest/Encina.Caching.json.
```

</details>

### Phase 3: Per-provider integration scenario and Redis run (pull request 3)

<details>
<summary><strong>Tasks</strong></summary>

PR 3 holds exactly these 14 files:

| # | File | Change |
|---|------|--------|
| 1 | `tests/Encina.IntegrationTests/Messaging/RoutingSlipCachingScenario.cs` | new |
| 2-4 | `tests/Encina.IntegrationTests/ADO/{SqlServer,PostgreSQL,MySQL}/RoutingSlip/RoutingSlipStoreADOCachingTests.cs` | new (3) |
| 5-7 | `tests/Encina.IntegrationTests/Dapper/{SqlServer,PostgreSQL,MySQL}/RoutingSlip/RoutingSlipStoreDapperCachingTests.cs` | new (3) |
| 8-10 | `tests/Encina.IntegrationTests/Infrastructure/EntityFrameworkCore/{SqlServer,PostgreSQL,MySQL}/RoutingSlip/RoutingSlipStoreEF<Db>CachingTests.cs` | new (3) |
| 11 | `tests/Encina.IntegrationTests/Infrastructure/MongoDB/Stores/RoutingSlipStoreMongoDBCachingTests.cs` | new |
| 12 | `tests/Encina.IntegrationTests/Messaging/RoutingSlipCachingRedisTests.cs` | new (existing Redis collection fixture) |
| 13 | `.github/coverage-manifest/Encina.Caching.json` | modify (integration targets) |
| 14 | `.github/coverage-manifest/Encina.Messaging.json` | modify (integration target of the default reader) |

Each class uses its shared `{Family}-{Database}` collection and `ClearAllDataAsync`. The scenario adds a slip, updates it, completes it, asserts the stored state through the real store after each step (guard against lost updates), then a status read as miss then hit, and a write that evicts. Redis shows eviction and entry round trip; it stands for the Redis family through the `ICacheProvider` contract. Folder names follow #590 and are re-verified.

</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```
CONTEXT: PR 1 and PR 2 of #701 are merged on the #590 stores.
TASK: Write RoutingSlipCachingScenario, one thin class per provider with its shared collection fixture, one Redis class, and the integration targets.
KEY RULES: [Collection] fixtures only; real stores and decorators; never dispose a shared fixture.
REFERENCE FILES: the store tests of #590, tests/Encina.IntegrationTests/Messaging.
```

</details>

### Phase 4: Observability and coverage targets

<details>
<summary><strong>Tasks</strong></summary>

1. **Telemetry**: the shared `StoreCacheTelemetry` of #695 with `store=routing_slip` (`hit`, `miss`, `skipped`, `failure`, evictions); spans come from `InstrumentedCacheProvider`. No id, key or state in a tag; tenant tag only per ADR-054 D4.
2. **Logs**: the shared ids 350-353 of `CachingStores` (350-389, the family's reserved block); **no new EventId** and no range change. If #4007 or #695 moves the family before this work, the ids follow it. Skip reasons `too_large`, `no_retention_left`, `tenant_mismatch`, `no_tenant`. Error code: shared `store_cache.failed`.
3. **Coverage targets** (percent; property 0 everywhere: no invariant beyond the unit cases, `StoreCacheKey` injectivity is property tested in #695; contract targets only for the public port's implementations). Precedents: `Encina.Caching.json` `Behaviors/CacheInvalidationPipelineBehavior.cs` (unit 100, guard 28) and `Behaviors/QueryCachingPipelineBehavior.cs` (98, 20, contract 75), `Encina.Messaging.json` `Inbox/InboxOptions.cs` (100, 100).

PR 1 (`Encina.Messaging.json`):

| File | unit | guard | contract | property | integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `RoutingSlip/StoreRoutingSlipStatusReader.cs` | 100 | 0 | 100 | 0 | 0 | One delegating call; internal type without `InternalsVisibleTo` for `Encina.GuardTests`; no store test exists in this PR (raised in PR 3) |
| `MessagingServiceCollectionExtensions.cs` (existing 95/60/70) | 95 | 60 | 0 | 0 | 70 | Existing targets kept; the DI test covers the added line |

PR 2 (`Encina.Caching.json`):

| File | unit | guard | contract | property | integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `MessagingStores/CachingRoutingSlipStatusReader.cs` | 95 | 0 | 80 | 0 | 0 | Every TTL, skip and tenant branch unit tested; contract drives hit, miss and `Left`; internal; integration in PR 3 |
| `MessagingStores/EvictingRoutingSlipStoreDecorator.cs` | 95 | 0 | 0 | 0 | 0 | Every member and eviction point unit tested; internal; forwards the store contract; integration in PR 3 |
| `MessagingStores/CachedRoutingSlipEntry.cs` | 100 | 0 | 0 | 0 | 0 | Mapping and round trip unit tested; internal |
| `MessagingStores/RoutingSlipCachingOptions.cs` | 100 | 100 | 0 | 0 | 0 | Setter validation reachable from both flags |
| `MessagingStores/StoreCachingServiceCollectionExtensions.cs` (a higher existing target is kept) | 95 | 90 | 0 | 0 | 0 | DI test and guard tests reach every line |

PR 3 (integration column, raised from 0):

| File | integration | Justification |
|------|-------------|---------------|
| `CachingRoutingSlipStatusReader.cs` | 70 | Hit, miss and expiry against real stores |
| `EvictingRoutingSlipStoreDecorator.cs` | 70 | Writes and eviction on ten providers |
| `CachedRoutingSlipEntry.cs` | 50 | Reached on every hit; branches unit tested |
| `StoreRoutingSlipStatusReader.cs` | 70 | The scenario reads through it |

4. **Load and benchmark**: none (a status view cached for seconds, no hot path); the manifest `reason` says so.

</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```
CONTEXT: The routing slip status cache exists.
TASK: Measure each flag (AGENTS.md section 9), compare with the plan's per-file targets, record targets with one-sentence justifications.
KEY RULES: Never lower an existing target; no new EventId or error code.
REFERENCE FILES: .github/coverage-manifest/Encina.Caching.json, Encina.Messaging.json.
```

</details>

### Phase 5: Documentation and finalization (pull request 4)

<details>
<summary><strong>Tasks</strong></summary>

1. XML documentation on all new public APIs (in PR 1 and PR 2), with the staleness bound and call order.
2. PR 4 holds exactly these 3 files: `docs/messaging/routing-slips.md` (the guide #590 creates; re-verify its name: what is cached, the staleness bound, the per-process limit, the payload stance), `src/Encina.Caching/README.md`, `docs/INVENTORY.md`. It carries `Fixes #701`.
3. Changelog fragment and PublicAPI lines travel with their PRs; `ROADMAP.md` and release notes unaffected; no ADR (the pattern is #695/#696).
4. `dotnet build --configuration Release` (0 warnings), `dotnet test` per flag, `dotnet run --file .github/scripts/coverage-report.cs -- --check-justifications`.

</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```
CONTEXT: #701 is implemented.
TASK: Add the guide section, README and INVENTORY entries; run the build, tests and coverage checks.
KEY RULES: Say what is cached (status view) and not (store reads, stuck and expired queries); never type coverage figures.
REFERENCE FILES: docs/messaging/sagas.md, changelog.d/README.md.
```

</details>

## Research

### Relevant Standards & Specifications
| Standard | Relevance |
|----------|-----------|
| AGENTS.md section 3 | Provider coherence, errors not swallowed, `TimeProvider`, fail-closed, `ForLogging()`, DI test |
| AGENTS.md section 5 | Caching (8) and Database (10) categories |
| ADR-054 D4, D6 | Telemetry tags |
| ADR-062 | `store_cache.failed` is `Internal` (R4), shared with #695 |
| EIP Routing Slip, cache-aside | The pattern and the caching strategy |

### Existing Encina Infrastructure to Leverage
| Component | Location | Usage in This Feature |
|-----------|----------|----------------------|
| `IRoutingSlipStore`, `IRoutingSlipState`, `RoutingSlipStatus` | `src/Encina.Messaging/RoutingSlip` | Decorated abstraction and status values |
| `ICacheProvider`, `CachingOptions` | `src/Encina.Caching` | Cache and `ThrowOnCacheErrors` |
| `IRequestContextAccessor` | `src/Encina/Core/RequestContextAccessor.cs` | Ambient tenant |
| `StoreCache*`, `StoreCachingRegistration` | #695 (not on `main`) | Shared foundation |
| Sibling decorators | #696 and #699 plans | Same shape |

### Event ID Allocation
| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Caching` (`CachingStores`, #695) | 350-389 | Reuses 350-353; no id added |

### Estimated File Count
| Category | New | Modified | Notes |
|----------|-----|----------|-------|
| Production code | 6 | 2 | Port, default, reader, decorator, entry, options; registration files |
| Tests | 19 | 1 | PR 1 3, PR 2 4, PR 3 12; guard tests modified |
| Documentation | 0 | 3 | Guide, README, INVENTORY |
| Configuration | 1 | 4 | Fragment; two PublicAPI, two manifests (each touched twice) |
| **Total** | **26** | **10** | 4 pull requests: 8, 13, 14 and 3 files |

## Combined AI Agent Prompts

<details>
<summary><strong>Complete Implementation Prompt - All Phases</strong></summary>

```
PROJECT CONTEXT: Encina, .NET 10 / C# 14, pre-1.0. #701 caches routing slip state lookups. #590 (stores, Either contract, tenant columns) and #695 (store-caching foundation) must be merged first; re-verify names and file lists.
IMPLEMENTATION OVERVIEW: PR 1 status-reader port (Messaging); PR 2 caching reader, evicting decorator, entry, options, AddEncinaRoutingSlipCaching (Caching); PR 3 scenario over 10 database providers plus Redis; PR 4 docs.
KEY PATTERNS: Copy-on-read; short TTL for running, long TTL for Completed/Compensated, capped by TimeoutAtUtc; null and Left never cached; tenant-qualified key with row/ambient match; evict after Right; never fail a committed write; no new EventIds; ForLogging().
REFERENCE FILES: src/Encina.Messaging/RoutingSlip, src/Encina.Caching, the plans of #590, #695, #696 and #699.
```

</details>

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ✅ Include | The feature, through `ICacheProvider` only |
| 2 | OpenTelemetry | ✅ Include | Shared counters; no ids or state in tags |
| 3 | Structured Logging | ✅ Include | Shared ids 350-353; no new ids |
| 4 | Health Checks | ❌ N/A | Optional cache that falls through; stores bring their checks (#590) |
| 5 | Validation | ✅ Include | Options setters reject non-positive values |
| 6 | Resilience | ✅ Include | A cache outage never fails a slip step (Design Choices 6 and 7) |
| 7 | Distributed Locks | ❌ N/A | No cached value is written back by a caller |
| 8 | Transactions | ✅ Include | Entries come only from reads; eviction after writes; bounded staleness, not atomicity |
| 9 | Idempotency | ❌ N/A | Status reads are idempotent |
| 10 | Multi-Tenancy | ✅ Include | Tenant-qualified key, cached only on a tenant match (Design Choice 5) |
| 11 | Module Isolation | ✅ Include | Module segment when #590 names a source (Design Choice 5) |
| 12 | Audit Trail | ❌ N/A | A status read is not an audit event |

**Deferred items:** #5056 (linked to #2407): erasure or exclusion of cached routing slip state holding personal data (Design Choice 8), the same gap as the saga and choreography caches.

## Prerequisites & Dependencies

| Prerequisite | Status | Notes |
|--------------|--------|-------|
| #590 persistent stores (interface, tenant and module columns, runner, `FakeRoutingSlipStore`, instrumented decorator) | ⏭️ Open | Blocks every pull request |
| #695 PR 1 and PR 2 (store-caching foundation) | ⏭️ Open | Blocks pull request 2 |
| #762 (`TenantId`, `ModuleId` on the state) | ⏭️ Open | Re-verify which plan adds the members |
| #591 (Marten store) | ⏭️ Open, not blocking | Works through the same interface |
| #696 and #699 | ⏭️ Sibling plans | Same pattern; shared Dilemma answers |
| Maintainer answers to Design Choices 1, 4, 5, 6, 7 and 8 | Pending | Asked when work starts |

## Next Steps

1. Link this plan from #701; keep #701 out of the work queue until #590 and #695 are merged.
2. Ask the Dilemmas together with those of #695, #696 and #699, record answers under `## Maintainer Decisions`, then brief PR 1 to PR 4 after re-verifying names and counts.
3. If the maintainer answers C to Design Choice 1, close #701 with the evidence of the Summary.
