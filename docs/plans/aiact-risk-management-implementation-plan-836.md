# Implementation Plan: `Encina.Compliance.AIAct.RiskManagement` — AI Act Risk Management System (Art. 9)

> **Issue**: [#836](https://github.com/dlrivada/Encina/issues/836) (child of [#881](https://github.com/dlrivada/Encina/issues/881), milestone v0.16.0 — AI Act, `p0-mandatory`)
> **Type**: Feature
> **Complexity**: High (10 phases, ten pull requests (4a and 4b are two), 1 new package, 1 core helper, Marten event sourcing, ~55 files)
> **Estimated Scope**: ~1,700-2,100 lines of production code + ~2,000-2,400 lines of tests
> **Prerequisites**: [#847](https://github.com/dlrivada/Encina/issues/847) (AIAct on Marten: `IAISystemService`), open and not implemented; its plan is on `main`

---

## Summary

Implement the EU AI Act Article 9 risk management system for high-risk AI systems built with Encina: a durable register of the risks of each system with an iterative lifecycle (Art. 9(1)), the analysis and estimation of known and foreseeable risks and of misuse (Art. 9(2)(a)-(b)), re-evaluation from post-market monitoring (Art. 9(2)(c)), targeted measures and their testing against predefined metrics (Art. 9(2)(d), 9(5), 9(6)-(8)), the consideration of children and vulnerable groups (Art. 9(9)), and a residual risk report for the deployers (Art. 9(5), Art. 13). State is event sourced on Marten (ADR-019, ADR-027); the package follows the shape of `Encina.Compliance.Consent`.

### What is in the code today (verified on `origin/main` `e6d03e23d`, 2026-12-01)

| Item | Location | State |
|---|---|---|
| Package `Encina.Compliance.AIAct.RiskManagement`, risk types, registry, tracker, documenter | none | `src/` holds only `Encina.Compliance.AIAct` |
| AI system registry | `src/Encina.Compliance.AIAct/InMemoryAISystemRegistry.cs`, `Abstractions/IAISystemRegistry.cs` (sync `IsRegistered`) | The only registry on `main`; #847 replaces it with `IAISystemService` (plan on `main`, issue open) |
| Core errors and diagnostics | `src/Encina.Compliance.AIAct/AIActErrors.cs` (codes `aiact.*`), `Diagnostics/AIActDiagnostics.cs` (`ActivitySource` and `Meter` named `Encina.Compliance.AIAct`) | Done; this package gets its own source and meter |
| Marten building blocks | `src/Encina.Marten/IAggregateRepository.cs:19` (`LoadAsync(Guid id, ...)`), `ServiceCollectionExtensions.cs:138` (`AddAggregateRepository<T>`) and `:214` (`AddProjection<,>`), `src/Encina.DomainModeling/AggregateBase.cs:64` | Done; used by Consent, DPIA and the others |
| Reference module | `src/Encina.Compliance.Consent/` (`Aggregates/`, `Events/`, `ReadModels/`, `ConsentMartenExtensions.cs`) | Done; its manifest targets are the baseline for the targets below |
| Tenant signal | `src/Encina/Abstractions/MultiTenancyMarker.cs` (presence in the container), `IRequestContextAccessor.RequestContext?.TenantId` (`Consent/Services/DefaultConsentService.cs:121`) | Done; `ITenantContext` does not exist |
| EventIds | `ComplianceAIAct` 9500-9599 is fully claimed (9500-9512 core, 9513-9529 #847, 9530-9547 #842, 9548-9561 #838, 9562-9575 #840, 9576-9587 #841, 9588-9599 #843) | See Research |

### Deviations from the issue text (each is a choice below or follows a binding rule)

- **No in-memory default.** The issue asks for "in-memory default implementations"; `AGENTS.md` section 3 says event-sourced compliance modules have no InMemory stores (choice 2). The issue's own March 2026 persistence note already points to Marten.
- **String ids become `Guid`.** Marten loads streams by `Guid` (`IAggregateRepository.cs:19`); the optional `ExternalReference` keeps a business key (choice 10).
- **Article references are corrected.** The issue cites "Art. 9.4" for residual risk and "Art. 9.7" for testing; in Regulation (EU) 2024/1689 the residual risk rule is Art. 9(5) and testing is Art. 9(6)-(8). The plan uses these and the XML docs state them; the article text is re-read against the consolidated text (Reg. (EU) 2026/1744 does not change Art. 9) when each worker is briefed.
- **The residual risk report adds `UnresolvedRisks` and `IsComplete`.** The issue's report holds only accepted risks, which could read as "all risks handled" (choice 6).
- **`UpdateMitigationEffectivenessAsync(double)` becomes a typed test record** (choice 5).
- **Dates.** Annex III high-risk obligations apply from 2 Dec 2027 and Annex I from 2 Aug 2028 (Reg. (EU) 2026/1744, SPEC-002 section 3.2, issue comment). The package carries no date logic; XML docs and the feature page state the dates.

### Scope per pull request (one worker issue = one PR, `AGENTS.md` section 11)

About 55 files and 4,300 lines, so ten sequential pull requests (PR-4 is 4a and 4b); file counts include tests, `PublicAPI` files, the manifest and test-project reference edits.

| PR | Phases | Content | Files | Lines (est.) |
|---|---|---|---|---|
| 1 | 1 | Skeleton (csproj, 2 `PublicAPI`, `Encina.slnx`, manifest), errors, 4 enums, scoring, 2 unit test files, `Encina.UnitTests.csproj` reference | 14 | ~600 |
| 2 | 2 | Events, `MitigationEffectiveness`, `RiskAssessmentAggregate`, `PublicAPI`, manifest, unit and guard tests, `Encina.GuardTests.csproj` reference | 9 | ~1,150 |
| 3 | 3 | 3 DTO records, 3 input records (`RiskIdentification`, `RiskEvaluation`, `RiskReassessmentSource`), read model, projection, `PublicAPI`, manifest, 2 unit test files, projection guard test | 13 | ~850 |
| 4a | 4 | Core: `AIActTenantScope`, the `AIActErrors.cs` and `ServiceCollectionExtensions.cs` edits, core `PublicAPI.Unshipped.txt`, core manifest rows, tenant scope unit and guard tests, `AIActErrorsTests.cs` (8 by name) | 8 | ~550 |
| 4b | 4 | `IRiskAssessmentRegistry`, options, validator, `MartenRiskAssessmentRegistry`, `RiskScoring.cs` (the `Band(score, options)` overload) and `RiskScoringTests.cs` (both modified), package `PublicAPI`, package manifest, registry and validator unit tests, registry and validator guard tests (12 by name) | 12 | ~1,000 |
| 5 | 5 | `IRiskMitigationTracker`, `IResidualRiskDocumenter`, `MitigationRegistration`, their two services, `PublicAPI`, manifest, 2 unit and 2 guard test files (11 by name) | 11 | ~1,100 |
| 6 | 6, 8 | Registration, health check, diagnostics, log messages, DI, health and guard tests, architecture map, registry claims row, `PublicAPI`, manifest, the start-up hosted service for the tenant opt-out log and its test (13; 15 when it also registers the block range in `EventIdRanges.cs` and the core `PublicAPI.Unshipped.txt`) | 13 | ~1,150 |
| 7 | 9 | Marten integration suite, contract class, property tests, two justification files, `Encina.IntegrationTests.csproj`, `Encina.ContractTests.csproj` and `Encina.PropertyTests.csproj` references, manifest targets | 11 | ~1,100 |
| 8 | 7 | Evidence adapters for the ports of #844 and #840 (conditional on both ports being on `main`), tests, `PublicAPI`, csproj reference, manifest | 8 | ~600 |
| 9 | 10 | Documentation (`docs-writer`), changelog fragment | 5 | ~500 |

Counts are re-measured when each worker brief is written (the `Size:` line). **Affected packages**: `Encina.Compliance.AIAct.RiskManagement` (new), `Encina.Compliance.AIAct` (PR-4: one new public helper; PR-6: one architecture-test map row only).

**Provider category**: event sourcing (Marten on PostgreSQL), ADR-019 and ADR-027. The 10-provider database rule does not apply (`AGENTS.md` section 5 excludes event sourcing); the caching, transport, lock and validation matrices do not apply.

**Family coordination (AI Act modules #836, #837, #839, #844, and #1965).** Ownership of the shared pieces and the order, repeated in each of the five plans:

| Shared piece | Owner | Used by |
|---|---|---|
| Marten foundation of the core: `AISystemAggregate`, `IAISystemService`, `HumanOversightAggregate`, `IHumanOversightService`, typed oversight decision | #847 (sibling, prerequisite of all five) | #836, #837, #839, #844 |
| `AIActTenantScope` (public, core): ambient tenant, fail closed in a multi-tenant application | **#836, PR-4a** | #837, #839, #844 |
| `IConformityEvidenceSource` and its item types (public, core) | #844, PR-1 | #836, #837, #839 (adapters, their `Evidence adapter` PR) |
| Risk register types, `IRiskAssessmentRegistry`, `RiskAssessmentAggregate` | **#836** | #844 (adapter), #840 (Annex IV section on the risk management system) |
| Dataset and lineage types | #837 | #844 (adapter), #838 (dataset ids), #840 |
| Review workflow, override record, `OriginalAiOutputHash` | #839 | #844 (adapter), #842 |
| Marten resilience decorators and `MartenFailureClassification` | #764 (sibling plan, by number) | all Marten-backed modules through `AddAggregateRepository<T>()` and `AddProjection<,>()` |
| Resilience of the AIAct recorder append, retention and export | #1965 | #842 |

Order: #847, then #836 (owns the tenant helper), then #837 and #839 (independent of each other), then #844 PR-1 (the port), then the adapter pull requests of #836, #837 and #839, then the rest of #844; #1965 follows #847 and #842 and does not wait for the others. EventIds: none of the five plans can take ids from `ComplianceAIAct` (full); see Research.

---

## Design Choices

<details>
<summary><strong>1. Package placement</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — New package `Encina.Compliance.AIAct.RiskManagement`** | Matches the issue title, the `new-package` label and the one-package-per-module layout of EPIC #881; no pipeline hook is needed, so nothing forces it into the core; applications without Art. 9 needs take no code | One more package to version and document |
| **B — `RiskManagement/` folder in the core package** | One assembly | The core grows by ~35 files for an opt-in feature |

### Chosen Option: **A — New package**

### Rationale

The package has no pipeline behavior; the pipeline behavior of #842 is the case that justified a folder in the core, and it does not apply here.

**Class:** Settled
**Settled by:** issue #836 (title, `new-package` label); EPIC #881; `AGENTS.md` section 1 (pay-for-what-you-use)

</details>

<details>
<summary><strong>2. Persistence: Marten event sourcing, no in-memory store</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — Event-sourced aggregate on Marten; unit tests mock `IAggregateRepository`, integration tests run on PostgreSQL through Testcontainers** | The register is durable evidence for Art. 9 and Art. 43; follows the nine other compliance modules | The module requires PostgreSQL |
| **B — In-memory default registered by `TryAdd`, replaced by a Marten store** | Runs without a database (issue text) | A volatile risk register can be mistaken for compliance evidence |

### Chosen Option: **A — Marten, no in-memory store**

### Rationale

`AGENTS.md` section 3 rules B out; the issue's own persistence note of March 2026 says the same. The acceptance criterion "In-memory default implementations" is dropped.

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (event-sourced compliance modules have no InMemory stores); ADR-019; ADR-027

</details>

<details>
<summary><strong>3. Aggregate granularity</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — One `RiskAssessmentAggregate` stream per identified risk; mitigations and their tests are events inside the risk's stream, each with its own `MitigationId`** | Small bounded streams; the unit an assessor follows (risk, its measures, its acceptance); no cross-aggregate invariant | "All risks of system X" and "all mitigations of system X" are read-model queries |
| **B — A second aggregate per mitigation, referring to the risk** | Independent lifecycle of a measure | Marking a risk `Mitigated` needs a cross-aggregate check (a process manager); two repositories to keep consistent |
| **C — One aggregate per AI system holding every risk** | Matches "a risk management system" per system | Unbounded stream; concurrent assessors conflict on one stream |

### Chosen Option: **A — One stream per risk, mitigations inside** (recommended, pending the maintainer)

### Rationale

A keeps each invariant (a risk cannot be `Mitigated` without a tested measure, cannot be `Accepted` without a rationale and an accepting person) inside one stream. B wins if measures are shared by several risks; C wins if the maintainer wants a whole-system snapshot as the unit of audit. The issue's `RiskMitigation.RiskId` refers to the assessment id, which A keeps.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Reassessment: reopen the stream or supersede it</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — Reopen: `RiskReassessmentStarted` returns a `Monitoring` risk to `Analyzing`, history stays in one stream** | One timeline per risk (Art. 9(1) "continuous iterative process"); matches the lifecycle of the issue's persistence note ("... Reassessed") | A long-lived stream per risk |
| **B — Supersede: a reassessment is a new risk linked by `SupersedesAssessmentId`; the old stream is closed and immutable** | Closed streams stay frozen evidence of a point in time | Two ids for one risk; queries must follow the chain |

### Chosen Option: **A — Reopen the same stream** (recommended, pending the maintainer)

### Rationale

A wins for the common case (post-market data changes a likelihood); B wins if auditors need each assessment frozen as it was signed. Allowed transitions under A: `Identified` to `Analyzing` to `Evaluated` to `Mitigated` or `Accepted` to `Monitoring`, then `Analyzing` (reassessment) or `Closed`; any other transition is `aiact.risk_invalid_transition`.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. How the effectiveness of a measure is recorded (Art. 9(6)-(8))</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — A typed `MitigationEffectiveness` record per test: metric name, predefined threshold, observed value, `Passed`, tested at, optional evidence reference** | Traceable to "testing against prior defined metrics and probabilistic thresholds" (Art. 9(8)); a pass is derived, not asserted | More fields than a score |
| **B — One `double? EffectivenessScore` (issue text)** | Simplest | A bare number does not show the metric or the threshold, so it is not evidence of Art. 9(8) |

### Chosen Option: **A — Typed test record** (recommended, pending the maintainer)

### Rationale

A wins when the register is shown to a market surveillance authority or a notified body; B wins for an internal dashboard that only needs a trend. `RecordMitigationTestAsync(Guid riskId, Guid mitigationId, MitigationEffectiveness test, ct)` replaces the issue's signature (the risk id is needed to find the stream).

**Class:** Dilemma

</details>

<details>
<summary><strong>6. What the residual risk report may claim</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — The report lists accepted risks, applied mitigations, `UnresolvedRisks` (status before `Mitigated` or `Accepted`) and `IsComplete`, true only when no risk is unresolved** | Never reads as "everything handled" while a risk is open (Art. 9(5): the overall residual risk is judged acceptable) | Two more members than the issue's record |
| **B — Accepted risks and applied mitigations only (issue text)** | Matches the issue | A report with open risks looks complete; fails open |

### Chosen Option: **A — Report with unresolved risks and `IsComplete`** (recommended, pending the maintainer)

### Rationale

Art. 9(5) asks for the overall residual risk to be judged acceptable and a report is read as a statement that it was; a report that cannot show an open risk reads as complete when it is not. A wins for that reason; B wins if the maintainer wants the report to be exactly the issue's record and a separate query for open risks. Neither Art. 9(5) nor `AGENTS.md` section 3 (a report is not a gate) prescribes the shape, so this is a choice, and `UnresolvedRisks` is defined by the statuses of choice 4.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. Risk scoring</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — Product of ordinals on the 5x5 matrix (`(severity+1) * (likelihood+1)`, 1 to 25) and four bands (Low, Medium, High, Critical) whose lower bounds are options validated to be strictly increasing, defaults 1, 5, 10, 17** | Transparent; configurable bands; the product of ordinals is the common qualitative matrix | The default bounds follow no cited standard: ISO 31000 and Art. 9 prescribe no scale, so they are a documented default of this package |
| **B — A fixed lookup table** | Explicit cells | Not configurable; 25 cells to maintain |
| **C — Bands only from options, no default (the application must set them)** | No unjustified default | Every adopter must invent bounds before the first score |

### Chosen Option: **A — Product score, configurable bands, documented defaults** (recommended, pending the maintainer)

### Rationale

The issue asks for "severity x likelihood matrix calculation" and cites ISO 31000:2018, which prescribes no scale; the defaults are therefore the maintainer's to confirm. A wins for a working default; C wins if the maintainer prefers that no default be mistaken for a legal threshold.

**Class:** Dilemma

</details>

<details>
<summary><strong>8. Must the AI system be registered</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — `RegisterAssessmentAsync` requires the system to exist in `IAISystemService` (#847); an unknown system returns `Left(aiact.system_not_registered)` (existing code `AIActErrors.SystemNotRegisteredCode`), a failed lookup returns the lookup's `Left` and nothing is created (fail closed)** | Referential integrity (issue criterion "Integration with `IAISystemRegistry` from #415"); no orphan risks | A risk found before the system is registered must wait for its registration |
| **B — No check; `SystemId` is a free string** | Risks can be recorded during development | Typos create orphan registers that no report finds |

### Chosen Option: **A — The system must exist** (recommended, pending the maintainer)

### Rationale

A follows the issue; B wins for a team that assesses risks before it registers the system (Art. 9 applies from design, registration under Art. 49 comes before placing on the market). The check reads the system by id through #847's service; a decommissioned system still accepts risks, because post-market monitoring continues.

**Class:** Dilemma

</details>

<details>
<summary><strong>9. Tenant scope and who owns the helper</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — Stamp `TenantId` and `ModuleId` on every event and read model; scope every read and write by the ambient tenant; fail closed with the one existing code `aiact.tenant_context_required` (#847's `AIActErrors`; no second or third code) when a multi-tenant application (the `MultiTenancyMarker` is registered) has no tenant; one public helper `AIActTenantScope` in the core, owned by this plan, reused by #837, #839 and #844; the nullable override is a parameter of `Resolve(bool? requireTenant)`, filled from `AIActOptions.RequireTenantContext` (#845), because a core singleton takes no per-package options; every write loads the aggregate by `Guid` (not tenant aware) and then compares its `TenantId` with the scope, a mismatch answering not found** | No cross-tenant read or write from day one (the class of #1315 and #1949); no stream migration later; one implementation for four packages; one error code | A core PR (PR-4a) before the other three packages can finish their services; #847's `DefaultAISystemService` keeps its own tenant code until a follow-up adopts the helper |
| **B — The same, with an internal copy of the logic in each package** | No core change; packages independent | The same 30 lines in four packages, four test sets |
| **C — No tenant scope (an organization-wide register)** | Smallest | A multi-tenant host shares one register with no fail-closed check; stamping tenants later needs an event upcaster |
| **D — Wait for and reuse `ITenantScopeResolver` of #1257 (named by the #845 plan as the shared resolver over `IRequestContextAccessor` and `MultiTenancyMarker`) instead of a new helper** | No second shared resolver in the family | #1257 has no implementation issue ready; this plan and the three after it wait for an unplanned type |

### Chosen Option: **A — Stamp, scope and fail closed, with a shared core helper** (recommended, pending the maintainer)

### Rationale

A wins because the compliance gates fail closed (`AGENTS.md` section 3, SPEC-002 DEC-006) and one helper is cheaper than four copies; B wins if the maintainer does not want a new public type in the core; C wins for a deployment with one organization; D wins if the maintainer wants one resolver across the whole SPEC-002 family and accepts waiting for #1257 (then `AIActTenantScope` is a thin adapter or is dropped). `IRequestContextAccessor` is registered by #847's `AddEncinaAIAct` change; the DI test builds the provider with `AddEncinaAIAct` absent and present and proves the helper resolves in both. The tenant comes from `IRequestContextAccessor.RequestContext?.TenantId`; the tenancy-on signal is `MultiTenancyMarker` through `IServiceProviderIsService`. Stream ids are random GUIDs and nothing is keyed by tenant, so no tenant-qualified id exists and the reserved `default` segment does not apply; another tenant's id reads as not found (the scoped query returns no row), so existence is not revealed. Per-tenant behavior stays in #845.

**Class:** Dilemma

</details>

<details>
<summary><strong>10. Identifier type</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — `Guid` ids always generated inside each call (`Guid.NewGuid()`); `string? ExternalReference` is only a stored business key** | Marten loads by `Guid`; simplest | A retry after a lost response generates a new `Guid` and creates a second risk: the register holds two |
| **B — `Guid` ids, deterministic when the caller supplies `ExternalReference`: the stream id is a name-based UUID (RFC 9562, version 5) of the tenant segment, the system id and the reference, joined by U+001F (parts containing U+001F are rejected, so the join is injective; the tenant segment is the tenant id, or the reserved `default` segment when there is no tenant, a convention shared with the sibling plans, and a real tenant named `default` is rejected); without a reference the id is random. A repeated call with the same reference finds `marten.stream_already_exists`, loads the stream and compares the identification: equal returns the existing id (idempotent success), different is `aiact.risk_idempotency_conflict` (`Conflict`, R2)** | A retried registration with the same reference never creates a second risk; the conflict rule stops a reused reference from silently merging two risks | A tenant-qualified id scheme (injectivity, reserved segment) and a repository comparison; a call without a reference keeps the duplicate risk on a lost response, which the XML docs and the feature page state: retry with the reference |

### Chosen Option: **B — Deterministic id from the `ExternalReference` when given** (recommended, pending the maintainer)

### Rationale

`IAggregateRepository.LoadAsync` takes a `Guid` (`src/Encina.Marten/IAggregateRepository.cs:19`), so a string key must become one. B wins because a lost response is the normal failure of a networked call and the register must not hold two risks after a retry; A wins when no caller retries registration or every caller deduplicates by itself. PR-4b tests: same reference twice returns one stream, a different identification under the same reference is the conflict, no reference twice creates two.

**Class:** Dilemma

</details>

<details>
<summary><strong>11. Who is the accepting person</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — The accepting person is the authenticated caller (`RequestContext.UserId`, read through `IRequestContextAccessor`); none is `aiact.risk_unauthenticated` (`Unauthenticated`, R6); `AcceptRiskAsync(riskId, rationale, ct)` has no person parameter** | A person cannot accept a risk in another's name; the record shows who | A clerk or a job accepting on behalf needs another route |
| **B — The person is a parameter (`AcceptRiskAsync(riskId, acceptedBy, rationale, ct)`)** | Works for a delegate and for jobs | Unverifiable: a caller can record an acceptance in someone else's name |

### Chosen Option: **A — The authenticated caller** (recommended, pending the maintainer)

### Rationale

A wins for risk acceptance, which is an accountable decision (Art. 9(5): the residual risk is judged acceptable); B wins when acceptance is recorded by an assistant for a named person (then an `OnBehalfOf` field is added). It replaces the issue's `UpdateAssessmentStatusAsync(id, status, reason)`, which carries no person.

**Class:** Dilemma

</details>

---

## Implementation Phases

Ten pull requests (table in the Summary; PR-4 is 4a and 4b). Phase 7 is delivered inside PR-8 and Phase 8 inside PR-6.

### Phase 1: Package skeleton, vocabulary and scoring (PR-1)

<details>
<summary>Tasks</summary>

1. `src/Encina.Compliance.AIAct.RiskManagement/Encina.Compliance.AIAct.RiskManagement.csproj` (new): references `Encina`, `Encina.DomainModeling`, `Encina.Marten`, `Encina.Compliance.AIAct`; `Microsoft.CodeAnalysis.PublicApiAnalyzers`; `InternalsVisibleTo` the five test projects (as `Encina.Compliance.Consent.csproj:25-42`); two `PublicAPI` files; entry in `Encina.slnx`; manifest created with `.github/scripts/generate-coverage-manifest.cs`; `Encina.UnitTests.csproj` gets the `ProjectReference`.
2. `Model/RiskSeverity.cs` (`Negligible`, `Low`, `Medium`, `High`, `Critical`), `Model/RiskLikelihood.cs` (`Rare` to `AlmostCertain`), `Model/RiskAssessmentStatus.cs` (`Identified`, `Analyzing`, `Evaluated`, `Mitigated`, `Accepted`, `Monitoring`, `Closed`), `Model/RiskBand.cs`.
3. `RiskScoring.cs` (internal static): `int Score(RiskSeverity, RiskLikelihood)` and `RiskBand Band(int score, RiskManagementOptions bands)` once options exist (PR-4b adds the overload and modifies `RiskScoringTests.cs`; PR-1 uses default bounds as constants).
4. `RiskManagementErrors.cs` (public static): codes and factories, never carrying an exception message. ADR-062 categories: `aiact.risk_not_found` (`NotFound`, R1, id supplied by the caller), `aiact.risk_mitigation_not_found` (`NotFound`), `aiact.risk_invalid_transition` (`Conflict`, R2), `aiact.risk_invalid_input` (`Validation`, R3), `aiact.risk_unauthenticated` (`Unauthenticated`, R6: acceptance needs an identity); the missing-tenant case reuses the one existing `aiact.tenant_context_required` of #847; an unknown system reuses `AIActErrors.SystemNotRegisteredCode` (`NotFound`), and every store or lookup failure is the repository's own `Left` returned unchanged (`marten.*`, `Internal`, R4).
5. Tests: `tests/Encina.UnitTests/Compliance/AIAct/RiskManagement/RiskScoringTests.cs` (every cell of the matrix, band boundaries) and `RiskManagementErrorsTests.cs` (code, category, no message leak).

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina issue #836, plan docs/plans/aiact-risk-management-implementation-plan-836.md, Phase 1. New package Encina.Compliance.AIAct.RiskManagement, modelled on src/Encina.Compliance.Consent. Marten event sourcing, no in-memory store (AGENTS.md section 3).
TASK: Create the project skeleton, the four enums, RiskScoring, RiskManagementErrors, the unit tests and the test-project reference as in the Tasks.
KEY RULES: .NET 10 / C# 14, nullable enabled; every error carries an ErrorCategory from ADR-062 (EncinaErrors.Create with category:); no exception message in an error or a log; XML docs on every public type citing the Art. 9 paragraph; PublicAPI.Unshipped.txt lists every public symbol; the manifest is generated, then per-file targets and one-sentence justifications are added through mechanical-fixer; edit repo files only with Edit/Write.
REFERENCE FILES: src/Encina.Compliance.Consent/Encina.Compliance.Consent.csproj, src/Encina.Compliance.Consent/ConsentErrors.cs, src/Encina.Compliance.AIAct/AIActErrors.cs, .github/scripts/generate-coverage-manifest.cs
```

</details>

### Phase 2: Events and the risk aggregate (PR-2)

<details>
<summary>Tasks</summary>

1. `Events/RiskAssessmentEvents.cs` (sealed records implementing `INotification`, timestamps ending `AtUtc`, `TenantId` and `ModuleId` on the first event): `RiskIdentified`, `RiskAnalysisStarted`, `RiskEvaluated` (severity, likelihood, score, band, misuse scenario for Art. 9(2)(b), affected rights, `AffectsVulnerableGroups` for Art. 9(9)), `RiskMitigationRegistered`, `RiskMitigationTested` (`MitigationEffectiveness`, a type created in this PR), `RiskMarkedMitigated` (the `MarkMitigated` transition, so a replay shows whether the separate command ran; the aggregate applies it and the projection moves the status to `Mitigated`), `RiskAccepted` (accepting person, rationale), `RiskMonitoringStarted`, `RiskReassessmentStarted` (reason, source: post-market monitoring or other), `RiskClosed`.
2. `Aggregates/RiskAssessmentAggregate.cs` (`AggregateBase`): static `Identify(...)` returning `Either<EncinaError, RiskAssessmentAggregate>`; commands `StartAnalysis`, `Evaluate`, `RegisterMitigation`, `RecordMitigationTest`, `MarkMitigated` (requires at least one mitigation whose last test passed), `Accept` (requires a rationale and a person), `StartMonitoring`, `StartReassessment`, `Close`, each returning `Either<EncinaError, Unit>`. Per ADR-053 (accepted 2026-10-22) a broken state or invariant rule is a `Left` with its own code (`aiact.risk_invalid_transition`, `aiact.risk_invalid_input`), decided before `RaiseEvent`; `Apply` stays pure, no event is raised on a violation, no exception is thrown on the rule path and the services have no `catch (InvalidOperationException)` (they compose with `Bind` and `Match`); argument guards (`ThrowIfNullOrWhiteSpace`) stay exceptions. `Apply` is one switch (`// crap-exempt: single-question switch` allowed).
3. Tests: `RiskAssessmentAggregateTests.cs` (every legal and illegal transition, mitigation rule, acceptance rule: an illegal one asserts the `Left` code and that no uncommitted event exists), guard tests for the public factory and commands. Guard targets for `Events/RiskAssessmentEvents.cs` are 0 (positional records have no argument checks).
4. `PublicAPI.Unshipped.txt`, manifest rows (mechanical-fixer), `Encina.GuardTests.csproj` reference.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Encina issue #836, plan docs/plans/aiact-risk-management-implementation-plan-836.md, Phase 2 (choices 3 and 4). Phase 1 is merged.
TASK: Write the events and RiskAssessmentAggregate with the transition table of choice 4 and the tests of the Tasks.
KEY RULES: ADR-053: commands return Either<EncinaError, Unit>, the factory Either<EncinaError, RiskAssessmentAggregate>, the rule code is decided before RaiseEvent, no exception on the rule path; no DateTime.UtcNow (timestamps are parameters supplied by the service from TimeProvider); guards use ArgumentException.ThrowIfNullOrWhiteSpace and ArgumentNullException.ThrowIfNull; one transition table, one test per row; CRAP <= 10 per method (split Evaluate and Accept validation into private methods); events are immutable sealed records.
REFERENCE FILES: src/Encina.Compliance.Consent/Aggregates/ConsentAggregate.cs, src/Encina.Compliance.Consent/Events/ConsentEvents.cs, src/Encina.Compliance.DPIA/Aggregates/DPIAAggregate.cs, src/Encina.DomainModeling/AggregateBase.cs
```

</details>

### Phase 3: Read model, projection and DTOs (PR-3)

<details>
<summary>Tasks</summary>

1. `Model/RiskAssessment.cs`, `Model/RiskMitigation.cs`, `Model/ResidualRiskReport.cs` (sealed records; `MitigationEffectiveness` is created in PR-2 because `RiskMitigationTested` uses it; the issue's members plus `Guid` ids, `ExternalReference`, `TenantId`, `UnresolvedRisks`, `IsComplete`).
2. `ReadModels/RiskAssessmentReadModel.cs` (`IReadModel`, `Id` = stream id, system id, status, severity, likelihood, score, band, mitigations as a serialized list, tenant, module, `LastModifiedAtUtc`) with `ToAssessment()` and `ToMitigations()`.
3. `ReadModels/RiskAssessmentProjection.cs` (`IProjection<TReadModel>`, creator for `RiskIdentified`, handlers for the other events; dependencies by constructor or `IDocumentOperations`, never `IServiceProvider`).
4. Tests: projection replay equals the aggregate state; `ToAssessment` mapping; a guard test file (`RiskAssessmentProjectionGuardTests.cs`: the projection constructor and handlers' null arguments) because the projection carries a guard target; `PublicAPI` and manifest rows. PR-3 is 13 files by name (3 DTO records, 3 input records, read model, projection, 2 unit test files, guard test file, `PublicAPI`, manifest).

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: Encina issue #836, plan docs/plans/aiact-risk-management-implementation-plan-836.md, Phase 3. The aggregate and events exist (Phase 2).
TASK: Create the four DTO records, the read model and the inline projection with their unit tests.
KEY RULES: projections take dependencies through IDocumentOperations and constructor injection, never IServiceProvider; the read model carries TenantId so every query can be scoped; no personal data in the records (risk text is free text the application must keep free of personal data, stated in the XML docs); UTC timestamps end in AtUtc.
REFERENCE FILES: src/Encina.Compliance.Consent/ReadModels/ConsentProjection.cs, src/Encina.Compliance.Consent/ReadModels/ConsentReadModel.cs, src/Encina.Compliance.DPIA/ReadModels/DPIAProjection.cs
```

</details>

### Phase 4: Abstractions, options, tenant helper and the registry service (PR-4a, PR-4b)

<details>
<summary>Tasks</summary>

1. `Encina.Compliance.AIAct/AIActTenantScope.cs` (new, public sealed, core; only if choice 9 is A): constructor `(IRequestContextAccessor accessor, IServiceProviderIsService isService)`; `string? CurrentTenantId`, `bool IsMultiTenant`, `Either<EncinaError, string?> Resolve(bool? requireTenant)` returning `Left(aiact.tenant_context_required)` (`InvalidRequest`, the one existing code of #847) when multi-tenant (or required by the override) and no tenant; the override comes from `AIActOptions.RequireTenantContext` of #845 at the call site, so the singleton takes no options; the singleton has no scoped dependency (`IRequestContextAccessor` is a singleton, `IServiceProviderIsService` is the container's); registered with `TryAddSingleton` in `AddEncinaAIAct`, whose change in #847 also registers `IRequestContextAccessor` (the DI test proves resolution with `AddEncinaAIAct` absent and present); `PublicAPI`, unit and guard tests, manifest row (the core manifest `Encina.Compliance.AIAct.json`).
2. `Abstractions/IRiskAssessmentRegistry.cs`, a surface that can drive every aggregate command (the issue's `UpdateAssessmentStatusAsync(id, status, reason)` is replaced because it carries no accepting person and none of the inputs the commands need; the table is the contract), `RiskManagementOptions.cs` (band bounds, page size; no tenant option) and `RiskManagementOptionsValidator.cs` (`IValidateOptions<>`):

   | Aggregate command | Service method | Inputs |
   |---|---|---|
   | `Identify` | `RegisterAssessmentAsync(RiskIdentification, ct)` returning the `Guid` | system id, description, optional misuse scenario, affected rights, `ExternalReference` |
   | `StartAnalysis` | `StartAnalysisAsync(Guid riskId, ct)` | risk id |
   | `Evaluate` | `EvaluateAsync(Guid riskId, RiskEvaluation, ct)` | `RiskEvaluation(severity, likelihood, misuse scenario, affected rights, affects vulnerable groups)` |
   | `MarkMitigated` | `MarkMitigatedAsync(Guid riskId, ct)` | risk id |
   | `Accept` | `AcceptRiskAsync(Guid riskId, string rationale, ct)` | rationale; the accepting person is the authenticated caller (`RequestContext.UserId`), none is `Unauthenticated` |
   | `StartMonitoring` | `StartMonitoringAsync(Guid riskId, ct)` | risk id |
   | `StartReassessment` | `StartReassessmentAsync(Guid riskId, RiskReassessmentSource source, string reason, ct)` | source (post-market monitoring or other), reason |
   | `Close` | `CloseAsync(Guid riskId, string reason, ct)` | reason |
   | read | `GetAssessmentAsync(Guid, ct)`, `GetAssessmentsBySystemAsync(string systemId, ct)` | ids |

3. `Services/MartenRiskAssessmentRegistry.cs` (scoped, as it uses `IAISystemService`; over `IAggregateRepository<RiskAssessmentAggregate>`, `IReadModelRepository<RiskAssessmentReadModel>`, `IAISystemService`, `AIActTenantScope`, `IRequestContextAccessor` (the accepting person, `UserId`), `IOptions<AIActOptions>` (the `RequireTenantContext` override passed to `Resolve`), `TimeProvider`; it takes no logger, the log messages land in PR-6, so PR-4b and PR-5 log nothing; #847's rule that the explicit opt-out (`RequireTenantContext = false` in a multi-tenant host) is logged is met in PR-6, where `TenantOptOutStartupLogger` (a hosted service) logs it once at start-up through `RiskManagementLogMessages`): every write loads the aggregate by `Guid` (not tenant aware), compares its `TenantId` with the scope and answers not found on a mismatch; only the two not-found codes map to the not-found errors, every other `Left` is returned unchanged; commands compose with `Bind` and `Match`, no `catch (InvalidOperationException)`; cancellation is rethrown, never a `Left`.
4. Tests: unit (mock `IAggregateRepository`, `IReadModelRepository` and `IAISystemService` with NSubstitute: each row of the table, not found, store failure passes through, system unknown, tenant missing, tenant isolation on write and read, cancellation), guard (constructor and each method), options validator. The three input records live in PR-3. PR-4 is split because by name it is 18 files in one piece: **PR-4a** (core, 8): `AIActTenantScope.cs`, `AIActTenantScopeTests.cs`, `AIActTenantScopeGuardTests.cs`, `AIActErrorsTests.cs` (the new factories), the core `ServiceCollectionExtensions.cs` and `AIActErrors.cs` edits, core `PublicAPI.Unshipped.txt`, core manifest rows; **PR-4b** (12): `IRiskAssessmentRegistry.cs`, `RiskManagementOptions.cs`, `RiskManagementOptionsValidator.cs`, `MartenRiskAssessmentRegistry.cs`, `RiskScoring.cs` and `RiskScoringTests.cs` (modified for the `Band` overload), package `PublicAPI.Unshipped.txt`, package manifest, registry and validator unit tests, registry and validator guard tests. PR-4b depends on PR-4a.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: Encina issue #836, plan docs/plans/aiact-risk-management-implementation-plan-836.md, Phase 4 (choices 8 and 9). #847 is merged: IAISystemService exists; if it is missing, stop and report.
TASK: Add AIActTenantScope to the core (if choice 9 is A), the registry interface, the options and validator and MartenRiskAssessmentRegistry with the tests of the Tasks.
KEY RULES: fail closed (a failed system lookup or a missing tenant in a multi-tenant application creates nothing); a store failure is never reported as not found; no scoped service captured by a singleton; every public constructor takes public types and guards its arguments; time only through TimeProvider; no exception message or EncinaError.Message in logs, only the error code (ForLogging for exceptions); tests mock the Marten abstractions.
REFERENCE FILES: src/Encina.Compliance.Consent/Services/DefaultConsentService.cs, src/Encina.Compliance.Consent/ConsentOptionsValidator.cs, src/Encina/Abstractions/MultiTenancyMarker.cs, src/Encina/Abstractions/IRequestContextAccessor.cs
```

</details>

### Phase 5: Mitigation tracker and residual risk documenter (PR-5)

<details>
<summary>Tasks</summary>

1. `Abstractions/IRiskMitigationTracker.cs` (`RegisterMitigationAsync(Guid riskId, MitigationRegistration, ct)`, `GetMitigationsByRiskAsync(Guid riskId, ct)`, `RecordMitigationTestAsync(Guid riskId, Guid mitigationId, MitigationEffectiveness, ct)`: the risk id is the stream id of choice 3, so every method carries it, as the issue's `RiskMitigation.RiskId` does) and `Services/MartenRiskMitigationTracker.cs` (scoped; same tenant comparison on the loaded aggregate; no logger until PR-6).
2. `Abstractions/IResidualRiskDocumenter.cs` and `Services/DefaultResidualRiskDocumenter.cs`: reads the read model by system and tenant, pages its query, returns `ResidualRiskReport` with `IsComplete = false` when any risk is unresolved or any read page fails (a `Left` from a page fails the report).
3. Tests: unit and guard for both services; the documenter over a table of statuses.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: Encina issue #836, plan docs/plans/aiact-risk-management-implementation-plan-836.md, Phase 5 (choices 5 and 6). Phase 4 is merged.
TASK: Implement the tracker, the documenter and their interfaces with unit and guard tests.
KEY RULES: the report never claims completeness while a risk is unresolved or a page failed (fail closed); effectiveness is the typed record of choice 5; the documenter pages through the read model with a bounded page size from options; same cancellation, tenant and logging rules as Phase 4; CRAP <= 10.
REFERENCE FILES: src/Encina.Compliance.Consent/Services/DefaultConsentService.cs, src/Encina.Marten/Projections/IReadModelRepository.cs
```

</details>

### Phase 6: Configuration, DI and health check (PR-6)

<details>
<summary>Tasks</summary>

1. `ServiceCollectionExtensions.cs` (`AddEncinaAIActRiskManagement(this IServiceCollection, Action<RiskManagementOptions>? configure = null)`): registers options and validator (`IOptions<T>`), the three services, `AddAggregateRepository<RiskAssessmentAggregate>()` and `AddProjection<RiskAssessmentProjection, RiskAssessmentReadModel>()` itself (one call registers everything it resolves, order independent), `TimeProvider` (`TryAddSingleton(TimeProvider.System)`) and `AIActTenantScope` (`TryAdd`, singleton; the three services are scoped). Opting into resilience is #764's `AddEncinaMartenResilience()`: the two closed registrations are the ones it decorates.
2. `Health/RiskManagementHealthCheck.cs` (`DefaultName`, static `Tags`, scoped resolution through `IServiceProvider.CreateScope()`): Unhealthy when the read model cannot be queried.
3. Tests: DI test building the provider with `ValidateOnBuild` and `ValidateScopes` in both registration orders and with `AddEncinaAIAct` before, after and absent; health check unit tests; a guard test file (`RiskManagementRegistrationGuardTests.cs`: `AddEncinaAIActRiskManagement(null)`, a valid-services case, the health check constructor). PR-6 by name: registration, health check, diagnostics, log messages, DI test, health test, guard test, architecture-test map, the registry file (`eventid-block-registry.md`, claims row and, if first, the registered-ranges and Blocks rows), the package `PublicAPI`, manifest, `TenantOptOutStartupLogger.cs` (an `IHostedService` whose `StartAsync` logs the explicit opt-out once, since an `AddEncina*` method has no logger or built provider; registered by the extension and a no-op unless `AIActOptions.RequireTenantContext` is false in a multi-tenant host) and `TenantOptOutStartupLoggerTests.cs` = 13, plus `EventIdRanges.cs` and the core `PublicAPI.Unshipped.txt` if this plan registers the block first = 15.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT: Encina issue #836, plan docs/plans/aiact-risk-management-implementation-plan-836.md, Phase 6. Registration completeness is a binding rule (AGENTS.md section 3).
TASK: Write AddEncinaAIActRiskManagement, the health check and the DI and health tests.
KEY RULES: an AddEncina* method registers every option type and dependency it resolves; IOptions<T> not T; TimeProvider? = null in constructors that take one; no factory for open generics; the DI test uses ValidateOnBuild and ValidateScopes; the Marten store is the application's (AddEncinaMarten), not registered here.
REFERENCE FILES: src/Encina.Compliance.Consent/ServiceCollectionExtensions.cs, src/Encina.Compliance.Consent/ConsentMartenExtensions.cs, src/Encina.Compliance.AIAct/Health/AIActHealthCheck.cs
```

</details>

### Phase 7: Cross-cutting integration and evidence adapters (PR-8, conditional)

<details>
<summary>Tasks</summary>

1. `Evidence/RiskManagementEvidenceSource.cs`: implements `IConformityEvidenceSource` of #844 for Art. 9 (reports `Met` when the system has risks and none is unresolved, with the report as evidence reference; `NotMet` otherwise; a failed read is `Left`, never `Met`).
2. The adapter for `IDocumentationEvidenceSource` of #840 (Annex IV point 5, the risk management system description) in the same pull request, written against the port as it is on `main` when the worker is briefed.
3. Tests, `PublicAPI`, project reference, manifest rows. Both ports must be on `main`; otherwise the pull request waits and nothing else in this plan is blocked.

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT: Encina issue #836, plan docs/plans/aiact-risk-management-implementation-plan-836.md, Phase 7. #844 PR-1 (IConformityEvidenceSource, in the core) and the #840 package are merged; if either is missing, stop and report.
TASK: Implement the two evidence adapters over the risk register and register them with TryAddEnumerable.
KEY RULES: a failed read is a Left, never "met"; tenant scope as everywhere; distinct service type per TryAddEnumerable registration; no reference from the core to this package.
REFERENCE FILES: docs/plans/aiact-conformity-assessment-implementation-plan-844.md (when merged), docs/plans/aiact-technical-documentation-implementation-plan-840.md, src/Encina.Compliance.AIAct.RiskManagement/Services/DefaultResidualRiskDocumenter.cs
```

</details>

### Phase 8: Observability (PR-6)

<details>
<summary>Tasks</summary>

1. `Diagnostics/RiskManagementDiagnostics.cs` (internal static): `ActivitySource` and `Meter` named `Encina.Compliance.AIAct.RiskManagement`; counters `aiact.risk.identified`, `aiact.risk.transitions`, `aiact.risk.rejected` tagged by band, status and outcome; tenant tag only when multi-tenancy is on (ADR-054 D4); no risk text, system name or error message in a tag.
2. `Diagnostics/RiskManagementLogMessages.cs` (`[LoggerMessage]` source generator): 14 events packed without gaps: risk identified, status advanced (analysis started, mitigated (`RiskMarkedMitigated`), monitoring started: the status is a tag), evaluated, mitigation registered, mitigation tested, accepted, reassessment started, closed, invalid transition, not found (risk, mitigation or system), tenant context denied, tenant opt-out (`RequireTenantContext = false` in a multi-tenant host, warning, logged once at start-up by the `TenantOptOutStartupLogger` hosted service), unauthenticated (`aiact.risk_unauthenticated`), store failure (error code only; exceptions through `ForLogging()`). EventIds: 53050-53063 (14 ids) of the new block `ComplianceAIActExtended` (53050-53149), assigned by the orchestrator; this PR adds the rows `EventIdRegistryAgreementTests` needs in `docs/engineering/eventid-block-registry.md`: the claims row and, when this plan registers the block, the registered-ranges row and the Blocks-table row (rules 1 and 2 of that test fail without them), plus the architecture-test map row; the block range is registered in `EventIdRanges.cs` (and the core `PublicAPI.Unshipped.txt`) by whichever plan of the family lands first, which is likely this one.

</details>

<details>
<summary>Prompt for AI Agents — Phase 8</summary>

```text
CONTEXT: Encina issue #836, plan docs/plans/aiact-risk-management-implementation-plan-836.md, Phase 8. The ids are 53050-53063 of ComplianceAIActExtended; never use another id.
TASK: Add the diagnostics, the log messages and the architecture-test map entry.
KEY RULES: ADR-021 (range registered in EventIdRanges.cs first, packed ids, XML line "Event IDs: a-b (see EventIdRanges.X)"); ADR-054 (names, no EncinaError.Message, tenant tag only with multi-tenancy); run EncinaEventIdAllocationTests and EventIdRegistryAgreementTests.
REFERENCE FILES: src/Encina.Compliance.AIAct/Diagnostics/AIActDiagnostics.cs, src/Encina.Compliance.AIAct/Diagnostics/AIActLogMessages.cs, tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs
```

</details>

### Phase 9: Testing (PR-7)

<details>
<summary>Tasks</summary>

1. Integration (`tests/Encina.IntegrationTests/Compliance/AIAct/RiskManagement/`, `[Collection(MartenCollection.Name)]`, `[Trait("Category", "Integration")]`): the full lifecycle on PostgreSQL, a reassessment, two tenants cannot read each other's risks, a missing tenant in a multi-tenant host is denied, replay equals the projection, an invalid transition is `Conflict`.
2. Property (`tests/Encina.PropertyTests/Compliance/AIAct/RiskManagement/`): the score is monotonic in severity and likelihood; no sequence of commands reaches a state outside the transition table.
3. Contract (`tests/Encina.ContractTests/Compliance/AIAct/RiskManagement/RiskManagementContractTests.cs`): over the real services with mocked Marten abstractions, an unknown id returns the not-found code with its category, a store failure is returned unchanged and never as not found, a missing tenant in a multi-tenant host is denied; over the real aggregate, the `AggregateBase` contract holds (uncommitted events are cleared after a save, the version follows the events). `Encina.ContractTests.csproj` gets the reference. A contract target of 0 would be rejected by `--check-zeros` for these files, because each implements an Encina-owned interface or abstract class.
4. Load and benchmark: two justification `.md` files (`tests/Encina.LoadTests/Compliance/AIAct/RiskManagement.md`, `tests/Encina.BenchmarkTests/Compliance/AIAct/RiskManagement.md`): low-rate registry, no hot path.
5. `Encina.IntegrationTests.csproj`, `Encina.ContractTests.csproj` and `Encina.PropertyTests.csproj` references; manifest integration, contract and property targets (mechanical-fixer).

</details>

<details>
<summary>Prompt for AI Agents — Phase 9</summary>

```text
CONTEXT: Encina issue #836, plan docs/plans/aiact-risk-management-implementation-plan-836.md, Phase 9.
TASK: Write the integration, property and justification files of the Tasks.
KEY RULES: collection fixtures only (never IClassFixture or a per-class container); tests execute real package code; FakeTimeProvider, never Thread.Sleep; assertions with Shouldly through Encina.Testing.Shouldly; assert codes, never messages.
REFERENCE FILES: tests/Encina.IntegrationTests/Infrastructure/Marten/Fixtures/MartenFixture.cs, tests/Encina.IntegrationTests/Compliance/Consent/, tests/Encina.PropertyTests/Compliance/
```

</details>

### Phase 10: Documentation and finalization (PR-9)

<details>
<summary>Tasks</summary>

1. XML documentation with an example on every public type; `docs-writer`: package `README.md`, `docs/features/aiact-risk-management.md`, the `docs/INVENTORY.md` rows; no ADR of its own (the family ADR number is assigned when the ADR pull request of the AI Act family opens, owned by the #838 plan).
2. `changelog.d/836-aiact-risk-management.added.md` through `mechanical-fixer`.
3. Verification: `dotnet build --configuration Release` with zero warnings; `dotnet test` for the five flags; per-flag measurement and `coverage-report.cs --check-justifications`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 10</summary>

```text
CONTEXT: Encina issue #836, plan docs/plans/aiact-risk-management-implementation-plan-836.md, Phase 10.
TASK: XML docs, hand the pages to docs-writer and the fragment to mechanical-fixer, run the verification commands.
KEY RULES: documentation never types coverage figures by hand (covref markers); never name a client application; English only; state the Annex III and Annex I dates in the feature page.
REFERENCE FILES: .claude/skills/encina-docs/SKILL.md, docs/features/, changelog.d/README.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Relevance |
|--------|-----------|
| Regulation (EU) 2024/1689 Art. 9(1)-(10) | Continuous iterative risk management (1), identification and estimation including misuse (2)(a)-(b), post-market data (2)(c), targeted measures (2)(d), residual risk (5), testing (6)-(8), children and vulnerable groups (9), combination with other Union law (10) |
| Reg. (EU) 2026/1744, SPEC-002 section 3.2 | Annex III obligations from 2 Dec 2027, Annex I from 2 Aug 2028 |
| Art. 13, Art. 72, Art. 43 | Residual risk communicated to deployers, post-market monitoring input, conformity evidence |
| ISO 31000:2018 | The qualitative severity x likelihood matrix |
| ADR-019, ADR-027, ADR-021, ADR-054, ADR-062 | Marten for compliance modules, EventIds, telemetry, error categories |
| SPEC-000 section 6.1, SPEC-002 DEC-006 | AI Act modules are in 1.0; compliance gates fail closed |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `AggregateBase`, `IAggregateRepository<T>`, `IReadModelRepository<T>`, `AddAggregateRepository<T>`, `AddProjection<,>` | `src/Encina.DomainModeling/`, `src/Encina.Marten/` | The aggregate and its read side |
| `ConsentAggregate`, `DefaultConsentService`, `ConsentMartenExtensions` | `src/Encina.Compliance.Consent/` | Reference shape, tenant handling and tests |
| `IAISystemService` (#847), `AIActErrors.SystemNotRegisteredCode` | core, `src/Encina.Compliance.AIAct/AIActErrors.cs` | System existence check |
| `MultiTenancyMarker`, `IRequestContextAccessor` | `src/Encina/Abstractions/` | The tenant signal and the ambient tenant |
| `EncinaErrors.Create(..., category:)` | `src/Encina.Compliance.Consent/ConsentErrors.cs:81` | Error construction with an ADR-062 category |
| `MartenCollection`, `MartenFixture` | `tests/Encina.IntegrationTests/Infrastructure/Marten/Fixtures/MartenFixture.cs:112` | Integration collection |
| `AddEncinaMartenResilience` (#764) | `Encina.Marten` (planned) | Opt-in retry and breaker over the closed registrations of this package |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Compliance.AIAct.RiskManagement` | 53050-53063 (14 ids) | New block `ComplianceAIActExtended` = (53050, 53149) in the Security and compliance zone, decided by the orchestrator and grep-verified free; #837 holds 53064-53077, #839 53078-53091, #844 53092-53103, #1965 53104-53109. `ComplianceAIAct` 9500-9599 is fully claimed and nothing below 10000 is assignable. The block starts at 53050 by the orchestrator's decision (the free 50-id slot after the claims of the merged plans, grep-verified; below it the Security and compliance area is claimed). PR-6 adds this plan's claims row and, when it registers the block, the registered-ranges and Blocks-table rows of `docs/engineering/eventid-block-registry.md` (`EventIdRegistryAgreementTests`); PR-1 to PR-5 do not wait for the ids; a brief re-checks `origin/main` for the block first so two PRs do not both add it |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Production, package | 32 | csproj, 2 `PublicAPI`, errors, 4 enums, scoring, events, aggregate, 4 records, read model, projection, 3 interfaces, 3 services, options, validator, registration, health check, diagnostics, log messages, 2 adapters, evidence folder |
| Production, core | 2 | `AIActTenantScope.cs`, the architecture-test map row (a test file) |
| Tests | 21 | unit (8), guard (4), property (2), integration (2), 2 justification `.md`, DI test, health test |
| Manifests, solution, csproj edits | 8 | package manifest, core manifest row, `Encina.slnx`, five test-project references |
| Documentation and changelog | 4 | README, feature page, INVENTORY rows, fragment |

Per-file coverage targets (new files; no row exists on `origin/main`; each target is set by the PR that adds its tests and its test file; the baseline of the reference module is `Encina.Compliance.Consent.json`):

| File | Unit | Guard | Contract | Integration | Justification |
|------|------|-------|----------|-------------|---------------|
| `Aggregates/RiskAssessmentAggregate.cs` (PR-2 unit and guard, PR-7 contract and integration) | 95 | 40 | 40 | 55 | Every transition row is a unit test; guard covers the string arguments of the commands; integration reaches the real replay (the Consent aggregate's measured figures are cited from the dashboard, `cov:Encina.Compliance.Consent/Aggregates/ConsentAggregate.cs`, not typed here); the contract class runs the `AggregateBase` contract (events cleared after save, version follows events) |
| `RiskScoring.cs` (PR-1) | 100 | 0 | 0 | 0 | A pure function with every matrix cell asserted; internal, no argument checks |
| `RiskManagementErrors.cs` (PR-1) | 95 | 0 | 0 | 0 | Each factory is called by a test; guard 0 because the factories check no argument |
| `Events/RiskAssessmentEvents.cs` (PR-2) | 60 | 0 | 0 | 0 | Positional records built by the aggregate tests; no argument checks, so guard 0 |
| `ReadModels/RiskAssessmentProjection.cs` (PR-3 unit and guard, PR-7 contract and integration) | 95 | 20 | 30 | 50 | Replay tests per event; the contract class replays a recorded stream through the creator and handler interfaces and compares it with the aggregate state; the integration test replays real streams |
| `Services/MartenRiskAssessmentRegistry.cs` (PR-4b unit and guard, PR-7 contract and integration) | 85 | 40 | 45 | 55 | Mocks drive every `Left` branch; the contract class asserts not found versus store failure and the tenant gate; integration runs the happy path and tenant isolation on PostgreSQL |
| `Services/MartenRiskMitigationTracker.cs` (PR-5, PR-7) | 85 | 40 | 45 | 50 | Same reasoning |
| `Services/DefaultResidualRiskDocumenter.cs` (PR-5, PR-7) | 90 | 30 | 40 | 50 | The status table drives the report; the contract class asserts an incomplete report on an unresolved risk and on a failed page; integration reads real rows |
| `AIActTenantScope.cs` in the core (PR-4a) | 100 | 30 | 0 | 0 | Cases for single tenant, tenant present, multi-tenant without tenant, marker absent and the override parameter; the guard test file of PR-4a reaches the constructor checks |
| `RiskManagementOptionsValidator.cs` (PR-4b) | 100 | 15 | 0 | 0 | Table of bounds; the guard test reaches the constructor and `Validate` null checks |
| `Model/RiskSeverity.cs`, `RiskLikelihood.cs`, `RiskAssessmentStatus.cs`, `RiskBand.cs` (PR-1; one manifest row each) | 0 | 0 | 0 | 0 | Enums: no executable line, a 0 is exempt (`--check-zeros`) |
| `Abstractions/IRiskAssessmentRegistry.cs`, `IRiskMitigationTracker.cs`, `IResidualRiskDocumenter.cs` (PR-4b, PR-5; one row each) | 0 | 0 | 0 | 0 | Interfaces with no default member: no executable line |
| `Model/RiskAssessment.cs`, `RiskMitigation.cs`, `MitigationEffectiveness.cs`, `ResidualRiskReport.cs`, `RiskIdentification.cs`, `RiskEvaluation.cs`, `RiskReassessmentSource.cs` (PR-3, except `MitigationEffectiveness.cs` in PR-2; one row each) | 60 | 0 | 0 | 0 | Positional records built by the mapping and service tests; no argument check, so guard 0; contract 0 because they implement no Encina-owned type |
| `ReadModels/RiskAssessmentReadModel.cs` (PR-3) | 95 | 0 | 0 | 0 | The `ToAssessment` and `ToMitigations` mappings are asserted; no method with a reference-type argument check |
| `RiskManagementOptions.cs` (PR-4b) | 100 | 0 | 0 | 0 | A property bag with defaults asserted by the validator tests |
| `Diagnostics/RiskManagementDiagnostics.cs` (PR-6) | 90 | 0 | 0 | 0 | Counters and tags asserted with a meter listener; internal static, no argument checks |
| `Diagnostics/RiskManagementLogMessages.cs` (PR-6) | 0 | 0 | 0 | 0 | Source-generated `[LoggerMessage]` methods, exempt; the log assertions are part of the service tests |
| `Evidence/RiskManagementEvidenceSource.cs` (PR-8) | 90 | 30 | 40 | 0 | `Met`, `NotMet`, `Left` and tenant cases with fakes; it implements an Encina-owned interface, so the contract class of PR-8 asserts "a failed read is never Met" |
| `AIActErrors.cs` additions in the core (PR-4a; existing row unit 100, guard 15) | 100 | 15 | 0 | 0 | Unchanged from the manifest on `origin/main`; each added factory is called by a unit test of PR-4a |
| `ServiceCollectionExtensions.cs` of the core (PR-4a; existing row guard 90, measured 93.9) | no row | 90 | 0 | 0 | Unchanged: only guard has a row; the added `TryAddSingleton<AIActTenantScope>` is reached by the existing guard tests and the DI test of PR-6 |
| `Model/MitigationRegistration.cs` (PR-5) | 60 | 0 | 0 | 0 | A positional record built by the tracker tests; no argument check |
| `ServiceCollectionExtensions.cs` (PR-6) | 90 | 20 | 0 | 0 | The DI test in every order; the guard test file of PR-6 reaches the null check and the valid-services case |
| `TenantOptOutStartupLogger.cs` (PR-6) | 90 | 20 | 0 | 0 | Opt-out, tenant-required and single-tenant cases with a fake logger and a fake `AIActOptions`; the guard test file of PR-6 reaches its constructor checks; the DI test builds the provider and starts the hosted service, covering its dependencies (`ILogger`, `IOptions<AIActOptions>`, `IServiceProviderIsService`) |
| `Health/RiskManagementHealthCheck.cs` (PR-6) | 95 | 20 | 0 | 0 | Healthy and unhealthy paths with mocks; the same guard file reaches the constructor checks |

Implementers of changed interfaces: none (every interface is new); `new RiskAssessmentAggregate` sites are the services and tests; the core change is one new class with no implementer. The CRAP of every added method is at most 10: transitions are one method each of at most two decisions.

---

## Combined AI Agent Prompts

<details>
<summary>Combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina (pre-1.0, .NET 10, C# 14). Issue #836: Encina.Compliance.AIAct.RiskManagement implements EU AI Act Art. 9 as a Marten event-sourced risk register (no in-memory store, AGENTS.md section 3). #847 (AIAct on Marten) is a prerequisite; #844, #837 and #839 are siblings; AIActTenantScope is owned here.

IMPLEMENTATION OVERVIEW: (1) skeleton, enums, scoring, errors; (2) events and RiskAssessmentAggregate with the transition table; (3) DTOs, read model, projection; (4) AIActTenantScope in the core, registry service, options; (5) mitigation tracker and residual risk documenter; (6) DI and health check; (7) evidence adapters for #844 and #840 (conditional); (8) diagnostics and log messages; (9) integration and property tests; (10) documentation and changelog.

KEY PATTERNS: Either<EncinaError, T> everywhere; ADR-062 categories on every code; a store Left passes through unchanged; cancellation is rethrown, never a Left; fail closed on a missing tenant in a multi-tenant application and on a failed system lookup; random GUID stream ids; tenant and module stamped on the first event; no exception message in logs; unit tests mock IAggregateRepository, integration tests use MartenCollection; documentation to docs-writer, fragments, manifests and PublicAPI lines to mechanical-fixer.

REFERENCE FILES: src/Encina.Compliance.Consent/, docs/plans/aiact-marten-event-sourcing-implementation-plan-847.md, docs/plans/aiact-gpai-implementation-plan-843.md, docs/architecture/adr/019-compliance-event-sourcing-marten.md, docs/architecture/adr/062-error-category-contract.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Risk records change rarely and a stale read could hide an unresolved risk from the report; no cache is added |
| 2 | OpenTelemetry | ✅ | Phase 8: source, meter and counters tagged by band and status; tenant tag only with multi-tenancy (ADR-054 D4) |
| 3 | Structured Logging | ✅ | Phase 8: 14 `[LoggerMessage]` events, ids assigned by the orchestrator |
| 4 | Health Checks | ✅ | Phase 6: `RiskManagementHealthCheck` (the issue deferred it; with a Marten store there is a dependency to check) |
| 5 | Validation | ✅ | Guards on every public member, options validator, `aiact.risk_invalid_input` for field rules |
| 6 | Resilience | ⏭️ | No retry or breaker here; the closed registrations are decorated by `AddEncinaMartenResilience()` of #764 (opt-in); the AIAct-specific seams are #1965 |
| 7 | Distributed Locks | ❌ | Optimistic concurrency on the stream version; a conflict is `marten.concurrency_conflict` returned unchanged |
| 8 | Transactions | ❌ | Each state change is one aggregate save with the expected stream version; there is no cross-aggregate transaction to coordinate |
| 9 | Idempotency | ✅ | With an `ExternalReference` the id is deterministic, so a retried registration returns the same risk (or the conflict code for a different identification); without one a lost response can create a second risk, which is stated (choice 10) |
| 10 | Multi-Tenancy | ✅ | Choice 9: tenant on events and read models, scoped reads, fail closed; no tenant-qualified id is built, so the reserved `default` segment does not apply |
| 11 | Module Isolation | ⏭️ | `ModuleId` is stamped on events; module-scoped enforcement is #846 (open issue, to be confirmed when briefed) |
| 12 | Audit Trail | ✅ | The event stream is the immutable audit trail; events are `INotification`s, so handlers can forward them; no `OperationAuditEntry` is written |

---

## Prerequisites & Dependencies

| Prerequisite | State | Effect |
|--------------|-------|--------|
| #847 AIAct on Marten | Open, plan on `main` | PR-4a, PR-4b and later need `IAISystemService`, the `IRequestContextAccessor` registration and `AIActOptions.RequireTenantContext`, which #847's options edit introduces (#845 uses it), so they compile only after it; PR-1 to PR-3 need nothing from it |
| #1257 `ITenantScopeResolver` (named by the #845 plan) | Open, no implementation planned | Option D of choice 9 |
| #844 PR-1 (`IConformityEvidenceSource`) and #840 (documentation port) | Plans on `main`/open, not built | Only PR-8 waits |
| #764 and the resilience foundation (#4380, #742) | Plans on `main` | Opt-in; nothing here waits |
| #845 (per-tenant AI Act options) | Plan on `main`, open | Per-tenant behavior only; this plan stamps and scopes |
| Event ids | To be assigned by the orchestrator | Phase 8 waits |

---

## Next Steps

1. Commit this plan, open its pull request and link it from #836.
2. When #836 is picked up, re-check the choices against today's code and #847's state, then ask the maintainer the Dilemmas (choices 3, 4, 5, 6, 7, 8, 9 and 11; choice 9 is the same question as #837, #839 and #844 and is answered once).
3. Brief PR-1 first; brief PR-4a and PR-4b only after #847 is merged (PR-6 also waits for the event ids).
