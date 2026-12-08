# Implementation Plan: FluentValidation Constraints in the OpenAPI Document (#446)

> **Issue**: [#446](https://github.com/dlrivada/Encina/issues/446) - [FEATURE] OpenAPI/Swagger Integration (Encina.OpenApi)
> **Type**: Feature
> **Milestone**: v0.18.0 - Integration & Platform Capabilities
> **Sibling**: [#198](https://github.com/dlrivada/Encina/issues/198) (plan `docs/plans/openapi-error-documentation-implementation-plan-198.md`). **The #198 plan owns every shared piece**: `Encina.AspNetCore.OpenApi`, `AddEncinaTransformers` (settled in its register row C9), `AddEncinaOpenApi` (only if its Design Choice 8 answers B; nothing here depends on it), the problem schema, the error declarations and EventIds 60750-60799. This plan only adds on top.
> **Governing decision**: [#2514](https://github.com/dlrivada/Encina/issues/2514), comment of 2026-10-21
> **Complexity**: Medium (3 pull requests)
> **Estimated Scope**: ~300 lines of production code, ~700 lines of tests, ~200 lines of documentation

---

## Summary

#446 asks for a package `Encina.OpenApi` that discovers commands and queries, generates the specification, optionally maps REST endpoints, extracts FluentValidation constraints, and covers routing conventions, authentication, versioning and Swagger UI. The #2514 decision replaced that with the narrow `Encina.AspNetCore.OpenApi`: error responses, their schema and validation constraints over the native OpenAPI support. After #198, **the one piece of code left for #446 is FluentValidation constraints**. The rest is owned elsewhere or is documentation. Whether #446 then closes as covered is the maintainer's call (Design Choices 3 and 7); nothing is closed by this plan.

**Where each acceptance criterion of #446 lands**

| #446 criterion | Delivered by |
|----------------|--------------|
| Auto-discovery of commands and queries | Design Choice 3 (endpoint discovery is #190 and #193) |
| OpenAPI 3.1 spec generation | Framework plus the #198 plan |
| Optional endpoint mapping | Design Choice 3 (#190 `MapEncinaEndpoints`, #193 modules) |
| FluentValidation constraint extraction | **Phases 1 and 2 of this plan** |
| Schema customization attributes | #198 `ProducesEncinaErrorsAttribute`; framework attributes for the rest (register row C5) |
| Convention-based routing | Design Choice 3 |
| Authentication integration | Design Choice 4 |
| Swagger UI integration (optional) | How-to, Phase 3 (register row C6) |

**Standards**: OpenAPI 3.1 / JSON Schema 2020-12 validation keywords.

**Provider category**: Validation (3). FluentValidation is this plan; data annotations (also what MiniValidator reads) are mapped by the framework and proved by #198 Phase 3.

**Affected packages**: new `Encina.AspNetCore.OpenApi.FluentValidation` (Design Choice 1); `Encina` (EventId range).

**Third-party facts** (checked on 2026-12-07 against `api.nuget.org`; nothing executed)

| Package | Version | Facts |
|---------|---------|-------|
| `FluentValidation` | 12.1.1 | Already pinned in `Directory.Packages.props` |
| `MicroElements.AspNetCore.OpenApi.FluentValidation` | 7.3.3 | MIT; groups for `net9.0`, `net10.0`, `net11.0`; on `net11.0` depends on `Microsoft.AspNetCore.OpenApi` `[11.0.0, 12.0.0)` |
| `Asp.Versioning.OpenApi` | 10.2.3 | MIT; only a `net10.0` group, depending on `Microsoft.OpenApi` `[2.7.5, 3.0.0)`, which conflicts with the 3.x model the `net11.0` framework package uses |
| `Scalar.AspNetCore` 3.4.3, `Swashbuckle.AspNetCore.SwaggerUI` 11.0.1 | latest | MIT; UI only, named in the how-to |

**Unverified**: the behavior and rule coverage of the MicroElements package; the members of `FluentValidation`'s `IValidatorDescriptor` and rule components needed to detect conditions and rule sets in 12.1.1; how `Microsoft.OpenApi` 3.x represents `ExclusiveMinimum` (expected as a numeric string); how the schema transformer context exposes the JSON property of a CLR member, and whether it can tell a root request schema from a nested or response use (if it cannot, an operation and a document transformer do that part).

---

## Design Choices

<details>
<summary><strong>1. Where the FluentValidation mapping lives</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Satellite `Encina.AspNetCore.OpenApi.FluentValidation`** | Applications without FluentValidation pull nothing; mirrors the validation satellites | A second OpenAPI package |
| **B) Inside `Encina.AspNetCore.OpenApi`** | One package, the literal wording of #2514 | Every user of error documentation pulls FluentValidation |

### Chosen Option: **A - satellite package** (recommended, pending the maintainer)

### Rationale

Pay for what you use. B wins if the maintainer reads #2514 as one package, or if most users validate with FluentValidation. Under B, Phase 1 adds the same two classes to the #198 package and drops the project files.

- Class: Dilemma

</details>

<details>
<summary><strong>2. Own mapper or third-party mapper</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Own mapper for a closed list of built-in rules** | Behavior on unsupported or conditional rules is ours and tested; no new third-party dependency | Rules to maintain |
| **B) Depend on `MicroElements.AspNetCore.OpenApi.FluentValidation` and only register it** | Little code; wider rule coverage claimed | Behavior unverified; one more maintainer in the chain; the Encina package adds little |

### Chosen Option: **A - own closed list** (recommended, pending the maintainer)

### Rationale

A document that states a constraint the server does not apply is a wrong contract; a closed list makes that testable rule by rule. B wins if a spike shows the library skips conditional rules correctly and covers the same list. Publishing nothing and pointing users at the library is not an option: #2514 places validation constraints in the Encina package.

- Class: Dilemma

</details>

<details>
<summary><strong>3. Discovery, endpoint mapping and routing conventions</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Record them as covered by #190 and #193; amend the #446 criteria** | One owner for endpoint mapping; matches the decided scope | `[Endpoint("POST", ...)]`, `CommandsAs`/`QueriesAs` and kebab-case conventions are not built |
| **B) A follow-up feature for convention-based mapping on top of #190** | Keeps the idea | A second way to map the same endpoints |

### Chosen Option: **A - covered elsewhere** (recommended, pending the maintainer)

### Rationale

Building them in the OpenAPI package is outside the #2514 scope, so it is not listed. #190 and #193 already give explicit routing. B wins when applications with many commands want routes without per-command code. Amending or closing the issue is the maintainer's act.

- Class: Dilemma

</details>

<details>
<summary><strong>4. Authentication in the document</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) How-to with the framework's documented security scheme transformer; 401 and 403 declared with `ProducesEncinaErrors`** | No guessing of schemes; nothing to maintain | A few lines in each application |
| **B) A transformer in `Encina.AspNetCore.OpenApi` that builds security requirements from authorization metadata** | Automatic, also for #198 "security scheme documentation" | Outside the decided scope; cannot infer OAuth flows or scopes reliably; Encina's `[Authorize]` on request types is not endpoint metadata |

### Chosen Option: **A - how-to** (recommended, pending the maintainer)

### Rationale

A wrong security requirement misleads clients. B wins when the applications share one scheme (bearer) and want it stated automatically. This choice also answers the "security scheme documentation" criterion of #198.

- Class: Dilemma

</details>

<details>
<summary><strong>5. API versioning</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) How-to: one named document per version with the framework's `AddOpenApi(name)` and `AddEncinaTransformers` on each** | Works with #192 and #348 description providers; no new dependency | One registration line per version |
| **B) Register documents automatically from the versions of #192** | No per-version code | Couples the packages and waits for #192 |

### Chosen Option: **A - named documents** (recommended, pending the maintainer)

### Rationale

The #192 and #348 plans leave "one document per version" to #446; A satisfies it without code. `Asp.Versioning.OpenApi` 10.2.3 cannot be used on `net11.0` (see the facts above). B wins when the number of versions changes often.

- Class: Dilemma

</details>

<details>
<summary><strong>6. Exclusive numeric bounds</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `GreaterThan(n)` writes `exclusiveMinimum: n`; `GreaterThanOrEqualTo(n)` writes `minimum: n`** | True for integers and decimals | None found |
| **B) The issue's sketch: `GreaterThan(0)` writes `minimum: 1`** | Familiar to older tools | Wrong for non-integers: 0.5 passes the validator and violates the document |

### Chosen Option: **A - exclusive keywords**

### Rationale

JSON Schema 2020-12, which OpenAPI 3.1 uses, has numeric `exclusiveMinimum` and `exclusiveMaximum`. B makes the document disagree with the validator.

- Class: Settled
- Settled by: https://spec.openapis.org/oas/v3.1.0 (Schema Object); #446 Motivation 3 ("Schema always matches actual types")

</details>

<details>
<summary><strong>7. How #446 ends</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) #446 delivers the constraint package and closes with its criteria amended per choices 3 and 4** | Each issue keeps a testable deliverable | Two issues for one package family |
| **B) Move the constraint work into #198 and close #446 as covered** | One issue, one plan | #198 grows by three pull requests; the #446 history moves |

### Chosen Option: **A - #446 delivers the constraints** (recommended, pending the maintainer)

### Rationale

#2514 says both issues carry the package. B wins if the maintainer prefers a single tracking issue.

- Class: Dilemma

</details>

### Register of defaults and semantics

Rows C1 to C4, C7 to C9 and Design Choice 6 are acceptance conditions for **both** options of Design Choice 2: under B, the contract and document tests of Phase 2 must pass against the third-party mapper, and B is not acceptable if they cannot.

| Id | Choice | Class | Basis |
|----|--------|-------|-------|
| C1 | A rule with `When`/`Unless`, a rule outside the default rule set, a custom or asynchronous predicate or an unknown validator writes no constraint (under choice 2 A each skip is logged at Debug, rule and type names only) | Settled | #446 Motivation 3 (the schema matches the behavior): a conditional constraint stated as unconditional is false |
| C2 | Severity is ignored: warning rules are written too, because `FluentValidationProvider` turns every failure into a rejection | Settled | #446 Motivation 3; `src/Encina.FluentValidation/FluentValidationProvider.cs` |
| C3 | Rules that must be written correctly (under choice 2 A this is the closed list): `NotNull` adds `required` only; `NotEmpty` adds `required` and, for strings and collections, `minLength: 1` or `minItems: 1`; `Length`, `MinimumLength`, `MaximumLength`; the four comparisons and `InclusiveBetween`/`ExclusiveBetween` with constant numeric values; `Matches` as `pattern` only without regex options and only for the portable subset (literals, bracket classes, `^`, `$`, quantifiers, alternation, plain groups). Inline options, `\A`, `\z`, shorthand classes and other .NET-only constructs write nothing, since JSON Schema reads ECMA-262. The contract test records that .NET `$` also accepts a final newline | Settled | https://spec.openapis.org/oas/v3.1.0 (`pattern` is ECMA-262); #446 Motivation 3 |
| C4 | Several validators of one type combine to the strictest bound, as all of them run | Settled | `FluentValidationProvider` runs every registered validator |
| C5 | No new schema customization attribute: the framework's attributes and transformers already customize schemas | Settled | #2514 ("on top of the native transformers"); `AGENTS.md` §3 |
| C6 | No Swagger UI or Scalar dependency; the how-to shows one | Settled | `AGENTS.md` §1 (pay-for-what-you-use); #446 marks the UI optional |
| C7 | A validator that cannot be constructed makes the document request fail (logged by exception type, rethrown), never a document silently without constraints | Settled | `AGENTS.md` §3 (errors are never swallowed; `ForLogging()`) |
| C8 | Validator error messages are never written into the document | Settled | `AGENTS.md` §3 (message text is not published) |
| C9 | Constraints are written only on root request schemas: a request body, or parameters bound from, a type implementing `IRequest<TResponse>`, because the server runs only the validators of the request type. A nested type with its own standalone validator, a response type and a DTO that is not the request get nothing; child validators wired with `SetValidator` are outside the list of row C3 and write nothing | Settled | `FluentValidationProvider.ValidateAsync<TRequest>` and `ValidationPipelineBehavior`; #446 Motivation 3 |
| C10 | `EmailAddress`: FluentValidation's default check is much looser than `format: email`. Option A: write no format. Option B: write `format: email` (an annotation in JSON Schema 2020-12) | Dilemma (recommended, pending the maintainer): option A | A never states more than the server checks; B wins when SDK users want the semantic hint |
| C11 | A request type whose schema component is also used by a response or nested elsewhere (row C9 forbids constraints there). Option A: write no constraints on the shared component and log it. Option B: give the request body its own schema copy with the constraints | Dilemma (recommended, pending the maintainer): option A | A keeps the component names stable for SDKs; B keeps the constraints at the price of a second type |

---

## Implementation Phases

Each phase is one pull request. Prerequisites in the #198 plan: Phase 1 needs its Phase 1; Phase 2 needs its Phase 2; Phase 3 needs its Phase 4, which creates the feature page edited here. `AddEncinaTransformers` exists whatever #198 Design Choice 8 answers.

### Phase 1: Package and rule mapping

<details>
<summary><strong>Tasks</strong></summary>

1. Create `src/Encina.AspNetCore.OpenApi.FluentValidation/` with the project file (references `Encina.AspNetCore.OpenApi`, `FluentValidation`), `PublicAPI.Shipped.txt`, `PublicAPI.Unshipped.txt`; add to `Encina.slnx`.
2. `FluentValidationOpenApiExtensions.cs`: `OpenApiOptions AddEncinaFluentValidationConstraints(this OpenApiOptions options)`.
3. `FluentValidationSchemaTransformer.cs` (internal `IOpenApiSchemaTransformer`): for root request schemas only (rows C9 and C11), resolve every `IValidator<T>` of the request type from a new scope of the context's services and apply the mapper to the matching JSON properties. Other schemas and types with no validator are untouched.
4. `FluentValidationRuleMapper.cs` (internal): register rows C1 to C4 and choice 6, over `IValidatorDescriptor`.
5. Manifest `.github/coverage-manifest/Encina.AspNetCore.OpenApi.FluentValidation.json`; references from `Encina.UnitTests` and `Encina.GuardTests`.
6. Tests: `FluentValidationRuleMapperTests.cs` (one case per rule, skipped cases including non-portable patterns, a nested type with a standalone validator, a request type shared with a response, singleton and scoped validators, a DI test with `ValidateOnBuild` and `ValidateScopes`); `FluentValidationOpenApiExtensionsGuardTests.cs` (null options, one valid call).
7. `changelog.d/446-openapi-fluentvalidation-constraints.added.md`.

Targets are final; contract, property and integration values enter the manifest in Phase 2 with their tests.

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `FluentValidationOpenApiExtensions.cs` | 100 | 100 | 50 | 0 | 80 | one check and one registration; no data to vary; the document test registers through it |
| `FluentValidationSchemaTransformer.cs` | 95 | 0 | 60 | 0 | 70 | internal, not visible to `Encina.GuardTests`; selection of schemas has no generated-data rule |
| `FluentValidationRuleMapper.cs` | 95 | 0 | 70 | 40 | 40 | internal; property covers the comparison and length families; one document uses a subset of rules |
| `Diagnostics/FluentValidationOpenApiLogMessages.cs` (Phase 2) | 0 | 0 | 0 | 0 | 0 | source-generated, no coverable lines |

13 files, about 700 lines.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina issue #446, plan docs/plans/openapi-validation-constraints-implementation-plan-446.md. Encina.AspNetCore.OpenApi exists from #198 Phase 1.
TASK: Create the FluentValidation constraint package (or add it to the #198 package if choice 1 B), mapper, schema transformer, extension, manifest, tests, changelog. Apply the maintainer's answers to choices 1 and 2.
KEY RULES: only the closed list of register row C3; conditional and unknown rules are skipped, never guessed; never OpenApiSchema.Nullable; guard tests only in Encina.GuardTests; keep each method CRAP <= 10 (one handler per rule family); PR <= 15 files / 1500 lines.
REFERENCE FILES: src/Encina.FluentValidation/{FluentValidationProvider,ServiceCollectionExtensions}.cs, src/Encina.AspNetCore.OpenApi/.
```

</details>

### Phase 2: Logs, contract, property and document tests

<details>
<summary><strong>Tasks</strong></summary>

1. `Diagnostics/FluentValidationOpenApiLogMessages.cs`: 60800 rule skipped (Debug), 60801 validator failure (Error, `ForLogging()`). Register `AspNetCoreOpenApiFluentValidation = (60800, 60849)` with `src/Encina/PublicAPI.Unshipped.txt`, the registry row and the assembly map; call the logs from the transformer.
2. `tests/Encina.ContractTests/AspNetCore.OpenApi/FluentValidationConstraintContractTests.cs`: for each supported rule, a value the document allows passes `FluentValidationProvider` and a value just outside is rejected.
3. `tests/Encina.PropertyTests/AspNetCore.OpenApi/FluentValidationConstraintPropertyTests.cs` (FsCheck): for random bounds and values, validator verdict equals the verdict of the written bound.
4. `tests/Encina.IntegrationTests/AspNetCore.OpenApi/FluentValidationOpenApiDocumentIntegrationTests.cs` (`TestServer`, no database).
5. Project references in the three test projects; raise the manifest to the contract, property and integration targets of the Phase 1 table.

13 files, about 500 lines.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: Encina issue #446, Phase 1 merged.
TASK: Add logs 60800-60801 with their range, contract, property and TestServer tests and manifest targets.
KEY RULES: re-check 60800-60849 against the registry, docs/plans, remote plan branches and open PR diffs; tests run real validators and the real transformer; never log values or validator messages.
REFERENCE FILES: src/Encina/Diagnostics/EventIdRanges.cs, docs/engineering/eventid-block-registry.md, tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs.
```

</details>

### Phase 3: Documentation

<details>
<summary><strong>Tasks</strong></summary>

1. Package `README.md`.
2. `docs/features/openapi-documentation.md` (created by #198): constraints, authentication (choice 4), versioned documents (choice 5), a UI example (register row C6).
3. `ROADMAP.md` and `docs/INVENTORY.md`: the #446 entries name the delivered package and where the other criteria went.
4. Justification files for load and benchmark tests (`tests/Encina.LoadTests/AspNetCore.OpenApi/FluentValidationConstraints.md`, same under `Encina.BenchmarkTests`).
5. The how-to says that constraints and patterns from validators become public in the document, and that bounds a validator reads from tenant or request data in its constructor are those of the instance built for the document request.

6 files, about 300 lines.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: Encina issue #446, Phases 1-2 merged.
TASK: Document constraints, authentication, versioned documents and the UI option; align ROADMAP and INVENTORY; write the two justification files.
KEY RULES: pages go to docs-writer; run every snippet or mark it unverified; every identifier must exist in src/.
REFERENCE FILES: src/Encina.AspNetCore.OpenApi*/, docs/features/openapi-documentation.md.
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard | Section | Use here |
|----------|---------|----------|
| OpenAPI 3.1 | https://spec.openapis.org/oas/v3.1.0 | Schema keywords |
| JSON Schema 2020-12 | Validation vocabulary | `exclusiveMinimum`, `minLength`, `minItems`, `pattern`, `format` |
| ASP.NET Core OpenAPI | https://learn.microsoft.com/aspnet/core/fundamentals/openapi/overview | Schema transformers, named documents, security schemes |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `Encina.AspNetCore.OpenApi` | #198 plan | Registration surface this package extends |
| `FluentValidationProvider` | `src/Encina.FluentValidation/` | The behavior the document must match |
| `AddEncinaFluentValidation` | `src/Encina.FluentValidation/ServiceCollectionExtensions.cs` | Validator registration (singleton by default, scoped possible) |
| `MapEncinaEndpoints`, endpoint modules | #190 and #193 plans | Endpoint mapping (choice 3) |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.AspNetCore.OpenApi.FluentValidation` (`AspNetCoreOpenApiFluentValidation`, area Observability and platform) | 60800-60849; 60800-60801 used | After 60750-60799 of the #198 plan. On 2026-12-07 no claim at 60750 or higher in `docs/plans` on `main`, the registry or open pull request diffs. Under choice 1 B, use ids 60752-60753 of the #198 range instead. Re-check before registering |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Production (`src/`) | 6 | project, extension, transformer, mapper, logs, `EventIdRanges.cs` |
| PublicAPI, manifest, solution, registry | 6 | |
| Tests | 12 | unit, guard, contract, property, integration, csproj references, justifications |
| Documentation and changelog | 5 | |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt</strong></summary>

```text
PROJECT CONTEXT: Encina, net11.0, pre-1.0, validation through IValidationProvider and ValidationPipelineBehavior; OpenAPI documentation lives in Encina.AspNetCore.OpenApi (#198 plan). Rules in AGENTS.md.
IMPLEMENTATION OVERVIEW: Issue #446 in three pull requests: (1) FluentValidation constraint transformer, (2) logs 60800-60801, contract, property and document tests, (3) how-tos.
KEY PATTERNS: write only what the server enforces, on root request schemas only; closed rule list; skip and log the rest; fail the document request on a broken validator; per-file numeric targets; CRAP <= 10; each PR <= 15 files and 1500 lines.
REFERENCE FILES: src/Encina.FluentValidation/, docs/plans/openapi-error-documentation-implementation-plan-198.md, src/Encina/Diagnostics/EventIdRanges.cs.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | The application can output-cache `MapOpenApi` |
| 2 | OpenTelemetry | ❌ | The document request is already traced (#198 register row C5) |
| 3 | Structured Logging | ✅ | 60800-60801, Phase 2 |
| 4 | Health Checks | ❌ | No dependency |
| 5 | Validation | ✅ | The feature itself: FluentValidation rules become constraints |
| 6 | Resilience | ❌ | No external calls |
| 7 | Distributed Locks | ❌ | No shared mutable state |
| 8 | Transactions | ❌ | No data access |
| 9 | Idempotency | ❌ | Read-only output |
| 10 | Multi-Tenancy | ❌ | No tenant variants of the document. A bound that a validator constructor reads from tenant options is an ordinary rule and is written with the value of the instance built for the document request; the how-to says so (Phase 3) |
| 11 | Module Isolation | ✅ | The transformer is added per named document, so module documents opt in separately |
| 12 | Audit Trail | ❌ | No mutation |

---

## Prerequisites & Dependencies

- #198 plan Phase 1 before Phase 1 here, its Phase 2 before Phase 2, its Phase 4 before Phase 3.
- #190 and #193 are needed only for the criteria choice 3 hands to them.
- #231 consumes specifications and is independent.
- The #2514 ADR and roadmap alignment are in the #198 plan, Phase 4.

## Next Steps

1. Maintainer answers choices 1, 2, 3, 4, 5, 7 and register rows C10 and C11 when work starts, together with the #198 Dilemmas.
2. Implement Phases 1-3 after the #198 prerequisites.
