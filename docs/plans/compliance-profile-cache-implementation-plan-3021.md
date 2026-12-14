# Implementation Plan: Cross-Request Cache of Resolved Compliance Profiles

> **Issue**: [#3021](https://github.com/dlrivada/Encina/issues/3021)
> **Type**: Feature
> **Complexity**: Medium (4 pull requests, each at most 15 files and 1500 changed lines)
> **Estimated Scope**: ~550-700 lines of production code + ~1,100-1,400 lines of tests
> **Milestone**: v0.17.0 — Compliance Lifecycle
> **Depends on**: [#686](https://github.com/dlrivada/Encina/issues/686) (not implemented; plan [compliance-applicability-resolver-implementation-plan-686.md](compliance-applicability-resolver-implementation-plan-686.md))
> **Related**: #687 (rule engine), #688 (`Encina.Compliance.OPA`, the main beneficiary), #277 (Memcached provider)
> **State of the code**: verified on `origin/main` `0fd4471b2`

---

## Summary

#686 resolves a `ComplianceProfile` per request instance and memoises it inside the request scope. A remote resolver (OPA, #688) or a resolver that reads its own store therefore pays one I/O per request, although the answer depends on a few context values that change rarely. This plan adds an opt-in decorator, `CachingComplianceApplicabilityResolver`, over `IComplianceApplicabilityResolver`, which reuses a resolved profile across requests through `ICacheProvider`.

The cache must never make a compliance gate weaker than the live resolver would (SPEC-002 INV-005, AGENTS.md §3). Three properties give that:

1. The key covers what the resolver reads from the `ComplianceContext` (recommended: every value field, Design Choice 2), so a change in what a contributor reports (tenant country, tenant regulations, subject country) is a different key and needs no invalidation.
2. A change the key cannot see (an OPA policy, a rule table inside a custom resolver) is bounded by the TTL and, under the recommendation of Design Choice 4, invalidated by a per-tenant generation token.
3. The #686 service gate runs on every request after the resolver, cached or not: it refuses a skip whose evidence, covering regulation or context countries do not pass (#686 Design Choice 15). A cached narrowed profile is held to the same gate as a fresh one.

**State of the code (verified on `0fd4471b2`).** Nothing of #686 exists in `src/` (no `IComplianceApplicabilityResolver`, no `Encina.Compliance.Applicability` project), so every phase below waits for #686. Two statements of the issue text do not match the code:

- The issue says "invalidation through the existing cache tag invalidation". `ICacheProvider` (`src/Encina.Caching/Abstractions/ICacheProvider.cs:43`) has no tag member. Only the concrete `HybridCacheProvider` has `RemoveByTagAsync` (`src/Encina.Caching.Hybrid/HybridCacheProvider.cs:172`).
- `RemoveByPatternAsync` is not reliable on every provider: `HybridCacheProvider` removes by glob only the keys it tracked through its tag overload (`HybridCacheProvider.cs:135-170` and `:321`), so a key written with `ICacheProvider.SetAsync` is never removed. This defect is open as #2402.

**Cache behaviour verified in the providers.** `RedisCacheProvider.GetAsync` (shared by Valkey, Dragonfly, Garnet and KeyDB) returns `default` on a miss, and lets connection errors and `JsonException` propagate. The decorator must therefore treat a `null` result as a miss and catch every exception except cancellation.

**Affected packages**: `Encina.Compliance.Applicability` (new in #686). No change to `Encina.Caching` or to any provider.

**Provider category**: Caching (8). The decorator uses only `GetAsync`, `SetAsync` and `RemoveAsync`, which every `ICacheProvider` has, so Memory, Hybrid, Redis, Valkey, Dragonfly, Garnet, KeyDB and the planned Memcached (#277) need no provider code under Design Choice 4 option A.

---

## Design Choices

Nine choices. Six are Dilemmas pending the maintainer (1, 2, 3, 4, 5, 6); three are Settled or Trivial.

<details>
<summary><strong>1. Package Placement of the Decorator</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Inside `Encina.Compliance.Applicability`, which gains a reference to `Encina.Caching`** | One package and one registration; the existing EventId range and meter serve it; Consent, LawfulBasis and DataResidency already reference `Encina.Caching` | The package of #686 references only `Encina` today by design; `Encina.Caching` pulls `Encina.Messaging`, `Encina.DistributedLock` and `Microsoft.EntityFrameworkCore` into an application that only wants the region-based resolver |
| **B) New satellite `Encina.Compliance.Applicability.Caching`** | Pay-for-what-you-use: the resolver package stays light | A new NuGet package, two PublicAPI files, a new EventId range and a coverage manifest for one decorator |

### Chosen Option: **A — Inside the resolver package** (recommended, pending the maintainer)

### Rationale

- A wins when the application already runs a compliance module that references `Encina.Caching` (most do), because the extra dependency costs nothing there.
- B wins when an application uses only the built-in resolvers with Anonymization, GDPR or AI Act (which reference only `Encina`) and must not pull Entity Framework Core.
- Under B, Phase 1 gains the project files and a new EventId range, and the phase split must be recounted before a brief.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Cache Key Granularity</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Every value field of `ComplianceContext`** | A profile is never reused for a different subject, country, operation or request type; a contributor change needs no invalidation | More entries and a lower hit rate; the subject id makes the key per subject |
| **B) Only the fields the resolver declares it reads** | Higher hit rate (a tenant-only resolver gets one entry per tenant) | A wrong declaration serves one subject's "not applicable" to another |
| **C) Per tenant only** | Fewest entries | Correct only for a resolver whose answer depends on nothing but the tenant |

### Chosen Option: **A — Full context** (recommended, pending the maintainer)

### Rationale

- The issue recommends A: profiles depend on subject and region values, so a per-tenant key would reuse one subject's profile for another.
- B wins when a resolver is expensive, reads one or two fields and has many subjects per tenant. C wins in a single-jurisdiction deployment where every tenant is homogeneous.
- Under every option the key is injective: each field is written with a field number and a length prefix, `null` differs from empty, sets are sorted ordinally. `RequestType` is its assembly-qualified name.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Which Resolvers May Be Cached</strong></summary>

`ComplianceContext` also carries `RequestContext` and `Metadata`, which no key can hold in general. A custom resolver that reads a claim from `RequestContext.Identity` would be cached wrongly.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Only a resolver that implements a marker, `ICacheableComplianceResolver`, which states that its answer is a function of the keyed fields; startup validation fails when caching is on and the configured resolver (or a composite child) does not implement it; a context with non-empty `Metadata` bypasses the cache** | A resolver cannot be cached by accident; the failure appears at startup | Third-party resolvers need one line of code before they can be cached |
| **B) Any configured resolver; the application's `CacheResolvedProfiles` call is the whole opt-in** | No new public type; works with any resolver | A resolver that reads request data outside the key serves one caller's answer to another, silently |

### Chosen Option: **A — Declared resolvers only** (recommended, pending the maintainer)

### Rationale

- A wins when resolvers come from packages the application author did not write. B wins when the application owns its only resolver and does not want another interface.
- Whatever is chosen, the #686 gate still refuses an unevidenced skip; it cannot detect a skip that was correct for another subject with the same countries, which is why A is recommended.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Invalidation of Changes the Key Cannot See</strong></summary>

A tenant's country or regulations reach the resolver through contributors that run on every request, so they are part of the key (`ITenantStore`, `src/Encina.Tenancy/Abstractions/ITenantStore.cs:55`, raises no change event, so nothing else could trigger on them). What remains is data inside the resolver: an OPA policy bundle, a rule table.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Per-tenant generation token in the key, replaced by `IComplianceProfileCacheInvalidator.InvalidateTenantAsync`, plus an application-set `PolicyVersion` string in the key** | Works with `Get`/`Set`/`Remove` only, so on all 8 caching providers; on a shared cache old entries become unreachable at once | One extra cache read per resolution; on Hybrid another node may use its local copy of the token until `LocalCacheExpiration` passes; with the Memory provider on several nodes the call reaches only the local node, still returns `Right`, and the other nodes serve their entries until the TTL |
| **B) `RemoveByPatternAsync` on the tenant prefix** | No extra read; frees memory | Does nothing on Hybrid today for these keys; a server key scan on Redis; Memcached has no scan |
| **C) TTL only** | Smallest code | A changed policy is served until the TTL passes |

### Chosen Option: **A — Generation token and policy version** (recommended, pending the maintainer)

### Rationale

- A wins with remote or editable policies. B wins on a single-node Memory or Redis deployment with large tenant counts where memory matters. C wins when policies change only with a deployment that also restarts the cache.
- Under A the token is a random value. When the token entry is missing (never written or evicted) a **new random** token is written, never a constant, so an eviction can never bring old entries back. The token is read before the inner resolver runs, so an answer computed during an invalidation is stored under the old, unreachable token.
- Whichever option is chosen, the documentation states that an in-process cache is invalidated per node only.

Two further decisions belong to option A and are pending with it.

| Decision | Options | Recommendation (pending the maintainer) |
|---|---|---|
| Lifetime of the token entry (`SetAsync` with `null` would take the provider's default expiration) | (a) A fixed long lifetime, 24 hours: fewer regenerations, wins with many profiles per tenant. (b) The same as the profile TTL: the token never outlives what it guards, wins on memory-constrained caches | (a). An expired token only empties that tenant's entries |
| Invalidating every tenant (an OPA bundle change otherwise needs one call per tenant) | (a) A global token as a second key part and `InvalidateAllAsync`: one call, one more cache read. (b) No such operation; change `PolicyVersion` and redeploy, or call per tenant: wins when policies change only with deployments | (a) |

**Class:** Dilemma

</details>

<details>
<summary><strong>5. TTL Default and Narrowed Profiles</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One TTL, default 5 minutes, for full and narrowed profiles** | The issue's recommendation; highest hit rate | A narrowed profile may be served for up to 5 minutes after an unannounced policy change |
| **B) One TTL, default 1 minute** | Fresher answers | Up to five times the load on the remote resolver |
| **C) Cache only `Full` profiles; narrowed ones are always resolved live** | A stale entry can never remove a check | No saving for tenants outside the EEA, which are the ones with narrowed profiles |

### Chosen Option: **A — 5 minutes, configurable** (recommended, pending the maintainer)

### Rationale

- A wins when invalidation (Design Choice 4) is wired to policy changes. B wins when policies are edited by a third party that cannot call the invalidator. C wins when the law must be applied the moment a policy changes and I/O cost is secondary.
- The TTL must be positive and finite; the options validator rejects zero, negative and `Timeout.InfiniteTimeSpan`.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Hashing of the Subject Id in the Key</strong></summary>

Cache keys are visible to operators and monitoring, and a subject id is personal data.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) HMAC-SHA256 of the canonical context with an application-supplied key (`ComplianceProfileCacheOptions.KeyHashSecret`, `[JsonIgnore]`, redacted `ToString()`); required when caching is on** | A low-entropy id cannot be recovered by guessing; all nodes compute the same key | One more secret to configure and rotate (rotation only empties the cache) |
| **B) HMAC with a random per-process key** | No configuration | Every node computes different keys: a distributed cache is never shared, and old entries are orphaned on restart |
| **C) Unkeyed SHA-256** | No configuration; shared across nodes | A national identity number can be recovered from the key by trying every value |

### Chosen Option: **A — Configured HMAC key** (recommended, pending the maintainer)

### Rationale

- A wins with any shared cache. B wins with the Memory provider only. C wins when subject ids are random GUIDs and a secret is not available.
- In every option the subject id never appears in clear, in logs, tags or keys (AGENTS.md §3, SPEC-002 REQ-062).

**Class:** Dilemma

</details>

<details>
<summary><strong>7. Cache Failure and Resolver Failure</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A cache error or miss calls the inner resolver; a `Left` or exception from the inner resolver is passed through and never cached; a cache write error is logged and ignored** | The decorator can only ever return what the live resolver returned | A broken cache costs one failed call per request |
| **B) A cache error returns the last known profile, or `Left`** | Hides resolver outages | Serves a stale narrowed profile, or fails requests the live resolver would answer |

### Chosen Option: **A — Bypass on error, cache only `Right`**

### Rationale

- The gate fails closed and the cache must never narrow beyond the live answer (AGENTS.md §3, SPEC-002 INV-005). A `Left` from the inner resolver already becomes the full profile in the #686 service (#686 Design Choice 6).
- A cached entry that cannot be deserialized or has an unknown format version is a miss. Cancellation propagates.
- A `ComplianceContext` with no tenant, subject and request type (the health-check probe of #686 Phase 8) bypasses the cache, so the probe tests the inner resolver.

**Class:** Settled
**Settled by:** AGENTS.md §3 (compliance gates fail closed); SPEC-002 INV-005; #3021 issue body, Design choice 1

</details>

<details>
<summary><strong>8. Tenant and Module Segments of the Key</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) An absent tenant or module is the reserved segment `default`; a present one is `t.` or `m.` followed by the base64url of its UTF-8 bytes** | Injective: no real tenant named `default`, and no separator inside an id, can collide; no glob metacharacters | Tenant ids are not readable in the key |
| **B) The raw tenant id as the segment** | Readable | A tenant called `default`, or one containing `:` or `*`, collides with another entry |

### Chosen Option: **A — Encoded segments with a reserved `default`**

### Rationale

- No two tenant and key pairs may map to one id. The module name is `ComplianceContext.ModuleName` (issue matrix row 11).
- This choice covers only the encoding of the tenant and module segments. The rest of the key depends on Design Choices 2, 4 and 6; an illustrative shape under their recommendations is `encina:compliance:profile:v1:{tenant}:{module}:{generation}:{mac}`.

**Class:** Settled
**Settled by:** AGENTS.md §3 (fail closed) and §6 (multi-tenancy and module isolation); #3021 issue body, matrix rows 10 and 11

</details>

<details>
<summary><strong>9. Opt-in Registration</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `options.CacheResolvedProfiles(cache => ...)`, off by default; with caching on, a missing `ICacheProvider` fails startup validation** | Pay-for-what-you-use; never a silent no-op | One more option |
| **B) On whenever an `ICacheProvider` is registered** | No configuration | An application that registered a cache for queries gets compliance answers cached without asking |

### Chosen Option: **A — Explicit opt-in**

### Rationale

- Every feature is opt-in, and a registration that adds a service must register or require its dependencies.

**Class:** Trivial
**Settled by:** AGENTS.md §1 (pay-for-what-you-use) and §3 (registration completeness)

</details>

---

## Implementation Phases

Every phase waits for #686 phases 1 to 3a and 8. The inner resolver's errors pass through unchanged. The only new `EncinaError` code is `compliance.profile_cache_invalidation_failed`, category `Internal` (ADR-062 R4), returned by the invalidator.

### Phase 1: Key Builder, Cached Shape and Options

<details>
<summary><strong>Tasks</strong></summary>

All paths under `src/Encina.Compliance.Applicability/` (Design Choice 1 option A).

1. `Encina.Compliance.Applicability.csproj`: add the `Encina.Caching` project reference.
2. `Caching/ComplianceProfileCacheOptions.cs`: `TimeSpan Ttl` (5 minutes; the setter throws `ArgumentOutOfRangeException` for zero, negative and `Timeout.InfiniteTimeSpan`), `string? PolicyVersion`, `string? KeyHashSecret` (base64; `[JsonIgnore]`, `ToString()` override; the setter throws `ArgumentException` for a non-null value that is not base64).
3. `Caching/ICacheableComplianceResolver.cs`: empty marker (Design Choice 3).
4. `Caching/ComplianceProfileCacheKeyBuilder.cs` (internal): `string Build(ComplianceContext context, string generation, ReadOnlySpan<byte> secret, string? policyVersion)` and `string GenerationKey(string? tenantId)`.
5. `Caching/CachedComplianceProfile.cs` (internal): versioned DTO with arrays only, one member per member of #686's `ComplianceProfile`: `Capabilities`, `Regulations` (ids), `ResolvedBy`, `Evidence` and `Alternatives`. `FromProfile` and `bool TryToProfile(out ComplianceProfile profile)`. `ResolvedBy` is restored exactly, so a cache hit keeps the provenance that reaches the audit trail (#687 puts matched rule names there). Arrays avoid depending on how each serializer treats set interfaces. A field that cannot be restored makes the entry a miss.
6. Under Design Choice 3 option A, `RegionBasedComplianceResolver`, `TenantAwareComplianceResolver` and `CompositeComplianceResolver` (#686 Phases 2b and 2c) implement the marker. `AlwaysEnforceComplianceResolver` lives in core `Encina` (#686 plan) and cannot implement a marker declared in this package, so it cannot be cached; it does no I/O, so nothing is lost.
7. `PublicAPI.Unshipped.txt` and `.github/coverage-manifest/Encina.Compliance.Applicability.json`.
8. Tests: unit (`ComplianceProfileCacheKeyBuilderTests`, `CachedComplianceProfileTests`), property (`ComplianceProfileCacheKeyProperties`: two contexts that differ in any keyed field give different keys; round-trip keeps every capability, regulation, `ResolvedBy`, evidence and alternative entry), guard (`ComplianceProfileCacheOptionsGuardTests`).

**Files (14), about 700 lines**: the csproj; the 4 new files of tasks 2 to 5; the 3 resolver files of task 6; PublicAPI; the manifest; the 2 unit, 1 property and 1 guard test files.

| File | unit | guard | contract | property | integration | Justification |
|---|---|---|---|---|---|---|
| `Caching/ComplianceProfileCacheOptions.cs` | 95 | 60 | 0 | 0 | 0 | Guard reaches the two setter checks through `ComplianceProfileCacheOptionsGuardTests`; no interface or invariant to contract- or property-test |
| `Caching/ICacheableComplianceResolver.cs` | 0 | 0 | 0 | 0 | 0 | Marker interface with no executable code |
| `Caching/ComplianceProfileCacheKeyBuilder.cs` | 100 | 0 | 0 | 90 | 0 | Internal type, invisible to GuardTests; injectivity is a property |
| `Caching/CachedComplianceProfile.cs` | 95 | 0 | 0 | 85 | 0 | Internal type; round-trip is a property |
| The three #686 resolver files | #686 | #686 | #686 | #686 | #686 | Only the interface list changes; the targets #686 sets in the manifest stay |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
You are implementing Phase 1 of issue #3021 in Encina (.NET 10, C# 14, nullable enabled).

CONTEXT:
- #686 is merged: ComplianceContext, ComplianceProfile, ComplianceSkipEvidence, IComplianceApplicabilityResolver.
- Design Choices 1, 2, 3, 5, 6 and 8 of docs/plans/compliance-profile-cache-implementation-plan-3021.md;
  use the maintainer's recorded answers, not the recommendations, where they differ.

TASK:
Create the options, the marker, the key builder and the cached DTO with their tests, PublicAPI lines and manifest
entries. At most 15 files and 1500 lines.

KEY RULES:
- Injective canonical encoding: field number plus length prefix; null differs from empty; sets sorted ordinally.
- The subject id never appears in clear in a key, log, tag or ToString().
- Absent tenant or module is the segment "default"; present ones are encoded so they cannot collide with it.
- A DTO that cannot restore every field is a miss, never a partial profile.

REFERENCE FILES:
- src/Encina.Compliance.Consent/Services/DefaultConsentService.cs (tenant-scoped cache keys, lines 697-720)
- src/Encina.Caching/Abstractions/ICacheProvider.cs
```

</details>

---

### Phase 2: Decorator and Observability

<details>
<summary><strong>Tasks</strong></summary>

1. `Caching/CachingComplianceApplicabilityResolver.cs`: `sealed class : IComplianceApplicabilityResolver`. Ctor: `IComplianceApplicabilityResolver inner`, `ICacheProvider cache`, `IOptions<ComplianceApplicabilityOptions>`, `ILogger<...>`. `ResolveAsync`: bypass check → read or create the generation token (Design Choice 4) → build key → `GetAsync<CachedComplianceProfile>` → on miss call inner → `SetAsync` with the TTL only for `Right`. The decorator does not implement `IComplianceContextReader`: the #686 options validator evaluates the resolver *selection* in the options, which wrapping the registration does not change.
2. `Diagnostics/ComplianceProfileCacheDiagnostics.cs`: counters `encina.compliance.profile_cache.hits`, `.misses` and `.errors`; activity `encina.compliance.profile_cache.resolve` with `cache.result` (`hit`, `miss`, `bypass`, `error`). `encina.tenant_id` on spans and metrics only when multi-tenancy is on (ADR-054 D4).
3. Log messages in the #686 log class (+10 to +13, see Research): cache hit (Debug), cache read failed (Warning, exception through `ForLogging()`), cache write failed (Warning), entry discarded (Warning).
4. `PublicAPI.Unshipped.txt`, coverage manifest.
5. Tests: unit (`CachingComplianceApplicabilityResolverTests`: hit, miss, read error, write error, corrupt entry, `Left` not cached, bypass, generation eviction; `ComplianceProfileCacheDiagnosticsTests`), property (`CachingComplianceApplicabilityResolverProperties`: for any context, inner answer and injected fault (miss, read throws, write throws, corrupt entry), the decorator never returns a profile with fewer capabilities than the inner resolver gives for that context; with an unchanged inner resolver the same holds on hits, `ResolvedBy` included), contract (the #686 resolver contract suite run against the decorator), guard (`CachingComplianceApplicabilityResolverGuardTests`).

**Files (10), about 800 lines**: decorator, diagnostics, log class, PublicAPI, manifest, 2 unit, 1 property, 1 contract, 1 guard test file.

| File | unit | guard | contract | property | integration | Justification |
|---|---|---|---|---|---|---|
| `Caching/CachingComplianceApplicabilityResolver.cs` | 95 | 55 | 60 | 60 | 0 (55 in Phase 4) | Guard through `CachingComplianceApplicabilityResolverGuardTests`; the property test proves the never-narrower criterion of the issue; the integration target lands with the Phase 4 tests |
| `Diagnostics/ComplianceProfileCacheDiagnostics.cs` | 90 | 0 | 0 | 0 | 0 | No parameters to guard |
| The #686 log class | #686 | #686 | #686 | #686 | #686 | Source-generated delegates; the targets #686 sets stay |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
You are implementing Phase 2 of issue #3021: the caching decorator and its telemetry.

CONTEXT:
- Phase 1 is merged (options, marker, key builder, cached DTO).
- The #686 service gate re-checks every skip after the resolver returns; do not duplicate or bypass it.

TASK:
Create the files of the Phase 2 tasks with their tests. At most 15 files and 1500 lines.

KEY RULES:
- Every cache exception except OperationCanceledException is caught and falls back to the inner resolver.
- Never cache a Left. Never reuse a generation token after it was missing: write a new random one.
- A cache error or miss never gives a narrower profile than the inner resolver (property test).
- Log error codes or ForLogging() only; no subject id, context values or EncinaError.Message.

REFERENCE FILES:
- src/Encina.Caching.Redis/RedisCacheProvider.cs (what a miss and a failure look like)
- src/Encina.Compliance.Consent/Services/DefaultConsentService.cs
```

</details>

---

### Phase 3: Invalidator, Registration and Validation

<details>
<summary><strong>Tasks</strong></summary>

1. `Caching/IComplianceProfileCacheInvalidator.cs`: `ValueTask<Either<EncinaError, Unit>> InvalidateTenantAsync(string? tenantId, CancellationToken)`, plus `InvalidateAllAsync(CancellationToken)` if Design Choice 4 keeps it; and `Caching/ComplianceProfileCacheInvalidator.cs` writing a new random token. A cache failure is logged and returns `Left` `compliance.profile_cache_invalidation_failed` (`ErrorCategory.Internal`), so a caller that discards the result still leaves a trace. Design Choice 4 options B or C change or remove this task.
2. Log messages (+14 and +15): invalidated (Information), invalidation failed (Error, error code and `ForLogging()` only).
3. `ComplianceApplicabilityOptions.cs`: `CacheResolvedProfiles(Action<ComplianceProfileCacheOptions>?)`.
4. `ServiceCollectionExtensions.cs`: when caching is on, wrap the selected resolver in the decorator and register the invalidator, both singletons. `ICacheProvider` is never replaced.
5. Options validator: `ICacheProvider` registered, resolver (and every composite child) implements `ICacheableComplianceResolver`, `KeyHashSecret` set and at least 32 bytes (Design Choices 3 and 6).
6. `PublicAPI.Unshipped.txt`, coverage manifest.
7. Tests: unit (`ComplianceProfileCacheInvalidatorTests`, including the logged failure; `ComplianceProfileCacheOptionsValidationTests`), guard (`ComplianceProfileCacheInvalidatorGuardTests`), DI test with `ValidateOnBuild` and `ValidateScopes`.

**Files (12), about 650 lines**: 2 new invalidator files, log class, options, registration, validator, PublicAPI, manifest, 2 unit, 1 guard, 1 DI test file.

| File | unit | guard | contract | property | integration | Justification |
|---|---|---|---|---|---|---|
| `Caching/IComplianceProfileCacheInvalidator.cs` | 0 | 0 | 0 | 0 | 0 | Interface, no executable code |
| `Caching/ComplianceProfileCacheInvalidator.cs` | 95 | 55 | 0 | 0 | 0 (55 in Phase 4) | Guard through `ComplianceProfileCacheInvalidatorGuardTests`; one implementation, so no contract suite; the integration target lands with the Phase 4 tests |
| `ComplianceApplicabilityOptions.cs`, `ServiceCollectionExtensions.cs`, the options validator, the log class | #686 | #686 | #686 | #686 | #686 | #686 files; the targets it sets in the manifest stay and the new branches are covered by the tests above |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
You are implementing Phase 3 of issue #3021: the invalidator, opt-in registration and startup validation.

CONTEXT:
- Phases 1 and 2 are merged. Use the maintainer's recorded answers to Design Choices 3, 4 and 6.

TASK:
Create the files of the Phase 3 tasks with their tests. At most 15 files and 1500 lines.

KEY RULES:
- The invalidator logs and returns Left when it could not invalidate; it never reports success.
- Registration completeness: ValidateOnBuild and ValidateScopes; never replace the application's ICacheProvider.
- No secret in logs, exceptions or ToString().

REFERENCE FILES:
- src/Encina.Compliance.Consent/Services/DefaultConsentService.cs (InvalidateCache is the pattern NOT to copy, #4953)
- src/Encina.Caching/Abstractions/ICacheProvider.cs
```

</details>

---

### Phase 4: Real-Provider Tests, Benchmark and Documentation

<details>
<summary><strong>Tasks</strong></summary>

1. `tests/Encina.IntegrationTests/Compliance/Applicability/ComplianceProfileCacheRedisTests.cs` (existing shared Redis collection, Testcontainers) and the same scenarios against `HybridCacheProvider` and `MemoryCacheProvider` in one class: hit across scopes, invalidation by generation, corrupt entry, tenant isolation, secret rotation.
2. `tests/Encina.BenchmarkTests/Encina.Benchmarks/Compliance/Applicability/ComplianceProfileCacheBenchmarks.cs` (`BenchmarkSwitcher`, results under `artifacts/performance/`): key building and a cache hit.
3. `tests/Encina.LoadTests/Compliance/Applicability/ComplianceProfileCache.md`: justification (no shared mutable state in the decorator; concurrency belongs to the cache provider).
4. Project references in the integration and benchmark projects if #686 did not add them.
5. Package README, `docs/features/compliance-applicability.md` (cache section: what is keyed, what needs invalidation, the Hybrid local-copy window, and that with the Memory provider on several nodes invalidation reaches only the local node although it returns `Right`), `docs/INVENTORY.md`, `changelog.d/3021-compliance-profile-cache.added.md`.
6. Coverage manifest integration targets: `CachingComplianceApplicabilityResolver.cs` 55 and `ComplianceProfileCacheInvalidator.cs` 55, justified by the real-provider round-trip and invalidation.
7. `dotnet build --configuration Release` with 0 warnings; every flag reaches its manifest target.

**Files (9 to 11), about 650 lines**: integration test, benchmark, load justification, up to 2 test project files, README, feature page, INVENTORY, changelog, manifest.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
You are implementing Phase 4 of issue #3021: integration tests, benchmark, load justification and documentation.

CONTEXT:
- Phases 1 to 3 are merged.

TASK:
Write the tests and documents of the Phase 4 tasks. At most 15 files and 1500 lines.

KEY RULES:
- Use the shared [Collection] Redis fixture; never create a per-class fixture.
- Documentation cites coverage with covref markers, never typed figures.
- State plainly that a policy change inside a resolver needs InvalidateTenantAsync or waits for the TTL.

REFERENCE FILES:
- tests/Encina.IntegrationTests (existing Redis collection fixtures)
- docs/testing/integration-tests.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard | Relevance |
|----------|-----------|
| GDPR Art. 5(1)(c), 25, 32 | Subject ids in keys are minimised and keyed-hashed |
| GDPR Art. 3 | Territorial scope decides what a profile may remove (#686) |
| SPEC-002 INV-005, DEC-006, REQ-062 | Fail closed; no direct subject identifier in telemetry |
| ADR-054 D4 | Tenant tag when multi-tenancy is on |
| ADR-062 R4 | Provider failures are `Internal` |
| RFC 2104 | HMAC construction for the key |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `ICacheProvider` | `src/Encina.Caching/Abstractions/ICacheProvider.cs` | Get, Set, Remove |
| `RedisCacheProvider` (and its wrappers) | `src/Encina.Caching.Redis/` | Miss and failure behaviour |
| `HybridCacheProvider` | `src/Encina.Caching.Hybrid/` | Local-copy window; pattern-removal limit |
| Tenant-scoped cache keys | `src/Encina.Compliance.Consent/Services/DefaultConsentService.cs:697` | Precedent (this plan encodes more strictly) |
| Resolver contract, service gate, options | #686 plan, Phases 1b, 2a and 3a | Decorated contract and the gate that re-checks skips |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Compliance.Applicability` | **53250-53299** (Security and compliance) | #686's plan names 8950-8999, which is not allocatable: AGENTS.md §7 lists no free gap below 10000 and new blocks are born in the 10000+ zone, and the #1189 plan claims the same numbers for `ComplianceBlocking`. #686 must therefore register a 10000+ block. 53250-53299 is the next slot after every claim in `docs/plans` on `origin/main` and the open plan branches (checked 2026-12-08). #686's ten messages take 53250-53259; this plan takes 53260-53265 (+10 to +13 in Phase 2, +14 and +15 in Phase 3). If #686 registers another block first, keep the offsets +10 to +15 of it |

### Estimated File Count

| Category | Files | Notes |
|----------|:-----:|-------|
| Production | 8 | Options, marker, key builder, DTO, decorator, invalidator pair, diagnostics |
| Edited production and project files | 10 | csproj, options, validator, registration, log messages, three built-in resolvers, two test projects |
| Tests | 14 | Unit, guard, contract, property, DI, integration, benchmark |
| Documentation and manifests | 7 | PublicAPI, manifest, README, feature page, INVENTORY, load justification, changelog |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT:
Encina, .NET 10 / C# 14, Railway Oriented Programming (Either<EncinaError, T>), pre-1.0, 8 caching providers behind
ICacheProvider. Issue #3021 adds a cross-request cache of compliance profiles on top of #686.

IMPLEMENTATION OVERVIEW:
Phase 1: options, cacheability marker, injective HMAC key builder, versioned cached DTO.
Phase 2: caching decorator, telemetry, logs, never-narrower property test.
Phase 3: tenant generation invalidator, opt-in registration, startup validation.
Phase 4: real-provider tests, benchmark, load justification, documentation.

KEY PATTERNS:
- Fail closed: any doubt resolves live; never cache a Left; never reuse a lost generation token.
- Tenant and module segments are encoded; absent is "default".
- No subject id in clear anywhere; ForLogging() for exceptions; encina.tenant_id only with multi-tenancy.
- Opt-in; startup validation when a dependency or declaration is missing.
- At most 15 files and 1500 lines per pull request; tests land with their coverage targets.

REFERENCE FILES:
- docs/plans/compliance-applicability-resolver-implementation-plan-686.md
- src/Encina.Caching/Abstractions/ICacheProvider.cs
- src/Encina.Caching.Redis/RedisCacheProvider.cs
- src/Encina.Compliance.Consent/Services/DefaultConsentService.cs
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ✅ | The feature: `ICacheProvider` decorator |
| 2 | OpenTelemetry | ✅ | Hit, miss and error counters, one span |
| 3 | Structured Logging | ✅ | Six messages in the applicability range, including a failed invalidation |
| 4 | Health Checks | ❌ | The cache provider has its own; the #686 probe bypasses the cache |
| 5 | Validation | ✅ | Options validator at startup |
| 6 | Resilience | ❌ | A cache failure falls back to the live resolver; resilience of a remote resolver belongs to #688 |
| 7 | Distributed Locks | ❌ | Concurrent misses resolve independently and write the same answer |
| 8 | Transactions | ❌ | No persistent state |
| 9 | Idempotency | ❌ | Not a message entry point |
| 10 | Multi-Tenancy | ✅ | Encoded tenant segment, per-tenant generation, tenant tag |
| 11 | Module Isolation | ✅ | Module segment in the key |
| 12 | Audit Trail | ❌ | Skip records are written by the #686 service on every request, cached or not |

---

## Prerequisites & Dependencies

| Item | State | Effect |
|------|-------|--------|
| #686 | Open, planned | Blocks every phase |
| #688 | Open | Not required; the main user of the cache. Its resolver implements `ICacheableComplianceResolver` only if its input is the keyed fields |
| #2402 (Hybrid `RemoveByPatternAsync` removes only tracked keys) | Open | Not required under Design Choice 4 option A; required before option B |
| #277 | Open | Memcached joins through `ICacheProvider` with no change here |
| #4953 (consent cache removal discarded) | Open | Not a prerequisite; it is the failure mode the invalidator avoids by logging and returning `Left` |
| EventId conflict of the #686 and #1189 plans (8950-8999) | Follow-up issue file | Must be corrected before #686 Phase 2a registers its range |

---

## Next Steps

1. Maintainer answers Design Choices 1 to 6 when work on the issue starts; record them in a `Maintainer Decisions` section.
2. Correct the issue text: there is no cache tag invalidation on `ICacheProvider`.
3. Brief Phase 1 after #686 Phase 8 merges.
