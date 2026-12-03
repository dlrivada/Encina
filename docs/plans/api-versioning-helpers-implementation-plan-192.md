# Implementation Plan: API Versioning Helpers over `Asp.Versioning.Http`

> **Issue**: [#192](https://github.com/dlrivada/Encina/issues/192)
> **Type**: Feature
> **Complexity**: Medium (3 pull requests)
> **Milestone**: v0.18.0 — Integration & Platform Capabilities
> **Sibling**: [#348](https://github.com/dlrivada/Encina/issues/348) (plan `docs/plans/api-versioning-integration-implementation-plan-348.md`). **This plan owns every shared piece**: the package, the registration, the HTTP version strategies, the deprecation and sunset headers, `IApiVersionContext` and the telemetry. #348 only adds on top.
> **Provider category**: none (HTTP routing; no database, cache, transport or lock code)

---

## Summary

Encina has no versioning code and no `Asp.Versioning` reference in `src/` or `tests/` (grep of `*.cs`, `*.csproj`, `*.props` on `origin/main` `61e36e9c7`). `Asp.Versioning` already does HTTP version negotiation, so this plan does not rebuild it. It adds a thin, opt-in layer that connects it to Encina:

1. `AddEncinaApiVersioning(...)`, which calls `Asp.Versioning`'s `AddApiVersioning` and registers Encina's own services.
2. `IApiVersionContext` (carried into #348 from #389), so handlers and pipeline behaviors can read the version of the current request.
3. Version telemetry: a tag on the request activity, a log scope, a counter and two log events.
4. `HasEncinaApiVersions<TRequest>()`, which applies the `[ApiVersion]` attributes of a request type to a Minimal API endpoint.
5. Integration tests for the four strategies (URL segment, query string, header, media type) and for the deprecation and sunset headers.

**Where each acceptance criterion of #192 is delivered**

| #192 criterion | Delivered by |
|----------------|--------------|
| Integration with `Asp.Versioning.Http` | Phase 1 |
| `[ApiVersion]` attribute support | Phase 3 (on request types; handler routing is the subject of #348) |
| Version-aware handler resolution | #348 plan, Design Choice 2 |
| Deprecation headers (Sunset, Deprecation) | Phase 1 (options pass-through), proved in Phase 3 |
| Version reporting in response headers | Phase 1 (`ReportApiVersions`), proved in Phase 3 |
| Four versioning strategies | Phase 3 tests (readers come from the library) |
| Version context available in pipeline | Phase 1 (`IApiVersionContext`) |
| Unit and integration tests, documentation | Phases 1-4 |

**Third-party facts** (checked on 2026-12-03 against `api.nuget.org` and the XML documentation files inside the packages):

| Package | Latest version | Used for |
|---------|----------------|----------|
| `Asp.Versioning.Http` | 10.2.3 | Minimal API versioning; MIT licence; has a `net10.0` assembly |
| `Asp.Versioning.Abstractions` | 10.2.1 | `ApiVersion`, `ApiVersionAttribute` (transitive) |

Present in the XML documentation: the readers `UrlSegmentApiVersionReader`, `QueryStringApiVersionReader`, `HeaderApiVersionReader`, `MediaTypeApiVersionReader`, `ApiVersionReader.Combine`; `ApiVersioningOptions.ReportApiVersions` (headers `api-supported-versions` and `api-deprecated-versions`) and `.Policies` with `Sunset` and `Deprecate`; `HttpResponse.WriteSunsetPolicy` and `WriteDeprecationPolicy`; `HttpContext.RequestedApiVersion`; `NewApiVersionSet`, `WithApiVersionSet`, `HasApiVersion`, `HasDeprecatedApiVersion`, `MapToApiVersion`.

**Unverified** (nothing was executed; Phase 1 and Phase 3 prove each with a test before relying on it): the value of `RequestedApiVersion` when the default version is assumed; the exact format of the `Deprecation` header the library writes (RFC 9745 or another); whether `HasApiVersion` on an endpoint requires a version set; how the library's error responses combine with an application's `AddProblemDetails` customization.

**Estimated scope**: about 1,900 lines (about 600 production, 950 tests, 350 documentation and metadata), 3 pull requests of at most 15 files each.

**Affected packages**: new `Encina.AspNetCore.Versioning` (Design Choice 1), `Encina` (EventId range), `Encina.OpenTelemetry` (meter registration).

---

## Design Choices

<details>
<summary><strong>1. Package placement (Dilemma D1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) New package `Encina.AspNetCore.Versioning`** | Only applications that version their API get the `Asp.Versioning` dependency; it is the package #348 asks for, so both issues share one | One more package to publish and document; #192 lists `Encina.AspNetCore` as the affected package |
| **B) Extend `Encina.AspNetCore`** | Matches the checkbox of #192; one package less | Every `Encina.AspNetCore` user gets two third-party assemblies; #348's new package would then hold almost nothing |

### Chosen Option: **A — new package** (recommended, pending the maintainer)

### Rationale

A wins when the dependency set of `Encina.AspNetCore` should stay limited to what every web application needs. B wins when the maintainer prefers fewer packages and treats versioning as part of ordinary web hosting. Under B the file paths of Phases 1-3 move into `src/Encina.AspNetCore/Versioning/` and the EventId range maps to that assembly; nothing else changes.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. How the version reaches handlers and behaviors (Dilemma D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) An injectable `IApiVersionContext` that reads the library's request feature through `IHttpContextAccessor`** | No change to `IRequestContext` or to the identity machinery; the library stays the single source of truth; nested dispatches see the same request | Empty outside an HTTP request (outbox, scheduled messages) |
| **B) Copy the version into `IRequestContext.Metadata` and read it with a `GetApiVersion()` extension, as the issue sketches** | Visible wherever the context goes; no extra service | Needs a hook into how `EncinaContextMiddleware` builds the context, which does not exist today; a string key |

### Chosen Option: **A — injectable `IApiVersionContext`** (recommended, pending the maintainer)

### Rationale

A wins when the API version is a property of the HTTP exchange and background work has none. B wins if deferred messages must carry the version of the request that created them. The shape follows #389 with one difference: both versions are nullable, because a dispatch with no HTTP request has no version.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Where the version of an operation is declared (Dilemma D3)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `[ApiVersion]` (the library's attribute) on the request type, applied to the endpoint by `HasEncinaApiVersions<TRequest>()`; the library's fluent `HasApiVersion` keeps working** | The contract carries its version; no second attribute; matches the sketch of #192 | One explicit call per endpoint |
| **B) Only the library's fluent calls; no Encina helper** | No new API | #192's "`[ApiVersion]` attribute support" is not delivered; versions are repeated at each mapping |
| **C) The attribute on the handler class** | Version sits next to the implementation | The handler type is not known when an endpoint is mapped; it needs a handler lookup at startup |

### Chosen Option: **A — attribute on the request type plus one helper** (recommended, pending the maintainer)

### Rationale

A wins when one request type is one contract version. B wins if the maintainer wants Encina to add no mapping surface until #190 (REPR endpoints) fixes how endpoints are declared. C wins only if one request type is served by several handlers, which is the other branch of #348's Design Choice 2.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Where the version telemetry is written (Dilemma D4)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A middleware `UseEncinaApiVersioning()`, placed after routing** | Counts each HTTP request exactly once; tags the server activity; the log scope covers the whole request, including code that never dispatches | One more call in the application's pipeline |
| **B) A pipeline behavior, as the sketch of #192** | Registered by DI only | Counts dispatches, so nested sends are counted again; requests that dispatch nothing are invisible; streams need a second behavior |

### Chosen Option: **A — middleware** (recommended, pending the maintainer)

### Rationale

A wins when the metric answers "how many clients still call this version". B wins when the maintainer wants per-operation scopes and no change to the application's middleware order. "Version context available in pipeline" is met by Design Choice 2 either way.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. How deprecation and sunset are configured (Dilemma D5)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Only the library: `[ApiVersion(Deprecated = true)]` and `ApiVersioningOptions.Policies` (`Sunset`, `Deprecate`), exposed by `EncinaApiVersioningOptions.ConfigureVersioning`** | The library writes the headers and links; no date parsing in Encina | A sunset date lives in startup code, not next to the type |
| **B) An Encina attribute property `SunsetDate`, as the sketch of #348, translated into policies at startup** | The date sits beside the contract | A second attribute with the same name as the library's, or a companion attribute; string dates; a startup scan |

### Chosen Option: **A — library policies** (recommended, pending the maintainer)

### Rationale

A wins when a sunset schedule is an operations decision kept in one place. B wins when every deprecated type must carry its own date. `Deprecated = true` alone reports the version in `api-deprecated-versions`; the `Sunset` and `Deprecation` headers need a policy. The guide says so.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. The response of a rejected version (Dilemma D6)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Keep the library's problem details (unsupported, unspecified, invalid, ambiguous version)** | No code; documented by the library; applications customize it with `AddProblemDetails` | It has no Encina `errorCode` or correlation id extension |
| **B) Rewrite it into the shape of `ProblemDetailsExtensions`** | One error shape across Encina endpoints | Encina must track the library's error cases; depends on the shape #191 chooses |

### Chosen Option: **A — library response** (recommended, pending the maintainer)

### Rationale

A wins when negotiation errors are infrastructure responses that happen before any Encina code runs. B wins if every error of an application must carry the same extensions. #191 (RFC 9457) changes `Encina.AspNetCore`'s own problem details and does not touch this path under A.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. Version negotiation is the library's, not Encina's</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Use the `Asp.Versioning` readers, parser, `ApiVersion` type and routing** | Solved problem; maintained by the .NET community | A third-party dependency |
| **B) Encina's own readers, parser and version type** | No dependency | Rebuilds routing-aware negotiation |

### Chosen Option: **A — the library** for everything this issue delivers

### Rationale

#192 asks for integration with `Asp.Versioning.Http` and records a custom solution as considered and not proposed. Whether #348 additionally ships its own resolver interface is that plan's Design Choice 1.

**Class:** Settled
**Settled by:** #192, task "Integration with `Asp.Versioning.Http` package" and Alternatives item 3

</details>

<details>
<summary><strong>8. Registration and options</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One opt-in `AddEncinaApiVersioning(Action<EncinaApiVersioningOptions>?)` that registers everything it resolves, with `TryAdd`** | The project rule; testable with `ValidateOnBuild` | None found |
| **B) Registration inside `AddEncinaAspNetCore`** | One call less | Not opt-in |

### Chosen Option: **A — own opt-in registration**

### Rationale

Every feature is opt-in, and a registration method must register every dependency it resolves, proved by a DI test.

**Class:** Settled
**Settled by:** AGENTS.md section 1 (pay-for-what-you-use) and section 3 (registration completeness)

</details>

---

## Implementation Phases

Each phase is one pull request, builds alone and lands in order. Paths assume Design Choice 1 option A.

### Phase 1: Package, registration and version context (pull request 1, 15 files, about 700 lines)

<details>
<summary>Tasks</summary>

1. `Directory.Packages.props`: add `Asp.Versioning.Http` 10.2.3 (re-check the latest patch).
2. `Encina.slnx`: add the project.
3. `src/Encina.AspNetCore.Versioning/Encina.AspNetCore.Versioning.csproj`: framework reference `Microsoft.AspNetCore.App`, project reference `Encina`.
4. `src/Encina.AspNetCore.Versioning/PublicAPI.Shipped.txt`.
5. `src/Encina.AspNetCore.Versioning/PublicAPI.Unshipped.txt`.
6. `src/Encina.AspNetCore.Versioning/README.md` (short; completed in Phase 3).
7. `ApiVersioningServiceCollectionExtensions.cs`: `IServiceCollection AddEncinaApiVersioning(this IServiceCollection services, Action<EncinaApiVersioningOptions>? configure = null)`; calls `AddApiVersioning`, `AddHttpContextAccessor`, `AddLogging`, `TryAddSingleton<IApiVersionContext, HttpApiVersionContext>`.
8. `EncinaApiVersioningOptions.cs`: `Action<ApiVersioningOptions>? ConfigureVersioning { get; set; }` (default version, `AssumeDefaultVersionWhenUnspecified`, readers, `ReportApiVersions`, policies).
9. `IApiVersionContext.cs` (namespace `Encina.AspNetCore.Versioning`): `ApiVersion? CurrentVersion { get; }`, `ApiVersion? RequestedVersion { get; }`, `bool IsDeprecated { get; }`.
10. `HttpApiVersionContext.cs` (internal sealed): constructor `IHttpContextAccessor`. `RequestedVersion` from `HttpContext.RequestedApiVersion`; `IsDeprecated` from the endpoint's `ApiVersionMetadata`; all empty or `false` with no `HttpContext`.
11. `.github/coverage-manifest/Encina.AspNetCore.Versioning.json`.
12. `tests/Encina.UnitTests/Encina.UnitTests.csproj`: project reference.
13. `tests/Encina.GuardTests/Encina.GuardTests.csproj`: project reference.
14. `tests/Encina.UnitTests/AspNetCore/Versioning/ApiVersioningRegistrationTests.cs`: `ValidateOnBuild` and `ValidateScopes` provider; context empty without `HttpContext`; options pass-through.
15. `tests/Encina.GuardTests/AspNetCore/Versioning/ApiVersioningRegistrationGuardTests.cs`.

| File | unit | guard | contract | property | integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `ApiVersioningServiceCollectionExtensions.cs` | 95 | 90 | 0 | 0 | 80 | One method with a null check; guard tests run the valid call too |
| `EncinaApiVersioningOptions.cs` | 100 | 100 | 0 | 0 | 100 | One property read by registration |
| `HttpApiVersionContext.cs` | 90 | 60 | 0 | 0 | 90 | Guard tests build the provider and read the no-request path; the contract flag arrives in Phase 3 (target then 60) |

`IApiVersionContext.cs` has no executable code (all flags 0 for that reason). The 0 contract and property targets elsewhere: no shared contract and no input space worth generating.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina (.NET 10, nullable, Either-based CQRS library). Issue #192, plan docs/plans/api-versioning-helpers-implementation-plan-192.md. Asp.Versioning does HTTP version negotiation; Encina only connects it. Read the maintainer's answers to D1 and D2 before starting.
TASK: Execute the "Tasks" list of Phase 1: create the package Encina.AspNetCore.Versioning with AddEncinaApiVersioning, EncinaApiVersioningOptions, IApiVersionContext and HttpApiVersionContext, the coverage manifest and the unit and guard tests. Verify with a test how RequestedApiVersion behaves when the default version is assumed, and record the result in the XML docs.
KEY RULES: no [Obsolete]; TryAdd registrations; DI test with ValidateOnBuild and ValidateScopes; PublicAPI files updated; zero warnings; no own version parser or reader; guard tests live in tests/Encina.GuardTests; at most 15 files.
REFERENCE FILES: src/Encina.AspNetCore/ServiceCollectionExtensions.cs; src/Encina.AspNetCore/Encina.AspNetCore.csproj; .github/coverage-manifest/Encina.AspNetCore.json; Directory.Packages.props.
```

</details>

### Phase 2: Middleware, telemetry and EventIds (pull request 2, 15 files, about 550 lines)

<details>
<summary>Tasks</summary>

1. `ApiVersioningMiddleware.cs`: reads `IApiVersionContext`; when `CurrentVersion` is set, tags `Activity.Current` with `encina.api.version` and `encina.api.deprecated`, opens a log scope with the version, increments the counter and logs. No version: calls `next` and does nothing.
2. `ApiVersioningApplicationBuilderExtensions.cs`: `IApplicationBuilder UseEncinaApiVersioning(this IApplicationBuilder app)`.
3. `Diagnostics/ApiVersioningDiagnostics.cs`: `Meter("Encina.AspNetCore.Versioning")`, `Counter<long> encina.api_versioning.requests` with tags `api.version` and `api.deprecated`. The version tag is the declared version of the matched endpoint, never the raw client text, so cardinality is bounded.
4. `Diagnostics/ApiVersioningLogMessages.cs`: 60550 `DeprecatedApiVersionRequested` (Warning), 60551 `ApiVersionSelected` (Debug).
5. `src/Encina/Diagnostics/EventIdRanges.cs`: `ApiVersioning = (60550, 60599)`.
6. `src/Encina/PublicAPI.Unshipped.txt`: the new field.
7. `docs/engineering/eventid-block-registry.md`: registered range row and block row.
8. `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs`: map the assembly.
9. `src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs`: `metrics.AddMeter("Encina.AspNetCore.Versioning")`.
10. `src/Encina.AspNetCore.Versioning/PublicAPI.Unshipped.txt`.
11. `.github/coverage-manifest/Encina.AspNetCore.Versioning.json`.
12. `tests/Encina.UnitTests/AspNetCore/Versioning/ApiVersioningMiddlewareTests.cs`.
13. `tests/Encina.GuardTests/AspNetCore/Versioning/ApiVersioningMiddlewareGuardTests.cs`.
14. `tests/Encina.IntegrationTests/Encina.IntegrationTests.csproj`: project reference.
15. `tests/Encina.IntegrationTests/AspNetCore/Versioning/ApiVersioningTelemetryIntegrationTests.cs` (TestHost, `[Trait("Category", "Integration")]`, no containers).

| File | unit | guard | contract | property | integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `ApiVersioningMiddleware.cs` | 95 | 70 | 0 | 0 | 80 | Both branches are reachable with a fake context; guard tests cover the constructor and the no-version path |
| `ApiVersioningApplicationBuilderExtensions.cs` | 100 | 100 | 0 | 0 | 100 | One checked call |
| `Diagnostics/ApiVersioningDiagnostics.cs` | 100 | 0 | 0 | 0 | 80 | No parameters; guard tests only reach it by accident |

`ApiVersioningLogMessages.cs` is source generated (no coverable lines). A changed `src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs` keeps its manifest targets; measure it.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Pull request 1 of docs/plans/api-versioning-helpers-implementation-plan-192.md is merged. Read the maintainer's answer to D4.
TASK: Execute the "Tasks" list of Phase 2. Register the EventId range 60550-60599 in EventIdRanges.cs and the block registry in the same pull request; first check that no registry row, docs/plans file or open PR claims it, and take the next free 50-id slot if one does (the #190/#191/#193 plans are being written in parallel).
KEY RULES: [LoggerMessage] source generator; EventIds packed sequentially; counter tags only from declared versions; the middleware never changes the response; no exception is caught or swallowed; CRAP <= 10 per changed method.
REFERENCE FILES: src/Encina.AspNetCore/EncinaContextMiddleware.cs; src/Encina/Diagnostics/EventIdRanges.cs; docs/engineering/eventid-block-registry.md; docs/architecture/adr/021-eventid-uniqueness-enforcement.md.
```

</details>

### Phase 3: Endpoint helper, strategy and header tests, documentation (pull request 3, 15 files, about 650 lines)

<details>
<summary>Tasks</summary>

1. `ApiVersionEndpointConventionBuilderExtensions.cs`: `TBuilder HasEncinaApiVersions<TRequest>(this TBuilder builder) where TBuilder : IEndpointConventionBuilder`. Reads the `ApiVersionAttribute` instances of `typeof(TRequest)` and calls `HasApiVersion` or `HasDeprecatedApiVersion`. A type with no attribute throws `InvalidOperationException` at mapping time (a startup configuration error, not business flow).
2. `PublicAPI.Unshipped.txt`.
3. `.github/coverage-manifest/Encina.AspNetCore.Versioning.json`.
4. `tests/Encina.UnitTests/AspNetCore/Versioning/ApiVersionEndpointConventionTests.cs`.
5. `tests/Encina.GuardTests/AspNetCore/Versioning/ApiVersionEndpointConventionGuardTests.cs`.
6. `tests/Encina.ContractTests/Encina.ContractTests.csproj`: project reference.
7. `tests/Encina.ContractTests/AspNetCore/Versioning/ApiVersionContextContractTests.cs`: with no request, nulls and `false`; with a versioned request, requested and current agree.
8. `tests/Encina.IntegrationTests/AspNetCore/Versioning/ApiVersioningStrategyIntegrationTests.cs`: URL segment, query string, header, media type; unsupported and unspecified versions; one validated request per version.
9. `tests/Encina.IntegrationTests/AspNetCore/Versioning/ApiVersioningHeaderIntegrationTests.cs`: `api-supported-versions`, `api-deprecated-versions`, `Sunset`, `Deprecation`, `Link`; assert the exact format the library writes.
10. `src/Encina.AspNetCore.Versioning/README.md`.
11. `docs/features/api-versioning.md` (guide with a Mermaid request flow and the configuration table).
12. `changelog.d/192-api-versioning.added.md`.
13. `docs/INVENTORY.md`.
14. `docs/architecture/adr/`: new ADR "API versioning over Asp.Versioning" (number assigned when the ADR pull request opens).
15. `docs/architecture/adr/index.md`.

| File | unit | guard | contract | property | integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `ApiVersionEndpointConventionBuilderExtensions.cs` | 95 | 70 | 0 | 0 | 80 | Three outcomes (supported, deprecated, none); guard tests cover the null builder and the missing attribute |

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: Pull requests 1 and 2 of docs/plans/api-versioning-helpers-implementation-plan-192.md are merged. Read the maintainer's answers to D3, D5 and D6. If D3 is B, drop tasks 1, 4 and 5.
TASK: Execute the "Tasks" list of Phase 3. Prove the four strategies and the headers on a TestHost application; assert what the library really sends, and correct the guide where the plan's "Unverified" list was wrong.
KEY RULES: tests execute real package code; no Thread.Sleep; Shouldly through Encina.Testing.Shouldly; documentation pages go to docs-writer; changelog fragment, never CHANGELOG.md.
REFERENCE FILES: src/Encina.AspNetCore/README.md; changelog.d/README.md; docs/architecture/adr/index.md; tests/Encina.IntegrationTests/AspNetCore/.
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard | Topic | Relevance |
|----------|-------|-----------|
| RFC 8594 | `Sunset` HTTP header | Written by the library from a sunset policy |
| RFC 9745 | `Deprecation` HTTP header | Expected from a deprecation policy; format unverified until Phase 3 |
| RFC 9457 | Problem Details | Library error responses; related to #191 |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| Request validation pipeline | `src/Encina/Validation/ValidationPipelineBehavior.cs` | One request type per version gets its own validator with no new code |
| EventId ranges | `src/Encina/Diagnostics/EventIdRanges.cs` | New `ApiVersioning` range |
| OpenTelemetry registration | `src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs` | Meter registration |
| ASP.NET Core integration | `src/Encina.AspNetCore/ServiceCollectionExtensions.cs` | Registration style; no dependency added there |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.AspNetCore.Versioning` | `ApiVersioning` 60550-60599; 60550 and 60551 used | Area "Observability and platform" (base 60000), current block 60000-60999 per the #4790 decision (PR #4803). Registry rows end at 60349 and plans on `main` claim up to 60549 (#455); no open PR claimed 60550 or higher on 2026-12-03. Re-check at implementation |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Production code and project files | 19 | New package plus two edits in `Encina` and one in `Encina.OpenTelemetry` |
| Tests (including test project files) | 15 | unit, guard, contract, integration |
| Documentation and metadata | 11 | READMEs, manifest, registry, guide, ADR, changelog |

Counts are per pull request touch: 15 files in each of the three.

### Test types not implemented

| Type | Reason |
|------|--------|
| Property | No domain invariant; parsing belongs to the library |
| Load, benchmark | The middleware adds a feature read and a counter increment; no shared state. Each gets its `.md` justification in the test project |

---

## Combined AI Agent Prompts

<details>
<summary>Combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina is a pre-1.0 .NET 10 CQRS library with Either<EncinaError, T>. Issue #192 asks for API versioning helpers over Asp.Versioning.Http. Issue #348 builds on this plan and must not duplicate it.

IMPLEMENTATION OVERVIEW: Phase 1 creates Encina.AspNetCore.Versioning (registration, options, IApiVersionContext). Phase 2 adds the middleware, the meter, the log events 60550-60551 and the EventId range. Phase 3 adds HasEncinaApiVersions<TRequest>(), the strategy and header integration tests, the guide, the ADR and the changelog fragment. One pull request per phase.

KEY PATTERNS: opt-in AddEncina* with TryAdd and a ValidateOnBuild DI test; library readers, parser and ApiVersion type only; per-file per-flag coverage targets as listed in each phase; [LoggerMessage] with registered ids; at most 15 files and 1500 changed lines per pull request.

REFERENCE FILES: docs/plans/api-versioning-helpers-implementation-plan-192.md; src/Encina.AspNetCore/ServiceCollectionExtensions.cs; src/Encina/Diagnostics/EventIdRanges.cs; docs/engineering/eventid-block-registry.md; AGENTS.md.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Nothing is read from a store; each version has its own request type, so existing query caching keys by type. The issue marked it deferred; no work is left to open an issue for |
| 2 | OpenTelemetry | ✅ | Activity tags and the `encina.api_versioning.requests` counter (Phase 2) |
| 3 | Structured Logging | ✅ | Log scope and events 60550-60551 (Phase 2) |
| 4 | Health Checks | ❌ | No external dependency |
| 5 | Validation | ✅ | Per-version request types run through the existing validation behavior; proved in Phase 3 |
| 6 | Resilience | ❌ | No external call |
| 7 | Distributed Locks | ❌ | No shared state |
| 8 | Transactions | ❌ | No writes |
| 9 | Idempotency | ❌ | The idempotency key is the client's and is not changed by versioning |
| 10 | Multi-Tenancy | ❌ | No tenant data; per-tenant version policies are not an acceptance criterion and can use the library's own extension points |
| 11 | Module Isolation | ❌ | Module contract versions belong to #366, which leaves HTTP versions to `Asp.Versioning` |
| 12 | Audit Trail | ❌ | A deprecated-version call is not a security or compliance event; the counter and event 60550 make it observable |

---

## Prerequisites & Dependencies

- No blocking prerequisite.
- **#348**: depends on this plan; starts after pull request 3.
- **#190** and **#193** (planned in parallel): endpoint organization. `HasEncinaApiVersions<TRequest>()` extends `IEndpointConventionBuilder`, so it composes with whatever they map. The `MapEncinaEndpoints(config => config.WithApiVersioning(...))` sketch of #192 is **not** delivered here: `MapEncinaEndpoints` does not exist and its shape belongs to those plans. They must also not claim EventIds 60550-60599.
- **#191** (planned in parallel): see Design Choice 6.
- **#446** (OpenAPI): version-per-document generation is its concern.
- **#366**: module versioning; no shared type.

---

## Next Steps

1. The maintainer answers D1 to D6 when work starts.
2. Adversarial review marks the Settled choices (7 and 8) as verified.
3. Implement pull requests 1 to 3 in order, then #348.
