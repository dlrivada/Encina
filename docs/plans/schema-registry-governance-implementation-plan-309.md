# Implementation Plan: Schema Registry governance - on-demand contract verification, event upcasting link and the CI check

> **Issue**: [#309](https://github.com/dlrivada/Encina/issues/309)
> **Type**: Feature
> **Complexity**: Medium (8 phases: 2 base pull requests and 2 conditional chains, each 3 to 15 files)
> **Estimated Scope**: ~600 lines of production code + ~900 lines of tests in the base chain; the conditional chains add ~900 lines of production code and ~1,100 of tests
> **Family**: schema registry (plan batch #3387): #4594 (merged plan, owns the abstraction, in-memory and REST backends and the startup verifier), #602 (formats at the registry level, schema references, native Apicurio), #259 (serializers, wire format, Kafka), **#309** (this plan: the umbrella's own integration points). Related: #2696 (Azure Schema Registry, post-1.0), #4545 (Amazon EventBridge registry), #318 (event streaming abstractions).

---

## Summary

#309 is the umbrella text over the same registry that #4594, #602 and #259 deliver under other names. The merged plan of #4594 (`docs/plans/schema-registry-implementation-plan-4594.md`) delivers the abstraction, the in-memory provider, the Confluent-compatible REST backend and the opt-in startup verifier. The maintainer's inventory on #4594 (issue comment 7342185018) lists as not covered for #309: the Avro and Protobuf serializer packages and the Kafka integration (both are #259's plan), Azure Schema Registry (#2696, post-1.0), the **integration with the existing event upcasting**, the **compatibility check as a CI/CD pipeline step**, and the shape of `ISchemaRegistryProvider` against the issue sketch (an `Either`-returning interface with "latest" as a `SchemaVersion` value, which is intended by ADR-001 and AGENTS.md section 3). This plan covers the two integration points no other plan owns, upcasting (Design Choice 3) and the CI step (Design Choice 4), and assigns every other piece of the umbrella to its owner. It restates none of the #4594 decisions.

State of `origin/main` (`c95c29853`), verified by reading and grep: `src/Encina.SchemaRegistry` does not exist (the #4594 plan is merged, no code); event upcasting exists in `src/Encina.Marten/Versioning/` (`IEventUpcaster` with `SourceEventType` and `TargetEventType`, `EventUpcasterRegistry` with `GetAllUpcasters()` and `HasUpcasterFor(string)`, applied to Marten by `ConfigureMartenEventVersioning`); `tools/` holds `tools/ai` and the shipped command-line project `tools/Encina.Security.ABAC.Cli`; file-based apps with `#:package` directives exist in `.github/scripts` with PowerShell self-test scripts (`coverage-report-selftest.ps1`, `crap-gate-selftest.ps1`) as the test precedent; no test or source file mentions a schema registry except `IModuleSchemaRegistry` of the database modules, which is unrelated.

**Piece ownership inside the family (one owner each):**

| Umbrella item of #309 | Owner | Note |
|-----------------------|-------|------|
| Core abstractions (`ISchemaRegistry`, `SchemaDefinition`, `CompatibilityResult`) and the Confluent REST backend | #4594 | `SchemaDefinition` and `CompatibilityResult` exist there; the interface is `ISchemaRegistryProvider` (Design Choice 1) |
| Avro and Protobuf in `SchemaFormat`, schema references (#309 Dilemma D2) | #602 | Design Choice 2 below only points to the single answer |
| Avro and Protobuf serializer packages (`Encina.SchemaRegistry.Avro`, `.Protobuf`) and the Kafka integration | #259 | same package names as the umbrella lists |
| Registration and verification on startup, fail closed | #4594 (verifier) | made callable on demand by **this plan**, Phase 1 |
| Compatibility checks in CI/CD pipelines | **this plan** | Design Choice 4, Phases 1 and 2 (base) or Phase 7 (conditional) |
| Integration with event upcasting | **this plan** | Design Choice 3, Phases 3 to 6 (conditional) or Phase 2 (guidance) |
| Azure Schema Registry | #2696 | Design Choice 5 |

**Delivered under the recommended answers**: a public, on-demand entry point to the contract verifier (`ISchemaContractVerifier`, returning `Either` and a per-subject report), so a pipeline step, an integration test or a `Program` argument can run the check without starting the long-lived host, and the guidance that the registry and the event upcasters are independent. The upcasting link (a satellite package) and a standalone checking tool are delivered only when the maintainer answers Design Choices 3 and 4 with option B.

**Not in scope**: everything owned by another plan in the table; changes to workflows under `.github/workflows` (the orchestrator's hot spot: the guide shows the step, this plan does not edit a workflow); Azure (#2696).

**Affected packages**: `Encina.SchemaRegistry` (owned by #4594, edited), `Encina.SchemaRegistry.Marten` (new, conditional), `tools/schema-registry` (new, conditional), `Encina` (one EventId range, conditional).

**Provider category**: none of the section 5 categories of AGENTS.md; event sourcing (Marten) is the other category the conditional chain touches, which is the single provider it supports.

**Scope check (SPEC-000 section 6, DEC-009)**: the registry runs as a local container and Marten on a PostgreSQL container, so everything here is in 1.0; Azure is not (#2696).

**Error contract (ADR-062)**: the base chain adds no error code (`ISchemaContractVerifier` returns the codes of #4594: `subject_not_mapped` `Internal` by R1, `subject_not_found` `NotFound` by R1, `incompatible` `Conflict` by R2, `provider_not_registered` `Internal` by R1 and R4, and the outbound `unavailable`, `timeout` and `upstream_failed` by R7). The conditional chain adds one: `encina.schemaregistry.upcaster_missing`, category `FailedPrecondition` (HTTP 409; the state the startup requires, an upcaster for each breaking version, does not hold; not R1, because no id is addressed). ADR-062 R2 on `main` still forbids this category before #3420, which is open, so the #3420 slice that amends the ADR is a prerequisite of pull request 5, which creates the code; #3420 D4 names consent and DPIA codes, and this plan extends its meaning to a missing upcaster. It is created with `EncinaErrors.Create(code, category, message)` and a constant message with no schema text, event type name list or credential. Cancellation propagates and is never a `Left` (ADR-052).

---

## Design Choices

<details>
<summary><strong>1. Names of the abstraction and slicing between #309, #602 and #259 (Dilemma D1 of #309)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Encina.SchemaRegistry` with `ISchemaRegistryProvider` (names of #602, #2696 and the plan of #611); #309 becomes a tracking umbrella and the work is done in #602, #259 and the plans of #4594 and this one** | No duplicate abstraction; slices of one worker-sized pull request each | This issue's `ISchemaRegistry`, `SchemaDefinition` and `JsonSchema` names change (`SchemaDefinition` and `CompatibilityResult` keep their names in #4594) |
| **B) This issue's names (`ISchemaRegistry`, `SchemaDefinition`) win and #602 and #2696 are rewritten** | Matches this text | Rewrites two issues and a plan |

### Chosen Option: **A - `Encina.SchemaRegistry` and `ISchemaRegistryProvider`, #309 as umbrella** (recommended, pending the maintainer)

### Rationale

The answer is shared with Design Choice 1 of #4594, #602 and #259: one answer for the family. A wins when the maintainer wants slices of one worker-sized pull request each; B wins when the registry belongs to the messaging namespace and rewriting two issues is acceptable. Nothing in this plan's phases depends on the names except the namespaces of its new types.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Schema references (Dilemma D2 of #309, answered once in the plan of #602)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `References` as `IReadOnlyDictionary<string, string>` (name to subject), as drafted** | Simple | The dictionary cannot pin a version, which Confluent and Apicurio references carry |
| **B) A typed `SchemaReference(Name, Subject, Version)` list** | Maps exactly to Confluent and Apicurio references | Larger model |

### Chosen Option: **B - the typed list** (recommended, pending the maintainer)

### Rationale

B wins when Avro or Protobuf schemas import one another; A wins for flat schemas. The type is created by the #602 plan (its Design Choice 6) and consumed by the serializers of #259; this plan adds nothing to it, so the answer is given once and applies here.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Relation to event upcasting (Dilemma D3 of #309)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Independent: the registry governs messages on the wire between services; upcasters (`IEventUpcaster`, `Encina.Marten`) govern events in the event store; no code link** | No coupling between the registry packages and `Encina.Marten`; nothing to build | A developer registers a new schema version and writes an upcaster separately |
| **B) Link them: a startup check in a satellite package `Encina.SchemaRegistry.Marten` that fails closed when a mapped event type has a breaking registered version and no upcaster targets it** | One governance story for events; the check uses `EventUpcasterRegistry.GetAllUpcasters()` and the registry's own compatibility answers | A package edge between the registry and Marten, one more provider operation (compatibility against a given version) with every implementer, and only events published from stored events benefit |

### Chosen Option: **A - independent** (recommended, pending the maintainer)

### Rationale

A wins when stored events and published messages evolve differently, which is the usual case (the stored event types are CLR types of one service, the published contract is shared across services); B wins in event-sourced systems that publish their stream as the contract. Under B the check is: for each event type in the subject map, find the versions the registry holds, ask `CheckCompatibilityAsync(subject, schemaOfVersion[i], against: version[i-1])`; a version that is not compatible with its predecessor is "breaking", and an event type with a breaking version needs at least one registered upcaster whose `TargetEventType` is that type, otherwise `upcaster_missing` fails the start. Phases 3 to 6 are the B chain and are briefed only after the answer.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Compatibility checks in CI/CD (Dilemma D4 of #309)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Run the opt-in verifier of #4594 in a pipeline step: an integration-test stage or a `Program` argument builds the host and runs the verification (how it is called is Design Choice 6)** | No new tool; the check uses the types and the subject map the application already has | Needs the application to build in CI |
| **B) A standalone file-based app (`tools/schema-registry/check-schemas.cs`, run with `dotnet run --file`) that checks schema files against the registry** | No application build; works for contract-first teams that keep schema files | A new tool to maintain and document, and it accepts the file formats the registry layer supports (#602) |

### Chosen Option: **A - the verifier in a pipeline step** (recommended, pending the maintainer)

### Rationale

A wins when the application already has an integration-test stage, because it reuses the allow-list subject map and the derived schemas (no schema file can drift from the type); B wins for contract-first teams that keep schema files and want to check them before any application exists. Whether Phase 1 (the on-demand entry point) is built is Design Choice 6, not this choice; the B tool calls the provider's compatibility check directly. The guide shows the step; this plan edits no workflow (the orchestrator's hot spot).

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Azure Schema Registry is not part of this issue</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Out of this issue: it is #2696, post-1.0** | Matches the scope decision; the 1.0 registry set runs on free local emulators | The umbrella no longer lists three backends |
| **B) Include `Encina.SchemaRegistry.Azure` here** | Matches the first draft | Needs a paid cloud account to test, which SPEC-000 excludes from 1.0 |

### Chosen Option: **A - out of this issue**

### Rationale

Only A complies with the 1.0 scope: SPEC-000 lists cloud services without a free local emulator as post-1.0 and names #2696 for this one, so B is not a valid option for a 1.0 plan.

**Class:** Settled
**Settled by:** SPEC-000 section 6.1 (cloud services without a free local emulator are post-1.0; #2696 listed) and DEC-009 (the amended 1.0 scope)

</details>

<details>
<summary><strong>6. Whether the verifier gets a public on-demand entry point (tied to Design Choice 4)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A public `ISchemaContractVerifier` with `VerifyAsync(CancellationToken)` returning `ValueTask<Either<EncinaError, SchemaContractReport>>`; the hosted service of #4594 calls it and fails the start on a `Left`** | One code path for the host and for CI; the failure is a value, the report names each subject and its outcome code | One more public interface; the internal class of #4594 becomes its implementer |
| **B) Keep the verifier internal and let CI start the host** | No new public API | The check cannot run without the long-lived host and its other hosted services |

### Chosen Option: **A - a public interface with an `Either` result** (recommended, pending the maintainer)

### Rationale

The question matters mainly under Design Choice 4 option A. A wins when the pipeline needs a per-subject result without starting the host's other hosted services; its operation returns `Either<EncinaError, T>` (AGENTS.md section 3), and its report carries subject names and outcome codes only, never schema text, URLs or credentials; it follows the `IEncinaHealthCheck` precedent of an interface the host calls and a test calls on demand. B wins when a public interface is not worth its surface and the pipeline can start the host and read its exit result. Under B, Phase 1 (pull request 1) is not built, the guide of Phase 2 shows the host-start step instead, and pull request 1 drops out of the family merge order.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. Where the upcasting check lives, if Design Choice 3 picks B</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A satellite package `Encina.SchemaRegistry.Marten` referencing both `Encina.SchemaRegistry` and `Encina.Marten`** | Neither package carries the other as a dependency; pay-for-what-you-use at package level | One more package |
| **B) Inside `Encina.Marten`, referencing the registry** | No new package | Every event-sourcing user carries the registry package and its HTTP and resilience dependencies |
| **C) Inside `Encina.SchemaRegistry`, referencing Marten** | No new package | Every registry user carries Marten and its dependencies |

### Chosen Option: **A - a satellite package**

### Rationale

Pay-for-what-you-use (AGENTS.md section 1: every feature opt-in) is satisfied only by A, because B and C make a user of one capability depend on the other.

**Class:** Trivial
**Settled by:** AGENTS.md section 1 (pay-for-what-you-use; every feature opt-in), the satellite convention of the provider packages of AGENTS.md section 5

</details>

---

## Implementation Phases

### Phase 1: The on-demand verification entry point (pull request 1)

> **Goal**: A pipeline step or a test can verify the contracts without running the host (built only under Design Choice 6 option A).

<details>
<summary>Tasks</summary>

1. `src/Encina.SchemaRegistry/Contracts/ISchemaContractVerifier.cs` (public): `ValueTask<Either<EncinaError, SchemaContractReport>> VerifyAsync(CancellationToken cancellationToken = default)`.
2. `Contracts/SchemaContractReport.cs` (public records): `SchemaContractReport(IReadOnlyList<SubjectVerification> Subjects)` and `SubjectVerification(string Subject, string Outcome)` where `Outcome` is `compatible`, `registered` (only with `AutoRegister` on) or the error code that failed it; data holders only.
3. `Contracts/SchemaRegistryContractVerifier.cs` (edited, created by #4594 PR 4, internal sealed): implements `ISchemaContractVerifier`; its `IHostedService.StartAsync` calls `VerifyAsync` when `VerifyOnStartup` is true and fails the start on a `Left` (error code only), exactly as today; `VerifyAsync` itself runs the same steps regardless of `VerifyOnStartup` (the flag only controls the host start); an unmapped type, an unreachable registry, a missing provider (`provider_not_registered`) or an incompatible schema is a `Left`, never an empty successful report (fail closed); a subject with no registered version and `AutoRegister` off is `subject_not_found`.
4. `ServiceCollectionExtensions.cs` (edited): the verifier is registered once as a singleton and exposed as `ISchemaContractVerifier` and as the hosted service (`TryAddSingleton` plus `TryAddEnumerable`, no second instance).
5. PublicAPI lines (through `mechanical-fixer`), the manifest `Encina.SchemaRegistry.json`, unit tests (every branch of `VerifyAsync` with the in-memory provider and a failing fake: all compatible, one incompatible, unmapped type, unreachable registry, no provider, `AutoRegister` on registers a new subject and never re-registers a compatible one), the existing registration guard and DI tests edited (the interface resolves to the same instance as the hosted service, `ValidateOnBuild` and `ValidateScopes`).

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT:
- Issue #309, plan docs/plans/schema-registry-governance-implementation-plan-309.md. #4594 pull requests 1 to 5 are merged (the verifier and its diagnostics exist); this phase is built only under Design Choice 6 option A. The Dilemmas of the plan are recommended, pending the maintainer: follow the Maintainer Decisions section if it exists.

TASK:
Add the public ISchemaContractVerifier and SchemaContractReport, make the internal verifier implement it, and register it, with tests.

KEY RULES:
- Either<EncinaError, T> with a CancellationToken; cancellation is never a Left.
- Fail closed: no mapped subject verified, no provider, or an unreachable registry is a Left, never an empty report; the host start still fails with the error code only.
- The report holds subject names and outcome codes only: never schema text, URLs, credentials or EncinaError.Message.
- The hosted service is a singleton and injects no scoped service; one instance serves the interface and the hosted service.

REFERENCE FILES:
- docs/plans/schema-registry-implementation-plan-4594.md (Phase 4)
- src/Encina.Messaging/Health/IEncinaHealthCheck.cs
```

</details>

---

### Phase 2: Guidance for the CI step and for upcasting (pull request 2)

> **Goal**: A developer knows how to run the check in a pipeline and how the registry relates to upcasters.

<details>
<summary>Tasks</summary>

1. Through `docs-writer`: a section of the schema registry guide, "Verify contracts in a pipeline" (an integration-test example calling `ISchemaContractVerifier`, and a `Program` argument example that builds the host, verifies and exits non-zero on a `Left`; a workflow step example shown as text, not edited into any workflow) and "Registry and event upcasting" (the two are independent under the recommended answer: which governs what, and the manual order of registering a version and writing an upcaster); the package README of `Encina.SchemaRegistry`; the ADR for the answers to Design Choices 1, 3, 4 and 6 (ADR number assigned when the ADR pull request opens).
2. `changelog.d/309-schema-registry-governance.added.md` (through `mechanical-fixer`); the `ROADMAP.md` line (the entry cites "Confluent/Azure Schema Registry"; Azure is #2696, post-1.0), through `docs-writer`.
3. A comment on #309 mapping each acceptance criterion to its owner plan is written by the orchestrator, not by this plan (workers never comment on issues).

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT:
- Issue #309, Phase 2 (pull request 2). Pull request 1 is merged.

TASK:
Write the guide sections, the README update, the ADR, the changelog fragment and the ROADMAP line.

KEY RULES:
- No hand-typed coverage figures; English only; no private application names; do not edit .github/workflows.

REFERENCE FILES:
- .claude/skills/encina-docs/SKILL.md
- changelog.d/README.md
```

</details>

---

### Phase 3: EventId range for the upcasting satellite (conditional pull request 3)

> **Goal**: Only for Design Choice 3 option B: the range exists before any log uses it.

<details>
<summary>Tasks</summary>

1. Register `SchemaRegistryMarten = (12850, 12899)` in `src/Encina/Diagnostics/EventIdRanges.cs` (50 ids, claimed for this plan, packed from 12850), the row in `docs/engineering/eventid-block-registry.md`, the entry in `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs`, and the line in `src/Encina/PublicAPI.Unshipped.txt` (through `mechanical-fixer`): 4 files.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT:
- Issue #309, Phase 3 (conditional pull request 3). AGENTS.md section 7.

TASK:
Register the EventId range 12850-12899 for Encina.SchemaRegistry.Marten in the four places.

KEY RULES:
- Register the range first; ids packed from 12850; run the architecture tests.

REFERENCE FILES:
- src/Encina/Diagnostics/EventIdRanges.cs
- docs/engineering/eventid-block-registry.md
- tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs
```

</details>

---

### Phase 4: Compatibility against a given version (conditional pull request 4)

> **Goal**: The provider can say whether a schema is compatible with a specific earlier version, not only the latest.

<details>
<summary>Tasks</summary>

1. `ISchemaRegistryProvider` (edited): `CheckCompatibilityAsync(string subject, SchemaDefinition schema, SchemaVersion against, CancellationToken)` returning `ValueTask<Either<EncinaError, CompatibilityResult>>`; the existing overload is the `Latest` case. Implementers in the same pull request: `InMemorySchemaRegistryProvider` (exact comparison with that version, `subject_not_found` for an unknown version) and `ConfluentCompatibleSchemaRegistryProvider` (`POST /compatibility/subjects/{subject}/versions/{version}`, the same status mapping), plus the test fakes of #4594 and #259 (grep `: ISchemaRegistryProvider` in `tests/` when briefed); the native Apicurio provider of #602 (conditional) implements it in its own pull request, ordered after this one.
2. PublicAPI lines, manifest, unit tests of both implementers, contract suite cases (unknown version is not found, a compatible and an incompatible case), guard test edit.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT:
- Issue #309, Phase 4 (conditional pull request 4). Pull requests 1 to 3 are merged.

TASK:
Add the against-version compatibility operation with all implementers and fakes in one pull request.

KEY RULES:
- Interface and every implementer change together so the build never breaks; grep implementers and fakes first.
- A failure to ask never becomes "compatible"; cancellation propagates; no schema text or URL in an error.
- The status mapping stays one crap-exempt switch.

REFERENCE FILES:
- docs/plans/schema-registry-implementation-plan-4594.md (Phases 1 to 3)
- the plan of #259 (its pull request 2 edits the same files)
```

</details>

---

### Phase 5: The `Encina.SchemaRegistry.Marten` satellite (conditional pull request 5)

> **Goal**: A startup check that every mapped event type with a breaking version has an upcaster.

<details>
<summary>Tasks</summary>

1. `src/Encina.SchemaRegistry.Marten/Encina.SchemaRegistry.Marten.csproj` (references `Encina.SchemaRegistry` and `Encina.Marten`), `Encina.slnx`, `PublicAPI.Shipped.txt`, `PublicAPI.Unshipped.txt`, the manifest `Encina.SchemaRegistry.Marten.json`, project references in `tests/Encina.UnitTests` and `tests/Encina.GuardTests`. Prerequisite: the #3420 slice that amends ADR-062 is merged (`upcaster_missing` is `FailedPrecondition`).
2. `SchemaRegistryMartenErrors.cs` (`UpcasterMissing`, `FailedPrecondition`, constant message), `UpcasterCoverageVerifier.cs` (internal sealed `IHostedService`; opt-in through `SchemaRegistryMartenOptions.VerifyOnStartup`, default `false`; takes `IOptions<SchemaRegistryOptions>`, `EventUpcasterRegistry` and `IServiceProvider`, resolves the provider with `GetService` only when enabled, a missing provider is `provider_not_registered`; for every mapped event type and every version after the first, `CheckCompatibilityAsync(subject, schema, against: previous)`; a not-compatible version marks the type breaking; a breaking type with no `GetAllUpcasters()` entry whose `TargetEventType` equals the type fails the start with `upcaster_missing` and the type is never named in a log or an error, only the code; any other `Left` fails the start, fail closed), `SchemaRegistryMartenOptions.cs`, `ServiceCollectionExtensions.cs` (`AddEncinaSchemaRegistryMarten(this IServiceCollection, Action<SchemaRegistryMartenOptions>? = null)`, `TryAddEnumerable`, options registered; it also calls `TryAddSingleton<EventUpcasterRegistry>()`, the registration `AddEncinaMarten` makes at `src/Encina.Marten/ServiceCollectionExtensions.cs:264`, so the hosted service resolves in any registration order and both share one instance (AGENTS.md section 3, registration completeness); without `AddEncinaMarten` the registry is empty and a breaking type fails the start).
3. Unit tests of every branch with the in-memory provider and a real `EventUpcasterRegistry`, a guard test of the registration extension, a DI test with `ValidateOnBuild` and `ValidateScopes` for the cases without `AddEncinaMarten` and with it before and after.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT:
- Issue #309, Phase 5 (conditional pull request 5). Pull request 4 and the #3420 slice that amends ADR-062 are merged.

TASK:
Create Encina.SchemaRegistry.Marten with the opt-in upcaster coverage verifier, its options and registration, with tests.

KEY RULES:
- Opt-in and fail closed; any Left stops the start with the error code only.
- The hosted service is a singleton and injects no scoped service.
- ErrorCategory.FailedPrecondition for upcaster_missing; never log or return event type names, schema text, URLs or credentials.

REFERENCE FILES:
- src/Encina.Marten/Versioning/EventUpcasterRegistry.cs
- src/Encina.Marten/Versioning/IEventUpcaster.cs
- docs/plans/schema-registry-implementation-plan-4594.md
```

</details>

---

### Phase 6: Logs and integration of the satellite (conditional pull requests 6 and 7)

> **Goal**: The check is logged by error code and proven against a real registry and a Marten store.

<details>
<summary>Tasks</summary>

1. Pull request 6: `Diagnostics/SchemaRegistryMartenLog.cs` (`[LoggerMessage]`, EventIds from 12850 packed: check started, type verified, check failed with the error code), the call sites in the verifier, the manifest edit, a unit test with a fake logger.
2. Pull request 7: `tests/Encina.IntegrationTests/SchemaRegistry/UpcasterCoverageIntegrationTests.cs` and a collection definition combining the Apicurio fixture of #4594 PR 6 and the Marten PostgreSQL fixture of `tests/Encina.IntegrationTests/Infrastructure/Marten`, `[Trait("Category", "Integration")]`: a breaking version without an upcaster fails the start, with an upcaster registered it passes; the `ProjectReference` to `Encina.SchemaRegistry.Marten` in `tests/Encina.IntegrationTests/Encina.IntegrationTests.csproj`; manifest integration targets; the package README and the changelog fragment `309-schema-registry-upcasting.added.md` (through `docs-writer` and `mechanical-fixer`).

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT:
- Issue #309, Phase 6 (conditional pull requests 6 and 7). Pull request 5 is merged.

TASK:
Add the log class and the integration test of the satellite.

KEY RULES:
- EventIds only inside 12850-12899, packed; error codes only in logs.
- Shared [Collection] fixtures only, no per-class containers, no Thread.Sleep.

REFERENCE FILES:
- tests/Encina.IntegrationTests/Infrastructure/Marten/Versioning/EventVersioningIntegrationTests.cs
- docs/testing/integration-tests.md
```

</details>

---

### Phase 7: The standalone checking tool (conditional pull request 8)

> **Goal**: Only for Design Choice 4 option B: schema files are checked against the registry without any application.

<details>
<summary>Tasks</summary>

1. `tools/schema-registry/check-schemas.cs` (a C# file-based app, `dotnet run --file`, `#:project` reference to `src/Encina.SchemaRegistry`): reads a directory of schema files named `<subject>.avsc`, `<subject>.proto` or `<subject>.json` (the format from the extension; formats beyond `Json` need #602), builds the REST provider with the registry URL from `--registry-url` and credentials only from environment variables (never from arguments, so process listings and CI logs do not show them), calls `CheckCompatibilityAsync` for each file, prints one line per subject with the outcome code only (never schema text, URLs or credentials), registers nothing unless `--register` is passed, and exits 0 (all compatible), 1 (an incompatible, missing or unreachable answer: fail closed) or 2 (usage error); `--help`.
2. `tools/schema-registry/check-schemas-selftest.ps1` and `tools/schema-registry/fixtures/` (two schema files and a fake registry answered by a local `HttpListener` in the script), the precedent of `.github/scripts/coverage-report-selftest.ps1`; `tools/schema-registry/README.md` (through `docs-writer`). No `src/` file is added, so no per-flag manifest target applies; the self-test is the test.

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT:
- Issue #309, Phase 7 (conditional pull request 8). Pull requests 1 to 3 of #4594 are merged; #602 added the non-Json formats.

TASK:
Write the file-based checking tool, its PowerShell self-test with fixtures and its README.

KEY RULES:
- PowerShell and C# file-based apps only (AGENTS.md section 2); no python, no bash.
- Fail closed: an unreachable registry or a missing subject exits 1, never 0.
- Credentials only from environment variables; output carries subject names and outcome codes only.

REFERENCE FILES:
- .github/scripts/coverage-report.cs
- .github/scripts/coverage-report-selftest.ps1
- tools/Encina.Security.ABAC.Cli
```

</details>

---

### Phase 8: Cross-Cutting Integration

> **Goal**: Every function of the matrix is evaluated for the added code.

<details>
<summary>Tasks</summary>

1. Validation (the verifier fails closed on an unmapped type or an unreachable registry), resilience (the registry client of #4594) and telemetry (the verification call goes through the provider, whose counter and span are #4594's) are covered by the base chain; logging of the conditional satellite is Phase 6.
2. The other functions are justified in the matrix.

</details>

<details>
<summary>Prompt for AI Agents — Phase 8</summary>

```text
CONTEXT:
- Issue #309; the code of Phase 1 exists.

TASK:
Verify the matrix against the code and fix any gap; add no feature.

KEY RULES:
- A gap in a gate fails closed; no new public API in this phase.

REFERENCE FILES:
- AGENTS.md section 6
```

</details>

---

### Proposed split into pull requests (limit 15 files and 1500 lines each)

| PR | Content | Files | Approx. lines |
|----|---------|------:|--------------:|
| 1 | `ISchemaContractVerifier`, `SchemaContractReport`, verifier edit, registration edit, PublicAPI, manifest, 2 unit test files, 2 edited guard and DI test files | 9 | 800 |
| 2 | Guide section, README edit, ADR, changelog fragment, ROADMAP line | 5 | 380 |
| 3 (conditional, D3 B) | `EventIdRanges.cs`, registry document, allocation test, `Encina` PublicAPI | 4 | 60 |
| 4 (conditional, D3 B) | `ISchemaRegistryProvider`, in-memory provider, REST provider, PublicAPI, manifest, 2 unit test files, contract suite edit, test fakes edit, guard edit | 10 | 700 |
| 5 (conditional, D3 B) | Satellite csproj, `Encina.slnx`, errors, options, verifier, registration, 2 PublicAPI, manifest, 2 test project references, unit test, guard test, DI test | 14 | 1,000 |
| 6 (conditional, D3 B) | Log class, verifier call-site edits, manifest edit, unit test | 4 | 300 |
| 7 (conditional, D3 B) | Integration test, collection definition, `Encina.IntegrationTests.csproj` reference, manifest edit, README, changelog fragment | 6 | 460 |
| 8 (conditional, D4 B) | `check-schemas.cs`, self-test script, 2 fixture files, README | 5 | 500 |

**Family merge order** for the shared files (`ISchemaRegistryProvider`, the in-memory and REST providers, `RegistryWire`, `SchemaRegistryContractVerifier`), stated the same way in the plans of #259, #602 and #309: #4594 pull requests 1 to 5, then #309 pull request 1 (not built under #309 Design Choice 6 option B), then #602 pull requests 1 and 2, then #259 pull request 2, then #259 pull request 7, then #309 pull request 4 (conditional), then #602 pull request 7 (conditional). Each one starts after the earlier ones that are built have merged; a conditional one that is not built is skipped.

PR 1 needs #4594 pull requests 1 to 5; PR 2 follows PR 1 (or #4594 pull request 5 when PR 1 is not built). The conditional chain runs in order 3, 4, 5, 6, 7 only for Design Choice 3 option B (PR 4 starts after #259 pull request 7 per the family order; PR 5 also needs the #3420 slice that amends ADR-062); PR 8 is independent and only for Design Choice 4 option B. Each builds alone: PR 1 adds an interface to a class that already exists and a registration; PR 4 changes the interface together with all its implementers and fakes; PR 5 adds a package that depends only on merged types. No existing interface other than `ISchemaRegistryProvider` changes, and a grep for its implementers and `new ` sites on `origin/main` finds none today (the package is not implemented yet), which must be re-run when PR 4 is briefed.

Per-file targets (new files have no baseline; for files created by #4594 the numbers below are never lower than the row of its plan):

| File (pull request) | Unit | Guard | Contract | Integration | Justification |
|------|-----:|------:|---------:|------------:|---------------|
| `ISchemaContractVerifier.cs`, `SchemaContractReport.cs` (1) | 0 | 0 | 0 | 0 | An interface and data records with no executable logic; read through the verifier tests |
| `SchemaRegistryContractVerifier.cs` (1, edit) | 92 | 0 | 0 | 70 | Row of #4594 kept; every `VerifyAsync` branch with fakes; internal constructor, no guard flag |
| `ServiceCollectionExtensions.cs` of `Encina.SchemaRegistry` (1, edit) | 90 | 30 | 0 | 0 | Row of #4594 kept; the single-instance registration by DI test; the existing registration guard test class of #4594 (found in `tests/Encina.GuardTests/SchemaRegistry/` when briefed) is edited in this pull request |
| `InMemorySchemaRegistryProvider.cs`, `ConfluentCompatibleSchemaRegistryProvider.cs` (4, conditional) | 95 / 92 | 30 / 25 | 90 / 90 | 0 / 75 | Rows of #4594 kept; the against-version rows tested with fakes; the contract suite runs here |
| `SchemaRegistryMartenErrors.cs` (5, conditional) | 90 | 0 | 0 | 0 | A constant factory read by the verifier tests |
| `SchemaRegistryMartenOptions.cs` (5, conditional) | 95 | 0 | 0 | 0 | Defaults; no checked parameter |
| `UpcasterCoverageVerifier.cs` (5, 7, conditional) | 92 | 0 | 0 | 70 | Every branch with a real registry of upcasters and the in-memory provider; internal constructor, no guard flag; the container run adds the integration flag |
| `ServiceCollectionExtensions.cs` of the satellite (5, conditional) | 90 | 30 | 0 | 0 | Registration by DI test; guard test `SchemaRegistryMartenRegistrationGuardTests` (same pull request) reaches the null arguments |
| `SchemaRegistryMartenLog.cs` (6, conditional) | 85 | 0 | 0 | 0 | Generated log methods asserted with a fake logger |
| `EventIdRanges.cs` (3, conditional, edit) | 95 (current, unchanged) | 0 | 0 | 0 | One new field read by the allocation test; the existing target is not lowered |

CRAP: the verifier methods stay under 10 by keeping one subject per private method; the status mapping of the REST provider stays one `switch` marked `// crap-exempt: single-question switch — maps one registry answer to one error`; `coverage-report.cs --check-justifications` and the crap-gate table are run per pull request.

---

## Research

### Relevant Standards & Specifications

| Reference | What it defines | Use in this feature |
|-----------|-----------------|---------------------|
| Confluent Schema Registry API (`POST /compatibility/subjects/{subject}/versions/{version}`) | Compatibility against a given version | Phase 4 |
| ADR-062 (R1, R2, R4, R7; R2 bars `FailedPrecondition` until the #3420 slice amends it) | Error category contract | Error contract of the Summary |
| ADR-054 (D3, D4) | Telemetry names; tenant tags only where multi-tenancy is on | Phase 8 |
| ADR-052 | Cancellation propagates, is not an error | Phases 1 and 5 |
| SPEC-000 section 6 and DEC-009 | 1.0 scope; Azure is post-1.0 | Design Choice 5 |
| AGENTS.md sections 1, 2, 3, 6 and 7 | Opt-in, scripting, fail closed, 12 functions, EventIds | All |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `IEventUpcaster`, `EventUpcasterRegistry` | `src/Encina.Marten/Versioning/` | The conditional upcasting check |
| `Encina.SchemaRegistry` types of #4594 | `docs/plans/schema-registry-implementation-plan-4594.md` (no code on `main` yet) | The verifier, provider and options |
| `IEncinaHealthCheck` | `src/Encina.Messaging/Health/IEncinaHealthCheck.cs` | Precedent for an on-demand interface |
| File-based app and self-test precedent | `.github/scripts/coverage-report.cs`, `.github/scripts/coverage-report-selftest.ps1`, `tools/Encina.Security.ABAC.Cli` | The conditional tool |
| Marten integration fixtures | `tests/Encina.IntegrationTests/Infrastructure/Marten/` | The conditional integration test |
| EventId registry | `src/Encina/Diagnostics/EventIdRanges.cs`, `docs/engineering/eventid-block-registry.md` | Phase 3 |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.SchemaRegistry.Marten` (new, conditional) | 12850-12899 (claimed, Core and messaging, 50 ids, packed from 12850) | Registered in Phase 3 only if Design Choice 3 is answered with option B; 12800-12849 is claimed by #259 and 12900-12949 by #602 |
| `Encina.SchemaRegistry` (#4594) | to be assigned by the orchestrator | The base chain of this plan adds no log |

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Production code (new) | 3 (+ 8 in the conditional chains) | Interface, report, nothing else in the base chain; satellite and tool in the conditional ones |
| Production code (edited) | 2 (+ 3) | Verifier and registration; provider interface and implementers |
| Public API and manifests | 2 (+ 7) | `Encina.SchemaRegistry`; satellite and `Encina` |
| Tests | 4 (+ 9) | Unit, guard, DI, integration, self-test |
| Documentation | 5 (+ 3) | Guide, README, ADR, changelog fragment, ROADMAP line |
| **Total** | **by the split table: 9 + 5 = 14 file touches in the base chain; 4 + 10 + 14 + 4 + 6 + 5 = 43 more in the conditional chains** | The split table is the authority |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT:
- Encina is a pre-1.0 .NET 10 / C# 14 library; Either<EncinaError, T>; no [Obsolete], no compatibility layers.
- Issue #309: the umbrella's own integration points. Plan: docs/plans/schema-registry-governance-implementation-plan-309.md; the Dilemmas of the plan are recommended, pending the maintainer. The abstraction is #4594, formats and references #602, serializers and Kafka #259.

IMPLEMENTATION OVERVIEW (2 base pull requests, 6 conditional, each builds alone):
1. ISchemaContractVerifier and report. 2. Documentation.
3-7 (only for the upcasting link, D3 B). EventId range, compatibility against a version, satellite package, logs, integration.
8 (only for the CI tool, D4 B). File-based checking tool.

KEY PATTERNS:
- One verification code path for the host and for CI; fail closed: a failure to ask is a Left, never "compatible" and never an empty report.
- The registry and the event upcasters are independent unless the maintainer chooses the satellite check.
- Never log, tag or return schema text, event type names, URLs or credentials; no tenant tag.
- Do not edit .github/workflows; EventIds only from the claimed range, packed.

REFERENCE FILES:
- docs/plans/schema-registry-implementation-plan-4594.md
- src/Encina.Marten/Versioning/EventUpcasterRegistry.cs
- .github/scripts/coverage-report.cs
- docs/architecture/adr/062-error-category-contract.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Not applicable: the verifier runs on demand or at startup, not per message; the provider's immutable-lookup cache of #4594 applies unchanged |
| 2 | OpenTelemetry | ✅ | The verification calls go through the provider, whose counter and span (`encina.schemaregistry.requests`, `encina.schemaregistry.request`) are #4594's; no tenant tag, schemas are not tenant data |
| 3 | Structured Logging | ✅ | Only the conditional satellite logs, range 12850-12899 claimed, error codes only; the verifier's own logs are #4594's |
| 4 | Health Checks | ❌ | Not applicable: registry connectivity is the check of #4594; a startup verification is not a probe |
| 5 | Validation | ✅ | The verifier validates every mapped subject against the registry before the host serves traffic; the report names outcome codes |
| 6 | Resilience | ✅ | Registry calls go through the resilience handler of the #4594 client; the CI path uses the same client |
| 7 | Distributed Locks | ❌ | Not applicable: the registry owns concurrency |
| 8 | Transactions | ❌ | Not applicable: verification is independent of any unit of work |
| 9 | Idempotency | ✅ | Verification is read-only, and a compatible existing subject is never re-registered even with `AutoRegister` on |
| 10 | Multi-Tenancy | ❌ | Not applicable: schemas and subjects are contract identity, not tenant data (#4594); no tenant-qualified key, no tenant tag, and the reserved `default` segment does not appear |
| 11 | Module Isolation | ❌ | Not applicable: subjects are application-wide configuration of the subject map |
| 12 | Audit Trail | ❌ | Not applicable: no Encina audit event; the registry keeps its own version history |

---

## Prerequisites & Dependencies

- #4594 pull requests 1 to 5 merged: Phase 1 edits files they create. #602 and #259 deliver the formats, references and serializers the umbrella lists; nothing in this plan waits on them except the conditional PR 4, which follows #259 pull request 7 in the family merge order.
- #3420: the slice that amends ADR-062 is merged before the conditional pull request 5.
- Design Choices 1, 3, 4 and 6 answered when work on #309 starts; the answers go into `## Maintainer Decisions`. Design Choice 2 is answered once in the plan of #602.
- Docker for the conditional integration test only (Apicurio and PostgreSQL images pinned in one place each by the LTS-or-stable rule).

---

## Next Steps

1. The maintainer answers Design Choices 1 to 4 and 6 when work on #309 starts; the answers go into `## Maintainer Decisions` and the markers are removed.
2. Pull requests 1 and 2 in order; the conditional chains only for the answers that require them.
