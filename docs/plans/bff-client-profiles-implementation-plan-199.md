# Implementation Plan: BFF client profiles on top of `Encina.BFF`

> **Issue**: [#199](https://github.com/dlrivada/Encina/issues/199) - [FEATURE] BFF Pattern Support (Backend for Frontend)
> **Type**: Feature
> **Complexity**: Medium (4 pull requests, after #383, no database provider)
> **Estimated Scope**: ~350-450 lines of production code, ~700-900 lines of tests

---

## Summary

#199 and #383 describe one pattern. The plan of #383 (`docs/plans/bff-api-gateway-implementation-plan-383.md`, on `main`) already owns aggregation: contracts, parallel fan-out with timeouts, optional steps (partial results), `[BffRoute]`, `MapBff(clientType)`, DI, diagnostics and the backend health check. **This plan does not repeat any of it.** It covers only what #199 asks and #383 does not design: a client profile per client type, response shaping per client type, and cache entries that never cross client types.

| #199 item | Owner |
|-----------|-------|
| `IBffRequest` / `IBffAggregator`, aggregator base, fluent builder | #383 (`IResponseAggregator<T>`, `BffAggregator<TRequest,TResponse>`, `AggregationBuilder`) |
| Parallel aggregation, timeout, partial results | #383 phases 2 and 5, its Dilemmas D2 and D6 |
| Combining queries outside a gateway | #342 |
| Idempotency of forwarded writes; gateway audit | #3620; #3619 |
| Client detection | This plan, choice 2 |
| Configuration per client type | This plan, choice 3 |
| Response transformers per client type | This plan, choices 4 and 5 |
| Client-aware caching | This plan, choice 6 |
| Realtime flag | #189 (SSE) and #194 / #3377 (SignalR); not here |

Facts checked on `origin/main` (`6e779becf`): no `src/Encina.BFF`; none of the types above exists. `IRequestKeyDiscriminator` does not exist either; the plan of #4845 proposes it. The issue's handler sample is outdated (`IEncina.Send` returns `ValueTask<Either<EncinaError,T>>`, and its `Match` that drops errors is what #383 choice 2 replaces).

**Standards**: Backends for Frontends pattern; RFC 9457; ADR-062.

**Affected packages**: `Encina.BFF` (created by #383). `Encina.AspNetCore` and `Encina.Caching` are not changed.

**Provider category**: none. Caching goes through the existing behavior and `ICacheProvider`, so all 8 cache providers work with no provider code.

**Test types**: unit, guard, contract (one new public interface), integration (TestServer). Property tests: one invariant (two client types never share a cache key). Load and benchmark: covered by the #383 suites; justification files in Phase 3.

---

## Design Choices

<details>
<summary><strong>1. What becomes of #199 next to #383 (Dilemma D1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Fold the client-profile layer into #383 as a further sub-issue and close #199** | One owner of one package; matches the recommendation of #383 D4 | #383 grows |
| **B) Keep #199 open, narrowed to the client-profile layer** | #383 stays as planned; this layer can ship later | Two open issues named "BFF" |
| **C) Close #199 and drop the layer** | Smallest 1.0 surface; applications shape responses with one query type per client | Response transformers and per-client configuration are never offered |

### Chosen Option: **A - fold into #383** (recommended, pending the maintainer)

### Rationale

This is the question of #383 Dilemma D4 seen from the other issue, and one answer settles both. A wins because the layer lives entirely inside `Encina.BFF`. B wins if #383 must stay small; C if one query per client is enough. Under C this plan is not implemented.

- Class: Dilemma

</details>

<details>
<summary><strong>2. Source of the client type</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Only the mapped group (`MapBff("mobile")`)** | The caller cannot choose a profile; nothing to detect; no unknown client at run time | One URL space per client type |
| **B) Detect it per request from a header, the User-Agent or a claim, as the issue asks** | One URL for all clients | Closed by #383 choice 7; a header lets any caller claim any profile |

### Chosen Option: **A - the mapped group**

### Rationale

The #383 plan already decided this: the client type comes from the mapping, never from a header, for every answer of its D1 and D5. This plan does not reopen it, so the issue's "client detection" item is met by the mapping. Reopening it (for example for a claim of the authenticated principal) means amending #383 first.

- Class: Settled
- Settled by: #383 plan, design choice 7 (`docs/plans/bff-api-gateway-implementation-plan-383.md`); `EncinaAspNetCoreOptions.TrustTenantIdHeader` (a client-chosen identity hint is refused by default)

</details>

<details>
<summary><strong>3. Which settings a client profile holds (Dilemma D3)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A profile holds its name and its transformers only; compression, cache duration and payload limits stay with ASP.NET Core and `[Cache]`** | No second way to configure what the host and the caching package already configure | Three keys of the issue's sample are not offered |
| **B) Add `MaxPayloadSize` (warn or fail), `EnableCompression`, `DefaultCacheDuration`** | The sample of the issue as written | Each needs behavior of its own: response buffering, compression of authenticated responses, a TTL override the caching behavior does not accept today |
| **C) Add only `MaxPayloadSize` as a warning with a metric** | Catches a mobile payload growing | Needs the serialized size, so serialization is measured in the endpoint |

### Chosen Option: **A - name and transformers** (recommended, pending the maintainer)

### Rationale

A wins while no consumer needs per-client limits. C wins for mobile teams with a size budget; B if per-client TTL is a requirement. `EnableRealtime` is not a BFF setting under any option: realtime delivery belongs to #189 and #194.

- Class: Dilemma

</details>

<details>
<summary><strong>4. How a response is shaped per client (Dilemma D4)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A typed `IBffResponseTransformer<TResponse>` registered for a client type, run by the endpoint after `Send`** | One composed query and one cache entry shape; transformers are unit-testable | The response type of the route varies by client, which OpenAPI metadata must declare |
| **B) No transformer: one query and aggregator per client type** | Nothing new; types are explicit | Aggregation steps are written once per client |
| **C) The aggregator receives the client type and branches** | No new interface | Presentation logic mixes into composition; every cached entry depends on the client |

### Chosen Option: **A - typed transformer** (recommended, pending the maintainer)

### Rationale

A wins when clients share data and differ in shape. B wins when they differ in which backends they call. C is the smallest change for one or two small differences. Under every option, shaping is not a security boundary: authorization decides what a caller may read.

- Class: Dilemma

</details>

<details>
<summary><strong>5. A route whose client type has no transformer (Dilemma D5)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The composed response is returned as it is** | Clients that need the full shape register nothing | A forgotten registration returns the larger shape |
| **B) A profile may declare `RequireTransformer`; a mapped route without one fails at startup** | A forgotten registration cannot ship | One more flag; off by default or noisy |

### Chosen Option: **A - pass through** (recommended, pending the maintainer)

### Rationale

Because shaping is not a security boundary, the full shape is what the caller is already allowed to read. B wins for strict payload contracts per client.

- Class: Dilemma

</details>

<details>
<summary><strong>6. Keeping cache entries apart per client type (Dilemma D6)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Register an `IRequestKeyDiscriminator` (the extension point the #4845 plan proposes) that returns the client type of the current BFF route** | No caching code in the BFF; works for every cache provider | Depends on #4845; splits entries even for responses that do not vary |
| **B) The composed query carries `ClientType` as a property, so the existing key differs** | Works today | Every query must remember it; forgetting it serves one client's entry to another |
| **C) No separation: transformers run after the cache, and aggregators never read the client type** | Best hit rate; nothing to add | The rule is a convention that nothing enforces |

### Chosen Option: **A - discriminator** (recommended, pending the maintainer)

### Rationale

A wins when any aggregator or step may vary by client. C wins if the maintainer makes the client type invisible to aggregators; B if #4845 is not delivered. #383 passes `BffContext.ClientType` to the adapter, so a client-dependent step is possible and unseparated entries are a real risk.

- Class: Dilemma

</details>

<details>
<summary><strong>7. A route group naming an unregistered profile (Dilemma D7)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) When profiles are used, `MapBff` with an unregistered name throws at startup** | A typo cannot silently drop shaping | Every mapped name must be registered |
| **B) Fall back to no profile** | Nothing to register | A typo changes the response with no signal |

### Chosen Option: **A - throw at startup** (recommended, pending the maintainer)

### Rationale

A wins where a typo must not reach production. B wins where only some client groups need a profile and the others are mapped without registration. Shaping is not a security boundary, so no rule decides it. Applications that register no profile are unaffected under both.

- Class: Dilemma

</details>

<details>
<summary><strong>8. Where the code lives</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Folder `Clients/` inside the package #383 creates** | No new package; opt-in by registering a profile | Follows #383's package split whatever it is |
| **B) A new package for profiles** | Smaller core of the BFF | A package for a few types |

### Chosen Option: **A**

### Rationale

Profiles act only inside BFF endpoint mapping. The issue's `Encina.AspNetCore.BFF` name is superseded by the package of #383.

- Class: Trivial
- Settled by: AGENTS.md section 1 (pay for what you use: opt-in registration)

</details>

---

## Implementation Phases

Written for the recommended options. Nothing starts before the sub-issues S1 to S5 of #383 are merged and #383's D1, D3 and D5 are answered; if they differ from its recommendations, re-plan. Type names of `Encina.BFF` below are those of that plan.

### Phase 1: Client profiles (PR 1, up to 12 files)

<details>
<summary><strong>Tasks</strong></summary>

1. `Clients/BffClientProfile.cs`: `public sealed class BffClientProfile(string name)`.
2. `BffOptions.cs` (modify): `BffOptions RegisterClient(string name, Action<BffClientProfile>? configure = null)`; names unique, ordinal-ignore-case.
3. `Clients/BffClientMetadata.cs`: `internal sealed record BffClientMetadata(string ClientType)`, added to the group by `MapBff`.
4. `Routing/BffEndpointExtensions.cs` (modify): add the metadata; throw `InvalidOperationException` for an unregistered name when at least one profile is registered (choice 7).
5. `BffOptionsValidator.cs` (modify): rejects empty or duplicate names.
6. `PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.BFF.json`.
7. Tests: `BffClientProfileTests.cs` (unit), additions to the BFF guard tests, DI test with `ValidateOnBuild` and `ValidateScopes`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Issue #199, client profiles on Encina.BFF (created by #383). Dilemmas D1 and D3-D7 must be answered first.
TASK: Execute the Phase 1 "Tasks" list.
KEY RULES: opt-in; the client type comes from the mapped group only (#383 choice 7); unregistered names fail at startup (D7); guard tests in Encina.GuardTests; CRAP <= 10; at most 15 files and 1500 lines.
REFERENCE FILES: docs/plans/bff-api-gateway-implementation-plan-383.md, src/Encina.BFF (Routing, BffOptions)
```

</details>

### Phase 2: Response transformers (PR 2, 15 files)

<details>
<summary><strong>Tasks</strong></summary>

1. `Clients/IBffResponseTransformer.cs`: `public interface IBffResponseTransformer<in TResponse> { ValueTask<Either<EncinaError, object>> TransformAsync(TResponse response, CancellationToken cancellationToken); }`.
2. `Clients/BffClientProfile.cs` (modify): `BffClientProfile Transform<TResponse, TTransformer>() where TTransformer : class, IBffResponseTransformer<TResponse>`; one transformer per response type and client, a second registration throws.
3. `Clients/BffResponseShaper.cs`: `internal sealed class` resolving the transformer from the request scope. `Left` from a transformer returns that error; an exception becomes `encina.bff.transformation_failed` (`Internal`), logged through `ForLogging()`. A registered transformer that cannot be resolved is the same failure, never a pass-through.
4. `ServiceCollectionExtensions.cs` (modify): `AddEncinaBFF` runs the `Action<BffOptions>` on an instance at registration time to read the declared transformers (an `IOptions` callback alone runs too late to register services), then registers the shaper and those transformers (`TryAddScoped`).
5. `Routing/BffEndpointExtensions.cs` (modify): shape a `Right` before writing; `Left` still goes to `ToProblemDetails`.
6. `BffErrors.cs` (modify): the new code. `Diagnostics/BffLog.cs` (modify): 6859 transformation failed (error code and client type only), 6860 response transformed (Debug). `Diagnostics/BffDiagnostics.cs` (modify): span `encina.bff.transform`, counter `encina.bff.transformations` (tags `client_type`, `outcome`).
7. `PublicAPI.Unshipped.txt`, manifest, changelog fragment `199-bff-client-profiles.added.md`.
8. Tests: `BffResponseShaperTests.cs` (unit, including a `ValidateOnBuild` and `ValidateScopes` registration with a declared transformer), `BffResponseTransformerContractTests.cs` (contract), additions to guard and to the #383 TestServer integration test (two client groups, two shapes, a failing transformer).

The list is exactly 15 files (8 production, `PublicAPI`, manifest, changelog, 4 test files). If one more is needed, `BffDiagnostics.cs` and its span and counter move to Phase 4.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: Profiles exist (Phase 1). The #383 endpoint sends the composed query through IEncina and renders Left with ToProblemDetails.
TASK: Execute the Phase 2 "Tasks" list.
KEY RULES: transformation runs after Send, so the cache holds the untransformed response; a failed or unresolvable transformer fails the request; no EncinaError.Message in logs or tags; no payload in telemetry; contract tests run a real transformer through the real shaper.
REFERENCE FILES: src/Encina.AspNetCore/ProblemDetailsExtensions.cs, src/Encina.BFF/Routing/BffEndpointExtensions.cs
```

</details>

### Phase 3: Documentation (PR 3, up to 6 files)

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.BFF/README.md` and the BFF guide of #383 (`docs-writer`): profiles, transformers, that shaping is not authorization, compression and size limits as host configuration. It warns that until Phase 4 ships, a client-dependent step or aggregator marked `[Cache]` can serve one client type's entry to another, so such requests must not be cached.
2. `docs/INVENTORY.md` row, `ROADMAP.md` entry for #199.
3. `tests/Encina.LoadTests/BFF/BffClientProfiles.md` and `tests/Encina.BenchmarkTests/BFF/BffClientProfiles.md`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: Profiles and transformers are done. Cache entries are not yet separated per client type.
TASK: Execute the Phase 3 "Tasks" list.
KEY RULES: documentation in English with no hand-typed figures; state the caching warning plainly.
REFERENCE FILES: src/Encina.BFF/README.md, AGENTS.md section 9 (justification file format)
```

</details>

### Phase 4: Cache separation (PR 4, up to 10 files)

<details>
<summary><strong>Tasks</strong></summary>

1. Precondition: `IRequestKeyDiscriminator` is on `main` (#4845).
2. `Clients/BffClientKeyDiscriminator.cs`: `internal sealed class ... : IRequestKeyDiscriminator`; reads `BffClientMetadata` from `IHttpContextAccessor`, returns `bffclient={name}` or null outside a BFF route.
3. `ServiceCollectionExtensions.cs` (modify): `TryAddEnumerable` of the discriminator when a profile is registered; `AddHttpContextAccessor`.
4. Tests: unit (value and null), guard, property (distinct client types give distinct keys), integration (`[Cache]` composed query: two client groups produce two entries and two backend calls), manifest.
5. README and guide (modify, `docs-writer`): describe the separation and remove the Phase 3 warning; changelog fragment.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: Profiles, transformers and documentation are done. Cache keys must not cross client types.
TASK: Execute the Phase 4 "Tasks" list. If IRequestKeyDiscriminator is not on main, stop and report.
KEY RULES: no caching logic in the BFF beyond the discriminator; the discriminator never reads a request header.
REFERENCE FILES: docs/plans/api-versioning-followups-implementation-plan-4845.md, src/Encina.Caching/Behaviors/QueryCachingPipelineBehavior.cs
```

</details>

### Per-file coverage targets

In `.github/coverage-manifest/Encina.BFF.json` (`-` = flag not applicable). Files that #383 creates keep its targets; rows here are new files.

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|:----:|:-----:|:--------:|:--------:|:-----------:|---------------|
| `Clients/BffClientProfile.cs` | 95 | 50 | - | - | - | Guard tests reach the name check and the registration entry; duplicate handling is unit work |
| `Clients/BffClientMetadata.cs` | 90 | 0 | - | - | - | A positional record with no argument checks |
| `Clients/IBffResponseTransformer.cs` | 0 | 0 | 0 | - | - | Interface with no executable code; contract tests drive implementations through the shaper |
| `Clients/BffResponseShaper.cs` | 95 | 20 | 80 | - | 70 | Constructor dependency checks are guard work; every failure branch has a unit case |
| `Clients/BffClientKeyDiscriminator.cs` | 95 | 20 | - | 80 | 70 | Constructor dependency check only for guard; value, null and distinct keys elsewhere |

Internal types are visible to `Encina.GuardTests`: the #383 plan gives `Encina.BFF` `InternalsVisibleTo` for the five test projects (its Phase 1 task 1).

---

## Research

### Relevant Standards & Specifications

| Standard | Reference | Relevance |
|----------|-----------|-----------|
| Backends for Frontends | Azure Architecture Center | One backend shape per client |
| RFC 9457 | Problem Details | Failure of a transformation |
| ADR-001, ADR-006, ADR-062 | `docs/architecture/adr/` | `Either` and error categories |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `Encina.BFF` | Planned, #383 plan | Aggregation, routing, options, diagnostics |
| `QueryCachingPipelineBehavior`, `ICacheKeyGenerator` | `src/Encina.Caching/Behaviors`, `Abstractions` | Caches composed queries; keys include tenant by default |
| `IRequestKeyDiscriminator` | Planned, #4845 plan | Separation by client type |
| `ToProblemDetails` | `src/Encina.AspNetCore/ProblemDetailsExtensions.cs` | Error rendering |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.BFF` | `EventIdRanges.BFF` (6850-6879, planned by #383 inside the `reserved-pre-zone` block 6850-6899) | ids 6859-6860, packed after #383's 6850-6858. No new range. If #383 registers a different range, use its next free ids |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Production, new | 5 | `Clients/` |
| Production, modified | 7 | options, validator, DI, endpoints, errors, log, diagnostics |
| Tests | 7 | unit, guard, contract, property, integration, two justifications |
| PublicAPI, manifest, changelog, docs | 7 | |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10 / C# 14, pre-1.0, Either<EncinaError,T>. Rules in AGENTS.md. Encina.BFF comes from #383; this work adds client profiles only. Dilemmas D1 and D3-D7 are recommended and pending the maintainer.
IMPLEMENTATION OVERVIEW: (1) client profiles and group metadata; (2) typed response transformers run after Send; (3) documentation; (4) cache separation through IRequestKeyDiscriminator, once #4845 is on main.
KEY PATTERNS: client type from the mapped group (#383 choice 7); unregistered name fails at startup (D7); shaping is not authorization; failed transformer fails the request; EventIds 6859-6860 in EventIdRanges.BFF; no EncinaError.Message or payloads in telemetry; guard tests in Encina.GuardTests; contract tests for the public interface; CRAP <= 10.
REFERENCE FILES: docs/plans/bff-api-gateway-implementation-plan-383.md, docs/plans/api-versioning-followups-implementation-plan-4845.md, src/Encina.AspNetCore/ProblemDetailsExtensions.cs
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ✅ | Entries separated per client type (Phase 4) |
| 2 | OpenTelemetry | ✅ | Transformation span and counter (Phase 2) |
| 3 | Structured Logging | ✅ | EventIds 6859-6860 (Phase 2) |
| 4 | Health Checks | ❌ | No new dependency; #383 probes the backends |
| 5 | Validation | ✅ | Profile names validated at startup (Phase 1) |
| 6 | Resilience | ❌ | In-process transformation; backend resilience is #383's |
| 7 | Distributed Locks | ❌ | Stateless |
| 8 | Transactions | ❌ | Read shaping only |
| 9 | Idempotency | ❌ | No writes; forwarded writes are #3620 |
| 10 | Multi-Tenancy | ❌ | No tenant data of its own; #383 flows the tenant and cache keys keep the tenant segment. Per-tenant profiles are not asked |
| 11 | Module Isolation | ❌ | The BFF aggregates across modules |
| 12 | Audit Trail | ❌ | Nothing to record beyond the gateway request audit of #3619 |

---

## Prerequisites & Dependencies

| Prerequisite | State | Effect |
|--------------|-------|--------|
| #383 S1-S5 and its D1, D3, D4, D5 | Not started, pending the maintainer | Hard prerequisite; D4 and D1 of this plan are one decision |
| #4845 (`IRequestKeyDiscriminator`) | Planned | Phase 4 only |
| #3426 published error codes | Open | The new error code follows it |
| SPIKE or ADR | None needed | #383 already requires an ADR for its D1 |

---

## Next Steps

1. The maintainer answers D1 together with #383 D4; under option C of D1 close #199 and stop.
2. Answer D3 to D7 when work starts; record them in `## Maintainer Decisions`.
3. Open the sub-issue or rewrite #199 to the client-profile scope, as D1 decides.
