# Implementation Plan: OpenAPI Documentation of Encina Error Responses (`Encina.AspNetCore.OpenApi`)

> **Issue**: [#198](https://github.com/dlrivada/Encina/issues/198) - [FEATURE] OpenAPI 3.1 Enhanced - Schema Generation and SDK Generation
> **Type**: Feature
> **Milestone**: v0.18.0 - Integration & Platform Capabilities
> **Sibling**: [#446](https://github.com/dlrivada/Encina/issues/446) (plan `docs/plans/openapi-validation-constraints-implementation-plan-446.md`). **This plan owns every shared piece**: the package, the registration, the transformer entry point, the problem schema, the error declaration and the logs. #446 only adds on top.
> **Governing decision**: [#2514](https://github.com/dlrivada/Encina/issues/2514), comment of 2026-10-21 (option b)
> **Complexity**: Medium (4 pull requests)
> **Estimated Scope**: ~500 lines of production code, ~900 lines of tests, ~350 lines of documentation and metadata

---

## Summary

### What exists today (read on 2026-12-07, `origin/main` `2ff89968d`)

- No OpenAPI code in `src/`, and no `Microsoft.AspNetCore.OpenApi`, `Microsoft.OpenApi`, NSwag, Kiota or Swashbuckle entry in `Directory.Packages.props`.
- `Encina.AspNetCore` writes failures with `ProblemDetailsExtensions.ToProblemDetails`: `status`, `title`, `detail` (Development only), `instance` (opt-in), `traceId`, `correlationId`, `errorCode`, `exception` (Development only). The status comes from `ErrorCategoryHttp` (ADR-062, 14 categories).
- The repository targets `net11.0` since #4278 (`Directory.Build.props`), although `AGENTS.md` §1 still says .NET 10. The issue's "OpenAPI 3.1" and "`OpenApiSchema.Nullable` removed" statements apply to the `Microsoft.OpenApi` object model used here.
- #48 rejected an `Encina.OpenApi` package; #2514 superseded that rejection. No ADR records either (`docs/architecture/adr/`), and `docs/engineering/PROJECT-HISTORY.md:530` still states the rejection.

### What this plan delivers

A new opt-in package, `Encina.AspNetCore.OpenApi`, of transformers over the native `Microsoft.AspNetCore.OpenApi`:

1. A shared problem schema component that matches the body `ToProblemDetails` writes.
2. Per-endpoint error responses: the HTTP status of each declared `ErrorCategory` and the `errorCode` values a client can receive.
3. Registration: an `OpenApiOptions` extension, `AddEncinaTransformers`, that #446 plugs into (register row C9); whether an `AddEncinaOpenApi` service method also exists is Design Choice 8.
4. The ADR and document alignment #2514 left open, and a how-to for client SDK generation.

**Provider category**: none (HTTP documentation). The validation category (`AGENTS.md` §5) is handled by #446 (FluentValidation); data annotations, which MiniValidator also reads, are mapped by the framework itself (proved by a test in Phase 3).

**Affected packages**: new `Encina.AspNetCore.OpenApi`; `Encina` (EventId range only).

**Where each acceptance criterion of #198 lands**

| #198 criterion | Delivered by |
|----------------|--------------|
| Auto-generate schemas from handler types | Framework (types exposed by endpoints); endpoint exposure is #190 and #193 (Design Choice 3) |
| Data annotation to constraint mapping | Framework; proved by Phase 3 |
| XML comments integration | Framework XML comment source generator; how-to, Phase 4 (register row C4) |
| Encina error response documentation | Phases 1 and 2 |
| Document transformers for customization | Phase 1 (public extension over `OpenApiOptions`) |
| YAML export support | Framework (`MapOpenApi` with a `.yaml` route); proved by Phase 3 |
| OpenAPI 3.1 compliance | Phase 3 (Design Choice 4) |
| Client SDK generation helpers | Design Choice 5 |
| Security scheme documentation | #446 plan, Design Choice 4 |
| Unit tests, documentation, warnings, coverage | Phases 1-4 |

**Third-party facts** (checked on 2026-12-07 against `api.nuget.org` nuspec files; nothing was executed)

| Package | Version | Facts |
|---------|---------|-------|
| `Microsoft.AspNetCore.OpenApi` | 11.0.0 | MIT; `net11.0`; depends on `Microsoft.OpenApi` `[3.11.0, 4.0.0)` and `Microsoft.Extensions.Hosting` 11.0.0 |
| `Microsoft.OpenApi` | 3.11.1 | MIT; the object model the transformers edit |
| `Microsoft.Extensions.ApiDescription.Server` | 11.0.0 exists | Build-time document generation, named only in the how-to |

**Unverified** (Phase 1 proves each before relying on it): that central package management restores `Microsoft.Extensions.Hosting` 11.0.0 beside the repository's 10.0.12 `Microsoft.Extensions.*` pins without a downgrade error; the default `OpenApiVersion` of 11.0.0 (3.1 or 3.2); the exact transformer context members (`ApplicationServices`, `Description`, `GetOrCreateSchemaAsync`) in 11.0.0; the list of data annotations the framework maps; whether the `.yaml` route needs an extra package on 11.0.0.

---

## Design Choices

<details>
<summary><strong>1. Package and relation with #446</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) New `Encina.AspNetCore.OpenApi`, referencing `Encina.AspNetCore` and the native OpenAPI package** | Pay for what you use; the name and shape the maintainer chose | A new package to ship |
| **B) Transformers inside `Encina.AspNetCore`** | No new package | Every `Encina.AspNetCore` user pulls the OpenAPI dependency |
| **C) `Encina.OpenApi`, the name in both issues** | Matches the issue text | The name was replaced by the decision |

### Chosen Option: **A - `Encina.AspNetCore.OpenApi`**

### Rationale

The maintainer decided the package and its narrow scope: it documents the `EncinaError` responses of each endpoint (statuses and error codes), their schema and validation constraints, on top of the native transformers. B was explicitly set aside there (pay-for-what-you-use).

- Class: Settled
- Settled by: #2514 maintainer decision of 2026-10-21 (comment); `AGENTS.md` §1

</details>

<details>
<summary><strong>2. How an endpoint declares its errors</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `ProducesEncinaErrorsAttribute` read from endpoint metadata only (handler method or `.ProducesEncinaErrors(...)`)** | One source; works with any endpoint | The issue's sketch (attribute on the command) does not work |
| **B) The same attribute on the request type only** | Matches the sketch; declared once per command | The transformer must find the request type among the parameters; endpoints with `[AsParameters]` or route-only input are missed |
| **C) Both, endpoint metadata first, request body type second, values unioned** | Sketch works and every endpoint can declare | Two places to look; more tests |

### Chosen Option: **C - both, unioned** (recommended, pending the maintainer)

### Rationale

Union never hides a declared error. A wins when endpoints, not commands, own the HTTP contract; B wins when every endpoint is generated from its command (#190, #193).

- Class: Dilemma

</details>

<details>
<summary><strong>3. "Auto-generate schemas from handler types"</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Rely on the framework: a type has a schema when an endpoint uses it; exposure is #190 and #193** | No phantom operations; no duplicate of the framework | A command with no endpoint has no schema |
| **B) A document transformer that scans assemblies and adds a component schema for every command and query** | Literal reading of the criterion | Components no operation references; internal commands published to clients |

### Chosen Option: **A - schemas follow endpoints** (recommended, pending the maintainer)

### Rationale

The decided scope is documenting what endpoints can return, on top of the framework. B also publishes internal request names. B wins when a non-HTTP consumer needs the schemas of messages.

- Class: Dilemma

</details>

<details>
<summary><strong>4. OpenAPI version of the document</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Leave `OpenApiOptions.OpenApiVersion` to the application; transformers work on the object model; tests assert a 3.1 document** | No hidden override of a framework setting | If the framework default is 3.2, "3.1 compliance" needs one line in the application |
| **B) `AddEncinaTransformers` sets 3.1 unless the application sets another value afterwards** | The criterion holds out of the box | Overrides the framework default; the how-to must say so |

### Chosen Option: **A - application's setting** (recommended, pending the maintainer)

### Rationale

The package documents errors; it does not own the document. B wins if Phase 1 finds that the default is not 3.1 and the maintainer reads the criterion as the default output.

- Class: Dilemma

</details>

<details>
<summary><strong>5. Client SDK generation helpers</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A how-to: build-time document plus Kiota, NSwag or OpenAPI Generator; a test proves the document is generated** | Nothing to maintain per generator; inside the decided scope | "Helpers" is read as documentation |
| **B) Ship MSBuild targets or a tool that runs one generator** | One command for the user | Outside the decided scope; pins a third-party tool and its templates |
| **C) Move SDK generation to its own follow-up feature** | Nothing is reinterpreted | #198 stays open for that criterion or its text changes |

### Chosen Option: **A - how-to** (recommended, pending the maintainer)

### Rationale

Generators consume the standard document; the package's work is making that document correct. B wins if a supported generator and its settings become part of what Encina promises. The criterion text is the maintainer's to accept or amend.

- Class: Dilemma

</details>

<details>
<summary><strong>6. Endpoints that declare nothing</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Add nothing; only declared errors are documented** | The document never claims an error that cannot happen | Undeclared failures (500, 401) are missing |
| **B) Add every ADR-062 status to every endpoint** | Nothing is missing | Noisy; SDK generators create error types that never occur |
| **C) Option `DefaultErrorCategories`, empty by default** | The application adds its global set once | One more option |

### Chosen Option: **C - empty default set** (recommended, pending the maintainer)

### Rationale

Default behavior equals A, and an application with global authentication states it once. B matches `WithEncinaResponses()` of the #193 plan, which an application can still call per endpoint.

- Class: Dilemma

</details>

<details>
<summary><strong>7. Declared unit: category or error code</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `ErrorCategory` values, plus validation error code strings (whether they must be exhaustive is register row C7)** | Matches what the wire carries; the status comes from `ErrorCategoryHttp` | Non-validation codes are not listed |
| **B) Internal error code strings** | One entry per failure | A code alone has no status, and the wire hides it |
| **C) Error types such as `NotFoundError` (the sketch)** | Strongly typed | Those types do not exist; errors are `EncinaError` values |

### Chosen Option: **A - categories and validation codes**

### Rationale

`errorCode` carries the category slug for every error and the exact code only for `Validation`. B and C would document values a client never receives. A declaration that gives validation codes without the `Validation` category throws `ArgumentException` (the `ValidationCodes` setter checks the categories of the constructor). The code strings are published in the document, so the XML documentation and the how-to warn against listing internal code names.

- Class: Settled
- Settled by: #3426 maintainer decision D2 of 2026-11-30; ADR-062

</details>

<details>
<summary><strong>8. Registration surface</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Only `OpenApiOptions.AddEncinaTransformers(...)`** | One surface; composes with `AddOpenApi` and several documents | The issues' `AddEncinaOpenApi` does not exist |
| **B) Also `services.AddEncinaOpenApi(documentName, configure)`, which is `AddOpenApi` plus the extension** | The name both issues ask for; one line for the simple case | Two entry points to document |

### Chosen Option: **B - extension plus service method** (recommended, pending the maintainer)

### Rationale

The extension exists under both options (register row C9); the question is only the extra method. A wins if the maintainer prefers a single surface.

- Class: Dilemma

</details>

### Register of defaults and semantics

| Id | Choice | Class | Basis |
|----|--------|-------|-------|
| C1 | No transformer for `Either<EncinaError, T>`: `Either` is never a wire shape; hosts map `Left` with `ToProblemDetails` and `Right` to the value. The sketch's `EitherSchemaTransformer` is not built | Settled | #2514 scope (documents error responses, schema, constraints); ADR-001 and the existing `ProblemDetailsExtensions` |
| C2 | The problem schema declares every member the body can carry; `detail` and `exception` are optional and described as Development only, `instance` as option dependent. No message text or example value from an `EncinaError` is written into the document | Settled | ADR-062; `ProblemDetailsExtensions.ShouldExposeErrorMessage` (the Development guard) |
| C3 | The documented media type is `application/problem+json`; `Retry-After` is documented for 429 and 503 and `WWW-Authenticate` for 401 | Settled | RFC 9457; ADR-062 |
| C4 | XML comments, data annotation constraints and YAML output are the framework's; the package writes none of them again | Settled | #2514 ("on top of the native transformers"); `AGENTS.md` §3 (every line serves a current purpose) |
| C5 | Telemetry of document generation. Option A: no own `ActivitySource` or `Meter`, since generation runs inside the request ASP.NET Core already traces. Option B: a source for the transformers, as #198 marks tracing as wanted | Dilemma (recommended, pending the maintainer): option A | A wins while generation is cheap; B wins when it is slow enough to profile |
| C6 | A declared category outside the enum, a blank validation code, or codes without the `Validation` category throw `ArgumentException`; a problem inside a transformer is logged by exception type and rethrown, so the document request fails instead of serving a wrong contract | Settled | `AGENTS.md` §3 (errors are never swallowed; `ForLogging()`) |
| C7 | `errorCode` schema of a status that includes `Validation` (400 is shared with `InvalidRequest` and `FailedPrecondition`; the wire carries the exact validation code, never `validation`). Option A: an open string, with declared codes in the description and examples. Option B: require an exhaustive code list and write a closed enum. A status without `Validation` has a closed enum of category slugs under both | Dilemma (recommended, pending the maintainer): option A | A never rejects a real body; B gives SDKs typed codes and breaks when a validator adds one |
| C8 | The application already declared a `application/problem+json` schema at a status the endpoint also declares through the package. Option A: keep the application's schema. Option B: replace it with the Encina schema | Dilemma (recommended, pending the maintainer): option A | A wins when that response is written by the application (`ProducesValidationProblem`, `Results.Problem`, tenancy); B wins when `ProducesProblem` was only a placeholder for Encina errors, as with `WithEncinaResponses()` of #193 |
| C9 | The public `OpenApiOptions.AddEncinaTransformers` extension exists whatever Design Choice 8 answers | Settled | #198 acceptance criterion "Document transformers for customization"; #2514 ("on top of the native transformers", which are added on `OpenApiOptions`) |
| C10 | A response the endpoint did not declare through the package (directly or through the default set) is never rewritten | Settled | #2514 (the package documents the `EncinaError` responses each endpoint can return); other bodies are not those |

---

## Implementation Phases

Each phase is one pull request and builds alone. Order: 1, 2, 3, 4. Phase 2 starts after #3426 is implemented, so the documented `errorCode` values are the ones on the wire.

### Phase 1: Package, problem schema and registration

<details>
<summary><strong>Tasks</strong></summary>

1. Create `src/Encina.AspNetCore.OpenApi/Encina.AspNetCore.OpenApi.csproj` (reference `Encina.AspNetCore`, `Microsoft.AspNetCore.OpenApi`), `PublicAPI.Shipped.txt`, `PublicAPI.Unshipped.txt`; add the version to `Directory.Packages.props` and the project to `Encina.slnx`.
2. Create `EncinaOpenApiOptions.cs`: `ISet<ErrorCategory> DefaultErrorCategories` (choice 6).
3. Create `EncinaOpenApiExtensions.cs`: `OpenApiOptions AddEncinaTransformers(this OpenApiOptions, Action<EncinaOpenApiOptions>? = null)`; under choice 8 B also `IServiceCollection AddEncinaOpenApi(this IServiceCollection, string documentName = "v1", Action<EncinaOpenApiOptions>? = null)`. Per-document options are captured in the closure, so two documents never share settings.
4. Create `EncinaProblemSchema.cs` (internal: builds the `EncinaProblemDetails` component with `OpenApiSchema` and `JsonSchemaType`, never `Nullable`) and `EncinaProblemDocumentTransformer.cs` (internal `IOpenApiDocumentTransformer`: adds the component once; it rewrites no existing response, register row C10).
5. Add `.github/coverage-manifest/Encina.AspNetCore.OpenApi.json`; reference the project from `Encina.UnitTests` and `Encina.GuardTests`.
6. Tests: `tests/Encina.UnitTests/AspNetCore.OpenApi/EncinaProblemDocumentTransformerTests.cs` (component added once, application responses left untouched, two documents; a DI test built with `ValidateOnBuild` and `ValidateScopes`); `tests/Encina.GuardTests/AspNetCore.OpenApi/EncinaOpenApiExtensionsGuardTests.cs` (null options, null configure accepted; under choice 8 B null services and null or blank document name).
7. `changelog.d/198-openapi-package.added.md`.

Targets are final; the contract and integration values enter the manifest in Phase 3 with their tests. Property is 0 for every file of this plan: the only rule over varied data is category to status, which the contract test enumerates completely.

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `EncinaOpenApiExtensions.cs` | 100 | 80 | 40 | 0 | 60 | checks plus registration; guard runs each check; the document tests register through it |
| `EncinaOpenApiOptions.cs` | 100 | 0 | 0 | 0 | 0 | a set property with no argument validation |
| `EncinaProblemSchema.cs`, `EncinaProblemDocumentTransformer.cs` | 100 | 0 | 60 | 0 | 80 | internal, not visible to `Encina.GuardTests`; every real document runs them |

15 files, about 600 lines.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina issue #198, plan docs/plans/openapi-error-documentation-implementation-plan-198.md. No OpenAPI code exists in src/. The package name and scope are fixed by the #2514 decision.
TASK: Create Encina.AspNetCore.OpenApi with options, registration, the problem schema component and its document transformer, manifest, tests and changelog fragment. First prove the unverified package facts (restore, default OpenApiVersion, transformer API).
KEY RULES: net11.0; never use OpenApiSchema.Nullable or WithOpenApi; apply the maintainer's answers to choices 4, 6 and 8; guard tests only in Encina.GuardTests; ValidateOnBuild + ValidateScopes DI test; zero warnings; CRAP <= 10; PR <= 15 files / 1500 lines.
REFERENCE FILES: src/Encina.AspNetCore/ProblemDetailsExtensions.cs, src/Encina/Errors/ErrorCategoryHttp.cs, Directory.Packages.props, Directory.Build.props.
```

</details>

### Phase 2: Error declarations, per-endpoint responses and logs

<details>
<summary><strong>Tasks</strong></summary>

1. Create `ProducesEncinaErrorsAttribute.cs` (`public sealed`, targets class and method; `params ErrorCategory[] categories`, `string[] ValidationCodes`).
2. Unless choice 2 is B, create `EncinaErrorsEndpointExtensions.cs`: `TBuilder ProducesEncinaErrors<TBuilder>(this TBuilder builder, params ErrorCategory[] categories) where TBuilder : IEndpointConventionBuilder`, plus an overload with validation codes.
3. Create `EncinaErrorsOperationTransformer.cs` (internal `IOpenApiOperationTransformer`): collects declarations per choice 2 and the default set; groups categories by `ErrorCategoryHttp.GetStatusCode`; writes one response per status with the problem schema, the `errorCode` schema of register row C7 and the headers of row C3. A status the application already declared keeps its description, and its schema follows row C8; other responses are not touched (row C10).
4. Modify `EncinaOpenApiExtensions.cs` to add the operation transformer.
5. Create `Diagnostics/OpenApiLogMessages.cs` (60750 declaration applied, Debug; 60751 transformer failure, Error, `ForLogging()`). Register `AspNetCoreOpenApi = (60750, 60799)` in `EventIdRanges.cs` (with its line in `src/Encina/PublicAPI.Unshipped.txt`), add the registry row and the assembly map in `EncinaEventIdAllocationTests.cs`.
6. Package `PublicAPI.Unshipped.txt`, manifest entries.
7. Tests: `EncinaErrorsOperationTransformerTests.cs` (unit); `EncinaErrorsEndpointExtensionsGuardTests.cs` (null builder, null categories, undefined category, blank code, codes without the `Validation` category).
8. `changelog.d/198-openapi-error-responses.added.md`.

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `ProducesEncinaErrorsAttribute.cs` | 100 | 100 | 50 | 0 | 50 | constructor and setter checks are the whole class; the document tests build it |
| `EncinaErrorsEndpointExtensions.cs` | 100 | 80 | 40 | 0 | 40 | checks plus metadata; guard runs each overload, the others map through one |
| `EncinaErrorsOperationTransformer.cs` | 95 | 0 | 60 | 0 | 70 | internal; the contract test runs the per-category path |
| `Diagnostics/OpenApiLogMessages.cs` | 0 | 0 | 0 | 0 | 0 | source-generated, no coverable lines |

14 files, about 600 lines. The contract test is in Phase 3 to keep this pull request inside the file limit.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: Encina issue #198 after Phase 1 and after #3426 (errorCode carries the ADR-062 category slug, exact code only for Validation).
TASK: Add the attribute, the endpoint extension, the operation transformer, logs 60750-60751 with the range registration, unit and guard tests, changelog.
KEY RULES: apply choices 2 and 6 and register rows C7, C8 and C10; slugs come from the helper #3426 adds, never a second table; re-check 60750-60799 against the registry, docs/plans, remote plan branches and open PR diffs; no EncinaError.Message anywhere in the document or logs; CRAP <= 10; PR <= 15 files / 1500 lines.
REFERENCE FILES: src/Encina/Errors/{ErrorCategory,ErrorCategoryHttp}.cs, src/Encina.AspNetCore/ProblemDetailsExtensions.cs, src/Encina/Diagnostics/EventIdRanges.cs, docs/engineering/eventid-block-registry.md.
```

</details>

### Phase 3: Contract and end-to-end document tests

<details>
<summary><strong>Tasks</strong></summary>

1. `tests/Encina.ContractTests/AspNetCore.OpenApi/EncinaProblemSchemaContractTests.cs`: for every category, the body `ToProblemDetails` writes has no member missing from the schema, its status equals the documented one and its `errorCode` validates against the documented schema (closed enum, or the schema row C7 gives for `Validation`). Add the project reference to `Encina.ContractTests.csproj`.
2. `tests/Encina.IntegrationTests/AspNetCore.OpenApi/EncinaOpenApiDocumentIntegrationTests.cs` (`TestServer`, no database): fetch the JSON and YAML documents; assert version 3.1, the component, per-status responses, data annotation constraints on a request type, and a real failing call whose body matches the document.
3. Add the project reference and `Microsoft.AspNetCore.TestHost` to `Encina.IntegrationTests.csproj`.
4. Justification files `tests/Encina.LoadTests/AspNetCore.OpenApi/OpenApiDocumentation.md` and `tests/Encina.BenchmarkTests/AspNetCore.OpenApi/OpenApiDocumentation.md` (documentation path, no shared mutable state, no hot path).
5. Raise the contract and integration targets in the manifest to the values of the Phase 1 and Phase 2 tables.
6. Property tests: not planned (targets 0, reason above Phase 1's table).

7 files, about 350 lines.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: Encina issue #198, Phases 1-2 merged.
TASK: Add the contract test, the TestServer document tests, the two justification files and the contract targets.
KEY RULES: parse the document with Microsoft.OpenApi, do not compare raw strings; build the host with ValidateOnBuild and ValidateScopes; [Trait("Category","Integration")]; no database fixture needed.
REFERENCE FILES: src/Encina.AspNetCore.OpenApi/, tests/Encina.IntegrationTests/Encina.IntegrationTests.csproj.
```

</details>

### Phase 4: Documentation and decision record

<details>
<summary><strong>Tasks</strong></summary>

1. ADR (number assigned when the pull request opens) superseding the #48 rejection with the #2514 scope; index line.
2. `src/Encina.AspNetCore.OpenApi/README.md`; `docs/features/openapi-documentation.md` (setup, declaring errors, XML comments, YAML, SDK generation how-to per choice 5).
3. `docs/engineering/PROJECT-HISTORY.md` (link the ADR), `ROADMAP.md` (the #198 and #446 lines name the real package), `docs/INVENTORY.md` rows, as #2514 lists them. The SPEC-000 scope line #2514 mentions is covered by DEC-009 unless the maintainer asks for an explicit entry.

About 7 files, 400 lines.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: Encina issue #198, Phases 1-3 merged.
TASK: Write the ADR, README and feature page, and align PROJECT-HISTORY, ROADMAP and INVENTORY with the #2514 decision.
KEY RULES: pages go to docs-writer; every identifier must exist in src/; verify each third-party generator command by running it, or mark it unverified; English.
REFERENCE FILES: #2514 (Location list), docs/architecture/adr/index.md, .claude/skills/encina-docs/SKILL.md.
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard | Section | Use here |
|----------|---------|----------|
| OpenAPI 3.1 | https://spec.openapis.org/oas/v3.1.0 | Document version; JSON Schema 2020-12 types instead of `nullable` |
| RFC 9457 | Problem details | Body and media type |
| ADR-062 | Category table | Statuses and category names |
| ASP.NET Core OpenAPI | https://learn.microsoft.com/aspnet/core/fundamentals/openapi/overview | Transformers, YAML, XML comments, build-time generation |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `ToProblemDetails` | `src/Encina.AspNetCore/ProblemDetailsExtensions.cs` | The body the schema describes |
| `ErrorCategoryHttp`, `ErrorCategory` | `src/Encina/Errors/` | Status per category |
| `EncinaErrorMetadataKeys` | `src/Encina/Errors/` | Header semantics |
| Endpoint helpers | #190 and #193 plans | Endpoints whose metadata the transformers read |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.AspNetCore.OpenApi` (`AspNetCoreOpenApi`, area Observability and platform) | 60750-60799; 60750-60751 used | Next packed 50 slot after 60700-60749 (SSE, open pull request #4895). On 2026-12-07 no claim at 60750 or higher in `docs/plans` on `main`, the registry, `EventIdRanges.cs` or open pull request diffs. Re-check before registering |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Production (`src/`) | 9 | 8 new source or project files plus `EventIdRanges.cs` |
| PublicAPI, manifest, solution, packages, registry | 6 | |
| Tests | 13 | unit, guard, contract, integration, csproj references, justifications |
| Documentation and changelog | 9 | |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt</strong></summary>

```text
PROJECT CONTEXT: Encina, net11.0, pre-1.0, ROP with Either<EncinaError, T>; HTTP failures are written by Encina.AspNetCore ToProblemDetails with ADR-062 statuses. Rules in AGENTS.md.
IMPLEMENTATION OVERVIEW: Issue #198 in four pull requests: (1) Encina.AspNetCore.OpenApi, registration and problem schema; (2) error declarations, per-endpoint responses, logs 60750-60751 (after #3426); (3) document tests; (4) ADR and docs. This plan owns what #446 builds on.
KEY PATTERNS: native Microsoft.AspNetCore.OpenApi transformers only; never document what the wire does not carry; contract test ties schema to the real body; guard tests in Encina.GuardTests; per-file numeric targets; CRAP <= 10; each PR <= 15 files and 1500 lines.
REFERENCE FILES: src/Encina.AspNetCore/ProblemDetailsExtensions.cs, src/Encina/Errors/, src/Encina/Diagnostics/EventIdRanges.cs, docs/plans/openapi-validation-constraints-implementation-plan-446.md.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | The application can add output caching to `MapOpenApi`; the how-to says so |
| 2 | OpenTelemetry | ❌ | The document request is already traced (register row C5) |
| 3 | Structured Logging | ✅ | 60750-60751, Phase 2 |
| 4 | Health Checks | ❌ | No dependency to check |
| 5 | Validation | ✅ | Attribute and registration arguments are checked; data annotation constraints proved in Phase 3; FluentValidation is #446 |
| 6 | Resilience | ❌ | No external calls |
| 7 | Distributed Locks | ❌ | No shared mutable state |
| 8 | Transactions | ❌ | No data access |
| 9 | Idempotency | ❌ | Read-only document output |
| 10 | Multi-Tenancy | ❌ | The document describes the API, which is the same for every tenant; #198 asks for no tenant variant in its criteria |
| 11 | Module Isolation | ✅ | Per-module documents use the framework's named documents with `AddEncinaTransformers` on each (Phase 1 test with two documents; how-to in Phase 4) |
| 12 | Audit Trail | ❌ | No mutation |

---

## Prerequisites & Dependencies

- #3426 (which `errorCode` clients see) before Phase 2.
- #191 changes the problem body (`errors`, `type`, `timestamp`); whichever lands second updates the schema, and the contract test fails until it does.
- #190 and #193 are not required; they add endpoints these transformers document.
- #231 (`Encina.Validation.OpenApi`) consumes a specification and pins `Microsoft.OpenApi` 3.x too: one version in `Directory.Packages.props` serves both.
- #446 starts after Phase 1.

## Next Steps

1. Maintainer answers choices 2, 3, 4, 5, 6, 8 and register rows C5, C7 and C8 when work starts, together with the #446 Dilemmas.
2. Implement Phases 1-4 in order.
