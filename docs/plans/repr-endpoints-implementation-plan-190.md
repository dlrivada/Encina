# Implementation Plan: REPR endpoints (Request-Endpoint-Response) in `Encina.AspNetCore`

> **Issue**: [#190](https://github.com/dlrivada/Encina/issues/190) - [FEATURE] REPR Pattern Support (Request-Endpoint-Response)
> **Type**: Feature
> **Complexity**: Medium (3 pull requests, depends on #193 Phases 1 and 2)
> **Estimated Scope**: ~300-400 lines of production code, ~600-800 lines of tests

---

## Summary

Add class-based, single-purpose endpoints to `Encina.AspNetCore`: `EncinaEndpoint<TRequest, TResponse>`, `CommandEndpoint<TCommand, TResponse>` and `QueryEndpoint<TQuery, TResponse>`, a small `EncinaEndpointBuilder`, and discovery through `MapEncinaEndpoints`. An endpoint declares its route; dispatch, error mapping and success mapping reuse the helpers of #193 and the existing `ToProblemDetails`. None of these types exists in `src/`.

**Standards**: ADR-062 (error category to HTTP), RFC 9110 status semantics.

**Affected packages**: `Encina.AspNetCore`.

**Provider category**: none (HTTP endpoint layer).

**Test types**: contract tests for the public abstract classes (Phase 1, with the `Encina.AspNetCore` references in `Encina.ContractTests.csproj`). Property tests: not planned; the classes hold no rule over generated data beyond the route check, covered by unit cases. Load and benchmark tests: not planned, with justification files in Phase 3 (mapping runs once; per-request cost is framework binding plus the existing pipeline).

---

## Design Choices

<details>
<summary><strong>1. Where the work of an endpoint runs</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `protected abstract HandleAsync` in the endpoint holds the logic (the issue sketch)** | One class per feature; no separate handler | The request never goes through `IEncina.Send`, so authorization, validation, transaction and audit behaviors do not run |
| **B) Dispatch only: the base class calls `IEncina.Send`; no `HandleAsync`** | Every pipeline behavior runs; endpoint stays transport-only | Two classes per feature (endpoint and handler) |
| **C) `protected virtual HandleAsync` whose default calls `Send`** | Default is safe; custom flows possible | An override that does not call the base silently skips every behavior |

### Chosen Option: **B - dispatch only** (recommended, pending the maintainer)

### Rationale

The package's gates live in the pipeline. B keeps one place for logic and lets the endpoint instance be created once at mapping time. Under A or C the base class would instead create the endpoint per request from `RequestServices`.

- Class: Dilemma

</details>

<details>
<summary><strong>2. Discovery entry point and relation with endpoint modules</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `EncinaEndpoint` implements `IEncinaEndpointModule`; `MapEncinaModules` (#193) maps both** | One entry point | `MapEncinaEndpoints` of the issue disappears; a "module" with one route reads oddly |
| **B) A separate `MapEncinaEndpoints` for REPR classes, sharing activation and prefix code with #193** | Matches the issue; each concept has its own name | Two mapping calls when an app uses both |
| **C) One `MapEncinaEndpoints` for both, replacing `MapEncinaModules`** | One name for #190, #192 and #446 | Contradicts the acceptance criteria of #193 |

### Chosen Option: **B - separate `MapEncinaEndpoints`** (recommended, pending the maintainer)

### Rationale

#192 and #446 sketch the same name; B gives them one method to extend (prefix, versioning, metadata) without redefining modules.

- Class: Dilemma

</details>

<details>
<summary><strong>3. Success status of command endpoints</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `CommandEndpoint` answers 201 on `Post`, 200 on `Put`/`Delete`, 204 for `Unit`; overridable `SuccessStatusCode`** | 201 only where creation is plausible | Narrower than "automatic 201" for every command |
| **B) Every `CommandEndpoint` answers 201 (204 for `Unit`)** | Literal reading of the acceptance criteria | A `Put` or `Delete` command would claim a creation |

### Chosen Option: **A - 201 on Post only** (recommended, pending the maintainer)

### Rationale

Same convention as #193 choice 4; `QueryEndpoint` answers 200 as the acceptance criteria say. The maintainer should answer both choices together.

- Class: Dilemma

</details>

<details>
<summary><strong>4. Fluent configuration surface and builder name</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `EncinaEndpointBuilder` with `Get/Post/Put/Delete(pattern)` returning the native `RouteHandlerBuilder`** | `Produces`, `WithTags`, `RequireAuthorization` work as in the sketch; nothing re-implemented | The builder itself is tiny |
| **B) A full custom builder named `EndpointBuilder`** | Own vocabulary | Re-implements ASP.NET Core and collides with `Microsoft.AspNetCore.Builder.EndpointBuilder` |

### Chosen Option: **A - thin `EncinaEndpointBuilder`**

### Rationale

The sketch's chain compiles unchanged against the native builder. `Microsoft.AspNetCore.Builder.EndpointBuilder` already exists, so that name would be ambiguous in every web project.

- Class: Settled
- Settled by: `AGENTS.md` §3 (every line serves a current purpose) and https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.builder.endpointbuilder

</details>

<details>
<summary><strong>5. OpenAPI integration and API versioning</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Emit standard endpoint metadata (`Produces`, `ProducesProblem`, tags) and a route prefix; generation stays with ASP.NET Core** | Works with any OpenAPI generator; no new dependency | No Encina-specific schema |
| **B) Add schema generation and versioning here** | One feature | Duplicates #446 and #192, which own those scopes |

### Chosen Option: **A - metadata and prefix only**

### Rationale

#190 asks for "OpenAPI/Swagger integration" and "Group/prefix support for API versioning", not for generation or versioning. Generation is the stated scope of #446 (its Summary: an `Encina.OpenApi` package that generates specifications from commands and queries) and versioning that of #192.

- Class: Settled
- Settled by: #190 Acceptance Criteria, with the scope sections of #446 and #192 as the boundary

</details>

<details>
<summary><strong>6. Package and base type hierarchy</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) In `Encina.AspNetCore`, the three base classes of the acceptance criteria, constrained on `IRequest<T>`, `ICommand<T>`, `IQuery<T>`** | Matches the issue; no new dependency (the reason FastEndpoints is rejected) | Package grows |
| **B) New `Encina.AspNetCore.Repr` package** | Isolated | A package with no dependency of its own |

### Chosen Option: **A - existing package**

### Rationale

Only `Encina.AspNetCore` is marked affected and the three class names are acceptance criteria.

- Class: Settled
- Settled by: #190 Affected Packages and Acceptance Criteria

</details>

---

## Implementation Phases

Each phase is one pull request and builds alone. Prerequisites: #193 plan Phase 1 (`EncinaEndpointResults`, binding and route rules) for Phase 1, and also #193 plan Phase 2 (activation and prefix code, and `IEncinaEndpointModule`/`MapEncinaModules`, needed by choice 2 options A to C) for Phase 2. Order: 1, 2, 3.

### Phase 1: Base classes and builder

<details>
<summary><strong>Tasks</strong></summary>

1. New `src/Encina.AspNetCore/Endpoints/EncinaEndpointBuilder.cs` (`public sealed`, internal constructor over `IEndpointRouteBuilder`): `RouteHandlerBuilder Get(string pattern)`, `Post`, `Put`, `Delete`. Exactly one verb call per endpoint; zero or two throw `InvalidOperationException` at mapping time.
2. New `Endpoints/IEncinaEndpointDefinition.cs` (`internal`): `void Map(IEndpointRouteBuilder endpoints)`.
3. New `Endpoints/EncinaEndpoint.cs`:
   - `public abstract class EncinaEndpoint<TRequest, TResponse> : IEncinaEndpointDefinition where TRequest : IRequest<TResponse>`;
   - `protected abstract void Configure(EncinaEndpointBuilder builder);`
   - `protected virtual TRequest Bind(HttpContext httpContext, TRequest request) => request;` (route values). Unless `Bind` is overridden, apply the route rule of #193 plan choice 3 to the combined pattern at endpoint build: fail on any route parameter for Post/Put, and for Get/Delete on a parameter that matches no route-bound member. Group and `WithPrefix` parameters count;
   - `protected virtual int? SuccessStatusCode` (default per choice 3);
   - `CommandEndpoint<TCommand, TResponse>` and `QueryEndpoint<TQuery, TResponse>`.
   - Handler: bind (body for Post/Put, `[AsParameters]` for Get/Delete, as in #193), `Bind`, `IEncina.Send`, `EncinaEndpointResults.ToResult`; adds `ProducesProblem` metadata through `WithEncinaResponses()` and `Produces<TResponse>`, except for `Unit`, which declares only 204.
4. `PublicAPI.Unshipped.txt`, manifest entries.
5. Tests: `tests/Encina.UnitTests/AspNetCore/EncinaEndpointTests.cs` (`TestServer`; calls the internal `Map`): command and query statuses, `Unit` 204, `Left` problem body, request-level `[Authorize]` still enforced, verb misuse throws, route failures for a parameter in an outer `MapGroup` and for a Get/Delete name mismatch, and `Bind` waiving them; `tests/Encina.GuardTests/AspNetCore/EncinaEndpointGuardTests.cs` (null endpoints in `Map`, null/blank pattern per verb, one valid configuration).
6. Contract: new `tests/Encina.ContractTests/AspNetCore/EncinaEndpointContractTests.cs` with one concrete class per base type: dispatch goes through `IEncina.Send`, status per verb, `Left` becomes a problem response. Add the `Microsoft.AspNetCore.App` framework reference, the `Encina.AspNetCore` project reference and the `Microsoft.AspNetCore.TestHost` package to `Encina.ContractTests.csproj` where a sibling plan has not already.
7. `changelog.d/190-repr-endpoint-base.added.md`.

| File | Unit | Guard | Contract | Justification |
|------|------|-------|----------|---------------|
| `Endpoints/EncinaEndpoint.cs` | 100 | 40 | 60 | all branches run through requests; guard covers `Map` checks and one mapping; contract runs each base type end to end |
| `Endpoints/EncinaEndpointBuilder.cs` | 100 | 60 | 50 | each verb is a check plus a map call; contract uses the verbs it maps |
| `Endpoints/IEncinaEndpointDefinition.cs` | 0 | 0 | 0 | interface with no executable code |

About 10 files.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina issue #190. #193 plan Phase 1 added EncinaEndpointResults and the binding and route rules in Encina.AspNetCore/Endpoints. ICommand<T>/IQuery<T> are in src/Encina/Abstractions/CqrsContracts.cs.
TASK: Add EncinaEndpoint, CommandEndpoint, QueryEndpoint, EncinaEndpointBuilder and the internal definition interface, with PublicAPI, manifest, unit, guard and contract tests (add the ContractTests references) and a changelog fragment. Apply the maintainer's answers to choices 1 and 3 and to #193 plan choices 3, 4 and 5.
KEY RULES: errors only through ToProblemDetails; check the combined route pattern at endpoint build; verb misuse throws at mapping time; never name a type EndpointBuilder; guard tests only in Encina.GuardTests; per-file numeric targets; CRAP <= 10; PR <= 15 files / 1500 lines.
REFERENCE FILES: src/Encina.AspNetCore/Endpoints/, ProblemDetailsExtensions.cs, src/Encina/Abstractions/{IEncina,IRequest,CqrsContracts}.cs.
```

</details>

### Phase 2: Discovery, logging and integration tests

<details>
<summary><strong>Tasks</strong></summary>

1. New `Endpoints/EncinaEndpointMappingOptions.cs`: `FromAssembly(Assembly)`, `WithPrefix(string)`; argument checks.
2. New `Endpoints/EncinaEndpointMappingExtensions.cs`: `RouteGroupBuilder MapEncinaEndpoints(this IEndpointRouteBuilder, params Assembly[])` and `(..., Action<EncinaEndpointMappingOptions>)`. Concrete, closed types deriving from `EncinaEndpoint<,>`, ordered by full name, created as #193 plan choice 2 (module activation) decides, mapped once each. Under its option A: `ActivatorUtilities` in a startup scope. Under its option B: add `AddEncinaEndpoints(assemblies)` to register them and a `ValidateOnBuild` plus `ValidateScopes` test of that registration. No assembly given throws `ArgumentException`.
3. New `Endpoints/EndpointMappingLog.cs`: 60605 endpoint mapped (Debug, type name only), 60606 no endpoint found (Warning).
4. EventIds: range `AspNetCoreWebApi` (60600-60649). Register it, with both registry tables and the assembly map in `EncinaEventIdAllocationTests.cs`, only if #191 or #193 have not.
5. `PublicAPI.Unshipped.txt`, manifest entries.
6. Tests: unit (discovery, ordering, prefix, logs, a route parameter in `WithPrefix` and in an outer group failing the endpoint build without `Bind`); guard (null/blank arguments, one valid mapping); `tests/Encina.IntegrationTests/AspNetCore/EncinaReprEndpointsIntegrationTests.cs` with a `TestServer` host built with `ValidateOnBuild` and `ValidateScopes`, real pipeline: create, query, validation failure, denial.
7. `changelog.d/190-repr-endpoint-discovery.added.md`.

| File | Unit | Guard | Justification |
|------|------|-------|---------------|
| `Endpoints/EncinaEndpointMappingOptions.cs` | 100 | 70 | every method is a check plus an assignment |
| `Endpoints/EncinaEndpointMappingExtensions.cs` | 100 | 50 | guard covers argument checks and one scan-and-map |
| `Endpoints/EndpointMappingLog.cs` | 0 | 0 | source-generated, no coverable lines |

At most 14 files.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: Encina issue #190 after Phase 1 and after #193 plan Phase 2.
TASK: Add EncinaEndpointMappingOptions, MapEncinaEndpoints, EndpointMappingLog (60605-60606), unit, guard and TestServer integration tests, registry lines and a changelog fragment. Apply the maintainer's answer to choice 2 and to #193 plan choice 2 (activation; under its option B add the registration method and its ValidateOnBuild test).
KEY RULES: re-check the EventId registry, docs/plans and open PR diffs; take the next free ids sequentially; deterministic discovery; ValidateOnBuild + ValidateScopes; CRAP <= 10; PR <= 15 files / 1500 lines.
REFERENCE FILES: src/Encina.AspNetCore/Endpoints/, DPIAEndpointExtensions.cs, src/Encina/Diagnostics/EventIdRanges.cs.
```

</details>

### Phase 3: Documentation

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.AspNetCore/README.md`: REPR endpoints section.
2. One how-to page with the migration guide from controllers (via `docs-writer`).
3. Justification files `tests/Encina.LoadTests/AspNetCore/ReprEndpoints.md` and `tests/Encina.BenchmarkTests/AspNetCore/ReprEndpoints.md`.

4 files.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: Encina issue #190, Phases 1-2 merged.
TASK: Document REPR endpoints and write the controller migration how-to.
KEY RULES: delegate pages to docs-writer; every identifier must exist in src/; English; no hand-typed figures.
REFERENCE FILES: src/Encina.AspNetCore/Endpoints/, src/Encina.AspNetCore/README.md, .claude/skills/encina-docs/SKILL.md.
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard | Section | Use here |
|----------|---------|----------|
| ADR-062 | HTTP column | Failure statuses |
| RFC 9110 | 15.3 | 200, 201, 204 |
| ADR-001 / ADR-064 | ROP carrier | `Either` today; ADR-064 is accepted, whichever lands second adapts |
| REPR pattern | https://deviq.com/design-patterns/repr-design-pattern/ | Endpoint per request |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `EncinaEndpointResults`, binding rules | #193 Phase 1 | Success and error mapping |
| `ToProblemDetails` | `src/Encina.AspNetCore/ProblemDetailsExtensions.cs` | `Left` mapping |
| `IEncina`, `IRequest<T>`, `ICommand<T>`, `IQuery<T>` | `src/Encina/Abstractions/` | Dispatch and constraints |
| `AuthorizationPipelineBehavior` | `src/Encina.AspNetCore/` | Request-level authorization on dispatch |
| `UseEncinaContext` | `src/Encina.AspNetCore/ApplicationBuilderExtensions.cs` | Request identity |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.AspNetCore` (area Observability and platform) | `AspNetCoreWebApi` 60600-60649 | ids 60605-60606, assuming #191 (60600-60602) and #193 (60603-60604) first; otherwise next free ids sequentially |
| existing `AspNetCore` 200-249 | not used | claims of other plans reach 249 |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Production (`src/`) | 6 | all new |
| Tests | 9 | unit, guard, contract (with csproj), integration, two justification files |
| PublicAPI, manifest, registry | 4 | |
| Docs and changelog | 4 | |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10 / C# 14, pre-1.0, ROP with Either<EncinaError, T>, host package Encina.AspNetCore. Rules in AGENTS.md.
IMPLEMENTATION OVERVIEW: Issue #190 in three pull requests after #193 plan Phases 1 and 2: (1) base classes and builder, (2) discovery, logs, integration tests, (3) docs.
KEY PATTERNS: dispatch through IEncina.Send; errors through ToProblemDetails; misconfiguration fails closed (route check on the combined pattern at endpoint build); LoggerMessage source generator; guard tests in Encina.GuardTests; per-file numeric targets; CRAP <= 10; each PR <= 15 files and 1500 lines.
REFERENCE FILES: src/Encina.AspNetCore/{ProblemDetailsExtensions,DPIAEndpointExtensions,AuthorizationPipelineBehavior}.cs, src/Encina/Abstractions/, src/Encina/Diagnostics/EventIdRanges.cs.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Applications add output caching on the returned route builder |
| 2 | OpenTelemetry | ✅ | ASP.NET Core spans the request and the pipeline instruments the dispatch; no new source |
| 3 | Structured Logging | ✅ | 60605-60606 at mapping (Phase 2) |
| 4 | Health Checks | ❌ | No dependency |
| 5 | Validation | ✅ | The validation behavior runs because the endpoint dispatches through `Send` (under the recommended choice 1 B of this plan) |
| 6 | Resilience | ❌ | No external calls |
| 7 | Distributed Locks | ❌ | No shared state |
| 8 | Transactions | ❌ | Owned by the pipeline behavior of each request |
| 9 | Idempotency | ❌ | The request context already carries the idempotency key header |
| 10 | Multi-Tenancy | ❌ | Tenant comes from the request context |
| 11 | Module Isolation | ❌ | Chosen by handler assembly, not by route |
| 12 | Audit Trail | ❌ | Audit behaviors run on dispatch |

---

## Prerequisites & Dependencies

- #193 plan Phase 1 must be merged before Phase 1; #193 plan Phase 2 before Phase 2. The #193 plan choices 2 to 5 must be answered first.
- #191 is independent; its body changes apply automatically.
- #192, #446 and #3994 touch the same package files; #192 and #446 also name `MapEncinaEndpoints`, so choice 2 is answered before any of them implements it.

## Next Steps

1. Maintainer answers choices 1, 2 and 3 when work starts, together with #193 choice 4.
2. Implement Phases 1-3 in order.
