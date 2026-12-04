# Implementation Plan: API Versioning Follow-ups (version-aware caching, idempotency behaviour, tenant version policies, deprecated-version audit)

> **Issue**: [#4845](https://github.com/dlrivada/Encina/issues/4845)
> **Type**: Feature
> **Complexity**: Medium (5 pull requests)
> **Milestone**: v0.18.0 — Integration & Platform Capabilities
> **Depends on**: [#192](https://github.com/dlrivada/Encina/issues/192) (plan `docs/plans/api-versioning-helpers-implementation-plan-192.md`, package `Encina.AspNetCore.Versioning`) and, for the proofs with controllers and discovery, [#348](https://github.com/dlrivada/Encina/issues/348) (plan `docs/plans/api-versioning-integration-implementation-plan-348.md`)
> **Provider category**: Caching (8) for the cache keys; none for the rest. No database store, SQL or schema changes under the recommended options.

---

## Summary

The plans of #192 and #348 defer four cross-cutting functions. Nothing they plan exists on `origin/main` yet (no `Asp.Versioning` reference and no versioning code), so every part below that touches the new package starts after the #192 pull requests it names.

What the code does today (`origin/main` `73cef41b8`):

| Topic | Today |
|-------|-------|
| Query cache key | `DefaultCacheKeyGenerator` builds `{prefix}:t:{tenant}:u:{user}:{typeof(TRequest).Name}:{hash}`; templates (`KeyTemplate`) carry whatever the application writes. Nothing knows about an API version |
| Invalidation | `CacheInvalidationPipelineBehavior` removes one pattern per `[InvalidatesCache]` attribute |
| Distributed idempotency key | `{IdempotencyKeyPrefix}:{tenant}:{key}`, without request type ([#3438](https://github.com/dlrivada/Encina/issues/3438)) |
| Inbox key | The raw `IRequestContext.IdempotencyKey`, `MessageId` limited to 255 characters on SQL Server, MySQL and EF Core ([#3437](https://github.com/dlrivada/Encina/issues/3437)) |
| Deferred re-dispatch | `DelayedRetryScheduler` copies the idempotency key and runs with no HTTP request, so no API version |

What this plan adds, under the recommended options:

1. A small core extension point, `IRequestKeyDiscriminator`, that the two caching behaviors use to separate entries, and an opt-in implementation in `Encina.AspNetCore.Versioning` that returns the current API version.
2. **No** version-specific idempotency key: the behaviour is documented and pinned by a test (Design Choice 5).
3. `ITenantApiVersionPolicy`, an opt-in per-tenant allow or deny gate in the versioning middleware.
4. An opt-in audit record, through `IOperationAuditStore`, for calls that were served by a deprecated version.

**Estimated scope**: about 2,300 lines (about 550 production, 1,350 tests, 400 documentation and metadata), 5 pull requests of at most 15 files each.

**Affected packages**: `Encina`, `Encina.Caching`, `Encina.AspNetCore.Versioning`. `Encina.Messaging` is listed by the issue but is not changed under the recommended options.

---

## Design Choices

<details>
<summary><strong>1. Which requests get the version in the cache key (Dilemma D1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Every request that has a current version, once the application opts in** | No handler that varies by version can share an entry by mistake; needs no attribute | Two versions that return the same data keep two entries (fewer hits) |
| **B) Only request types that declare more than one `[ApiVersion]`** | More cache hits | A type mapped with the library's fluent `HasApiVersion` only, or one endpoint serving several versions with an unattributed type, is silently shared |
| **C) Documentation only: the application puts the version into the request** | No code | The application must remember; a mistake serves one version's response to another |

### Chosen Option: **A — every request with a current version** (recommended, pending the maintainer)

### Rationale

A wins when serving a wrong shape is worse than a lower hit rate. B wins for an application with many versions, one type per attribute set and expensive queries. C wins if every versioned contract has its own request type with its own simple name and no handler reads the version. Requests with no current version (background work, version-neutral endpoints, non-HTTP callers) keep their keys unchanged under A and B.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. How the version reaches the caching behaviors (Dilemma D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A core interface `IRequestKeyDiscriminator` in `Encina`; the versioning package implements it** | The versioning package gains no reference to `Encina.Caching`; the same point can serve idempotency or another dimension later | The core gains a public interface |
| **B) The same interface in `Encina.Caching`; the versioning package (or a bridge package) references it** | The core stays free of a caching concept | Either every versioning user gets the caching assemblies or there is one more package |
| **C) The versioning package decorates `ICacheKeyGenerator`** | No new interface | Depends on registration order; cannot add the second removal that invalidation needs |

### Chosen Option: **A — interface in the core** (recommended, pending the maintainer)

### Rationale

A wins when the dependency set of the versioning package should stay as #192 plans it. B wins if the maintainer wants no key concept in `Encina`. C wins only if no public surface may be added and exact invalidation patterns are not used.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Where the discriminator is applied (Dilemma D3)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The caching behaviors append a suffix `:d:{values}` to whatever `ICacheKeyGenerator` returns** | Covers the default generator, templates and every custom generator | A custom generator cannot place the value elsewhere |
| **B) `DefaultCacheKeyGenerator` adds a segment** | The key grammar stays in one class | A custom generator silently stays unversioned |

### Chosen Option: **A — suffix applied by the behaviors** (recommended, pending the maintainer)

### Rationale

A wins when an application that replaced the generator must still be protected. B wins if applications that write a generator must own the whole key. The EF Core SQL query cache (`QueryCacheInterceptor`) needs nothing under either: its key is built from the SQL and parameters, so a different query is a different key.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Which discriminated entries a write invalidates (Dilemma D4)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) All of them, from every process: the behavior always removes `pattern` and also `pattern:d:*`** | Works when the writer shares the cache but registers no discriminator (a worker, a second service) or runs with no version | One more pattern removal per attribute, also for applications that use no discriminator |
| **B) All of them, only where a `CachingOptions` flag is on or a discriminator is registered** | No extra removal elsewhere | Every process that writes to a shared cache must be configured; one that is not leaves `:d:*` entries stale, with no error |
| **C) Only the entries of the current version** | Fewer removals | Versions that read the same data serve stale entries until they expire |

### Chosen Option: **A — all discriminated entries, from every process** (recommended, pending the maintainer)

### Rationale

A wins when several processes share a distributed cache, because the discriminator's only implementation lives in the ASP.NET Core versioning package. B wins for a single application where the extra removal is a measurable cost; the guide must then state the requirement and its limit. C wins only if each version reads its own data store. Without the second removal, an exact template pattern (no `*`) cannot reach a suffixed key, the class of defect filed as #2436 and #3614.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. The version and the idempotency key (Dilemma D5)</strong></summary>

### What happens today when a key is reused against another request type

This is the case of one request type per version (#348 Design Choice 2, option A). Neither key holds the request type: the distributed key is `{prefix}:{tenant}:{key}` and the Inbox key is the raw key. The outcomes below come from reading the code; none was run.

| Store | Outcome |
|-------|---------|
| Memory cache provider | The cast `(T?)value` in `MemoryCacheProvider.GetAsync` should throw; the behavior swallows it (`ThrowOnCacheErrors` is false by default), so the handler runs **without idempotency** and the entry is overwritten |
| Serializing cache providers | The other type's payload is likely deserialized into `TResponse` and replayed in the **wrong shape** |
| Inbox | The stored response of the first type is deserialized into the second `TResponse` and replayed (#3437) |

None of these fails closed, and no option below may leave them so.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The version is part of the key identity: another version is another operation** | A response of one version is never replayed to a request that carries another version | A client that upgrades and retries the same key runs the operation twice; a delayed retry has no version and computes a different key unless [#1164](https://github.com/dlrivada/Encina/issues/1164) carries it; the composed Inbox `MessageId` can pass 255 characters; changes both behaviors and their tests on the 10 Inbox providers; two request types with no version still collide, so reuse across types must be closed as well |
| **B) The version is an input of the payload fingerprint of #3438: reuse against another version or type is refused** | No double execution and no cross-version replay: fails closed by construction | Exists only if #3438 chooses a fingerprint that covers the request type; the Inbox would need a stored value on 10 providers (decided with #3437) |
| **C) No version-specific key: a request type shared by versions replays the first response; reuse across request types is closed by #3437 and #3438** | No double execution; no code here; for a shared type the stored response has the .NET type the caller expects | A shared type whose handler varies by version replays the older shape; closes the cross-type cases only if both issues are answered with request type scoping or refusal, which neither guarantees |

### Chosen Option: **C — no version-specific idempotency key** (recommended, pending the maintainer)

### Rationale

A key names one intent of the client, so replaying the first result is the idempotent answer and running a payment twice is not. C wins when each contract version has its own request type and the maintainer answers #3437 and #3438 so that reuse across types is refused or kept separate. That is not given: #3438 option (c) leaves the key unchanged, and none of #3437's options (a), (b) or (c) as written includes the request type. If either answer lacks it, C does not fail closed: stop and re-plan. B wins for payment style APIs that must refuse any reuse with a changed contract. A wins if versions are unrelated operations that happen to share keys. Under A or B, stop: the idempotency part is re-planned after #3437 and #3438 are answered. Under every option, #4845 is not closed and no cross-version safety is claimed until a key reused against another request type is refused or separated in both stores.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Shape of the tenant version policy (Dilemma D6)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `ITenantApiVersionPolicy` with an allow or deny answer; the application supplies the data; enforced by the versioning middleware** | One place; testable; a tenant past its sunset date is simply denied | New public API; no per-tenant `Sunset` header |
| **B) No Encina API: a documented recipe over `Asp.Versioning` extension points and an endpoint filter** | No new surface | `Asp.Versioning` has no tenant concept, so each application writes and secures the gate |
| **C) As A, but the answer also carries a per-tenant sunset date and Encina writes the `Sunset` header** | Tenants are told their own date | Two sources of `Sunset` headers (library policy and Encina) |

### Chosen Option: **A — allow or deny interface** (recommended, pending the maintainer)

### Rationale

A wins when tenants differ in which versions they may use. B wins if the maintainer wants Encina to add nothing to the library's negotiation. C wins when contracts promise each tenant its own retirement date.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. The response when a tenant may not use the version (Dilemma D7)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) 403 problem details with `errorCode`, `ErrorCategory.Forbidden`** | Says the version exists but this tenant may not use it | A caller can learn which versions exist (the response headers already list them) |
| **B) 400 like the library's unsupported version, `ErrorCategory.InvalidRequest`** | Same answer for "does not exist" and "not for you" | Hides the real cause from the client and from operators |

### Chosen Option: **A — 403** (recommended, pending the maintainer)

### Rationale

A wins when clients and support must understand why a call failed. B wins if the set of versions per tenant is itself confidential.

**Class:** Dilemma

</details>

<details>
<summary><strong>8. Whether calls to deprecated versions are recorded (Dilemma D8)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Opt-in: one `OperationAuditEntry` per call served by a deprecated version** | Queryable by user and tenant on the existing stores | One write per such call |
| **B) Opt-in, deduplicated: one entry per caller, version and period** | Far fewer writes | Needs shared state and a distributed lock across instances |
| **C) Only the counter and the Debug and Warning events of #192** | No cost | No record of who called |

### Chosen Option: **A — one entry per call, opt-in** (recommended, pending the maintainer)

### Rationale

A wins when an operator of a regulated application must show who used a retiring version. B wins at high traffic, where per-call rows are noise. C wins if telemetry is enough evidence.

**Class:** Dilemma

</details>

<details>
<summary><strong>9. Where the audit writer lives (Dilemma D9)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Encina.AspNetCore.Versioning` references `Encina.Security.Audit`** | One call; no new package | Every versioning user gets the audit assembly and its dependencies |
| **B) A bridge package `Encina.AspNetCore.Versioning.Audit`** | Only auditing applications pay | A package for one class |
| **C) A hook `IDeprecatedApiVersionObserver` in the versioning package; the application writes the record** | No reference at all | The issue's "record through the audit stores" is left to the application |

### Chosen Option: **A — reference the audit package** (recommended, pending the maintainer)

### Rationale

A wins when the package set should stay small and the audit assembly is cheap. B wins when the dependency set of the versioning package must stay as #192 plans it. C wins if the audit format is the application's own. Under B or C, re-cut Phase 4.

**Class:** Dilemma

</details>

<details>
<summary><strong>10. When the audit entry is written and what a failed write does (Dilemma D10)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Before the endpoint runs, following `OperationAuditOptions.FailureMode` (default `FailClosed`: a failed write rejects the request); only calls the tenant gate admitted** | Same guarantee as the audit pipeline behavior; no served call goes unrecorded | An audit outage stops deprecated-version traffic; the entry has no outcome of the call |
| **B) After the response, never rejecting** | No availability impact; the entry can carry the status code | Under `FailClosed` the setting cannot be honoured |

### Chosen Option: **A — before, honouring the failure mode** (recommended, pending the maintainer)

### Rationale

A wins when the record is evidence. B wins when the record is statistics and availability matters more.

**Class:** Dilemma

</details>

<details>
<summary><strong>11. Which caller data the entry holds (Dilemma D11)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The caller fields other operation audit entries take from the request context: user, tenant, correlation id, IP address, user agent** | Anonymous callers can still be identified; same shape as the rest of the trail | More personal data |
| **B) User, tenant and correlation id only** | Data minimisation | Anonymous callers cannot be told apart |

### Chosen Option: **A — same caller fields as other entries** (recommended, pending the maintainer)

### Rationale

A wins when the purpose is to contact or find whoever still calls. B wins when the application has a lawful basis for identified callers only.

**Class:** Dilemma

</details>

<details>
<summary><strong>12. Everything is opt-in with its own registration</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Each feature that ships gets its own opt-in registration, registering what it resolves** (under the recommended options: `AddEncinaApiVersionCacheKeys()`, `AddEncinaTenantApiVersionPolicy<TPolicy>()`, `AddEncinaDeprecatedApiVersionAudit()`) | No cost until asked for; provable with `ValidateOnBuild` | One call per feature |
| **B) All of them switched on by `AddEncinaApiVersioning`** | One call | Behaviour and cost the application did not ask for |

### Chosen Option: **A — one opt-in registration each**

### Rationale

Only A keeps the features opt-in and each registration complete.

**Class:** Settled
**Settled by:** AGENTS.md section 1 (pay-for-what-you-use) and section 3 (registration completeness)

</details>

<details>
<summary><strong>13. Any tenant version gate Encina ships fails closed</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) No tenant, or a policy `Left`, denies; the only opt-out is explicit and logged** | A missing context never widens access | A wrongly ordered pipeline denies every versioned call |
| **B) Allow when there is no tenant or the lookup fails** | Better availability | A restricted tenant gets through whenever the lookup fails |

### Chosen Option: **A — fail closed**

### Rationale

The rule is stated for compliance and security gates; a version restriction per tenant is an access gate.

**Class:** Settled
**Settled by:** AGENTS.md section 3 (compliance and security gates fail closed; SPEC-002 DEC-006)

</details>

<details>
<summary><strong>14. The audit entry holds no payload, path value or query string</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Record the version and the route pattern only (`orders/{id}`)** | No identifiers or payload copied into the trail | Cannot tell which object was read |
| **B) Record the raw path, query and body** | Full detail | Copies personal data the question "who still calls this version" does not need |

### Chosen Option: **A — version and route pattern**

### Rationale

The purpose of the record is the caller and the version; anything else exceeds it.

**Class:** Settled
**Settled by:** GDPR Art. 5(1)(c) (data minimisation)

</details>

<details>
<summary><strong>15. Any policy contract Encina ships returns Either</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `ValueTask<Either<EncinaError, T>>`, where Design Choice 6 decides `T`** | Lookup failures are values with a code and a category | Callers match the result |
| **B) `ValueTask<T>` with exceptions for failures** | Shorter signature | Exceptions as control flow |

### Chosen Option: **A — Either**

### Rationale

Encina operations return `Either`. `T` is `bool` under Design Choice 6 option A and a decision value carrying the sunset date under option C.

**Class:** Settled
**Settled by:** AGENTS.md section 3 (Railway Oriented Programming, ADR-001)

</details>

---

## Implementation Phases

Each phase is one pull request, builds alone and lands in order. Phase 1 needs nothing from #192. Phases 2 to 5 need the #192 package, `IApiVersionContext`, middleware, diagnostics, the `ApiVersioning` EventId range and the contract and integration test project references (#192 Phases 1 to 3). Before starting each phase, read the maintainer's answers to the Dilemmas it names. Names and paths of the #192 package are those of its plan; if the merged code differs, follow the code.

### Phase 1: Key discriminator in the core and the caching behaviors (pull request 1, 15 files, about 500 lines)

<details>
<summary>Tasks</summary>

1. `src/Encina/Abstractions/IRequestKeyDiscriminator.cs`: namespace `Encina`; `public interface IRequestKeyDiscriminator { string? GetDiscriminator(Type requestType); }`. XML docs: called once per cached request; returns null or empty when the request has nothing to separate by; must be safe as a singleton.
2. `src/Encina/PublicAPI.Unshipped.txt`.
3. `src/Encina.Caching/KeyGeneration/CacheKeyDiscriminator.cs`: `internal static class` with `string Append(string key, Type requestType, IReadOnlyList<IRequestKeyDiscriminator> discriminators)` (non-empty values, sorted ordinally, joined with `,`, escaped with `CacheKeyRedactor.EscapeSegment`, suffix `:d:{values}`; unchanged key when there are none) and `string AllPattern(string pattern)` returning `{pattern}:d:*`.
4. `src/Encina.Caching/Behaviors/QueryCachingPipelineBehavior.cs`: new optional constructor parameter `IEnumerable<IRequestKeyDiscriminator>? discriminators = null`; append to the generated key before redaction and lookup.
5. `src/Encina.Caching/Behaviors/CacheInvalidationPipelineBehavior.cs`: always remove (and broadcast) `AllPattern(pattern)` after `pattern`, in the immediate and the delayed path, whether or not a discriminator is registered in this process (D4 option A; no constructor change).
6. `src/Encina.Caching/PublicAPI.Unshipped.txt`: the changed constructor signature of the query caching behavior.
7. `.github/coverage-manifest/Encina.Caching.json`.
8. `.github/coverage-manifest/Encina.json`.
9. `tests/Encina.UnitTests/Caching/KeyDiscriminatorBehaviorTests.cs`: key suffix, no discriminator keeps today's key, null and empty values ignored, order independence, invalidation removes both patterns with no discriminator registered, delayed invalidation.
10. `tests/Encina.GuardTests/Caching/KeyDiscriminatorBehaviorGuardTests.cs`: the query caching constructor with null discriminators succeeds; one `Handle` with and without a discriminator, and one invalidation.
11. `tests/Encina.PropertyTests/Caching/CacheKeyDiscriminatorProperties.cs`: every appended key matches `AllPattern` of its base key; different values never give the same key; separator characters in a value cannot forge a segment.
12. `changelog.d/4845-cache-key-discriminator.added.md`.
13. `tests/Encina.UnitTests/Caching/CacheInvalidationPipelineBehaviorTests.cs`: expected removals now include the second pattern.
14. `tests/Encina.UnitTests/Caching/CacheInvalidationBroadcastTests.cs`: the same for broadcasts.
15. `tests/Encina.UnitTests/Caching/CacheLogRedactionTests.cs`: the same for the logged patterns.

| File | unit | guard | contract | property | integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `KeyGeneration/CacheKeyDiscriminator.cs` | 100 | 60 | 0 | 90 | 0 | Pure string logic; guard tests reach it through the behaviors |
| `Behaviors/QueryCachingPipelineBehavior.cs` | 98 | 20 | 75 | 0 | 0 | Existing targets, not lowered |
| `Behaviors/CacheInvalidationPipelineBehavior.cs` | 100 | 28 | 0 | 0 | 0 | Existing targets, not lowered |
| `Encina/Abstractions/IRequestKeyDiscriminator.cs` | 0 | 0 | 0 | 0 | 0 | Interface, no executable code |

Integration targets rise in Phase 2, which holds the integration tests.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina (.NET 10, nullable). Issue #4845, plan docs/plans/api-versioning-followups-implementation-plan-4845.md. Read the maintainer's answers to D1 to D4. If D2 or D3 is not option A, or D1 is C, stop: re-plan. If D4 is B, make the second removal conditional on the flag or a registered discriminator and document the requirement; if D4 is C, stop: re-plan.
TASK: Execute the "Tasks" list of Phase 1: IRequestKeyDiscriminator in Encina and its use by QueryCachingPipelineBehavior and CacheInvalidationPipelineBehavior.
KEY RULES: no change to keys when no discriminator is registered; no new log events; the ICacheProvider contract and the 8 providers are unchanged (keys are opaque strings); DI with no discriminator must resolve under ValidateOnBuild and ValidateScopes; PublicAPI files updated; zero warnings; CRAP <= 10 per changed method; at most 15 files. Check whether the #746 pull requests changed these behaviors first.
REFERENCE FILES: src/Encina.Caching/Behaviors/; src/Encina.Caching/KeyGeneration/; src/Encina.Caching/ServiceCollectionExtensions.cs; .github/coverage-manifest/Encina.Caching.json.
```

</details>

### Phase 2: Version discriminator, eight caching providers and idempotency behaviour (pull request 2, 12 files, about 600 lines)

<details>
<summary>Tasks</summary>

1. `src/Encina.AspNetCore.Versioning/ApiVersionKeyDiscriminator.cs`: `internal sealed class ApiVersionKeyDiscriminator(IApiVersionContext versions) : IRequestKeyDiscriminator`; returns `apiversion={CurrentVersion}` or null (D1 option A ignores `requestType`).
2. `src/Encina.AspNetCore.Versioning/ApiVersioningServiceCollectionExtensions.cs`: `IServiceCollection AddEncinaApiVersionCacheKeys(this IServiceCollection services)` with `TryAddEnumerable` and the registrations the discriminator resolves.
3. `src/Encina.AspNetCore.Versioning/PublicAPI.Unshipped.txt`.
4. `.github/coverage-manifest/Encina.AspNetCore.Versioning.json`.
5. `.github/coverage-manifest/Encina.Caching.json`: integration target 60 for both caching behaviors.
6. `tests/Encina.UnitTests/AspNetCore/Versioning/ApiVersionKeyDiscriminatorTests.cs`, including the `ValidateOnBuild` and `ValidateScopes` provider.
7. `tests/Encina.GuardTests/AspNetCore/Versioning/ApiVersionKeyDiscriminatorGuardTests.cs`: null `services`; the discriminator resolved without a request returns null.
8. `tests/Encina.ContractTests/AspNetCore/Versioning/RequestKeyDiscriminatorContractTests.cs`: resolved from a real provider, null without a version, stable and non-empty with one, singleton-safe.
9. `tests/Encina.IntegrationTests/AspNetCore/Versioning/ApiVersionCacheKeyIntegrationTests.cs` (TestHost, memory cache): one request type served by two versions gives two entries; a command invalidates both; with distributed idempotency, the same key and request type under another version replays the stored response (pins D5 option C for a shared type only; it proves nothing about reuse across request types).
10. `tests/Encina.IntegrationTests/Infrastructure/Caching/DiscriminatedKeyInvalidationIntegrationTests.cs` (`RedisFixture` collection style of the folder): `pattern:d:*` removes suffixed keys for the Memory, Hybrid and Redis providers and for the Garnet, Valkey, Dragonfly and KeyDB registrations (each resolves `RedisCacheProvider`; same Redis container). Memcached is not implemented ([#277](https://github.com/dlrivada/Encina/issues/277)): record it in the file.
11. `tests/Encina.IntegrationTests/Encina.IntegrationTests.csproj`: references to the four Redis-compatible packages.
12. `changelog.d/4845-api-version-cache-keys.added.md`.

| File | unit | guard | contract | property | integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `ApiVersionKeyDiscriminator.cs` | 100 | 60 | 60 | 0 | 90 | One method with two branches; internal type reached through the registration |
| `ApiVersioningServiceCollectionExtensions.cs` | 95 | 90 | 60 | 0 | 80 | Targets of #192, contract raised by task 8 |

`QueryCachingPipelineBehavior.cs` and `CacheInvalidationPipelineBehavior.cs`: integration 60 (tasks 9 and 10 run both).

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Phase 1 of docs/plans/api-versioning-followups-implementation-plan-4845.md and #192 pull requests 1 to 3 are merged. Read the maintainer's answers to D1 and D5.
TASK: Execute the "Tasks" list of Phase 2. If D5 is A or B, stop before task 9's idempotency case: the idempotency part must be re-planned. If #192 D7 is not option A, stop: a request that sends no version would share the unversioned key. If D1 is B, the discriminator reads the ApiVersionAttribute instances of requestType (cached per type) and returns null when there are fewer than two.
KEY RULES: no change in Encina.Messaging; no provider-specific code; integration tests use the shared collection fixtures; Shouldly through Encina.Testing.Shouldly; [Trait("Category", "Integration")]; at most 15 files. Note #2402 (HybridCacheProvider removes only tracked keys): assert within one instance.
REFERENCE FILES: src/Encina.AspNetCore.Versioning/; src/Encina.Caching/Behaviors/DistributedIdempotencyPipelineBehavior.cs; tests/Encina.IntegrationTests/Infrastructure/Caching/; src/Encina.Caching.Garnet/ServiceCollectionExtensions.cs.
```

</details>

### Phase 3: Tenant version policy (pull request 3, 14 files, about 650 lines)

<details>
<summary>Tasks</summary>

1. `src/Encina.AspNetCore.Versioning/Tenancy/ITenantApiVersionPolicy.cs`: `ValueTask<Either<EncinaError, bool>> IsAllowedAsync(string tenantId, ApiVersion version, CancellationToken cancellationToken)`.
2. `Tenancy/TenantApiVersionPolicyOptions.cs`: `bool AllowRequestsWithoutTenant { get; set; }` (default false, the explicit opt-out).
3. `Tenancy/ApiVersioningErrorCodes.cs`: `encina.versioning.version_not_allowed_for_tenant` (`ErrorCategory.Forbidden`).
4. `ApiVersioningMiddleware.cs`: when `CurrentVersion` is set (under #192 D7 option A it is the version that selected the endpoint, so an assumed default is gated too) and an `ITenantApiVersionPolicy` is registered, read the tenant from `IRequestContextAccessor`; deny (403 problem details, `errorCode` extension) on no tenant (unless the opt-out, logged), on `false` and on `Left`; log codes only. A policy exception is not caught (the request fails). The #192 telemetry still counts the call.
5. `ApiVersioningServiceCollectionExtensions.cs`: `IServiceCollection AddEncinaTenantApiVersionPolicy<TPolicy>(this IServiceCollection services, Action<TenantApiVersionPolicyOptions>? configure = null) where TPolicy : class, ITenantApiVersionPolicy` (`TryAddScoped`, options, and `AddEncinaRequestIdentity()`, which registers `IRequestContextAccessor`).
6. `Diagnostics/ApiVersioningLogMessages.cs`: 60552 `TenantApiVersionDenied` (Warning), 60553 `TenantApiVersionPolicyFailed` (Error, error code only), 60554 `TenantApiVersionCheckBypassed` (Warning). Inside the `ApiVersioning` range (60550-60599) that #192 registers.
7. `Diagnostics/ApiVersioningDiagnostics.cs`: `Counter<long> encina.api_versioning.tenant_rejections` tagged with `api.version` only (no tenant tag).
8. `PublicAPI.Unshipped.txt`.
9. `.github/coverage-manifest/Encina.AspNetCore.Versioning.json`.
10. `tests/Encina.UnitTests/AspNetCore/Versioning/TenantApiVersionPolicyMiddlewareTests.cs`, including the DI validation test and the no-tenant, `Left` and opt-out cases.
11. `tests/Encina.GuardTests/AspNetCore/Versioning/TenantApiVersionPolicyGuardTests.cs`.
12. `tests/Encina.ContractTests/AspNetCore/Versioning/TenantApiVersionPolicyContractTests.cs`: the middleware treats `true`, `false` and `Left` from any policy as allow, deny and deny.
13. `tests/Encina.IntegrationTests/AspNetCore/Versioning/TenantApiVersionPolicyIntegrationTests.cs` (TestHost with `UseEncinaContext` before `UseEncinaApiVersioning`): two tenants, different allowed versions; a restricted tenant that sends no version and is routed to a default it may not use is denied; a version-neutral endpoint is not gated.
14. `changelog.d/4845-tenant-api-version-policy.added.md`.

| File | unit | guard | contract | property | integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `Tenancy/ITenantApiVersionPolicy.cs` | 0 | 0 | 0 | 0 | 0 | Interface, no executable code |
| `Tenancy/TenantApiVersionPolicyOptions.cs` | 100 | 100 | 100 | 0 | 100 | One property read by registration and middleware |
| `Tenancy/ApiVersioningErrorCodes.cs` | 0 | 0 | 0 | 0 | 0 | Constants, no executable code |
| `ApiVersioningMiddleware.cs` | 95 | 70 | 60 | 0 | 85 | Targets of #192, contract and integration raised |
| `ApiVersioningServiceCollectionExtensions.cs` | 95 | 90 | 60 | 0 | 80 | Existing targets |
| `Diagnostics/ApiVersioningDiagnostics.cs` | 100 | 0 | 0 | 0 | 80 | No parameters, so no guard test targets it |
| `Diagnostics/ApiVersioningLogMessages.cs` | 0 | 0 | 0 | 0 | 0 | Source generated, no coverable lines |

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: Phase 2 of docs/plans/api-versioning-followups-implementation-plan-4845.md is merged. Read the maintainer's answers to D6 and D7. If D6 is B or C, #192 D4 chose a behavior instead of a middleware, or #192 D7 is not option A, stop: re-plan so that the gate uses the version that selected the endpoint, never only the version the client sent.
TASK: Execute the "Tasks" list of Phase 3. Under D7 option B use ErrorCategory.InvalidRequest and status 400.
KEY RULES: fail closed (AGENTS.md section 3); EncinaError.Message never reaches logs or tags; EventIds 60552-60554 packed after #192's 60550-60551 (check they are still free); [LoggerMessage]; no tenant id as a metric tag; no exception swallowed; CRAP <= 10 per changed method; at most 15 files.
REFERENCE FILES: src/Encina.AspNetCore.Versioning/ApiVersioningMiddleware.cs; src/Encina/Abstractions/IRequestContextAccessor.cs; src/Encina.AspNetCore/EncinaContextMiddleware.cs; docs/engineering/eventid-block-registry.md.
```

</details>

### Phase 4: Deprecated-version audit (pull request 4, 11 files, about 450 lines)

<details>
<summary>Tasks</summary>

1. `src/Encina.AspNetCore.Versioning/Encina.AspNetCore.Versioning.csproj`: project reference `Encina.Security.Audit`.
2. `Audit/DeprecatedApiVersionAuditor.cs`: `internal sealed class DeprecatedApiVersionAuditor(IOperationAuditStore store, IOptions<OperationAuditOptions> options, ILogger<DeprecatedApiVersionAuditor> logger, TimeProvider? timeProvider = null)`; `ValueTask<Either<EncinaError, Unit>> RecordAsync(IRequestContext? context, ApiVersion version, string? routePattern, CancellationToken cancellationToken)`. Entry: `Action = "DeprecatedApiVersionCall"`, `EntityType = "ApiVersion"`, `EntityId` = version, `Outcome = AuditOutcome.Success`, timestamps from `TimeProvider`, caller fields per D11, `Metadata["routePattern"]`.
3. `ApiVersioningMiddleware.cs`: after the tenant check, when `IsDeprecated` and the auditor is registered, write before `next`; on `Left` apply `FailureMode` (reject with 503 problem details and an `errorCode`, or continue); log the error code.
4. `ApiVersioningServiceCollectionExtensions.cs`: `IServiceCollection AddEncinaDeprecatedApiVersionAudit(this IServiceCollection services)`: `TryAddScoped` of the auditor, `TryAddSingleton<IOperationAuditStore, InMemoryOperationAuditStore>()` and `AddOptions<OperationAuditOptions>()`, so a database store registered in any order wins (`OperationAuditStoreRegistration`).
5. `Diagnostics/ApiVersioningLogMessages.cs`: 60555 `DeprecatedApiVersionAuditFailed` (Warning, error code only).
6. `PublicAPI.Unshipped.txt`.
7. `.github/coverage-manifest/Encina.AspNetCore.Versioning.json`.
8. `tests/Encina.UnitTests/AspNetCore/Versioning/DeprecatedApiVersionAuditTests.cs`: entry fields, both failure modes, an entry when no version is sent and the assumed default is deprecated, no entry for a supported version, DI validation and registration order against a store registered before and after.
9. `tests/Encina.GuardTests/AspNetCore/Versioning/DeprecatedApiVersionAuditGuardTests.cs`.
10. `tests/Encina.IntegrationTests/AspNetCore/Versioning/DeprecatedApiVersionAuditIntegrationTests.cs` (TestHost, in-memory store; the persisted stores are unchanged and keep their own tests).
11. `changelog.d/4845-deprecated-api-version-audit.added.md`.

| File | unit | guard | contract | property | integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `Audit/DeprecatedApiVersionAuditor.cs` | 95 | 60 | 0 | 0 | 80 | Internal; guard tests drive it through the registration |
| `ApiVersioningMiddleware.cs` | 95 | 70 | 60 | 0 | 85 | Existing targets |
| `ApiVersioningServiceCollectionExtensions.cs` | 95 | 90 | 60 | 0 | 80 | Existing targets |
| `Diagnostics/ApiVersioningLogMessages.cs` | 0 | 0 | 0 | 0 | 0 | Source generated, no coverable lines |

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: Phase 3 of docs/plans/api-versioning-followups-implementation-plan-4845.md is merged. Read the maintainer's answers to D8 to D11.
TASK: Execute the "Tasks" list of Phase 4. If D8 is C, drop the phase. If D8 is B, D9 is B or C, D10 is B, or #192 D7 is not option A (calls with no version sent would go unrecorded), stop: re-plan. Under D11 option B leave IpAddress and UserAgent null.
KEY RULES: no payload, path value or query string in the entry; a failed write is never silent; suppress any ambient transaction as AuditPipelineBehavior does; TimeProvider only; DI test with ValidateOnBuild and ValidateScopes; no change to any audit store; EventId 60555 inside the registered range; at most 15 files.
REFERENCE FILES: src/Encina.Security.Audit/AuditPipelineBehavior.cs; src/Encina.Security.Audit/OperationAuditEntry.cs; src/Encina.Security.Audit/DefaultOperationAuditEntryFactory.cs; src/Encina.Security.Audit/ServiceCollectionExtensions.cs; src/Encina.Security.Audit/OperationAuditStoreRegistration.cs.
```

</details>

### Phase 5: Documentation and test justifications (pull request 5, 5 files, about 150 lines)

<details>
<summary>Tasks</summary>

1. `docs/features/api-versioning.md`: sections "Caching and idempotency across versions" (including D5's behaviour and the dependency on #3437 and #3438), "Tenant version policies" (middleware order, fail closed) and "Auditing deprecated versions".
2. `src/Encina.AspNetCore.Versioning/README.md`.
3. `docs/INVENTORY.md`.
4. `tests/Encina.LoadTests/AspNetCore/Versioning/ApiVersioningFollowups.md`: load test justification.
5. `tests/Encina.BenchmarkTests/AspNetCore/Versioning/ApiVersioningFollowups.md`: benchmark justification.

Pull requests 1 to 4 say `Refs #4845`. This one says `Fixes #4845` only if, in both idempotency stores, a key reused against another request type is already refused or separated (Design Choice 5); otherwise it says `Refs #4845`, and the guide states the three outcomes of that case as open defects.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: Pull requests 1 to 4 of docs/plans/api-versioning-followups-implementation-plan-4845.md are merged.
TASK: Execute the "Tasks" list of Phase 5, describing what the code does today and which Dilemma answers it follows.
KEY RULES: documentation pages go to docs-writer; every identifier named must exist in src/; justification files follow AGENTS.md section 9; do not claim that version-scoped idempotency exists.
REFERENCE FILES: src/Encina.AspNetCore.Versioning/; src/Encina.Caching/Behaviors/; AGENTS.md.
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard | Topic | Relevance |
|----------|-------|-----------|
| IETF Idempotency-Key header draft | A reused key with a different payload is refused | Background for Design Choice 5, option B |
| RFC 9745 / RFC 8594 | `Deprecation` and `Sunset` headers | Written by the library (#192); define "deprecated" here |
| GDPR Art. 5(1)(c) | Data minimisation | Content of the audit entry |
| RFC 9457 | Problem details | Shape of the rejection responses |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| Query caching and invalidation behaviors | `src/Encina.Caching/Behaviors/` | Apply the discriminator |
| Segment escaping | `src/Encina.Caching/KeyGeneration/CacheKeyRedactor.cs` | `EscapeSegment` for the suffix |
| Redis-compatible registrations | `src/Encina.Caching.Garnet/ServiceCollectionExtensions.cs` (and Valkey, Dragonfly, KeyDB) | All resolve `RedisCacheProvider` |
| Request context accessor | `src/Encina/Abstractions/IRequestContextAccessor.cs` | Tenant and caller of the current request |
| Operation audit store | `src/Encina.Security.Audit/Abstractions/IOperationAuditStore.cs` | Record, with its existing implementations (ADO.NET, Dapper, EF Core, MongoDB, Marten, in-memory) |
| `IApiVersionContext`, middleware, diagnostics | `src/Encina.AspNetCore.Versioning/` (created by #192) | Version, deprecated flag, enforcement point |
| Error categories | `src/Encina/` (`ErrorCategory`, ADR-062) | `Forbidden` for the tenant rejection |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.AspNetCore.Versioning` | `ApiVersioning` 60550-60599, ids 60552-60555 | The range is registered by the #192 plan (which uses 60550-60551). No new range. On `origin/main` `73cef41b8` no other plan names an id in it. Re-check at implementation |
| `Encina.Caching` | none new | No new log event |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Production code and project files | 18 | Core interface, caching behaviors and helper, versioning package additions |
| Tests (including test project files) | 19 | unit, guard, contract, property, integration |
| Documentation, metadata and justifications | 20 | PublicAPI, manifests, changelog, guide, README, inventory, `.md` justifications |

Counts are per pull request touch: 15, 12, 14, 11 and 5 files.

### Test types not implemented

| Type | Reason |
|------|--------|
| Database integration (10 providers) | No store, SQL or schema changes under the recommended options; D5 options A and B would change that and are re-planned |
| Load, benchmark | A string suffix on cached requests, and a lookup in application code; no shared state in Encina. Each gets its `.md` justification (Phase 5) |

---

## Combined AI Agent Prompts

<details>
<summary>Combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina is a pre-1.0 .NET 10 CQRS library with Either<EncinaError, T>. Issue #4845 covers what the API versioning plans of #192 and #348 defer.

IMPLEMENTATION OVERVIEW: Phase 1 adds IRequestKeyDiscriminator to the core and applies it in the two caching behaviors. Phase 2 implements it in Encina.AspNetCore.Versioning and proves it on the caching providers. Phase 3 adds the fail-closed tenant version gate (EventIds 60552-60554). Phase 4 records calls to deprecated versions through IOperationAuditStore (EventId 60555). Phase 5 documents. No version-specific idempotency key under the recommended D5. One pull request per phase; read the maintainer's answers to D1 to D11 first.

KEY PATTERNS: opt-in AddEncina* with TryAdd and a ValidateOnBuild and ValidateScopes test; unchanged keys when nothing is registered; invalidation also removes pattern:d:* in every process; fail closed for the tenant gate, including calls that send no version; error codes, never messages, in logs; per-file per-flag targets as listed; at most 15 files and 1500 changed lines per pull request.

REFERENCE FILES: docs/plans/api-versioning-followups-implementation-plan-4845.md; docs/plans/api-versioning-helpers-implementation-plan-192.md; src/Encina.Caching/Behaviors/; src/Encina.Security.Audit/; AGENTS.md.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ✅ | Version-separated query cache entries and invalidation (Phases 1 and 2); the tenant policy result is not cached by Encina, the application's policy may cache |
| 2 | OpenTelemetry | ✅ | Tenant rejection counter (Phase 3); the #192 counter and tags are unchanged |
| 3 | Structured Logging | ✅ | Events 60552-60555 (Phases 3 and 4) |
| 4 | Health Checks | ❌ | No new dependency of Encina's; the audit store has its own health check |
| 5 | Validation | ❌ | No new request input: the version is already validated by the library and the tenant by the context |
| 6 | Resilience | ❌ | Encina calls no external system; resilience of a policy lookup is the application's |
| 7 | Distributed Locks | ❌ | No shared state under D8 option A (option B would need one) |
| 8 | Transactions | ✅ | The audit write runs outside any ambient transaction, as `AuditPipelineBehavior` does (Phase 4) |
| 9 | Idempotency | ✅ | Behaviour across versions of a shared type documented and pinned by a test (Design Choice 5, Phases 2 and 5); reuse across request types is open until #3437 and #3438 close it, and blocks closing #4845 |
| 10 | Multi-Tenancy | ✅ | Tenant version gate (Phase 3); tenant segment of cache keys is unchanged; the audit entry carries `TenantId` |
| 11 | Module Isolation | ❌ | Versions are declared per endpoint; the module segment of cache keys is #746 and composes with the suffix |
| 12 | Audit Trail | ✅ | Calls to deprecated versions recorded (Phase 4) |

---

## Prerequisites & Dependencies

- **#192** pull requests 1 to 3 (blocking for Phases 2 to 5) and the maintainer's answers to its D1, D2, D4 and D7: if D1 is "extend `Encina.AspNetCore`", paths move; if D2 is "copy into `IRequestContext.Metadata`", the discriminator reads that instead; if D4 is a pipeline behavior, Phases 3 and 4 are re-planned; if D7 is not option A (the version that selected the endpoint, including an assumed default), Phases 2 to 4 are re-planned, because a client could skip the tenant gate and the audit, and share cache keys, by sending no version.
- **#348**: not blocking. Under its D2 option A (one request type per version) a reused idempotency key meets the cross-type outcomes of Design Choice 5.
- **#3437** and **#3438** (epic #3452): **blocking for closing #4845** and for any claim of cross-version safety. Neither guarantees request type scoping today (both are undecided Dilemmas); Design Choice 5 option C holds only if both answers refuse or separate reuse across request types.
- **#2452**, **#3439**, **#334**: other changes to the distributed idempotency behavior; this plan changes none of it.
- **#746**: changes the generators; the suffix of Phase 1 composes with its module segment. **#3614**, **#2436**, **#2402**: existing invalidation defects that apply to suffixed keys as to any key.
- **#1164**: a version carried with background messages would let background work separate cache entries; not required.
- **#2620**: records that handler-level versioning was rejected for the CQRS core; this plan adds no version routing and the core interface knows nothing about versions.
- **#4852** (bug): the default cache key uses the simple type name, so two request types with the same name in different namespaces can share an entry. Independent of this feature, but likely with one request type per version.

---

## Next Steps

1. The maintainer answers D1 to D11 when work starts; D5 and D8 first.
2. Adversarial review marks the Settled choices (12 to 15) as verified.
3. Implement one pull request per phase, Phase 1 at any time, Phases 2 to 5 after the #192 pull requests.
