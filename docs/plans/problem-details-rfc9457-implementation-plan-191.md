# Implementation Plan: RFC 9457 Problem Details in `Encina.AspNetCore`

> **Issue**: [#191](https://github.com/dlrivada/Encina/issues/191) - [FEATURE] Update Problem Details to RFC 9457
> **Type**: Feature
> **Complexity**: Low-medium (4 pull requests, no persistence, no provider matrix)
> **Estimated Scope**: ~300-400 lines of production code, ~600-700 lines of tests

---

## Summary

`ProblemDetailsExtensions.ToProblemDetails` (in `Encina.AspNetCore`) already maps an `EncinaError` to a problem response through the category table of ADR-062. Today it writes `status`, a reason-phrase `title`, `detail` (only under the Development-only option), `instance` (opt-in), `traceId` (`HttpContext.TraceIdentifier`), `correlationId`, `errorCode` (omitted for code-less errors) and the `Retry-After` / `WWW-Authenticate` headers. It has no `timestamp` or `errors` member, sets no `type` of its own (ASP.NET Core applies a default when `TypedResults.Problem` builds the result; not run, Phase 2 asserts it), and there is no `IExceptionHandler` in `src/`. Validation field errors exist only inside `EncinaError.Message` (`ValidationOrchestrator` calls `ValidationResult.ToErrorMessage`), so no host can render them.

This plan delivers: structured validation errors in core, RFC 9457 members in the body, an opt-in global exception handler, and documentation that names RFC 9457 instead of RFC 7807.

**Standards**: [RFC 9457](https://www.rfc-editor.org/rfc/rfc9457.html) (obsoletes RFC 7807). The media type `application/problem+json` is already written by `TypedResults.Problem`.

**Affected packages**: `Encina` (core: one metadata key and the validation orchestrator), `Encina.AspNetCore`.

**Provider category**: none (HTTP response formatting). Cloud: `Encina.AwsLambda` (`ApiGatewayResponseExtensions.cs`) and `Encina.AzureFunctions` (`HttpResponseDataExtensions.cs`) hold their own mappings; their parity is #4827 (choice 11).

**Test types**: contract tests for the response body shape (Phase 2, with the `ContractTests` reference). Property tests: not planned, because the only invariant is one grouping step covered by unit cases. Load and benchmark tests: not planned, with justification files in Phase 4 (error path, no shared state, no hot path). The existing `ProblemDetailsExtensionsTests` already cover the status of the error categories; Phase 2 keeps them.

---

## Design Choices

<details>
<summary><strong>1. Value of the <code>type</code> member</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Keep the ASP.NET Core default (an RFC 9110 section URI per status)** | Nothing to host or own; no new option; adds no second place that carries a code | `type` identifies the status, not the problem type |
| **B) `urn:encina:error:{published errorCode}`** | Identifies the problem type; stable; no domain needed | Not dereferenceable; bakes the library name, which changes after 1.0 (`AGENTS.md` §1) |
| **C) Option `ProblemTypeBaseUri` (default `null` = A); when set, `type` is `{base}/{published errorCode}`** | Applications publish their own documentation pages; no vendor domain in the library | One more option; two shapes to test; most types name only a category (see below) |

### Chosen Option: **C - opt-in base URI** (recommended, pending the maintainer)

### Rationale

RFC 9457 section 3.1.1 treats `type` as the identifier of the problem type and recommends that a locator be dereferenceable. Only the application can serve those pages. The issue's `https://encina.dev/errors/{code}` sketch assumes a domain this repository does not document. Under #3426 (choice 2) the published value is the category slug except for `Validation`, so B and C identify an exact error only for validation failures.

- Class: Dilemma

</details>

<details>
<summary><strong>2. Which code a custom <code>type</code> may be built from</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Only the value #3426 publishes in `errorCode`** | `type` never reveals more than `errorCode`; code-less errors need no special case | Most types are category-level |
| **B) The internal error code** | One page per code | Publishes the subsystem names #3426 removes, through a second member |

### Chosen Option: **A - the published value**

### Rationale

The maintainer decided #3426 (D2): `errorCode` carries the category slug for every error, and the exact code only for `Validation`. B would undo that decision. #3426 is open and not implemented (today `ToProblemDetails` still publishes the full code), so no custom `type` is written before its helper exists.

- Class: Settled
- Settled by: #3426 maintainer decision D2 of 2026-11-30 (issue comment)

</details>

<details>
<summary><strong>3. Source of <code>traceId</code></strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Activity.Current?.Id`, falling back to `HttpContext.TraceIdentifier`** | Same convention ASP.NET Core uses for its own problem bodies; carries the W3C `traceparent` | Long value; a backend search needs the middle segment |
| **B) `Activity.Current?.TraceId` (32 hex), same fallback** | Pasteable directly into a tracing backend | Differs from the framework's own `traceId` format |
| **C) Keep `HttpContext.TraceIdentifier` only (today)** | Matches server request logs | No distributed correlation, which the issue asks for |

### Chosen Option: **A - activity id with fallback** (recommended, pending the maintainer)

### Rationale

An application that also uses `AddProblemDetails()` gets one format on every error response. B wins where support staff paste the value into a trace search.

- Class: Dilemma

</details>

<details>
<summary><strong>4. Shape of the <code>errors</code> member</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `{ "Email": ["..."], "": ["object-level"] }`, the `ValidationProblemDetails` shape** | ASP.NET Core clients and generators already read it | Field names are CLR names, not JSON pointers |
| **B) `[ { "detail": "...", "pointer": "#/email" } ]`, the RFC 9457 section 3 example** | Language-neutral; unambiguous nesting | Needs a CLR-path to JSON-pointer conversion, which depends on serializer naming policy |

### Chosen Option: **A - dictionary shape** (recommended, pending the maintainer)

### Rationale

`ValidationError` carries a `PropertyName` string, which maps to A without guessing. Both shapes are valid RFC 9457 extension members.

- Class: Dilemma

</details>

<details>
<summary><strong>5. Whether <code>errors</code> is written outside Development</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Written for the `Validation` category by default; option `IncludeValidationErrorsInProblemDetails` (default `true`) turns it off** | A 400 tells the caller what to fix; matches ASP.NET Core model validation | A validator message that quotes stored data reaches the client; a `ValidationFailed` from a nested internal `Send` propagates to the host, so field names of an internal request reach the client |
| **B) Same option, default `false`** | Same fail-closed posture as `detail` | Out of the box a validation 400 still names no field |
| **C) Only under the existing `IncludeErrorMessageInProblemDetails` Development guard** | One switch | Production clients never get field errors, which the issue asks for |

### Chosen Option: **A - on by default with an opt-out** (recommended, pending the maintainer)

### Rationale

Field errors are authored for the caller who sent the input, unlike `EncinaError.Message`, which may carry internal state. Health-data applications (SPEC-002) may prefer B.

- Class: Dilemma

</details>

<details>
<summary><strong>6. How field errors travel from the pipeline to the host</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `details[EncinaErrorMetadataKeys.ValidationErrors]` holding `IReadOnlyList<ValidationError>`** | Existing host-read mechanism; no change to `EncinaError` | Untyped dictionary value |
| **B) A typed property on `EncinaError`** | Strongly typed; the contract is visible in the type | Changes the core carrier that ADR-064 is about to replace |
| **C) Parse `EncinaError.Message`** | No core change | Fragile; commas and colons appear inside messages |

### Chosen Option: **A - details key** (recommended, pending the maintainer)

### Rationale

`EncinaErrorMetadataKeys` already holds the keys hosts read for `Retry-After` and the challenge, although ADR-062 does not require other host data to travel that way. `ValidationError` already exists in `Encina.Validation`. No `src/` reader persists the details dictionary today (readers are `ErrorCategoryHttp`, retry rules, audit `cause`, testing helpers). B wins if the error carrier work of ADR-064 is done first.

- Class: Dilemma

</details>

<details>
<summary><strong>7. Writer used by the exception handler</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Build the same body as `ToProblemDetails` and execute the result** | One body for `Either` and exception paths | Application `CustomizeProblemDetails` callbacks may not run |
| **B) Fill a `ProblemDetails` and call `IProblemDetailsService.TryWriteAsync`** | Honours application customisation | Two code paths; content negotiation can make the write decline |

### Chosen Option: **A - one body path** (recommended, pending the maintainer)

### Rationale

Clients see an identical shape whether a failure was returned or thrown. B wins for an application that decorates every problem body centrally.

- Class: Dilemma

</details>

<details>
<summary><strong>8. Handler registration</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Opt-in `AddEncinaExceptionHandler()` (also calls `AddProblemDetails()`); app calls `app.UseExceptionHandler()`** | Pay for what you use; standard `IExceptionHandler` | Two lines for the application |
| **B) Registered by `AddEncinaAspNetCore()`** | Nothing to remember | Silently takes over exception handling |

### Chosen Option: **A - opt-in**

### Rationale

Features are opt-in.

- Class: Settled
- Settled by: `AGENTS.md` §1 (design principles: every feature opt-in, pay-for-what-you-use)

</details>

<details>
<summary><strong>9. Status of cancellations and unhandled exceptions</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `OperationCanceledException` with `RequestAborted` cancelled answers 499; any other exception is `Internal` (500) with no message** | The category table decides; a cancellation is not a server fault | None found |
| **B) Add per-exception-type branches (the sketch's `EncinaException`, `ValidationException`)** | Richer statuses for thrown errors | `EncinaException` is internal to core, no `ValidationException` type is referenced here, and business failures travel as `Either` |

### Chosen Option: **A - category table**

### Rationale

ADR-062 R5 makes a cancellation `Cancelled` (499) and never a server fault; R4 and the `Internal` category make a server fault 500. `AGENTS.md` §3 forbids exceptions for business logic, so no business branch is needed.

- Class: Settled
- Settled by: ADR-062 rules R4 and R5 and `AGENTS.md` §3 (Railway Oriented Programming)

</details>

<details>
<summary><strong>10. Status of <code>BadHttpRequestException</code></strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Keep the exception's own `StatusCode`** | A 413 or 415 stays what the server decided | A status outside the category table |
| **B) Map to `InvalidRequest` (400)** | One table for every status | Turns "too large" and "wrong media type" into 400 |

### Chosen Option: **A - keep its status** (recommended, pending the maintainer)

### Rationale

The server already chose a client-error status. B wins if every host response must come from the ADR-062 table.

- Class: Dilemma

</details>

<details>
<summary><strong>11. Cloud host parity</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Encina.AspNetCore` only; `Encina.AwsLambda` and `Encina.AzureFunctions` follow in #4827** | The issue marks only this package; the cloud packages reuse the answers given here | Until #4827 the three hosts return different bodies |
| **B) All three hosts in this issue** | Parity at once (`AGENTS.md` §5) | Triples the surface and needs more pull requests |

### Chosen Option: **A - parity in #4827** (recommended, pending the maintainer)

### Rationale

The follow-up is already tracked, so the gap is recorded.

- Class: Dilemma

</details>

---

## Implementation Phases

Each phase is one pull request and builds alone. Order: 1, 2, 3, 4.

### Phase 1: Structured validation errors in core (`Encina`)

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina/Errors/EncinaErrorMetadataKeys.cs`: add `public const string ValidationErrors = "encina.validation_errors";` documented as an `IReadOnlyList<Encina.Validation.ValidationError>`.
2. `src/Encina/Validation/ValidationOrchestrator.cs`: pass `details` to `EncinaErrors.Create(EncinaErrorCodes.ValidationFailed, ErrorCategory.Validation, ...)` with `result.Errors` under that key. Code, category and message stay as they are.
3. `src/Encina/PublicAPI.Unshipped.txt`: the new constant.
4. `tests/Encina.UnitTests/Validation/ValidationOrchestratorTests.cs`: errors present in details with names and messages, object-level error with `null` name; `GetCode`/`GetCategory` unchanged.
5. Check existing Verify snapshots of validation errors (`Encina.Testing.Verify` prints details) and update any that change.
6. `changelog.d/191-validation-error-details.added.md`.

Coverage targets (manifest `Encina.json`): `Validation/ValidationOrchestrator.cs` unit 100, guard 84 (existing, unchanged; the added line is on the failure path the unit tests drive); `Errors/EncinaErrorMetadataKeys.cs` unit 0 (const strings only, existing justification).

About 6 files.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina issue #191. Validation field errors exist only inside EncinaError.Message, so hosts cannot render an errors member. ValidationError(string? PropertyName, string ErrorMessage) is in Encina.Validation; ADR-062 defines EncinaErrorMetadataKeys as the details keys hosts read.
TASK: Add EncinaErrorMetadataKeys.ValidationErrors and have ValidationOrchestrator put ValidationResult.Errors into the details of its Left. Update PublicAPI.Unshipped.txt, add unit tests and a changelog fragment. Apply the maintainer's answer to choice 6 first.
KEY RULES: TDD; never log details or EncinaError.Message; code, category and message unchanged; CRAP <= 10; keep the Encina.json targets; PR <= 15 files / 1500 lines.
REFERENCE FILES: src/Encina/Validation/ValidationOrchestrator.cs, src/Encina/Validation/ValidationResult.cs, src/Encina/Errors/EncinaErrorMetadataKeys.cs, src/Encina/Results/EncinaErrors.cs.
```

</details>

### Phase 2: RFC 9457 body (`Encina.AspNetCore`)

<details>
<summary><strong>Tasks</strong></summary>

1. `ProblemDetailsExtensions.cs` (edit; signature unchanged, returns `IResult`):
   - split the body construction into small private methods (CRAP <= 10) reusable by Phase 3;
   - `type` from `ProblemTypeBaseUri` + the published `errorCode` value of the #3426 helper (never the internal code), unset when no base URI is configured (choices 1 and 2). Prerequisite for this bullet: #3426 implemented; if it is not, this phase adds no custom `type`;
   - `traceId` per choice 3;
   - `timestamp` extension from `TimeProvider` resolved from `RequestServices` (fallback `TimeProvider.System`), never `DateTimeOffset.UtcNow`;
   - `errors` extension per choices 4 and 5 when `GetCategory()` is `Validation` and the details key holds a list;
   - XML docs name RFC 9457.
2. `EncinaAspNetCoreOptions.cs`: `public Uri? ProblemTypeBaseUri { get; set => field = value is null || value.IsAbsoluteUri ? value : throw new ArgumentException(...); }` and `public bool IncludeValidationErrorsInProblemDetails { get; set; } = true;` (default per choice 5).
3. `ServiceCollectionExtensions.cs`: `services.TryAddSingleton(TimeProvider.System);` in `AddEncinaAspNetCore`.
4. `PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.AspNetCore.json`.
5. Tests: new `tests/Encina.UnitTests/AspNetCore/ProblemDetailsRfc9457Tests.cs` (type with and without base URI, code-less error answers 500 and gets the same `type` as a coded `Internal` error, no internal code in `type`, traceId with and without an `Activity`, timestamp from `FakeTimeProvider`, errors grouping including the `""` key, option off, non-validation category with the key ignored, content type `application/problem+json`, `Retry-After` still written); `tests/Encina.GuardTests/AspNetCore/ProblemDetailsGuardTests.cs` (null `httpContext`, valid default context result, relative `ProblemTypeBaseUri` throws, `null` accepted); extend `ServiceCollectionExtensionsTests` with a `ValidateOnBuild` and `ValidateScopes` resolution of `TimeProvider` that keeps an application registration.
6. Contract: new `tests/Encina.ContractTests/AspNetCore/ProblemDetailsContractTests.cs` (for every `ErrorCategory`: status, `application/problem+json`, `traceId`, `timestamp`, `errors` only for `Validation`) executing real results against a `DefaultHttpContext`; add the `Microsoft.AspNetCore.App` framework reference and the `Encina.AspNetCore` project reference to `Encina.ContractTests.csproj` unless a sibling plan already did (report any restore warning about its `System.Security.Cryptography.Xml` or DataProtection overrides).
7. `changelog.d/191-rfc9457-problem-details.changed.md`.

Per-file targets:

| File | Unit | Guard | Contract | Justification |
|------|------|-------|----------|---------------|
| `ProblemDetailsExtensions.cs` | 100 | 40 | 50 | every member and branch is driven by real calls; guard runs the null checks plus one valid default-context call; contract runs the mapping once per category |
| `EncinaAspNetCoreOptions.cs` | 100 | 10 | 0 | defaults and setters asserted; guard covers only the URI setter; a POCO has no behavioral contract |
| `ServiceCollectionExtensions.cs` | 95 | 30 | 0 | existing targets; registration is asserted by the DI tests |

About 11 files. #3415 (code-less error) is already handled by the code read here; add a regression assertion and let the orchestrator decide whether the issue closes.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: Encina issue #191, after Phase 1. ProblemDetailsExtensions.ToProblemDetails already maps status/title/headers through ErrorCategoryHttp (ADR-062) and withholds detail outside the Development-only option.
TASK: Add type (opt-in base URI, built only from the value #3426 publishes as errorCode), traceId, timestamp via TimeProvider and the errors member; add the two options, the TimeProvider registration, PublicAPI lines, manifest targets, unit, guard and contract tests. Apply the maintainer's answers to choices 1, 3, 4 and 5. If #3426 is not implemented, add no custom type and say so.
KEY RULES: keep the message/exception exposure guard unchanged; never log or add EncinaError.Message anywhere new; no DateTime(Offset).UtcNow; TryAdd registrations; guard tests only in Encina.GuardTests; CRAP <= 10; PR <= 15 files / 1500 lines.
REFERENCE FILES: src/Encina.AspNetCore/ProblemDetailsExtensions.cs, EncinaAspNetCoreOptions.cs, ServiceCollectionExtensions.cs, src/Encina/Errors/ErrorCategoryHttp.cs, tests/Encina.UnitTests/AspNetCore/ProblemDetails*Tests.cs.
```

</details>

### Phase 3: Global exception handler

<details>
<summary><strong>Tasks</strong></summary>

1. New `src/Encina.AspNetCore/EncinaExceptionHandler.cs`: `internal sealed class EncinaExceptionHandler : IExceptionHandler` with constructor `(ILogger<EncinaExceptionHandler>)`; `TryHandleAsync(HttpContext, Exception, CancellationToken)` maps per choices 9 and 10, builds an `EncinaError` with `EncinaError.New(exception)` (category `Internal`, no code, so message and exception appear only under the Development guard) and writes it through the Phase 2 body path (choice 7).
2. New `src/Encina.AspNetCore/ExceptionHandlerLog.cs`: 60600 unhandled exception (Error, `exception.ForLogging()`), 60601 request aborted by the caller (Debug), 60602 bad request rejected (Debug). The integration test must check whether the middleware answers aborted requests with 499 before any handler runs (not verified); if it does, 60601 and its branch are dropped and the next ids move down. The handler must log: .NET 10 changed the exception handler middleware to suppress its own diagnostics when a handler returns `true` (from the .NET 10 compatibility notes; not verified here, confirm in the docs and assert the log in the integration test).
3. `ServiceCollectionExtensions.cs`: `public static IServiceCollection AddEncinaExceptionHandler(this IServiceCollection services)`: `AddProblemDetails()`, `AddLogging()`, `AddExceptionHandler<EncinaExceptionHandler>()` once (`TryAddEnumerable` on `IExceptionHandler`), `TryAddSingleton(TimeProvider.System)`.
4. EventIds: register `AspNetCoreWebApi = (60600, 60649)` in `src/Encina/Diagnostics/EventIdRanges.cs` (core `PublicAPI.Unshipped.txt`), both tables of `docs/engineering/eventid-block-registry.md`, and map `Encina.AspNetCore` to it in `EncinaEventIdAllocationTests.cs`. Skip any of these already done by the #193 or #190 pull request.
5. AspNetCore `PublicAPI.Unshipped.txt`, manifest entries.
6. Tests: unit (three mappings, Development versus Production body, log ids and no message in logs); guard (`AddEncinaExceptionHandler(null)`, `TryHandleAsync` null context and exception); `tests/Encina.IntegrationTests/AspNetCore/ProblemDetailsIntegrationTests.cs` with `TestServer` (thrown exception, rejected command to 400 with `errors` through the real validation pipeline, `ValidateOnBuild` host). `correlationId` is absent when the handler runs outside the `UseEncinaContext` scope; assert and document it.
7. `changelog.d/191-exception-handler.added.md`.

Per-file targets: `EncinaExceptionHandler.cs` unit 100, guard 60 (null checks plus one handled exception); `ExceptionHandlerLog.cs` unit 0, guard 0 (source-generated, no coverable lines); `ServiceCollectionExtensions.cs` unit 95, guard 30; `Diagnostics/EventIdRanges.cs` (core manifest) unit 95, existing target. Contract: 0 for the handler (its shape is the one the Phase 2 contract test pins).

About 13 files.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: Encina issue #191, after Phase 2. No IExceptionHandler exists in src/. UseExceptionHandler must be registered before UseAuthentication and UseEncinaContext (see ApplicationBuilderExtensions docs).
TASK: Add EncinaExceptionHandler, AddEncinaExceptionHandler(), EventIds 60600-60602 in range AspNetCoreWebApi (60600-60649), manifest and PublicAPI lines, unit, guard and TestServer integration tests. Apply the maintainer's answers to choices 7 and 10.
KEY RULES: before using the range, re-check the registry, docs/plans and open PR diffs; fail closed (no exception message outside the Development guard); log through ForLogging(); cancellation is not an error; ValidateOnBuild + ValidateScopes DI test; CRAP <= 10; PR <= 15 files / 1500 lines.
REFERENCE FILES: src/Encina.AspNetCore/ProblemDetailsExtensions.cs, ProblemDetailsStartupLog.cs, ServiceCollectionExtensions.cs, src/Encina/Diagnostics/EventIdRanges.cs, tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs.
```

</details>

### Phase 4: Documentation

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.AspNetCore/README.md`: RFC 9457 body members, the two options, the exception handler, pipeline order.
2. One how-to page under `docs/` (via `docs-writer`): configuring problem types and field errors; no changes to figures by hand.
3. Replace remaining "RFC 7807" wording in `Encina.AspNetCore` XML docs and README.
4. Justification files `tests/Encina.LoadTests/AspNetCore/ProblemDetails.md` and `tests/Encina.BenchmarkTests/AspNetCore/ProblemDetails.md` (format of `AGENTS.md` §9).

At most 6 files.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: Encina issue #191, Phases 1-3 merged.
TASK: Update the Encina.AspNetCore README and write one how-to page for RFC 9457 problem details and the exception handler; remove RFC 7807 wording in the package.
KEY RULES: delegate pages to docs-writer; every identifier must exist in src/; English; no hand-typed coverage figures.
REFERENCE FILES: src/Encina.AspNetCore/README.md, ProblemDetailsExtensions.cs, EncinaExceptionHandler.cs, .claude/skills/encina-docs/SKILL.md.
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard | Section | Use here |
|----------|---------|----------|
| RFC 9457 | 3.1.1 `type`, 3.1.3 `title`, 3.2 extensions, 4.2.1 `about:blank` | Body members; `title` stays the stable status reason phrase |
| ADR-062 | error category contract | Status, headers, details keys |
| ADR-001 / ADR-064 | ROP carrier | `Either` today; ADR-064 is accepted but this code still uses `Either` |
| .NET 10 compatibility note | exception handler diagnostics | The handler logs itself |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `ProblemDetailsExtensions` / internal `ProblemResult` | `src/Encina.AspNetCore/ProblemDetailsExtensions.cs` | Single body path |
| `ErrorCategoryHttp` | `src/Encina/Errors/ErrorCategoryHttp.cs` | Status, reason phrase, headers |
| `EncinaErrorExtensions.GetCode/GetCategory/GetDetails` | `src/Encina/Results/EncinaErrors.cs` | Read code, category, field errors |
| `ValidationOrchestrator`, `ValidationError` | `src/Encina/Validation/` | Source of field errors |
| `IRequestContextAccessor` | core | `correlationId` |
| `ForLogging()` | `RedactedException.cs` in core | Safe exception logging |
| `ProblemDetailsStartupWarningService` | `src/Encina.AspNetCore/` | Existing exposure-guard warning, unchanged |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.AspNetCore` (area Observability and platform) | new `AspNetCoreWebApi` 60600-60649 | ids 60600-60602 (this issue); shared with #193 (60603-60604) and #190 (60605-60606) in that merge order; if the order differs, take the next free ids sequentially |
| existing `AspNetCore` 200-249 | not used | claims of other plans reach 249; moves to 60000-60049 in #4007 OP-1 |
| avoided | 60350-60549, 60550-60599 | claimed by other plans (`ApiVersioning` is #192/#348) |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Production (`src/`) | 8 | 2 new, 6 edited (core 3 incl. `EventIdRanges.cs`) |
| Tests | 10 | unit, guard, contract (with csproj), integration, two justification files |
| PublicAPI, manifest, registry | 5 | |
| Docs and changelog | 6 | |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10 / C# 14, pre-1.0, ROP (Either<EncinaError, T>), ADR-062 maps error categories to HTTP. Rules in AGENTS.md.
IMPLEMENTATION OVERVIEW: Issue #191 in four pull requests: (1) core puts ValidationOrchestrator field errors into EncinaError details; (2) Encina.AspNetCore problem body gains type (opt-in), traceId, timestamp and errors; (3) opt-in AddEncinaExceptionHandler() with EventIds 60600-60602; (4) docs.
KEY PATTERNS: one body path for returned and thrown failures; detail and exception only under the Development-only option; TimeProvider; TryAdd registrations; LoggerMessage source generator; guard tests in Encina.GuardTests; per-file numeric coverage targets; CRAP <= 10; each PR <= 15 files and 1500 lines.
REFERENCE FILES: src/Encina.AspNetCore/{ProblemDetailsExtensions,ServiceCollectionExtensions,EncinaAspNetCoreOptions,ProblemDetailsStartupLog}.cs, src/Encina/Errors/{ErrorCategoryHttp,EncinaErrorMetadataKeys}.cs, src/Encina/Validation/{ValidationOrchestrator,ValidationResult}.cs, src/Encina/Diagnostics/EventIdRanges.cs.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Error responses are not cached |
| 2 | OpenTelemetry | ✅ | `traceId` comes from the current `Activity`; no new source or meter, ASP.NET Core already records the request |
| 3 | Structured Logging | ✅ | Exception handler logs 60600-60602 (Phase 3) |
| 4 | Health Checks | ❌ | No external dependency |
| 5 | Validation | ✅ | Field errors become the `errors` member (Phases 1-2) |
| 6 | Resilience | ❌ | No external calls; `Retry-After` already comes from the category table |
| 7 | Distributed Locks | ❌ | No shared state |
| 8 | Transactions | ❌ | Response formatting |
| 9 | Idempotency | ❌ | Stateless |
| 10 | Multi-Tenancy | ❌ | The body carries no tenant data |
| 11 | Module Isolation | ❌ | Module-independent |
| 12 | Audit Trail | ❌ | Formatting only; denials are audited where they are decided |

---

## Prerequisites & Dependencies

- #1922 is closed: the validation code and category exist.
- #3426 (open, decided, not implemented) owns which codes a client may see (ADR-062, "Ownership of related decisions"). The custom `type` of Phase 2 needs its helper; `errorCode` itself is left to #3426.
- #4827 tracks `Encina.AwsLambda` and `Encina.AzureFunctions` parity.
- #3415 and #3424 are open; the code read already omits `errorCode` for code-less errors and writes `Retry-After`. Phase 2 adds regression assertions.
- #3420 owns the provisional status of `FailedPrecondition`; this plan does not change it.
- Shared files with #190, #193, #192 and #3994 (`ServiceCollectionExtensions.cs`, `PublicAPI.Unshipped.txt`, manifest): merge sequentially.

## Next Steps

1. Maintainer answers choices 1, 3, 4, 5, 6, 7, 10 and 11 when work starts.
2. Implement Phases 1-4 in order; implement #3426 before Phase 2's `type`.
