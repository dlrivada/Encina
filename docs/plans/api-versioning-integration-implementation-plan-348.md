# Implementation Plan: API Versioning Integration (versioned handlers, version discovery, MVC)

> **Issue**: [#348](https://github.com/dlrivada/Encina/issues/348) (carries `IApiVersionContext` from #389 and the version discovery endpoint from #458)
> **Type**: Feature
> **Complexity**: Low to medium (2 pull requests, after #192)
> **Milestone**: v0.18.0 — Integration & Platform Capabilities
> **Sibling**: [#192](https://github.com/dlrivada/Encina/issues/192) (plan `docs/plans/api-versioning-helpers-implementation-plan-192.md`)
> **Provider category**: none

---

## Summary

#348 and #192 describe the same feature area. **Most of #348 is covered by the #192 plan**, which owns the package `Encina.AspNetCore.Versioning`, the registration, the four strategies, the headers, `IApiVersionContext` and the telemetry. This plan adds only what is left: the version discovery endpoint, the proof that different handlers serve different versions, and the proof that MVC controllers work. Whether #348 stays open for that remainder or is closed as covered is Design Choice 5; this plan closes nothing.

State of `origin/main` (`61e36e9c7`): no versioning code, no `Asp.Versioning` reference, no `IRequestDispatcher` and no `EncinaErrors.UnsupportedApiVersion` in `src/` or `tests/`.

| #348 task or criterion | Status in this plan family |
|------------------------|----------------------------|
| Create `Encina.AspNetCore.Versioning` | #192 plan, Phase 1 |
| `[ApiVersion]` for handlers and requests | #192 plan, Design Choice 3. Under its option A the attribute goes on **request types**, not on handler classes: a handler is versioned through the request type it handles |
| `IApiVersionResolver` and built-in resolvers | Design Choice 1 below (recommended: the library's readers, no Encina interface) |
| `VersionedRequestDispatcher`, version-aware handler registration | Design Choice 2 below (recommended: routing by endpoint, no dispatcher) |
| Deprecation header middleware, headers "automatically added" | #192 plan: no Encina middleware writes them. Under its D5 option A the `Sunset` and `Deprecation` headers need a library policy; `Deprecated = true` alone adds neither (it only lists the version in `api-deprecated-versions`) |
| Multiple strategies, clear errors for unsupported versions | #192 plan |
| `IApiVersionContext` (from #389) | #192 plan, Phase 1 |
| Version discovery endpoint (from #458) | **This plan, Phase 1** |
| Integration with `Asp.Versioning.Mvc` | **This plan, Phase 2** (Design Choice 4) |
| Handlers routed by version | **This plan, Phase 2** (proof and guide) |

The two `GetProductQuery` handlers with different DTOs in the issue do not compile: `IQueryHandler<TQuery, TResponse>` requires `TQuery : IQuery<TResponse>`. The recommended design uses one request type per contract version.

**Third-party facts** (checked on 2026-12-03 against `api.nuget.org` and the packages' XML documentation): `Asp.Versioning.Http` 10.2.3 and `Asp.Versioning.Mvc` 10.2.1 exist, MIT licence. `IApiVersionDescriptionProviderFactory.Create(EndpointDataSource)`, `ApiVersionDescription` (`ApiVersion`, `IsDeprecated`, `SunsetPolicy`, `DeprecationPolicy`), `IsApiVersionNeutral()` and `IApiVersioningBuilder.AddMvc()` are documented. **Unverified**: whether the description provider factory is registered by `AddApiVersioning` alone or needs another call, and whether calling `AddApiVersioning()` a second time to reach `AddMvc()` is harmless. The first test of each phase answers these.

**Estimated scope**: about 800 lines (about 200 production, 450 tests, 150 documentation), 2 pull requests of 14 and 8 files.

**Affected packages**: `Encina.AspNetCore.Versioning`. `Encina` (core) is not touched under the recommended options, although #348 lists it.

---

## Design Choices

<details>
<summary><strong>1. Encina resolvers or the library's readers (Dilemma D1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) No `IApiVersionResolver`; the `Asp.Versioning` readers are the strategies** | One implementation of negotiation, aware of routing and of the error responses | The task "implement `IApiVersionResolver`" is not delivered |
| **B) `IApiVersionResolver.Resolve(IRequestContext)` plus four classes, as the issue shows** | A resolver could work outside HTTP | Duplicates the readers; `IRequestContext` carries no URL, query or header, so the built-in classes would need the HTTP request anyway |

### Chosen Option: **A — library readers** (recommended, pending the maintainer)

### Rationale

A wins when every versioned entry point is HTTP. B wins if message consumers or gRPC services must resolve a version through the same interface; then it needs its own design of what each transport exposes.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. How a version reaches the right handler (Dilemma D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One request type per contract version; endpoints on the same route declare their version and each sends its own type** | Compiles and type checks; DI, validation, caching and authorization work per version; no new runtime | One endpoint mapping per version |
| **B) `VersionedRequestDispatcher` with a handler registry keyed by request type and version, as the issue shows** | One endpoint; non-HTTP callers can route by version | Bypasses the one-handler registration (`TryAdd`) of `AddEncina`; a second dispatch path that every pipeline feature must support; cannot return different response types for one request type |
| **C) A version map helper that picks the request factory by `IApiVersionContext.CurrentVersion` inside one endpoint** | One mapping, still one type per version | A second routing table beside the endpoint routing; the response type of the endpoint becomes `object` |

### Chosen Option: **A — routing by endpoint** (recommended, pending the maintainer)

### Rationale

A wins when versions are HTTP contracts. B wins if a non-HTTP caller sends one message type and the version decides the handler; it would then need an error such as `encina.versioning.unsupported_version` with `ErrorCategory.InvalidRequest` (ADR-062) and its own plan. C wins if endpoint declarations must not grow with the number of versions. Under A the criterion "dispatcher automatically routes to the correct handler version" is met by endpoint routing, not by a dispatcher.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Access to the discovery endpoint (Dilemma D3)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `MapEncinaApiVersionDiscovery()` is opt-in and returns the route handler builder; the application adds `RequireAuthorization()` or not** | Same as other mapped endpoints in ASP.NET Core; public APIs can publish their versions | Anonymous unless the application or its fallback policy says otherwise |
| **B) The endpoint requires authorization by default; an explicit option allows anonymous** | Closed by default | Clients that need to learn the versions often have no credentials yet |

### Chosen Option: **A — the application decides** (recommended, pending the maintainer)

### Rationale

A wins when version numbers and sunset dates are public information, which the response headers already expose. B wins if the maintainer treats the discovery document as an inventory that must not be public. The document never lists routes, handler names or types.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. MVC controllers (Dilemma D4)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) No `Asp.Versioning.Mvc` reference in the package; the application adds `AddMvc()`; Encina proves with an integration test that `IApiVersionContext`, telemetry and discovery work, and documents it** | Minimal API users do not get MVC assemblies | One extra line in controller applications |
| **B) The package references `Asp.Versioning.Mvc` and calls `AddMvc()` from an option** | One registration call | Every user of the package gets the dependency |
| **C) A third package `Encina.AspNetCore.Versioning.Mvc`** | Clean dependencies and one call | A package for a few lines |

### Chosen Option: **A — test and document** (recommended, pending the maintainer)

### Rationale

A wins because Encina's pieces read the request and endpoint metadata, which do not depend on how the endpoint was declared; the test proves it. B wins if the task "integrate with `Asp.Versioning.Mvc`" means a package reference. C wins if both that and a small dependency set are required.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. What happens to #348 as an issue (Dilemma D5)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Keep #348, reduced to this plan, implemented after #192** | The carried items of #389 and #458 keep their home; smaller pull requests | Two issues and two plans for one area |
| **B) Move the discovery endpoint and the proofs into #192 and close #348 as covered** | One issue | #192 grows; the history of the duplicate triage moves again |

### Chosen Option: **A — keep with reduced scope** (recommended, pending the maintainer)

### Rationale

A wins while the discovery endpoint can ship later than negotiation. B wins if the maintainer wants one issue per feature area; Phases 1 and 2 below then become pull requests 5 and 6 of #192. Only the maintainer closes or edits issues.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Public names and defaults of discovery (Dilemma D6)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Default path `/api/versions`; public records `ApiVersionDocument(Versions)` and `ApiVersionEntry(Version, IsDeprecated, SunsetDate, Links)`; public `ApiVersionCatalog`** | One call with a predictable path; an application can serve the document from its own endpoint | Four public types to keep; the path may collide with an application resource named "versions" |
| **B) No default path (the caller passes it); the records public, the catalog internal** | Nothing is claimed in the application's URL space; smaller public surface | Every application chooses a path; the document cannot be reused outside the mapped endpoint |
| **C) Default path under a well-known prefix such as `/.well-known/api-versions`, types as in A** | Does not collide with application resources | That well-known name is not registered; versioned prefixes and gateways often do not route it |

### Chosen Option: **A — `/api/versions` with a public catalog** (recommended, pending the maintainer)

### Rationale

A wins when applications want a working endpoint with no arguments. B wins if the package must claim no URL and keep the smallest surface; the catalog's guard and contract targets would then be reached through the endpoint. C wins if the application's `/api` space is fully its own.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. Source of the discovery data (Dilemma D7)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The library's `IApiVersionDescriptionProviderFactory` over the application's `EndpointDataSource`** | Reflects what is really mapped, including deprecation and sunset policies | Depends on the library's registration (see Unverified) |
| **B) A list the application declares in Encina options** | No dependency on the provider | Drifts from the mapped endpoints |

### Chosen Option: **A — the library's description provider** (recommended, pending the maintainer)

### Rationale

A wins when the document must describe what the application really maps. B wins if the maintainer wants to publish versions that are not mapped endpoints (announced or retired ones), or if the Phase 1 registration test shows that the provider factory cannot be resolved with the library's public registration.

**Class:** Dilemma

</details>

---

## Implementation Phases

Both phases start after the four pull requests of #192 are merged. Each builds alone.

### Phase 1: Version discovery endpoint (pull request 1, 14 files, about 500 lines)

<details>
<summary>Tasks</summary>

All source files are in `src/Encina.AspNetCore.Versioning/`.

1. `Discovery/ApiVersionDocument.cs`: `sealed record ApiVersionDocument(IReadOnlyList<ApiVersionEntry> Versions)` and `sealed record ApiVersionEntry(string Version, bool IsDeprecated, DateTimeOffset? SunsetDate, IReadOnlyList<string> Links)`.
2. `Discovery/ApiVersionCatalog.cs`: `sealed class ApiVersionCatalog(IApiVersionDescriptionProviderFactory factory, EndpointDataSource endpoints)` with `ApiVersionDocument GetDocument()`, ordered by version.
3. `Discovery/ApiVersionDiscoveryEndpointRouteBuilderExtensions.cs`: `RouteHandlerBuilder MapEncinaApiVersionDiscovery(this IEndpointRouteBuilder endpoints, string pattern = "/api/versions")`; version neutral; rejects a null builder and a blank pattern.
4. `ApiVersioningServiceCollectionExtensions.cs`: register the catalog with `TryAddSingleton` and whatever the factory needs.
5. `PublicAPI.Unshipped.txt`.
6. `.github/coverage-manifest/Encina.AspNetCore.Versioning.json`.
7. `tests/Encina.UnitTests/AspNetCore/Versioning/ApiVersionCatalogTests.cs`, including the `ValidateOnBuild` and `ValidateScopes` provider.
8. `tests/Encina.GuardTests/AspNetCore/Versioning/ApiVersionDiscoveryGuardTests.cs`.
9. `tests/Encina.ContractTests/AspNetCore/Versioning/ApiVersionDocumentContractTests.cs`: resolve `ApiVersionCatalog` from the provider of an application with mapped versions, call `GetDocument()`, and check its ordering, its entries and the JSON property names of the serialized result.
10. `tests/Encina.IntegrationTests/AspNetCore/Versioning/ApiVersionDiscoveryIntegrationTests.cs` (TestHost): supported, deprecated and sunset versions; `RequireAuthorization()` composes.
11. `src/Encina.AspNetCore.Versioning/README.md`.
12. `changelog.d/348-api-version-discovery.added.md`.
13. `tests/Encina.LoadTests/AspNetCore/Versioning/ApiVersionDiscovery.md`: load test justification.
14. `tests/Encina.BenchmarkTests/AspNetCore/Versioning/ApiVersionDiscovery.md`: benchmark justification.

| File | unit | guard | contract | property | integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `Discovery/ApiVersionDocument.cs` | 100 | 0 | 100 | 0 | 100 | Positional records with no checks; guard tests have no argument to reject |
| `Discovery/ApiVersionCatalog.cs` | 90 | 60 | 60 | 0 | 90 | Guard tests resolve the catalog from the provider and read an empty document |
| `Discovery/ApiVersionDiscoveryEndpointRouteBuilderExtensions.cs` | 90 | 80 | 0 | 0 | 90 | Two argument checks and one mapping, all reachable |

Property targets are 0: the mapping from descriptions to entries has no input space beyond the unit cases. `ApiVersioningServiceCollectionExtensions.cs` keeps its #192 targets.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina (.NET 10, nullable). The four pull requests of docs/plans/api-versioning-helpers-implementation-plan-192.md are merged: package Encina.AspNetCore.Versioning, AddEncinaApiVersioning, IApiVersionContext. This is issue #348, plan docs/plans/api-versioning-integration-implementation-plan-348.md. Read the maintainer's answers to D3, D5, D6 and D7. If D3 is B, add the default authorization and the anonymous opt-out; if D6 or D7 is not A, stop: the phase must be re-planned.
TASK: Execute the "Tasks" list of Phase 1: the version document records, ApiVersionCatalog over IApiVersionDescriptionProviderFactory, MapEncinaApiVersionDiscovery and their tests. First write a test that shows whether the factory is registered by AddApiVersioning.
KEY RULES: no second list of versions; the document holds no route, handler or type names; DI test with ValidateOnBuild and ValidateScopes; PublicAPI updated; XML docs; guard tests in tests/Encina.GuardTests; changelog fragment.
REFERENCE FILES: src/Encina.AspNetCore.Versioning/ApiVersioningServiceCollectionExtensions.cs; src/Encina.AspNetCore/DPIAEndpointExtensions.cs (endpoint mapping style); .github/coverage-manifest/Encina.AspNetCore.Versioning.json.
```

</details>

### Phase 2: Versioned handlers and MVC, proved and documented (pull request 2, 8 files, about 350 lines)

<details>
<summary>Tasks</summary>

1. `Directory.Packages.props`: `Asp.Versioning.Mvc` 10.2.1 (used by the test project only).
2. `tests/Encina.IntegrationTests/Encina.IntegrationTests.csproj`: package reference.
3. `tests/Encina.IntegrationTests/AspNetCore/Versioning/VersionedHandlerRoutingIntegrationTests.cs`: one route, two versions, two request types with different DTOs and handlers; each version has its own validator; unsupported version is rejected before any dispatch.
4. `tests/Encina.IntegrationTests/AspNetCore/Versioning/MvcVersioningTestController.cs`.
5. `tests/Encina.IntegrationTests/AspNetCore/Versioning/MvcApiVersioningIntegrationTests.cs`: `IApiVersionContext`, the telemetry tags and the discovery document with controllers.
6. `docs/features/api-versioning.md`: sections "Versioning handlers", "Controllers" and "Version discovery".
7. `src/Encina.AspNetCore.Versioning/README.md`.
8. `docs/INVENTORY.md`.

No `src/` code changes, so there are no new coverage targets. If the controller test shows that Encina code is needed, stop and report. This pull request meets the last criterion of both issues ("version-aware handler resolution"), so under D2 option A it says `Fixes #348` and `Fixes #192`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Phase 1 of docs/plans/api-versioning-integration-implementation-plan-348.md is merged. Read the maintainer's answers to D2 and D4. Under D2 option B or C, or D4 option B or C, stop: this phase must be re-planned.
TASK: Execute the "Tasks" list of Phase 2: prove per-version handler routing and MVC support with TestHost integration tests and document both.
KEY RULES: tests execute real package code and assert responses; [Trait("Category", "Integration")], no containers needed; documentation goes to docs-writer; no production code.
REFERENCE FILES: tests/Encina.IntegrationTests/AspNetCore/Versioning/ApiVersioningStrategyIntegrationTests.cs (from #192); docs/features/api-versioning.md.
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard | Topic | Relevance |
|----------|-------|-----------|
| RFC 8594 | `Sunset` HTTP header | The sunset date shown by discovery is the one the header carries |
| RFC 9745 | `Deprecation` HTTP header | Written by the library; configured in the #192 plan |
| RFC 8288 | Web linking | Links of sunset and deprecation policies |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| One handler per request and response type | `src/Encina/Core/ServiceCollectionExtensions.cs` (`TryAdd`) | Reason for one request type per version |
| CQRS contracts | `src/Encina/Abstractions/CqrsContracts.cs` | The constraint on handler response types |
| Validation pipeline | `src/Encina/Validation/ValidationPipelineBehavior.cs` | Per-version validation |
| Package from #192 | `src/Encina.AspNetCore.Versioning/` (created by that plan) | Everything shared |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.AspNetCore.Versioning` | none new | The `ApiVersioning` range (60550-60599) is registered by the #192 plan; this plan adds no log message |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Production code | 5 | Three new files, registration, public API |
| Tests and project files | 9 | unit, guard, contract, integration, package references |
| Documentation, metadata and test justifications | 8 | manifest, README (twice), changelog, guide, inventory, two `.md` justifications |

### Test types not implemented

| Type | Reason |
|------|--------|
| Property | No invariant beyond the unit cases |
| Load, benchmark | Discovery is a low-traffic read of in-memory metadata; each gets its `.md` justification (Phase 1, tasks 13 and 14) |

---

## Combined AI Agent Prompts

<details>
<summary>Combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina is a pre-1.0 .NET 10 CQRS library. API versioning is delivered by the #192 plan; issue #348 adds the remainder on top of it.

IMPLEMENTATION OVERVIEW: Phase 1 adds the version discovery endpoint to Encina.AspNetCore.Versioning. Phase 2 proves per-version handler routing and MVC support with integration tests and documents both. No dispatcher, no Encina resolver, no second version type under the recommended options; read the maintainer's answers to D1-D7 first.

KEY PATTERNS: reuse the Asp.Versioning metadata; opt-in endpoint mapping that returns its builder; TryAdd and a ValidateOnBuild DI test; per-file per-flag targets as listed; at most 15 files and 1500 changed lines per pull request.

REFERENCE FILES: docs/plans/api-versioning-integration-implementation-plan-348.md; docs/plans/api-versioning-helpers-implementation-plan-192.md; src/Encina/Abstractions/CqrsContracts.cs; AGENTS.md.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ⏭️ | The discovery document needs none, but a handler shared by several versions that varies by `IApiVersionContext` would share one cache entry. Follow-up issue to be created (API versioning follow-ups, same as in the #192 plan) |
| 2 | OpenTelemetry | ✅ | Delivered by the #192 middleware; Phase 2 proves it for controllers |
| 3 | Structured Logging | ❌ | Version selection and deprecation are logged by #192; discovery adds no event |
| 4 | Health Checks | ❌ | No external dependency |
| 5 | Validation | ✅ | Phase 2 proves one validator per version |
| 6 | Resilience | ❌ | No external call |
| 7 | Distributed Locks | ❌ | No shared state |
| 8 | Transactions | ❌ | No writes |
| 9 | Idempotency | ⏭️ | A key reused across versions could replay another version's response. Same follow-up issue |
| 10 | Multi-Tenancy | ⏭️ | Tenant-specific version policies. Same follow-up issue |
| 11 | Module Isolation | ❌ | Cannot apply: versions are declared on each endpoint that a module maps, so there is no shared registration to scope; module contract versions are #366 |
| 12 | Audit Trail | ⏭️ | Audit of calls to deprecated versions. Same follow-up issue |

---

## Prerequisites & Dependencies

- **Blocking**: pull requests 1 to 4 of #192, and the maintainer's answers to that plan's D1 to D7. If #192 D1 is "extend `Encina.AspNetCore`", the paths here move with it.
- `IApiVersionContext` is declared once, by #192; this plan adds no second declaration.
- **#366**: module versioning; no shared type. Mapping an HTTP version to a requested module version is in neither plan.
- **#190** and **#193** (planned in parallel): discovery and versioned endpoints use standard endpoint builders and compose with their grouping.
- **#446**: one OpenAPI document per version is its concern; it can read the same description provider.
- The related issue "#347 - OpenAPI Integration" in the body of #348 is the closed Specification Pattern issue; the OpenAPI issue is #446.

---

## Next Steps

1. The maintainer answers D1 to D7 when work starts; D5 first.
2. Implement after #192, one pull request per phase.
