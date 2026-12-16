# Implementation Plan: Minimal API organization extensions in `Encina.AspNetCore`

> **Issue**: [#193](https://github.com/dlrivada/Encina/issues/193) - [FEATURE] Minimal APIs Organization Extensions
> **Type**: Feature
> **Complexity**: Low-medium (4 pull requests, no persistence, no provider matrix)
> **Estimated Scope**: ~350-450 lines of production code, ~700-900 lines of tests

---

## Summary

Add to `Encina.AspNetCore` a convention for organizing Minimal API endpoints into discoverable endpoint modules, plus verb helpers (`MapPostEncina`, `MapGetEncina`, `MapPutEncina`, `MapDeleteEncina`) that bind a command or query, dispatch it through `IEncina.Send` and turn the `Either` result into an HTTP response through the existing `ToProblemDetails` mapping. None of these types exists in `src/` today.

The result mapping built here is the base that the REPR endpoints of #190 reuse.

**Standards**: ADR-062 (error category to HTTP), RFC 9110 status semantics.

**Affected packages**: `Encina.AspNetCore` (one line in core for the EventId range).

**Provider category**: none (HTTP mapping).

**Test types**: contract tests for the public interface `IEncinaEndpointModule` (Phase 2, adding the `Encina.AspNetCore` references to `Encina.ContractTests.csproj`). Property tests: not planned; the one matching rule (route parameter against bindable member) is a finite set of cases covered by unit tests. Load and benchmark tests: not planned, with justification files in Phase 4 (mapping runs once at startup; per-request cost is the framework's binding plus the existing pipeline).

---

## Design Choices

<details>
<summary><strong>1. Shape of the endpoint module contract</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Standalone `IEncinaEndpointModule { void MapEndpoints(IEndpointRouteBuilder) }`, found by assembly scan only** | Works without the module system; matches the issue sketch | An application using `AddEncinaModules` has two unrelated module notions |
| **B) `IModuleWithEndpoints : Encina.Modules.IModule`, found through `IModuleRegistry`** | Follows the `IModuleWithHealthChecks : IModule` precedent in this package | Requires `AddEncinaModules` and a `Name` for plain endpoint grouping |
| **C) A, and `MapEncinaModules` also maps registered `IModule` instances that implement it** | Both styles work; one interface | Needs de-duplication between scan and registry |

### Chosen Option: **C - standalone interface, registry aware** (recommended, pending the maintainer)

### Rationale

Pay-for-what-you-use keeps the interface independent of `AddEncinaModules`, while a modular monolith can put routes on its existing `IModule`. When a type is both registered and scanned, the registered instance is used once.

- Class: Dilemma

</details>

<details>
<summary><strong>2. How module instances are created</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `ActivatorUtilities.CreateInstance` inside a startup scope, no registration** | One line in `Program.cs`; constructor injection of singletons works | A scoped dependency captured in a route lambda would be disposed |
| **B) `AddEncinaEndpointModules(assemblies)` registers modules; `MapEncinaModules` resolves them** | Validated by `ValidateOnBuild`; replaceable by the application | Two calls; easy to forget one |

### Chosen Option: **A - activate at mapping time** (recommended, pending the maintainer)

### Rationale

Routes are declared once at startup; per-request dependencies arrive as handler parameters, which is the Minimal API model. B wins for applications that want module construction checked when the container is built.

- Class: Dilemma

</details>

<details>
<summary><strong>3. Request binding and route values</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) POST/PUT bind the body, GET/DELETE use `[AsParameters]`; unless a `Func<HttpContext, TRequest, TRequest>` binder is given, a route parameter of the combined pattern fails the endpoint build on POST/PUT, and on GET/DELETE when it matches no route-bound member** | Without a binder, a route value is not silently ignored, including values from `MapGroup` and global prefixes | An extra lambda for the common `PUT /{id}` and for tenant-style group prefixes; a binder that skips a parameter is the application's responsibility |
| **B) Same binding, route parameters ignored** | Shortest call, as in the sketch | The route id and the body id can disagree, and authorization by route is misled |
| **C) `[AsParameters]` on every verb; the command declares `[FromRoute]`/`[FromBody]` members** | No extra lambda | Puts ASP.NET Core attributes on application messages |
| **D) Copy route values onto command properties by name** | Sketch works unchanged | Reflection over init-only records; silent mismatches on renames |

### Chosen Option: **A - explicit binder, fail at endpoint build** (recommended, pending the maintainer)

### Rationale

The failure mode of B is a write to the wrong resource. The local `pattern` is not the endpoint pattern, so the check runs in a `Finally` convention that reads `RouteEndpointBuilder.RoutePattern`. It therefore fails when endpoints are built, not at the `Map` call; that moment may be later than host startup (not run; the Phase 1 test records it). A "route-bound member" is a public property or constructor parameter whose name (or `[FromRoute(Name = ...)]`) equals the parameter, case-insensitively, with no `[FromQuery]`, `[FromHeader]` or `[FromBody]` attribute.

- Class: Dilemma

</details>

<details>
<summary><strong>4. Success status per verb</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) POST 201, others 200, `Unit` always 204; optional `successStatusCode` overrides** | Matches the issue sketch and the creation case | A POST that creates nothing must override |
| **B) Always 200 (or 204), `successStatusCode` to opt into 201** | Never claims a creation that did not happen | The creation case needs the argument every time |

### Chosen Option: **A - verb convention** (recommended, pending the maintainer)

### Rationale

The sketch declares `Produces<OrderDto>(201)` on the POST. No `Location` header is guessed. The same answer applies to #190.

- Class: Dilemma

</details>

<details>
<summary><strong>5. Authorization default of the mapped endpoints</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) ASP.NET Core default: anonymous unless the group, endpoint, global option or `FallbackPolicy` says otherwise** | Behaves like every Minimal API | A forgotten `RequireAuthorization` exposes the endpoint; a plain command with no `[Authorize]` and no default policy has no gate at all |
| **B) Mapping throws unless every Encina endpoint declares authorization or anonymity** | Fail closed at startup | Extra ceremony on public APIs; diverges from the framework |

### Chosen Option: **A - framework default, plus `WithGlobalAuthorization`** (recommended, pending the maintainer)

### Rationale

These are mapping helpers, not a security gate. The authorization behavior gates only requests that carry `[Authorize]` (or a configured default policy) and only when it is registered, so it is not a safety net for a plain command. A health-data application may want B.

- Class: Dilemma

</details>

<details>
<summary><strong>6. Result and error mapping</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Left` through `ToProblemDetails`; `Right` through one internal `EncinaEndpointResults` helper** | One error contract; reused by #190 | None found |
| **B) Per-endpoint mapping delegates** | Flexible | Re-creates the divergence ADR-062 removed |

### Chosen Option: **A - existing mapping**

### Rationale

ADR-062 states that each protocol owns its column and that HTTP is written once in core as data and consumed by the hosts. Per-endpoint delegates for `Left` would write a second HTTP column per endpoint, which excludes B. Success statuses stay adjustable through choice 4. #191 changes the body behind the same call, so the two issues do not depend on each other.

- Class: Settled
- Settled by: ADR-062, "The table" ("HTTP is written once in core as data and consumed by the three hosts")

</details>

<details>
<summary><strong>7. Package placement and public names</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Encina.AspNetCore`, namespace `Encina.AspNetCore.Endpoints`, names from the issue** | The package already owns the HTTP integration | The package grows |
| **B) New `Encina.AspNetCore.MinimalApis` package** | Smaller core package | A package for a few files with no extra dependency |

### Chosen Option: **A - existing package**

### Rationale

The issue marks only `Encina.AspNetCore` as affected and its acceptance criteria name the types and methods.

- Class: Settled
- Settled by: #193 Affected Packages and Acceptance Criteria

</details>

---

## Implementation Phases

Each phase is one pull request and builds alone. Order: 1, 2, 3, 4.

### Phase 1: Verb helpers and result mapping

<details>
<summary><strong>Tasks</strong></summary>

1. New `src/Encina.AspNetCore/Endpoints/EncinaEndpointResults.cs` (`internal static`): `IResult ToResult<TResponse>(Either<EncinaError, TResponse> result, HttpContext httpContext, int successStatusCode)`; `Unit` answers 204; `Left` calls `error.ToProblemDetails(httpContext)`.
2. New `src/Encina.AspNetCore/Endpoints/EncinaRouteExtensions.cs` (`public static`), each returning `RouteHandlerBuilder`:
   - `MapPostEncina<TCommand, TResponse>(this IEndpointRouteBuilder, string pattern, int? successStatusCode = null) where TCommand : ICommand<TResponse>`, and the same with `Func<HttpContext, TCommand, TCommand> bind`;
   - `MapPutEncina` (same shapes), `MapGetEncina<TQuery, TResponse> where TQuery : IQuery<TResponse>`, `MapDeleteEncina<TCommand, TResponse> where TCommand : ICommand<TResponse>`;
   - `WithEncinaResponses(this RouteHandlerBuilder)`: `ProducesProblem` for the statuses of the ADR-062 table (400, 401, 403, 404, 409, 429, 500, 502, 503, 504).
   - Handlers take `IEncina` and `CancellationToken` parameters and call `encina.Send(command, ct)`, so the ambient request identity bound by `UseEncinaContext()` applies.
   - `MapGetEncina` and `MapDeleteEncina` have the same binder overload.
   - Route check of choice 3 in a `Finally` convention on the returned builder: read `((RouteEndpointBuilder)builder).RoutePattern.Parameters` (combined pattern, including group prefixes); throw `InvalidOperationException` naming the pattern and parameter.
3. `PublicAPI.Unshipped.txt`, manifest entries.
4. Tests: `tests/Encina.UnitTests/AspNetCore/EncinaRouteExtensionsTests.cs` with `TestServer` (each verb, binding, 201/200/204, validation and not-found `Left` to problem responses, endpoint-build failure for an unbound parameter in the local pattern, in a `MapGroup("/api/orders/{orderId}")` prefix, on DELETE `/{id}` with a member named `OrderId`, and with a `[FromQuery]` member of the same name; a binder waives the check; OpenAPI metadata of `WithEncinaResponses`); `tests/Encina.GuardTests/AspNetCore/EncinaRouteExtensionsGuardTests.cs` (null endpoints, null/blank pattern, null binder, null builder, valid mapping result, `ToResult` with null `HttpContext`).
5. `changelog.d/193-minimal-api-helpers.added.md`.

| File | Unit | Guard | Justification |
|------|------|-------|---------------|
| `Endpoints/EncinaEndpointResults.cs` | 100 | 40 | all branches run through real requests; guard calls it directly for the null context and one success |
| `Endpoints/EncinaRouteExtensions.cs` | 100 | 50 | guard runs every public method's checks and a valid mapping; request lambdas run only in unit tests |

Contract and property: 0 for these two files; they hold static mapping helpers with no polymorphic contract.

About 7 files.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina issue #193. Encina.AspNetCore has ToProblemDetails(EncinaError, HttpContext) returning IResult; IEncina.Send(IRequest<TResponse>, CancellationToken); ICommand<T>/IQuery<T> in src/Encina/Abstractions/CqrsContracts.cs.
TASK: Add EncinaEndpointResults and EncinaRouteExtensions (Map{Post,Get,Put,Delete}Encina, WithEncinaResponses), PublicAPI and manifest entries, unit and guard tests, changelog fragment. Apply the maintainer's answers to choices 3 and 4.
KEY RULES: no new error mapping; no EncinaError.Message in logs; check the combined route pattern at endpoint build, test group prefixes and GET/DELETE name mismatches; guard tests only in Encina.GuardTests; per-file numeric targets; CRAP <= 10; PR <= 15 files / 1500 lines.
REFERENCE FILES: src/Encina.AspNetCore/ProblemDetailsExtensions.cs, DPIAEndpointExtensions.cs, src/Encina/Abstractions/IEncina.cs, src/Encina/Errors/ErrorCategoryHttp.cs.
```

</details>

### Phase 2: Endpoint modules and discovery

<details>
<summary><strong>Tasks</strong></summary>

1. New `Endpoints/IEncinaEndpointModule.cs`: `void MapEndpoints(IEndpointRouteBuilder endpoints);`.
2. New `Endpoints/EncinaModuleMappingOptions.cs` (`public sealed`): `FromAssemblies(params Assembly[])`, `WithGlobalPrefix(string)`, `WithGlobalAuthorization(string policyName)`; argument checks on each.
3. New `Endpoints/EncinaModuleEndpointExtensions.cs`: `RouteGroupBuilder MapEncinaModules(this IEndpointRouteBuilder, params Assembly[] assemblies)` and `MapEncinaModules(this IEndpointRouteBuilder, Action<EncinaModuleMappingOptions> configure)`. Concrete types only, ordered by full name, each mapped once (choices 1, 2). A global policy that is not registered throws at startup, as `MapDPIAEndpoints` does. A scan with no assembly given throws `ArgumentException`.
4. AspNetCore `PublicAPI.Unshipped.txt`, manifest entries.
5. Tests: unit (discovery order, prefix, authorization applied, registry instance used once); guard (null/empty arguments of the options and extensions, one valid mapping).
6. Contract: new `tests/Encina.ContractTests/AspNetCore/EncinaEndpointModuleContractTests.cs` with real implementations mapped through `MapEncinaModules` (each module's `MapEndpoints` called once, with a builder carrying the global prefix and authorization; the endpoint data source shows its routes). Add the `Microsoft.AspNetCore.App` framework reference and the `Encina.AspNetCore` project reference to `Encina.ContractTests.csproj` unless a sibling plan already did; report any restore warning.
7. `changelog.d/193-endpoint-modules.added.md`.

| File | Unit | Guard | Contract | Justification |
|------|------|-------|----------|---------------|
| `Endpoints/IEncinaEndpointModule.cs` | 0 | 0 | 0 | interface with no executable code; its contract is asserted through the extensions |
| `Endpoints/EncinaModuleMappingOptions.cs` | 100 | 70 | 50 | every method is a check plus an assignment; contract tests set prefix and authorization |
| `Endpoints/EncinaModuleEndpointExtensions.cs` | 100 | 50 | 50 | guard covers argument checks and one scan-and-map; contract runs the discovery path |

About 10 files.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: Encina issue #193 after Phase 1. Encina.Modules.IModule and IModuleRegistry exist in core; IModuleWithHealthChecks is the precedent in this package.
TASK: Add IEncinaEndpointModule, EncinaModuleMappingOptions, MapEncinaModules, PublicAPI and manifest entries, unit, guard and contract tests (add the ContractTests references) and a changelog fragment. Apply the maintainer's answers to choices 1, 2 and 5. Under choice 2 option B also add the registration method and a ValidateOnBuild test.
KEY RULES: deterministic discovery; unregistered policy fails at startup; contract tests instantiate real implementations; CRAP <= 10; PR <= 15 files / 1500 lines.
REFERENCE FILES: src/Encina/Modules/{IModule,IModuleRegistry,ModuleServiceCollectionExtensions}.cs, src/Encina.AspNetCore/Modules/IModuleWithHealthChecks.cs, DPIAEndpointExtensions.cs, src/Encina/Diagnostics/EventIdRanges.cs.
```

</details>

### Phase 3: Logging and integration tests

<details>
<summary><strong>Tasks</strong></summary>

1. New `Endpoints/EndpointModuleLog.cs`: 60603 module mapped (Debug, type name only), 60604 no module found in the given assemblies (Warning); call both from `EncinaModuleEndpointExtensions.cs`.
2. EventIds: register `AspNetCoreWebApi = (60600, 60649)` (core `EventIdRanges.cs` and its `PublicAPI.Unshipped.txt`), both registry tables and the assembly map in `EncinaEventIdAllocationTests.cs`; skip what #191 already did.
3. Manifest entry.
4. Tests: unit (both logs); `tests/Encina.IntegrationTests/AspNetCore/EncinaModulesIntegrationTests.cs` building a `TestServer` host with `ValidateOnBuild` and `ValidateScopes`, `AddEncina`, `AddEncinaAspNetCore`, then `MapEncinaModules` and real requests.
5. `changelog.d/193-endpoint-module-logging.added.md`.

| File | Unit | Guard | Justification |
|------|------|-------|---------------|
| `Endpoints/EndpointModuleLog.cs` | 0 | 0 | source-generated, no coverable lines |
| `Endpoints/EncinaModuleEndpointExtensions.cs` | 100 | 50 | existing targets; the added calls run in the discovery tests |
| `Diagnostics/EventIdRanges.cs` (core manifest) | 95 | 0 | existing target; no parameters |

About 10 files.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: Encina issue #193 after Phase 2.
TASK: Add EndpointModuleLog with EventIds 60603-60604, register or reuse the range AspNetCoreWebApi (60600-60649), add the TestServer integration test, manifest entry and changelog fragment.
KEY RULES: re-check the registry, docs/plans and open PR diffs before using the range; take the next free ids sequentially; log type names only; ValidateOnBuild + ValidateScopes; CRAP <= 10; PR <= 15 files / 1500 lines.
REFERENCE FILES: src/Encina.AspNetCore/Endpoints/, src/Encina/Diagnostics/EventIdRanges.cs, tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs.
```

</details>

### Phase 4: Documentation

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.AspNetCore/README.md`: modules, helpers, binding and route-value rules, status conventions.
2. One how-to page under `docs/` (via `docs-writer`) with best practices (feature folders, group-level authorization).
3. Justification files `tests/Encina.LoadTests/AspNetCore/MinimalApiModules.md` and `tests/Encina.BenchmarkTests/AspNetCore/MinimalApiModules.md`.

4 files.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: Encina issue #193, Phases 1-3 merged.
TASK: Document endpoint modules and the verb helpers in the package README and one how-to page.
KEY RULES: delegate pages to docs-writer; every identifier must exist in src/; English; no hand-typed figures.
REFERENCE FILES: src/Encina.AspNetCore/Endpoints/, src/Encina.AspNetCore/README.md, .claude/skills/encina-docs/SKILL.md.
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard | Section | Use here |
|----------|---------|----------|
| ADR-062 | HTTP column | Error status and documented problem statuses |
| RFC 9110 | 15.3 | 200, 201, 204 |
| ADR-018 | cross-cutting principle | Matrix below |
| ADR-064 | ROP carrier | Accepted; code still uses `Either`, whichever lands second adapts |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `ToProblemDetails` | `src/Encina.AspNetCore/ProblemDetailsExtensions.cs` | `Left` mapping |
| `IEncina` | `src/Encina/Abstractions/IEncina.cs` | Dispatch |
| `ICommand<T>`, `IQuery<T>` | `src/Encina/Abstractions/CqrsContracts.cs` | Generic constraints |
| `IModule`, `IModuleRegistry` | `src/Encina/Modules/` | Choice 1 |
| `MapDPIAEndpoints` | `src/Encina.AspNetCore/DPIAEndpointExtensions.cs` | Group and policy check pattern |
| `UseEncinaContext`, `AuthorizationPipelineBehavior` | `src/Encina.AspNetCore/` | Identity and request-level authorization |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.AspNetCore` (area Observability and platform) | `AspNetCoreWebApi` 60600-60649 | ids 60603-60604, assuming #191 takes 60600-60602 first; otherwise next free ids sequentially |
| existing `AspNetCore` 200-249 | not used | claims of other plans reach 249 |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Production (`src/`) | 7 | 6 new, plus `EventIdRanges.cs` |
| Tests | 9 | unit, guard, contract (with csproj), integration, two justification files |
| PublicAPI, manifest, registry | 4 | |
| Docs and changelog | 4 | |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10 / C# 14, pre-1.0, ROP with Either<EncinaError, T>, Minimal APIs host package Encina.AspNetCore. Rules in AGENTS.md.
IMPLEMENTATION OVERVIEW: Issue #193 in four pull requests: (1) verb helpers and result mapping, (2) endpoint modules with discovery and contract tests, (3) logging and integration tests, (4) docs. #190 reuses (1) and (2).
KEY PATTERNS: dispatch only through IEncina.Send; errors only through ToProblemDetails; fail closed on misconfiguration (route check on the combined pattern); LoggerMessage source generator; guard tests in Encina.GuardTests; per-file numeric targets; CRAP <= 10; each PR <= 15 files and 1500 lines.
REFERENCE FILES: src/Encina.AspNetCore/{ProblemDetailsExtensions,DPIAEndpointExtensions,ServiceCollectionExtensions}.cs, src/Encina/Abstractions/{IEncina,CqrsContracts}.cs, src/Encina/Modules/, src/Encina/Diagnostics/EventIdRanges.cs.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Applications add output caching on the returned builder |
| 2 | OpenTelemetry | ✅ | ASP.NET Core spans each request and the dispatch is already instrumented by the pipeline; the helpers add no source |
| 3 | Structured Logging | ✅ | 60603-60604 at mapping time (Phase 3) |
| 4 | Health Checks | ❌ | No dependency; module health checks already exist (`IModuleWithHealthChecks`) |
| 5 | Validation | ✅ | Dispatch goes through `Send`, so a registered validation behavior runs |
| 6 | Resilience | ❌ | No external calls |
| 7 | Distributed Locks | ❌ | No shared state |
| 8 | Transactions | ❌ | Owned by the pipeline behavior of each request |
| 9 | Idempotency | ❌ | The existing middleware passes the idempotency key into the request context |
| 10 | Multi-Tenancy | ❌ | Tenant comes from the request context; the helpers neither read nor store it |
| 11 | Module Isolation | ❌ | Module behaviors are chosen by handler assembly, not by route; no change needed |
| 12 | Audit Trail | ❌ | Audit behaviors run on dispatch |

---

## Prerequisites & Dependencies

- None blocking. #191 is independent (same call into `ToProblemDetails`).
- #190 depends on Phases 1 and 2.
- Shared files with #190, #191, #192, #446 and #3994 (`PublicAPI.Unshipped.txt`, manifest, README): merge sequentially. #192 may later add versioned prefixes on top of `WithGlobalPrefix`.

## Next Steps

1. Maintainer answers choices 1 to 5 when work starts.
2. Implement Phases 1-4 in order; #190 can start after Phases 1 and 2.
