# Implementation Plan: Property-based idempotency key derivation

> **Issue**: [#319](https://github.com/dlrivada/Encina/issues/319)
> **Type**: Feature
> **Verified against**: origin/main `04ff8106a` (2026-12-10)
> **Complexity**: Low-Medium (3 phases, 3 pull requests of at most 12 files)
> **Estimated Scope**: about 300 lines of production code and 700 lines of tests and documentation

---

## Summary

Today `InboxPipelineBehavior` (`src/Encina.Messaging/Inbox/InboxPipelineBehavior.cs`) uses `IRequestContext.IdempotencyKey` as the inbox message id, and nothing derives a key from a request. The merged plans of #124, #334 and #355 leave derivation from request properties to this issue, and #124 plans the seam `IDeduplicationKeyResolver<TRequest>`.

This plan delivers `[IdempotencyKey(properties)]`, a key generator and a resolver that plugs into the #124 seam. It does not deliver:

| Part of the issue | Owner |
| --- | --- |
| The resolver seam, content hashing, scope by type, tenant and user, the reserved key prefix, the failure log | #124 (plan on `main`) |
| Inbox behavior and store changes, expiry windows | #124 |
| Distributed idempotency behavior and its key scope | #334, #3438 |
| HTTP `Idempotency-Key` handling | #355 |
| Concurrent deliveries of one key | #2401 |

Provider category: none new. Keys are computed in process and stored by the existing Inbox stores of the 10 database providers; Phase 3 proves the derived key on all 10. Affected packages: `Encina.Messaging`.

---

## Design Choices

<details>
<summary><strong>1. Where property-based derivation plugs in (Dilemma D1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) A `IDeduplicationKeyResolver<TRequest>` of #124, selected by `[IdempotencyKey]` together with `[Deduplicate(Source = Custom)]`** | One seam; hashing, tenant scope and refusal rules come from #124 | Depends on #124; the distributed cache behavior of #334 does not see the derived key |
| **B) A standalone generator that fills `IRequestContext.IdempotencyKey` before the behaviors** | Every consumer of the context key sees it | A behavior cannot replace the context for later behaviors (`RequestHandlerCallback<TResponse>` takes no argument), so it needs a new dispatch step in core |
| **C) Close the issue into #124's custom resolver; applications write their own composition** | Nothing new | Every application repeats the same encoding code |

### Chosen Option: **A — a resolver on the #124 seam** (recommended, pending the maintainer)

### Rationale

- A wins when #124 ships first and one seam should exist. B wins when the Inbox and the distributed cache behavior must both use the derived key. C wins when applications are expected to write their own composition.
- **Class:** Dilemma

</details>

<details>
<summary><strong>2. Which key formats ship (Dilemma D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Hash only** | Never exposes property values; fixed length | Stored keys are opaque to operators |
| **B) Hash and composite** | Readable keys for debugging non-personal data | Composite keys can carry personal data and can exceed the 255-character column |
| **C) Hash, composite and UUID v5** | Matches the issue; external systems get a UUID | A third format; UUID v5 is name-based SHA-1 and not time-sortable |

### Chosen Option: **A — hash only** (recommended, pending the maintainer)

### Rationale

- A wins when keys must never expose values. Under Dilemma D1 A the stored key is the #124 hash of the resolver output, so a composite format would never be visible in the Inbox; B wins when keys are also read outside the Inbox. C wins when an external system requires a UUID.
- **Class:** Dilemma

</details>

<details>
<summary><strong>3. Which key wins when the caller sends one and the type also declares derivation (Dilemma D3)</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) The caller's key** | The `Idempotency-Key` HTTP convention | A careless client can reuse one key for two operations |
| **B) The derived key** | Clients cannot choose keys | The HTTP header is ignored |
| **C) Reject when both exist and differ** | A client defect is visible | A derived hash and a client key never match, so it rejects whenever both exist |

### Chosen Option: **A — the caller's key** (recommended, pending the maintainer)

### Rationale

- A wins for HTTP APIs following the convention; B wins when clients are not trusted. C only makes sense if the caller is expected to compute the same derivation. #124 derives only for types marked with `[Deduplicate]`, so A means the resolver returns the context key when one is present and #124 hashes it like any resolver output.
- **Class:** Dilemma

</details>

<details>
<summary><strong>4. How derivation is enabled per type</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Both `[IdempotencyKey]` and `[Deduplicate(Source = Custom)]`** | #124 stays the only switch; its policy is unchanged | Two attributes on one type |
| **B) `[IdempotencyKey]` alone implies a custom source** | One attribute | Changes the #124 policy class; a second switch for the same thing |

### Chosen Option: **A — both attributes** (recommended, pending the maintainer)

### Rationale

- A wins while #124 owns the policy; a startup check reports a type with `[IdempotencyKey]` and no `Custom` source. B wins if users find the pair noisy.
- **Class:** Dilemma

</details>

<details>
<summary><strong>5. Opt-in per request type</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Only attributed types** | Pay for what you use | An attribute per type |
| **B) Every `IIdempotentRequest` derives from all public properties** | No attribute | Silently changes which requests count as duplicates |

### Chosen Option: **A — opt-in**

### Rationale

- Every feature is opt-in.
- **Class:** Settled
- **Settled by:** AGENTS.md section 1 (pay-for-what-you-use)

</details>

<details>
<summary><strong>6. A missing or unreadable key property</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Fail: a bad property name fails at registration, a null value returns a `Left`** | No weaker key is ever used | A request with a null optional property is rejected |
| **B) Skip the property** | Fewer failures | Two different operations share a key |

### Chosen Option: **A — fail closed**

### Rationale

- A weaker key silently merges distinct operations. Codes: `inbox.idempotency_property_invalid` (`ErrorCategory.Internal`, a wiring fault) at registration and `inbox.idempotency_key_part_missing` (`ErrorCategory.InvalidRequest`) per request.
- **Class:** Settled
- **Settled by:** AGENTS.md section 3 (fail closed; errors are never swallowed); issue #319 implicit choice 2

</details>

<details>
<summary><strong>7. Tenant scope of a derived key</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) The pipeline key is scoped by tenant (hashed with the tenant by #124); with tenancy on and no tenant the request is refused** | No tenant ever receives another's cached response | One refusal case |
| **B) Hash the properties only** | Shorter | Tenant B gets tenant A's response for the same business key |

### Chosen Option: **A — tenant-scoped**

### Rationale

- B discloses one tenant's response to another. Whether the user is also part of the scope is decided in #124 (its Dilemma D7). The public generator is a pure function: a caller who sets the context key from it owns the scoping, like any raw context key (#760).
- **Class:** Settled
- **Settled by:** AGENTS.md section 3 (security gates fail closed); #124 plan design choice 6

</details>

<details>
<summary><strong>8. Keys in logs</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Keys are never logged** | No personal data leaks through composite keys | Debugging needs the database |
| **B) Log generated keys for debugging** | The issue's original text | Personal data in logs |

### Chosen Option: **A — never logged**

### Rationale

- Composite keys can contain personal data.
- **Class:** Settled
- **Settled by:** AGENTS.md section 3 (no sensitive data in logs); issue #319 implicit choice 4

</details>

<details>
<summary><strong>9. How property values are combined</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Length-prefixed segments of invariant-culture values, in the declared property order** | `("ab","c")` and `("a","bc")` never collide | Slightly longer pre-image |
| **B) Join with a separator** | Readable | Values that contain the separator collide |

### Chosen Option: **A — length-prefixed**

### Rationale

- The same rule that keeps the #124 scope injective.
- **Class:** Settled
- **Settled by:** AGENTS.md section 3 (fail closed on ambiguity); #124 plan design choice 6 (segments are length-prefixed)

</details>

<details>
<summary><strong>10. A public generator besides the resolver</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Resolver only** | Smallest surface | No way to compose a key for a message sent by hand |
| **B) Also `IIdempotencyKeyGenerator` with `Generate<TRequest>` and `GenerateFromParts`** | Matches the issue's examples; used by tests and producers | A second public type |

### Chosen Option: **B — public generator** (recommended, pending the maintainer)

### Rationale

- B wins when producers outside the pipeline need the same key as the consumer; A wins when only the pipeline derives keys. `GenerateWithNamespace` is a parameter of `GenerateFromParts`, not a third method.
- **Class:** Dilemma

</details>

---

## Implementation Phases

### Phase 1: Attribute, encoding and generator (pull request 1)

<details>
<summary><strong>Tasks</strong></summary>

All in `src/Encina.Messaging/Inbox/Idempotency/`, namespace `Encina.Messaging.Inbox`:

1. `IdempotencyKeyAttribute.cs`: `[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)] public sealed class IdempotencyKeyAttribute(params string[] properties) : Attribute` with `IReadOnlyList<string> Properties` and `string? Namespace`; empty or whitespace names throw `ArgumentException`.
2. `IIdempotencyKeyGenerator.cs`: `Either<EncinaError, string> Generate<TRequest>(TRequest request)`, `Either<EncinaError, string> GenerateFromParts(string? @namespace, params object?[] parts)`.
3. `IdempotencyKeyGenerator.cs`: hash format only (`idk:` plus 64 hex characters of SHA-256 over the length-prefixed segments of Design Choice 9; fits the 255-character column); per-type accessors compiled once and cached.
4. `IdempotencyKeyErrorCodes.cs`: the two codes of Design Choice 6.
5. `PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Messaging.json`, `changelog.d/319-idempotency-keys.added.md`.
6. Tests: `tests/Encina.UnitTests/Messaging/Inbox/IdempotencyKeyGeneratorTests.cs`, `tests/Encina.GuardTests/Messaging/Inbox/IdempotencyKeyGeneratorGuardTests.cs` (attribute names, null request), `tests/Encina.PropertyTests/Messaging/IdempotencyKeyPropertyTests.cs` (determinism; different parts give different keys), `tests/Encina.ContractTests/Messaging/IdempotencyKeyGeneratorContractTests.cs`.

Targets: `IdempotencyKeyGenerator.cs` unit 100, guard 40, property 70, contract 60; `IdempotencyKeyAttribute.cs` unit 100, guard 100; interface and constants 0 (no executable lines).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina.Messaging, .NET 10 / C# 14, nullable, Railway Oriented Programming. Issue #319 derives idempotency
keys from declared request properties; docs/plans/idempotency-key-generator-implementation-plan-319.md.
TASK: Add IdempotencyKeyAttribute, IIdempotencyKeyGenerator, IdempotencyKeyGenerator and the two error codes.
KEY RULES: length-prefixed invariant-culture encoding; SHA-256; a bad property name is an error, never skipped; no
key, value or property content in any log; ADR-062 category on every new code; per-type reflection cached once.
REFERENCE FILES: src/Encina.Messaging/Inbox/InboxPipelineBehavior.cs, src/Encina/Errors/ErrorCategory.cs,
docs/plans/deduplication-strategies-implementation-plan-124.md
```

</details>

### Phase 2: Resolver and registration (pull request 2, after #124 Phase 1 and Phase 3)

<details>
<summary><strong>Tasks</strong></summary>

1. `PropertyDeduplicationKeyResolver.cs`: `public sealed class PropertyDeduplicationKeyResolver<TRequest>(IIdempotencyKeyGenerator generator) : IDeduplicationKeyResolver<TRequest>`; returns the context key when present (Design Choice 3), otherwise the generated key; a null part is a `Left`.
2. `IdempotencyKeyServiceCollectionExtensions.cs`: `AddEncinaPropertyIdempotencyKey<TRequest>(this IServiceCollection services)` and `AddEncinaPropertyIdempotencyKeys(this IServiceCollection services, params Assembly[] assemblies)`; validates attribute property names at registration; `TryAddSingleton` of the generator, `TryAddScoped` of the resolver.
3. PublicAPI, manifest, changelog, `src/Encina.Messaging/README.md`, unit tests (including a DI test with `ValidateOnBuild` and `ValidateScopes`), guard test `tests/Encina.GuardTests/Messaging/Inbox/PropertyDeduplicationKeyResolverGuardTests.cs`.

Targets: the resolver unit 100, guard 30; the registration unit 100, guard 60.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: issue #319 Phase 2. #124 provides IDeduplicationKeyResolver<TRequest> and calls it for
[Deduplicate(Source = Custom)] types, hashing the result with request type, tenant and user.
TASK: Add PropertyDeduplicationKeyResolver<TRequest> and the two registration extensions.
KEY RULES: TryAdd registrations; names validated at registration; the context key wins; no new log id (the #124 log
records a resolution failure with the error code).
REFERENCE FILES: src/Encina.Messaging/Inbox/ (after #124), tests/Encina.UnitTests/Messaging/Inbox
```

</details>

### Phase 3: All-providers proof (pull request 3)

<details>
<summary><strong>Tasks</strong></summary>

1. `tests/Encina.IntegrationTests/Messaging/InboxPipelineScenario.cs`: a scenario where two sends of the same business values with no context key run the handler once, a different value runs it again, and two tenants with equal values each run it.
2. One call from each of the 10 provider inbox test classes (ADO.NET, Dapper and EF Core on SqlServer, PostgreSQL and MySQL, and MongoDB). 11 files in total; coordinate with the #124 scenario pull request, which edits the same files.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: issue #319 Phase 3. InboxPipelineScenario is called by the 10 database provider inbox test classes.
TASK: Add the derived-key scenario and one fact per provider class.
KEY RULES: shared [Collection] fixtures, ClearAllDataAsync in InitializeAsync, no per-class database fixtures.
REFERENCE FILES: tests/Encina.IntegrationTests/Messaging/InboxPipelineScenario.cs
```

</details>

---

## Research

### Standards and Specifications

| Standard | Relevance | Where |
| --- | --- | --- |
| IETF draft `Idempotency-Key` header | Caller key wins (choice 3) | #355 owns the header |
| ADR-001, ADR-006 | Failures are `Either` | Generator and resolver |
| ADR-062 | Error categories | `Internal` and `InvalidRequest` codes |
| ADR-018 | Cross-cutting evaluation | Matrix below |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
| --- | --- | --- |
| `InboxPipelineBehavior`, `InboxOrchestrator` | `src/Encina.Messaging/Inbox/` | Unchanged by this plan |
| `IDeduplicationKeyResolver<TRequest>`, `IContentHasher` | #124 (planned) | Seam and scoped hashing |
| `RequestContext.IdempotencyKey` | `src/Encina/` | Caller key |
| `InboxPipelineScenario` | `tests/Encina.IntegrationTests/Messaging/` | Provider proof |

### Event ID Allocation

| Package | Range | Notes |
| --- | --- | --- |
| `Encina.Messaging` | none | The #124 plan logs a key resolution failure (14002 in its `MessagingDeduplication` range); this plan adds no log message |

### Estimated File Count

| Category | Files | Notes |
| --- | --- | --- |
| Production, new | 6 | Attribute, generator, codes, resolver, registration |
| Production, modified | 0 | No existing behavior changes |
| Tests | 16 | Unit, guard, property, contract, 11 integration files |
| Docs and metadata | 6 | PublicAPI, manifest, changelog, README |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10 / C# 14, pre-1.0, Railway Oriented Programming; the Inbox deduplicates on
IRequestContext.IdempotencyKey. #124 adds the custom key resolver seam.

IMPLEMENTATION OVERVIEW: PR1 attribute and generator, PR2 resolver on the #124 seam and registration, PR3 the
derived-key scenario on the 10 database providers.

KEY PATTERNS: fail closed on a missing property or tenant; length-prefixed SHA-256; keys never logged; opt-in.

REFERENCE FILES: src/Encina.Messaging/Inbox/InboxPipelineBehavior.cs,
docs/plans/deduplication-strategies-implementation-plan-124.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
| --- | --- | --- | --- |
| 1 | Caching | ❌ | Key generation is stateless; the cache behavior is #334 |
| 2 | OpenTelemetry | ❌ | The #124 deduplication counter and tags cover derived keys |
| 3 | Structured Logging | ❌ | The #124 log records resolution failures; this plan adds none and never logs keys |
| 4 | Health Checks | ❌ | No external dependency |
| 5 | Validation | ✅ | Attribute names validated at registration, null parts rejected per request |
| 6 | Resilience | ❌ | Pure computation |
| 7 | Distributed Locks | ❌ | Stateless; concurrent deliveries are #2401 |
| 8 | Transactions | ❌ | No data change |
| 9 | Idempotency | ✅ | Core purpose |
| 10 | Multi-Tenancy | ✅ | Tenant in the hashed scope through #124 |
| 11 | Module Isolation | ❌ | Module-scoped message ids are #761 |
| 12 | Audit Trail | ❌ | No compliance event |

## Prerequisites & Dependencies

| Item | Kind | Needed by |
| --- | --- | --- |
| #124 Phases 1 and 3 | Blocks | Phases 2 and 3 |
| #760 | Related | Tenant column of the inbox |
| #3438 | Related | Key scope of the distributed behavior |

## Next Steps

1. The maintainer answers D1 to D3 and the pending choices 4 and 10.
2. Open pull request 1; it does not wait for #124.
