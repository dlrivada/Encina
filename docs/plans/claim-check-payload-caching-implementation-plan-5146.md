# Implementation Plan: Claim Check Payload Caching — Opt-In, Tenant-Scoped Decorator over `ICacheProvider`

> **Issue**: [#5146](https://github.com/dlrivada/Encina/issues/5146) (`[FEATURE] Claim check: opt-in, tenant-scoped caching of retrieved payloads`)
> **Type**: Feature
> **Complexity**: Medium (one decorator plus a resolution seam it shares with #5147; 4 pull requests)
> **Estimated Scope**: ~600 lines of production code, ~1,700 lines of tests
> **Related plans**: #599 (contract, service), #122 (keyed stores, cleanup, tenant mismatch), #600 (cloud stores), #601 (database stores), #5147 (audit, the other decorator)

---

## Summary

`AddEncinaClaimCheckCaching()` wraps every claim check store so that a payload retrieved again is served from `ICacheProvider` instead of the store. The feature is off unless registered, bounded by payload size, tenant-scoped, evicted on delete, and fails open to the store when the cache itself fails (recommended, pending the maintainer). The cached bytes are exactly what the store holds, so encrypted (`ENC:v1:`) or compressed (#122) content stays so.

- **Affected packages**: `Encina.Messaging` (the resolution seam, two constructor-free call-site changes), `Encina.Caching` (decorator, options, registration; recommended, pending the maintainer, choice 6).
- **Provider category**: Caching (8). The decorator uses `ICacheProvider` only, so it has no provider-specific code. No database provider is involved.
- **Out of scope**: audit of accesses (#5147), stores, the claim check contract itself.

### Boundary: what this plan does not own

| Piece | Owner | This plan |
|-------|-------|-----------|
| `IClaimCheckStore`, `ClaimCheckReference`, `ClaimCheckErrors`, claim id and tenant segment, `ClaimCheckService`, `ClaimCheckOptions` | #599 | consumes them |
| `IExpiringClaimCheckStore`, `ClaimCheckCleanupProcessor`, keyed stores, `claimcheck.tenant_mismatch`, `ResilientClaimCheckStore` | #122 | keeps the expiring capability through the decorator; reuses the mismatch code |
| Cloud blob stores | #600 | decorated like any store |
| Database stores and their per-key expiring forwarder | #601 | decorated like any store; the forwarder must resolve through the seam |
| `IClaimCheckStoreDecorator` and `IClaimCheckStoreResolver` (the composition seam) | **this plan** | #5147 consumes it; if #5147 is implemented first, its first pull request brings the seam from Phase 1 here |

### Composition order (binding on this plan and on #5147)

Outermost to innermost:

```text
ClaimCheckService (offload, resolve, compression of #122, envelope)
  -> audit decorator (#5147)           order 100: every call, cache hits included, is recorded
    -> cache decorator (this plan)     order 200
      -> ResilientClaimCheckStore (#122, Redis only, built into the store registration)
        -> backend store (in-memory, Redis, storage adapter, cloud, database)
```

A cache hit never skips the audit because the audit sits outside the cache. A cache hit never consumes a retry because the resilience decorator sits inside. Compression and encryption happen above the store, so the cache holds the stored bytes. The order comes from an `Order` number on each decorator, never from the registration order.

### What the code does today (`origin/main` at `d4756d757`)

- No `ClaimCheck` type exists in `src/`; #599 and #122 are planned, not implemented.
- `ICacheProvider` (`src/Encina.Caching/Abstractions/ICacheProvider.cs`) has `GetAsync<T>`, `SetAsync<T>`, `RemoveAsync` and throws on a backend failure (`RedisCacheProvider` calls Redis with no catch).
- `Encina.Caching` already references `Encina.Messaging` (`src/Encina.Caching/Encina.Caching.csproj`), so a reference from `Encina.Messaging` to `Encina.Caching` is a project cycle. The issue's choice 6 option A cannot build.
- `MemoryCacheProvider` and the local level of `HybridCacheProvider` are per process: a removal on one instance does not remove the entry of another.
- `IClaimCheckStore.RetrieveAsync` (planned by #599) returns bytes only; the expiry of a payload is known only from the `ClaimCheckReference` returned by `StoreAsync`.

---

## Design Choices

Choices 1 to 6 are the choices of the issue and keep its numbers. Choices 7 to 11 were found while planning.

<details>
<summary><strong>1. Default — off until registered</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Registered explicitly with `AddEncinaClaimCheckCaching`** | Pay for what you use | One more call |
| **B) Cache whenever an `ICacheProvider` is registered** | No extra call | An application that caches queries silently starts caching payloads that may hold personal data |

### Chosen Option: **A — explicit registration**

### Rationale

**Class:** Settled. **Settled by:** AGENTS.md §1 (every feature opt-in, pay-for-what-you-use) and §3 (messaging patterns are optional and disabled by default).

</details>

<details>
<summary><strong>2. What is cached — the bytes as the store holds them</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The stored bytes; the decorator sits at store level** | Encrypted or compressed content stays so in the cache | A hit is still decompressed by the service |
| **B) The resolved content above `ClaimCheckService`** | A hit skips decompression | Plain content lands in the cache even when the store holds it encrypted or compressed |

### Chosen Option: **A — stored bytes**

### Rationale

**Class:** Trivial. **Settled by:** #5146 "Alternatives Considered" 2 and the store-level seam of #599 (the store works on bytes).

</details>

<details>
<summary><strong>3. Cache failure — fall back to the store, or return <code>Left</code></strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Fall back to the store, log by code, count `encina.claimcheck.cache_failures`** | A cache outage does not stop message delivery | A silent increase of store load until someone reads the metric |
| **B) Return `Left(claimcheck.cache_unavailable)`** | The outage is visible at once; the store is never hit by surprise load | The cache becomes a hard dependency of delivery |

### Chosen Option: **A — fall back** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. A wins when availability matters. B wins when the store cannot take the load. A read or write failure of the cache is not a swallowed error: it is logged and counted, and the store answers. A failed **removal** is different (choice 9). `OperationCanceledException` always propagates.

</details>

<details>
<summary><strong>4. Entry lifetime — a fixed option capped by the payload expiry, or the expiry only</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `EntryLifetime` (default 5 minutes), capped by the payload expiry when known** | Works for payloads that never expire, the #599 default | One more option |
| **B) The payload expiry only** | No option | Entries of non-expiring payloads take the provider default lifetime, which the decorator does not control |

### Chosen Option: **A — fixed lifetime capped by expiry** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. A wins with payloads that never expire. B wins when every payload has a short time to live. The decorator always passes an explicit lifetime to `SetAsync`, because `null` means the provider's default.

</details>

<details>
<summary><strong>5. Maximum cached payload size</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Default 1 MiB (`MaxCachedPayloadBytes`)** | Safe for shared distributed caches | A guess for applications with larger hot payloads |
| **B) No default; the application must set it** | A conscious choice for uneven sizes | Start-up fails until set |

### Chosen Option: **A — 1 MiB** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. A wins with shared distributed caches. B wins when payload sizes are very uneven. The limit applies to the payload bytes; a JSON-serialising provider (Redis) stores them as Base64, about a third larger. A larger payload is returned and not cached.

</details>

<details>
<summary><strong>6. Package of the decorator</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A reference from `Encina.Messaging` to `Encina.Caching`** (the issue's A) | Decorator next to the contract | **Cannot build**: `Encina.Caching` already references `Encina.Messaging` |
| **B) A satellite `Encina.ClaimCheck.Caching`** (the issue's B) | `Encina.Caching` carries no claim check types; versioned on its own | One more package, README, manifest and PublicAPI set |
| **C) A `ClaimCheck/` folder of `Encina.Caching`** | No new package or reference; every application with a cache provider already references `Encina.Caching` | `Encina.Caching` gains claim check types that an application without claim check never uses |

### Chosen Option: **C — folder of `Encina.Caching`** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. C wins on package count and follows the existing dependency direction. B wins if `Encina.Caching` must stay free of feature-specific decorators. A is listed because the issue names it; the project graph rules it out. If B is chosen, the file list of Phase 2 and 3 moves to the new project and gains a csproj, a `Encina.slnx` entry, two PublicAPI files and a manifest.

</details>

<details>
<summary><strong>7. How a cache hit learns that the payload is gone (deleted or expired)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Evict on delete plus a tombstone key, trust the cache on hit** | A hit makes no store call | Per-process caches (`Memory`, the local level of `Hybrid`) on other instances keep serving a deleted payload until the lifetime ends; lifecycle rules and native expiry are invisible |
| **B) Call the inner `ExistsAsync` on every hit** | Correct on all 8 providers and for every way a payload disappears (another instance, the sweeper, a lifecycle rule) | One store round trip per hit; only the transfer of the payload is saved |
| **C) Publish removals over `IPubSubProvider`** | No store call, cross-instance | A pub/sub message can be lost; lifecycle rules still invisible; another dependency |

### Chosen Option: **B — verify with `ExistsAsync` on each hit** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. B wins when the issue's acceptance criterion "a deleted or expired payload is not served from the cache" must hold on every provider. A wins when the cache is a shared distributed one only and round trips matter most. A `Left` from `ExistsAsync` is returned (the store is the authority); `false` calls the inner `RetrieveAsync`, which returns `claimcheck.not_found`, and the entry is evicted.

</details>

<details>
<summary><strong>8. How the decorator learns the payload expiry (to cap the entry lifetime)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Expiry marker: `StoreAsync` writes a small cache entry `{key}:x` holding `ExpiresAtUtc`; a read miss caches only when the marker exists** | No contract change; unknown expiry means no caching | A lost marker (eviction, restart) means that payload is not cached; payloads stored before registration are not cached |
| **B) Optional store capability `IClaimCheckExpirySource`** | Exact for every payload | A new interface on every store (in-memory, Redis, storage adapter, cloud, 10 database) |
| **C) No expiry knowledge; cap only by `EntryLifetime`** | Simplest | Bytes of an expired payload can stay in the cache up to `EntryLifetime` (never served under choice 7 B), against "never outliving the payload's expiry" |

### Chosen Option: **A — expiry marker** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. A wins when no store may change. B wins when every payload, including old ones, must be cacheable. C wins when a few minutes of retention after expiry is acceptable. Under A the marker lives until the payload expiry, or `ExpiryMarkerLifetime` (default 30 days) for a non-expiring payload, and the entry lifetime is `min(EntryLifetime, ExpiresAtUtc - now)`; a non-positive value means no caching.

</details>

<details>
<summary><strong>9. Delete when the eviction fails</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Delete from the store, then evict; a failed eviction returns `Left(claimcheck.cache_invalidation_failed)`** | The data leaves the store first; `DeleteAsync` is idempotent, so a retry evicts again | A caller sees a failure although the payload is gone |
| **B) Evict first; on failure return `Left` without deleting** | Never leaves a cached copy of a deleted payload | A cache outage keeps payloads in the store, including personal data due for deletion |

### Chosen Option: **A — delete, then evict, failure visible** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. A wins when removal of the data from the durable store comes first. B wins when no cached copy may ever outlive a successful or attempted delete. In both the failure is visible, never discarded (the defect of #4953). With choice 7 B a surviving entry is not served; it is only retained until its lifetime ends.

</details>

<details>
<summary><strong>10. Composition mechanism — a resolver seam or rewritten DI descriptors</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `IClaimCheckStoreDecorator` (with `Order`) applied by `IClaimCheckStoreResolver`, which `ClaimCheckService` and the cleanup path use** | Independent of the order of registration; deterministic composition of cache and audit; works for stores registered later | Code that injects the keyed `IClaimCheckStore` directly gets the undecorated store |
| **B) `AddEncinaClaimCheckCaching` rewrites the keyed descriptors** | Covers direct injection | A store registered afterwards is silently undecorated, so audit fails open and registration order decides behaviour |

### Chosen Option: **A — resolver seam** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. A wins when every Encina path must be covered in any registration order (AGENTS.md §3, registration completeness). B wins when the application calls the store itself and registers stores first. Under A the XML doc and the guide say that a direct injection bypasses caching and audit, and name `IClaimCheckStoreResolver` as the way in.

</details>

<details>
<summary><strong>11. Tenant of a cache lookup on background paths</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Refuse a mismatch when an ambient tenant resolves; with none (processor), use the tenant of the claim id** | The outbox processor benefits from the cache; same rule as #122 choice 11 | The id comes from message data on background paths |
| **B) Cache only when an ambient tenant resolves** | Strictest reading of "missing context denies" | Background replays, the main repeated readers, never hit the cache |

### Chosen Option: **A — id tenant on background paths** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. A wins when processors are the main repeated readers. B wins when no lookup may rest on message data. In both, under tenancy an id without a tenant segment is `Left(claimcheck.tenant_required)` and an ambient tenant that differs from the id's tenant is `Left(claimcheck.tenant_mismatch)`, refused before the cache and the store are touched.

</details>

---

## Implementation Phases

Phases 2 to 9 are delivered through pull requests 1 to 4 below, plus 1b when needed. Every pull request builds and passes alone, stays within 15 files and 1,500 changed lines, and carries its own tests and manifest targets. Pull request 1b exists only when a #600 or #601 expiring registration merged before pull request 1 (Phase 1 task 7); it lists the files of both, and only those that merged are touched.

New types: `IClaimCheckStore`, `ClaimCheckReference`, `ClaimCheckErrors`, `ClaimCheckOptions`, `IClaimCheckService`, `ClaimCheckService`, `IExpiringClaimCheckStore`, `ClaimCheckCleanupProcessor`, `ResilientClaimCheckStore`, `InMemoryClaimCheckStore`, `ClaimCheckStoreContract`, `IClaimCheckStoreDecorator`, `IClaimCheckStoreResolver`, `ClaimCheckStoreResolver`, `ClaimCheckTenantSegment`, `ClaimCheckCacheOptions`, `ClaimCheckCacheKey`, `ClaimCheckCacheErrors`, `ClaimCheckCacheLog`, `ClaimCheckCacheMetrics`, `ClaimCheckCacheStore`, `ExpiringClaimCheckCacheStore`, `ClaimCheckCacheDecorator`, `ClaimCheckCachingServiceCollectionExtensions`, `ClaimCheckCacheStartupCheck`, `CachedClaimCheckPayload`

New files: `src/Encina.Caching/ClaimCheck/ClaimCheckCacheDecorator.cs`, `src/Encina.Caching/ClaimCheck/ClaimCheckCacheErrors.cs`, `src/Encina.Caching/ClaimCheck/ClaimCheckCacheKey.cs`, `src/Encina.Caching/ClaimCheck/ClaimCheckCacheLog.cs`, `src/Encina.Caching/ClaimCheck/ClaimCheckCacheMetrics.cs`, `src/Encina.Caching/ClaimCheck/ClaimCheckCacheOptions.cs`, `src/Encina.Caching/ClaimCheck/ClaimCheckCacheStartupCheck.cs`, `src/Encina.Caching/ClaimCheck/ClaimCheckCacheStore.cs`, `src/Encina.Caching/ClaimCheck/ClaimCheckCachingServiceCollectionExtensions.cs`, `src/Encina.Caching/ClaimCheck/ExpiringClaimCheckCacheStore.cs`, `src/Encina.ClaimCheck.AzureBlob/ServiceCollectionExtensions.cs`, `src/Encina.ClaimCheck.S3/ServiceCollectionExtensions.cs`, `src/Encina.Messaging/ClaimCheck/ClaimCheckCleanupProcessor.cs`, `src/Encina.Messaging/ClaimCheck/ClaimCheckService.cs`, `src/Encina.Messaging/ClaimCheck/ClaimCheckStoreRegistration.cs`, `src/Encina.Messaging/ClaimCheck/ClaimCheckStoreResolver.cs`, `src/Encina.Messaging/ClaimCheck/ClaimCheckTenantSegment.cs`, `src/Encina.Messaging/ClaimCheck/IClaimCheckStoreDecorator.cs`, `src/Encina.Messaging/ClaimCheck/IClaimCheckStoreResolver.cs`

| PR | Content | Files | Lines |
|----|---------|-------|-------|
| 1 | Seam in `Encina.Messaging` | `src/Encina.Messaging/ClaimCheck/IClaimCheckStoreDecorator.cs`, `src/Encina.Messaging/ClaimCheck/IClaimCheckStoreResolver.cs`, `src/Encina.Messaging/ClaimCheck/ClaimCheckStoreResolver.cs`, `src/Encina.Messaging/ClaimCheck/ClaimCheckTenantSegment.cs`, `src/Encina.Messaging/ClaimCheck/ClaimCheckService.cs`, `src/Encina.Messaging/ClaimCheck/ClaimCheckCleanupProcessor.cs`, `src/Encina.Messaging/MessagingServiceCollectionExtensions.cs`, `src/Encina.Messaging/PublicAPI.Unshipped.txt`, `tests/Encina.UnitTests/Messaging/ClaimCheck/ClaimCheckStoreResolverTests.cs`, `tests/Encina.UnitTests/Messaging/ClaimCheck/ClaimCheckTenantSegmentTests.cs`, `tests/Encina.GuardTests/Messaging/ClaimCheck/ClaimCheckStoreResolverGuardTests.cs`, `tests/Encina.UnitTests/Messaging/ClaimCheck/ClaimCheckServiceTests.cs`, `tests/Encina.UnitTests/Messaging/ClaimCheck/ClaimCheckCleanupProcessorTests.cs`, `.github/coverage-manifest/Encina.Messaging.json` | 800 |
| 1b | Forward merged expiring registrations through the resolver | `src/Encina.ClaimCheck.AzureBlob/ServiceCollectionExtensions.cs`, `src/Encina.ClaimCheck.S3/ServiceCollectionExtensions.cs`, `tests/Encina.UnitTests/ClaimCheck/AzureBlob/ClaimCheckAzureBlobRegistrationTests.cs`, `tests/Encina.UnitTests/ClaimCheck/S3/ClaimCheckS3RegistrationTests.cs`, `.github/coverage-manifest/Encina.ClaimCheck.AzureBlob.json`, `.github/coverage-manifest/Encina.ClaimCheck.S3.json`, `src/Encina.Messaging/ClaimCheck/ClaimCheckStoreRegistration.cs`, `tests/Encina.UnitTests/Messaging/ClaimCheck/ClaimCheckStoreRegistrationTests.cs`, `.github/coverage-manifest/Encina.Messaging.json` | 300 |
| 2 | Options, key, errors, diagnostics | `src/Encina.Caching/ClaimCheck/ClaimCheckCacheOptions.cs`, `src/Encina.Caching/ClaimCheck/ClaimCheckCacheKey.cs`, `src/Encina.Caching/ClaimCheck/ClaimCheckCacheErrors.cs`, `src/Encina.Caching/ClaimCheck/ClaimCheckCacheLog.cs`, `src/Encina.Caching/ClaimCheck/ClaimCheckCacheMetrics.cs`, `src/Encina/Diagnostics/EventIdRanges.cs`, `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs`, `src/Encina/PublicAPI.Unshipped.txt`, `docs/engineering/eventid-block-registry.md`, `src/Encina.Caching/PublicAPI.Unshipped.txt`, `src/Encina.Caching/Encina.Caching.csproj`, `tests/Encina.UnitTests/Caching/ClaimCheck/ClaimCheckCacheKeyTests.cs`, `tests/Encina.GuardTests/Caching/ClaimCheck/ClaimCheckCacheKeyGuardTests.cs`, `.github/coverage-manifest/Encina.Caching.json`, `.github/coverage-manifest/Encina.json` | 750 |
| 3 | Decorator and registration | `src/Encina.Caching/ClaimCheck/ClaimCheckCacheStore.cs`, `src/Encina.Caching/ClaimCheck/ExpiringClaimCheckCacheStore.cs`, `src/Encina.Caching/ClaimCheck/ClaimCheckCacheDecorator.cs`, `src/Encina.Caching/ClaimCheck/ClaimCheckCachingServiceCollectionExtensions.cs`, `src/Encina.Caching/ClaimCheck/ClaimCheckCacheStartupCheck.cs`, `src/Encina.Caching/PublicAPI.Unshipped.txt`, `tests/Encina.UnitTests/Caching/ClaimCheck/ClaimCheckCacheStoreTests.cs`, `tests/Encina.UnitTests/Caching/ClaimCheck/ClaimCheckCachingRegistrationTests.cs`, `tests/Encina.GuardTests/Caching/ClaimCheck/ClaimCheckCachingGuardTests.cs`, `tests/Encina.ContractTests/Caching/ClaimCheck/ClaimCheckCacheStoreContractTests.cs`, `tests/Encina.PropertyTests/Caching/ClaimCheck/ClaimCheckCacheKeyProperties.cs`, `.github/coverage-manifest/Encina.Caching.json`, `changelog.d/5146-claim-check-caching.added.md` | 1450 |
| 4 | Integration and documentation | `tests/Encina.IntegrationTests/Caching/ClaimCheck/ClaimCheckCacheStoreRedisTests.cs`, `tests/Encina.LoadTests/Caching/ClaimCheckCaching.md`, `tests/Encina.BenchmarkTests/Caching/ClaimCheckCaching.md`, `src/Encina.Caching/README.md`, `docs/features/claim-check.md`, `docs/INVENTORY.md` | 450 |

Depends on, in order: #599 pull requests 1 to 5, then #122's cleanup processor and `claimcheck.tenant_mismatch` pull requests. #600 and #601 may land before or after.

### Phase 1: Resolution seam

> **Goal**: One place composes the decorators of a claim check store.

<details>
<summary><strong>Tasks</strong></summary>

1. `IClaimCheckStoreDecorator` (public, `Encina.Messaging.ClaimCheck`): `int Order { get; }`; `IClaimCheckStore Decorate(string storeKey, IClaimCheckStore inner)`.
2. `IClaimCheckStoreResolver`: `IClaimCheckStore? Resolve(string storeKey)`.
3. `ClaimCheckStoreResolver` (internal sealed, singleton): gets the keyed store, applies the registered decorators from highest `Order` to lowest (so the lowest ends outermost), caches the composed instance per key. When the inner store is `IExpiringClaimCheckStore` and a decorator returns one that is not, it throws `InvalidOperationException` naming the decorator (a purge must never stop silently).
4. `ClaimCheckService` resolves through `IClaimCheckStoreResolver` instead of `GetKeyedService<IClaimCheckStore>`; the health probe stays on the raw store (a probe is neither cached nor audited). Purges go through the seam in whichever shape `ClaimCheckCleanupProcessor` has when this pull request opens (task 7).
5. Public `AddEncinaClaimCheckStoreResolver(this IServiceCollection)` (in `MessagingServiceCollectionExtensions.cs`) registers the resolver with `TryAddSingleton`; `RegisterClaimCheck` calls it, and so does every registration that needs the resolver, so none depends on `RegisterClaimCheck` (the #601 rule).
6. `ClaimCheckTenantSegment` (public static, `Encina.Messaging.ClaimCheck`): `bool TryRead(string claimId, out string segment, out string tenantId)` for the format of #599 choice 10 (URL-safe Base64 of the tenant id, then `.`); no segment or a malformed one is `false`. `Encina.Caching` and `Encina.Security.Audit` (#5147) use it, and `ClaimCheckService` uses it for the #122 tenant check. If #599 choice 10 or 11 is answered differently, the helper follows the answer.
7. Purge rule for both processor shapes. Single-store shape (#122: the processor takes the keyed store): it resolves the store with `IClaimCheckStoreResolver`. Enumerable shape (#601 D1 B: the processor takes `IEnumerable<IExpiringClaimCheckStore>`): every per-key expiring registration, including the one #600 registers, is a forwarder that resolves its keyed store through `IClaimCheckStoreResolver` at purge time and calls `AddEncinaClaimCheckStoreResolver`; a store is never registered as `IExpiringClaimCheckStore` directly. A registration merged before this pull request is changed in pull request 1b, before pull request 3; one that merges later follows the rule itself. Without it, purges bypass every decorator and #5147 records nothing for them.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```
CONTEXT: Encina issue #5146, pull request 1. #599 added src/Encina.Messaging/ClaimCheck/ (IClaimCheckStore keyed, default key
"default", ClaimCheckService); #122 added IExpiringClaimCheckStore and ClaimCheckCleanupProcessor.
TASK: Add IClaimCheckStoreDecorator, IClaimCheckStoreResolver and ClaimCheckStoreResolver as in Phase 1 of
docs/plans/claim-check-payload-caching-implementation-plan-5146.md and route the service and the cleanup processor through it.
KEY RULES: decorators ordered by Order, never by registration order; unknown key returns null; no decorator registered means the
raw store instance; an expiring store stays expiring; TryAdd registration through AddEncinaClaimCheckStoreResolver; purges go
through the resolver in either processor shape (task 7); add ClaimCheckTenantSegment; DI test with ValidateOnBuild and
ValidateScopes.
REFERENCE FILES: src/Encina.Messaging/ClaimCheck/, src/Encina.Messaging/MessagingServiceCollectionExtensions.cs.
```

</details>

### Phase 2: Options, key, errors and diagnostics

> **Goal**: Everything the decorator needs, without the decorator.

<details>
<summary><strong>Tasks</strong></summary>

All new files under `src/Encina.Caching/ClaimCheck/` (namespace `Encina.Caching.ClaimCheck`, choice 6 C).

1. `ClaimCheckCacheOptions`: `int MaxCachedPayloadBytes` (1 MiB), `TimeSpan EntryLifetime` (5 minutes), `TimeSpan ExpiryMarkerLifetime` (30 days); internal `Validate()` rejects values that are not positive.
2. `ClaimCheckCacheKey` (internal static): `encina:claimcheck:cache:{base64url(storeKey)}:{tenant}:{claimId}`, where `tenant` is `t.{segment}` (the tenant segment of the id, read with `ClaimCheckTenantSegment`, which also gives the tenant id the gate compares) or the reserved `default` when the id has no segment. `t.` and `default` cannot collide, the Base64 alphabet has no `:`, and the claim id comes last, so no two store key, tenant and id triples map to one key. An id that contains `:` is not cacheable (the decorator passes through). The key holds no personal data: an opaque tenant id (Base64, not anonymised) and a generated id.
3. `ClaimCheckCacheErrors`: `claimcheck.cache_invalidation_failed` and `claimcheck.cache_unavailable` (only under choice 3 B), both `ErrorCategory.Internal` (ADR-062 R4: store and provider failures). `claimcheck.tenant_required` and `claimcheck.tenant_mismatch` come from #599 and #122.
4. EventIds: register `CachingClaimCheck = (30700, 30749)` first (Caching area, current block 30000-30999, first slot free of the registry and of `docs/plans` claims, which reach 30699), add it to the `Encina.Caching` entry of `AssemblyRanges`, add the registry row. `ClaimCheckCacheLog` uses 30700-30703 packed: read failed, write failed, eviction failed, verification failed.
5. `ClaimCheckCacheMetrics`: `Meter("Encina.ClaimCheck.Caching")` with `encina.claimcheck.cache_hits`, `cache_misses` and `cache_failures` (tags: `operation`, `store_key`, and `encina.tenant_id` when multi-tenancy is on, ADR-054 D4). The span attribute `claimcheck.cache_hit` is set on `Activity.Current` (the `encina.claimcheck.retrieve` span of #599).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```
CONTEXT: Encina issue #5146, pull request 2. The seam of pull request 1 is merged.
TASK: Add ClaimCheckCacheOptions, ClaimCheckCacheKey, ClaimCheckCacheErrors, ClaimCheckCacheLog and ClaimCheckCacheMetrics
in src/Encina.Caching/ClaimCheck/ as Phase 2 of the plan says, with the EventId range 30700-30749.
KEY RULES: register the range in EventIdRanges.cs before any [LoggerMessage] (ADR-021); search docs/plans on origin/main and the
open origin/docs/plan-* branches for 307 ids first and stop if taken; keys never carry payload text; errors carry ADR-062
categories; no EncinaError.Message in logs.
REFERENCE FILES: src/Encina/Diagnostics/EventIdRanges.cs, docs/engineering/eventid-block-registry.md,
tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs.
```

</details>

### Phase 3: Decorator, registration and start-up check

> **Goal**: Caching works, is opt-in and fails at start-up when a dependency is missing.

<details>
<summary><strong>Tasks</strong></summary>

1. `ClaimCheckCacheStore : IClaimCheckStore` (internal sealed): constructor `(IClaimCheckStore inner, string storeKey, ICacheProvider cache, IOptions<ClaimCheckCacheOptions>, TimeProvider, IRequestContextAccessor, ILogger, MultiTenancyMarker?)`. Cached value `CachedClaimCheckPayload(byte[] Content)`; a hit returns a copy.
   - `StoreAsync` (bytes and stream): inner first; on `Right(reference)` write the expiry marker (choice 8); never caches the payload.
   - `RetrieveAsync`: tenant gate (choice 11); read the entry; hit: `ExistsAsync` on the inner (choice 7), then the copy; miss: inner `RetrieveAsync`, then cache it when within the size limit and the marker exists.
   - `RetrieveStreamAsync` and `ExistsAsync`: tenant gate, then pass through (a stream is never buffered into the cache).
   - `DeleteAsync`: tenant gate, inner delete, then remove entry and marker (choice 9).
2. `ExpiringClaimCheckCacheStore` adds `IExpiringClaimCheckStore` and forwards `PurgeExpiredAsync`. Purged entries are not enumerable; choice 7 B keeps them from being served and the lifetime cap removes them.
3. `ClaimCheckCacheDecorator : IClaimCheckStoreDecorator` with `Order = 200`, choosing the expiring class when the inner is expiring.
4. `AddEncinaClaimCheckCaching(Action<ClaimCheckCacheOptions>?)`: options, `Validate`, `TryAddSingleton(TimeProvider.System)`, `TryAddEnumerable` of the decorator, `ClaimCheckCacheStartupCheck` (fails start-up when no `ICacheProvider` is registered, naming the fix).
5. Tests: see Phase 8.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```
CONTEXT: Encina issue #5146, pull request 3; pull requests 1 and 2 are merged.
TASK: Implement ClaimCheckCacheStore, its expiring variant, ClaimCheckCacheDecorator (Order 200), the registration extension
and the start-up check of Phase 3, with unit, guard, DI and contract tests.
KEY RULES: opt-in; Either results; cache failures fall back and are logged and counted; a failed removal is
Left(claimcheck.cache_invalidation_failed); tenant gate before cache and store; OperationCanceledException propagates;
TimeProvider only; always an explicit cache lifetime.
REFERENCE FILES: src/Encina.Caching/Abstractions/ICacheProvider.cs, src/Encina.Messaging/ClaimCheck/, src/Encina.Messaging/DeadLetter/DeadLetterManager.cs.
```

</details>

### Phase 6: Cross-cutting integration

> **Goal**: The functions marked included in the matrix.

<details>
<summary><strong>Tasks</strong></summary>

Delivered inside pull requests 2 and 3: validation (options and start-up check), multi-tenancy (tenant gate and key), OpenTelemetry and logging (Phase 7). No other integration.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 6</strong></summary>

```
CONTEXT: Encina issue #5146. The matrix marks OpenTelemetry, logging, validation and multi-tenancy as included.
TASK: Verify each is implemented and tested in pull requests 2 and 3; add nothing else.
KEY RULES: tenant gate fails closed; no second health check (the cache provider owns its own).
REFERENCE FILES: docs/plans/claim-check-payload-caching-implementation-plan-5146.md.
```

</details>

### Phase 7: Observability

> **Goal**: Hits, misses and failures are visible.

<details>
<summary><strong>Tasks</strong></summary>

The meter, span attribute and EventIds 30700-30703 of Phase 2, wired in Phase 3; tests assert the counters with a `MeterListener` and that no payload reaches a log or a tag.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 7</strong></summary>

```
CONTEXT: Encina issue #5146. Diagnostics were created in pull request 2.
TASK: Emit them from the decorator and test them.
KEY RULES: bounded tags only; codes and exception types through ForLogging(); never payload or message text.
REFERENCE FILES: src/Encina.Caching/ClaimCheck/ClaimCheckCacheMetrics.cs.
```

</details>

### Phase 8: Testing

> **Goal**: Each flag reaches its own target; tests execute real code.

<details>
<summary><strong>Tasks</strong></summary>

| File | unit | guard | contract | property | integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `ClaimCheckStoreResolver.cs` | 90 | 30 | 0 | 0 | 0 | every branch reachable with substitutes; guard tests reach only the argument checks |
| `ClaimCheckTenantSegment.cs` | 95 | 30 | 0 | 0 | 0 | pure parsing; guard tests reach only the null and blank id checks |
| `ClaimCheckCacheOptions.cs`, `ClaimCheckCacheErrors.cs` | 90 | 0 | 0 | 0 | 0 | no public method or constructor takes an argument, so guard tests have no check to reach |
| `ClaimCheckCacheKey.cs` | 90 | 30 | 0 | 90 | 0 | pure function; property tests prove injectivity; guard tests reach only the argument checks |
| `ClaimCheckCacheStore.cs` | 90 | 25 | 70 | 0 | 50 | contract base drives the public methods; Redis test covers the hit and eviction path; guard tests reach constructor and method argument checks |
| `ExpiringClaimCheckCacheStore.cs` | 90 | 40 | 70 | 0 | 50 | a small class: the constructor checks are a large part of it |
| `ClaimCheckCacheDecorator.cs`, `ClaimCheckCachingServiceCollectionExtensions.cs`, `ClaimCheckCacheStartupCheck.cs` | 90 | 30 | 0 | 0 | 0 | registration and DI; guard tests reach only the argument checks |
| `ClaimCheckCacheLog.cs`, `ClaimCheckCacheMetrics.cs` | 80 | 0 | 0 | 0 | 0 | no argument checks that guard tests can reach |
| `ClaimCheckService.cs`, `ClaimCheckCleanupProcessor.cs` (modified) | 90 | manifest | manifest | manifest | manifest | unit 90 as the #599 and #122 plans set it; every flag keeps the target its manifest entry has when pull request 1 opens |
| `MessagingServiceCollectionExtensions.cs` (modified) | 95 | 60 | 0 | 0 | 70 | the manifest targets, unchanged; the new public method gets a null-argument guard test |
| `EventIdRanges.cs` (modified) | 95 | 0 | 0 | 0 | 0 | the manifest target, unchanged: the allocation tests read every range |

Guard tests by file: resolver null and blank `storeKey`; tenant segment null and blank `claimId`; `AddEncinaClaimCheckStoreResolver` null `services`; key null and blank ids; store, decorator, extension and start-up check constructor and method nulls (`ClaimCheckCachingGuardTests`, `ClaimCheckStoreResolverGuardTests`). Unit cases: hit, miss, expired, deleted by another instance (inner `Exists` false), size limit, marker missing, cache throws on get, set and remove, delete ordering, tenant mismatch never touching cache or store, stream pass-through, cancellation. Contract: `ClaimCheckStoreContract` through the decorator over the in-memory store with the Memory provider. Integration: `[Collection]` Redis, the same store behind two provider instances, delete on one then retrieve on the other. Load and benchmark: `.md` justification (thin decorator).

Manifest files `.github/coverage-manifest/Encina.Caching.json` and `Encina.Messaging.json`; never lower an existing target.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 8</strong></summary>

```
CONTEXT: Encina issue #5146 tests, delivered inside each pull request.
TASK: Write the unit, guard, contract, property and integration tests of the table, raise the manifest targets to those numbers,
and report measured per-flag coverage and the CRAP of changed methods.
KEY RULES: AAA, Shouldly through Encina.Testing.Shouldly, FakeTimeProvider, no Thread.Sleep, shared [Collection] fixtures.
REFERENCE FILES: .github/coverage-manifest/, tests/Encina.ContractTests/.
```

</details>

### Phase 9: Documentation and finalization

> **Goal**: Documented and tracked.

<details>
<summary><strong>Tasks</strong></summary>

1. XML docs with `<example>` on every public member.
2. `changelog.d/5146-claim-check-caching.added.md`.
3. `src/Encina.Caching/README.md` and a caching section in `docs/features/claim-check.md` (order of the chain, per-process cache note, retention of bytes up to the lifetime).
4. `docs/INVENTORY.md`. `ROADMAP.md`: no change (no milestone text changes).
5. No new ADR: the composition order is recorded in the claim check ADR that #122 writes; if that ADR is already merged, an ADR number is assigned when the ADR pull request opens.
6. `PublicAPI.Unshipped.txt`, `dotnet build --configuration Release` with no warnings, `dotnet test`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 9</strong></summary>

```
CONTEXT: Encina issue #5146, pull request 4.
TASK: Produce the documentation list of Phase 9 and verify every identifier exists in src/.
KEY RULES: never edit CHANGELOG.md; coverage figures only through covref markers; English, no emojis.
REFERENCE FILES: .claude/skills/encina-docs/SKILL.md, changelog.d/README.md.
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Reference | Relevance |
|--------|-----------|-----------|
| Cache-aside pattern (Azure Architecture Center) | Read through, evict on change | The decorator shape |
| AWS SQS Extended Client Library for Java (`awslabs/amazon-sqs-java-extended-client-lib`) | README read 2026-12-14: payloads go to S3, no cache is mentioned | Comparable product |
| MassTransit message data (`MassTransit/MassTransit`, `develop`) | File tree read 2026-12-14: repositories and an encrypting decorator, no file with "cache" in its message data paths | Comparable product; a decorator over the repository is its own extension point too |
| GDPR Art. 5(1)(e) | Storage limitation | Entry lifetime capped by expiry (choices 4 and 8) |
| AGENTS.md §3, §6, §9; ADR-054 D4, ADR-062 | Rules | Fail closed, tenant tag, error categories |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `ICacheProvider` | `src/Encina.Caching/Abstractions/ICacheProvider.cs` | Entry and marker |
| `Encina.Caching` to `Encina.Messaging` reference | `src/Encina.Caching/Encina.Caching.csproj` | Home of the decorator (choice 6) |
| 7 providers: Memory, Hybrid, Redis, Valkey, Dragonfly, Garnet, KeyDB | `src/Encina.Caching.*` | Behind `ICacheProvider`; Valkey, Dragonfly, Garnet and KeyDB share `RedisCacheProvider` |
| Memcached | planned, #277 | Covered through `ICacheProvider` when it ships |
| `MultiTenancyMarker`, `IRequestContextAccessor` | `src/Encina` | Tenant gate |
| `EventIdRanges` | `src/Encina/Diagnostics/EventIdRanges.cs` | `CachingClaimCheck` |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Caching` | `CachingClaimCheck` 30700-30749 (new, proposed) | Caching area block 30000-30999; `docs/plans` claims on `origin/main` and the `origin/docs/plan-*` heads reach 30699 (checked before claiming); 30700-30703 used |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| New production files | 14 | 4 in Messaging, 10 in Caching |
| Modified production and registry files | 9 | service, processor, registration, EventId ranges, three PublicAPI files, csproj, registry |
| Tests | 12 | unit, guard, contract, property, integration |
| Manifests | 3 | Caching, Messaging, Encina |
| Documentation | 6 | README, feature page, inventory, changelog, two justifications |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt</strong></summary>

```
PROJECT CONTEXT:
Encina (.NET 10, C# 14, nullable, pre-1.0). Issue #5146: opt-in, tenant-scoped cache of claim check payloads, built on the
contract of #599 and the cleanup of #122. Rules: AGENTS.md.

IMPLEMENTATION OVERVIEW:
1. IClaimCheckStoreDecorator and IClaimCheckStoreResolver in Encina.Messaging.
2. Options, key, errors, log (30700-30703) and metrics in Encina.Caching/ClaimCheck.
3. ClaimCheckCacheStore (Order 200) and AddEncinaClaimCheckCaching.
4. Integration test and documentation.
Chain: audit (#5147, Order 100) over cache (200) over resilience over backend.

KEY PATTERNS:
Either results; verify each hit with ExistsAsync; delete then evict, failure visible; tenant gate before cache and store;
explicit cache lifetime; no payload or message text in logs or tags; TryAdd; per-flag targets; CRAP at most 10.

REFERENCE FILES:
src/Encina.Messaging/ClaimCheck/, src/Encina.Caching/, src/Encina/Diagnostics/EventIdRanges.cs,
docs/plans/claim-check-payload-caching-implementation-plan-5146.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ✅ | This feature |
| 2 | OpenTelemetry | ✅ | Hit, miss and failure counters, span attribute |
| 3 | Structured Logging | ✅ | EventIds 30700-30703 |
| 4 | Health Checks | ❌ | The cache provider has its own health check |
| 5 | Validation | ✅ | Options validated, start-up check for the provider |
| 6 | Resilience | ❌ | No new kind of external call; choice 3 defines failure behaviour |
| 7 | Distributed Locks | ❌ | Claim ids are written once; the store is the authority on every hit |
| 8 | Transactions | ❌ | A cache takes part in no atomic operation |
| 9 | Idempotency | ❌ | Reads and an idempotent delete |
| 10 | Multi-Tenancy | ✅ | Tenant gate and tenant in the key |
| 11 | Module Isolation | ❌ | Claim check has no module scoping (#747) |
| 12 | Audit Trail | ⏭️ | #5147; the chain order makes a cache hit audited |

---

## Prerequisites & Dependencies

- Hard: #599 (contract, service, registration) and, for the purge path and the mismatch code, #122.
- Related: #600, #601 (stores), #5147 (audit; shares the seam), #277 (Memcached).

---

## Next Steps

1. The maintainer answers choices 3 to 11 when work starts; record them in a Maintainer Decisions section.
2. The orchestrator records on #122, #600 and #601 that their store lookups and expiring registrations must go through `IClaimCheckStoreResolver` (Phase 1 task 7).
3. Implement pull requests 1, 1b (when needed), 2, 3 and 4 in order.
