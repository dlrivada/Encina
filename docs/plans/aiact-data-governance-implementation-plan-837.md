# Implementation Plan: `Encina.Compliance.AIAct.DataGovernance` — AI Act Data Governance & Quality (Art. 10)

> **Issue**: [#837](https://github.com/dlrivada/Encina/issues/837) (child of [#881](https://github.com/dlrivada/Encina/issues/881), milestone v0.16.0 — AI Act, `p0-mandatory`)
> **Type**: Feature
> **Complexity**: Very high (10 phases, ten pull requests, 1 new package, Marten event sourcing, ~60 files)
> **Estimated Scope**: ~2,000-2,500 lines of production code + ~2,300-2,800 lines of tests
> **Prerequisites**: [#847](https://github.com/dlrivada/Encina/issues/847) (`IAISystemService`) for the services; [#836](https://github.com/dlrivada/Encina/issues/836) PR-4 for `AIActTenantScope`; [#838](https://github.com/dlrivada/Encina/issues/838) is a collaborating plan (one seam, choice 5)

---

## Summary

Implement the EU AI Act Article 10 data governance practices for the training, validation and testing data sets of high-risk AI systems: a durable register of data sets with their governance metadata (Art. 10(2)), a recorded data lineage of every preparation operation (Art. 10(2)(c)), a quality assessment against a configurable profile (relevance, representativeness, freedom from errors, completeness: Art. 10(3)), a representativeness assessment against the groups the system is meant to be used on (Art. 10(3)-(4)), gap identification with recommended mitigations (Art. 10(2)(h)), and the link to the bias examination of #838 (Art. 10(2)(f)-(g)). State is event sourced on Marten (ADR-019, ADR-027). The package computes from data profiles the application supplies; it never holds the data.

### What is in the code today (verified on `origin/main` `e6d03e23d`, 2026-12-01)

| Item | Location | State |
|---|---|---|
| Package `Encina.Compliance.AIAct.DataGovernance`, `IDatasetRegistry`, `IDataQualityAssessor`, `IDataLineageTracker` | none | `src/` holds only `Encina.Compliance.AIAct` |
| Seam `IDataQualityValidator` (`ValidateTrainingDataAsync`, `DetectBiasAsync`) | `src/Encina.Compliance.AIAct/Abstractions/IDataQualityValidator.cs` | Done; no consumer in the core pipeline |
| Stub `DefaultDataQualityValidator` | `src/Encina.Compliance.AIAct/DefaultDataQualityValidator.cs:64` (`MeetsAIActRequirements = true`, all scores 1.0), `:89` (`OverallFairness = true`), registered at `ServiceCollectionExtensions.cs:86` | Fails open: any dataset id "meets the requirements" (the fail-open stubs at :64 and :89 are tracked by issue #4684) |
| Core vocabulary reused | `Model/DataQualityReport.cs` (three scores, `IdentifiedGaps`, `BiasIndicators`, `MeetsAIActRequirements`), `Model/DataGap.cs`, `Model/DataGapSeverity.cs` (`Low` to `Critical`), `Model/BiasReport.cs`, `Model/BiasIndicator.cs` | Done; extended by #838 (shared bias types) |
| Marten building blocks, reference module, tenant signal | `src/Encina.Marten/IAggregateRepository.cs:19`, `ServiceCollectionExtensions.cs:138` and `:214`; `src/Encina.Compliance.Consent/`; `MultiTenancyMarker`, `IRequestContextAccessor` | Done (see the #836 plan for the verified references) |
| EventIds | `ComplianceAIAct` 9500-9599 fully claimed; the new block `ComplianceAIActExtended` (53050-53149) is the orchestrator's decision | See Research |

### Deviations from the issue text (each is a choice below or follows a binding rule)

- **No in-memory default** (choice 2): the issue asks for in-memory implementations; `AGENTS.md` section 3 forbids them for event-sourced compliance modules.
- **Article lettering is corrected.** The issue cites Art. 10(2)(a) for annotation, 10(2)(b) for design choices, 10(2)(c) for availability and 10(2)(g) for gaps. In Regulation (EU) 2024/1689 the paragraph is: (a) design choices, (b) collection processes and origin (and, for personal data, the original purpose), (c) preparation operations (annotation, labelling, cleaning, updating, enrichment, aggregation), (d) assumptions, (e) availability, quantity and suitability, (f) examination for biases, (g) measures against biases, (h) data gaps and how they can be addressed. The plan uses these letters; the text is re-read against the consolidated text when each worker is briefed. Art. 10(5) (special categories of personal data for bias detection) is carried as Art. 4a by Reg. (EU) 2026/1744 (as the #838 plan records).
- **`AssessRepresentativenessAsync` takes reference proportions.** A ratio of dataset share to population share cannot be computed from group names alone (choice 7).
- **`DataPreparationAction` gains `Updating`** (named in Art. 10(2)(c)); `DatasetMetadata` gains `OriginalCollectionPurpose`, required when `ContainsPersonalData` (Art. 10(2)(b)).
- **The lifecycle says `Approved` or `Rejected`, not "Certified".** The Regulation has no certification of data sets; a person approves a data set for a stated use.
- **Dates.** Annex III high-risk obligations apply from 2 Dec 2027 and Annex I from 2 Aug 2028 (Reg. (EU) 2026/1744, SPEC-002 section 3.2). The package carries no date logic; XML docs and the feature page state the dates.

### Scope per pull request (one worker issue = one PR, `AGENTS.md` section 11)

About 60 files and 5,200 lines, so twelve sequential pull requests (PR-7 is 7a, 7b and 7c); counts include tests, `PublicAPI`, manifests and test-project references.

| PR | Phases | Content | Files | Lines (est.) |
|---|---|---|---|---|
| 1 | 1 | Skeleton (csproj, 2 `PublicAPI`, `Encina.slnx`, manifest), errors, 3 enums, `DatasetMetadata`, `DataPreparationStep`, 2 unit test files, `Encina.UnitTests.csproj` reference (14 by name) | 14 | ~600 |
| 2 | 2 | `DataLineage` and the analysis records (target group, group representation, representativeness report, gap analysis, quality profile, dataset profile), `QualityCalculators` (internal), unit tests, `PublicAPI`, manifest | 13 | ~1,000 |
| 3 | 3 | Events, `BiasReportReference` (used by `BiasAssessmentLinked` and the link command), `DatasetGovernanceAggregate`, unit and guard tests, `PublicAPI`, manifest, `Encina.GuardTests.csproj` reference | 9 | ~1,150 |
| 4 | 4 | Read model, projection, unit tests, projection guard test, `PublicAPI`, manifest | 7 | ~650 |
| 5 | 5 | `IDatasetRegistry` (lifecycle, snapshot-recording and external-reference methods), `IDataLineageTracker`, their Marten services, unit and guard tests, `PublicAPI`, manifest (`BiasReportReference` is PR-3's) | 10 | ~1,350 |
| 6 | 6 | `IDataQualityAssessor`, `IDatasetProfileSource`, `DefaultDataQualityAssessor` (reads datasets through PR-5's `IDatasetRegistry`), options and validator, unit and guard tests, `PublicAPI`, manifest | 11 | ~1,200 |
| 7a | 7 | Core handshake (choice 5): `IDataQualityValidatorComposite`, the wrap helper, `DataQualityValidatorKeys`, `DataQualityValidatorWrapOutcome`, their unit and guard tests, core `PublicAPI`, core manifest rows (9 by name) | 9 | ~600 |
| 7b | 7, 8 | Composite validator, registration, health check, diagnostics, log messages, DI, health and guard tests, architecture map, registry file, `PublicAPI`, manifest (12 by name; 14 when it also registers the block range in `EventIdRanges.cs` and the core `PublicAPI.Unshipped.txt`) | 12 | ~1,000 |
| 7c | 7 | `GovernanceStartupLogger` (an `IHostedService` whose `StartAsync` logs once the tenant opt-out and, when `Wrap` left an application's own validator in place, that governance validation is not installed), its unit test, its guard test file, its registration edit (`ServiceCollectionExtensions.cs` modified) and the DI test modified to start the hosted service in each Wrap state, manifest (6 by name) | 6 | ~350 |
| 8 | 9 | Marten integration suite, contract class, property tests, two justification files, three test-project references, manifest targets | 11 | ~1,100 |
| 9 | 7 | Evidence adapters for the ports of #844 and #840 (conditional), tests, `PublicAPI`, reference, manifest | 8 | ~600 |
| 10 | 10 | Documentation (`docs-writer`), changelog fragment | 5 | ~500 |

**Affected packages**: `Encina.Compliance.AIAct.DataGovernance` (new). `Encina.Compliance.AIAct` (PR-7a only: the seam handshake of choice 5; the shared tenant helper is #836's).

**Provider category**: event sourcing (Marten on PostgreSQL), ADR-019 and ADR-027. The 10-provider database rule, caching, transport, lock and validation matrices do not apply.

**Family coordination (AI Act modules #836, #837, #839, #844, #1965).** The ownership table and the order are in the plan of #836 and apply here unchanged: #847 first; #836 owns `AIActTenantScope`; #844 PR-1 owns `IConformityEvidenceSource`; this plan owns the dataset and lineage types; #838 owns the shared bias types (this plan reads `BiasReport` and `BiasIndicator`, it does not redefine them); #764 owns the Marten decorators; #1965 owns the AIAct recorder resilience. EventIds: this plan takes 53064-53077 of the new block `ComplianceAIActExtended` (53050-53149), assigned by the orchestrator (Research).

---

## Design Choices

<details>
<summary><strong>1. Package placement</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — New package `Encina.Compliance.AIAct.DataGovernance`** | Matches the issue title, the `new-package` label and EPIC #881; statistics and lineage code stay out of the core; opt-in | One more package |
| **B — Folder in the core package** | One assembly | The core grows by ~45 files for an opt-in feature; nothing in the core pipeline calls it |

### Chosen Option: **A — New package**

### Rationale

The package has no pipeline behavior, so nothing forces it into the core.

**Class:** Settled
**Settled by:** issue #837 (title, `new-package` label); EPIC #881; `AGENTS.md` section 1 (pay-for-what-you-use)

</details>

<details>
<summary><strong>2. Persistence: Marten event sourcing, no in-memory store</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — Event-sourced aggregate on Marten; unit tests mock `IAggregateRepository`, integration tests run on PostgreSQL** | Durable evidence for Art. 10 and Art. 43; same shape as the other compliance modules | Requires PostgreSQL |
| **B — In-memory default replaced by a Marten store (issue text)** | Runs without a database | A volatile dataset register can be mistaken for evidence |

### Chosen Option: **A — Marten, no in-memory store**

### Rationale

`AGENTS.md` section 3 rules B out, and the issue's own persistence note of March 2026 points to Marten.

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (event-sourced compliance modules have no InMemory stores); ADR-019; ADR-027

</details>

<details>
<summary><strong>3. Aggregate granularity and where the lineage lives</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — One `DatasetGovernanceAggregate` stream per dataset holding registration, each assessment snapshot, each preparation step and the decision** | One timeline per dataset ("data lineage IS the audit trail"); the unit an auditor follows; no cross-stream invariant (a dataset cannot be approved before a quality assessment exists) | A pipeline that records a step per batch makes a long stream |
| **B — The dataset aggregate plus a separate append-only lineage stream per dataset** | Bounded decision stream; unbounded lineage | The approval invariant needs the lineage count across two streams |

### Chosen Option: **A — One stream per dataset** (recommended, pending the maintainer)

### Rationale

A wins when lineage records are operations (collection, cleaning, splitting: dozens per dataset); B wins for a pipeline that logs every batch. Lifecycle: `Registered`, `QualityAssessed`, `BiasAssessed`, then `Approved` or `Rejected`, and `Reassessing` back to `QualityAssessed`; lineage steps are allowed in every state except after `Rejected`.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. How the data reaches the assessor</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — `IDatasetProfileSource.GetProfileAsync(datasetId, DataQualityProfile, ct)` returns a `DatasetProfile` of aggregates (record count, per-field missing and invalid counts, duplicate count, per-group counts); the application writes the adapter** | The package never sees individual records or personal data; constant memory; works over any store; the same principle as the observation source of #838 | The application writes one adapter |
| **B — The request carries the numbers** | No new abstraction | Pushes the statistics into every caller |
| **C — Built-in profilers for files (CSV, Parquet)** | Works out of the box | Format parsers and file access in a compliance package; every user needs a different format |

### Chosen Option: **A — A profile source port** (recommended, pending the maintainer)

### Rationale

A wins because Art. 10(3) is about properties of the data set, not the data. B wins for a unit test, and stays possible through an in-test adapter; C wins for a team with one file format, as a later opt-in adapter. A registered source is required: with none, the assessor returns `Left(aiact.dataset_profile_source_missing)` (never a passing report).

**Class:** Dilemma

</details>

<details>
<summary><strong>5. One seam, two satellites: `IDataQualityValidator`</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — Package-side composite `DatasetGovernanceDataQualityValidator` joined to the core by one small, shared handshake owned by this plan (PR-7a, core): a marker interface `IDataQualityValidatorComposite` (a composite exposes the `IDataQualityValidator Inner` it delegates to) and a registration helper `DataQualityValidatorRegistration.Wrap<TComposite>(services)`. The inner key is per composite: `DataQualityValidatorKeys.InnerOf(Type)` (the key text is the composite's full type name); a composite takes `IKeyedServiceProvider` and resolves its own key at run time (an attribute argument must be a constant, so no `[FromKeyedServices]`), so two composites never share a key and none resolves itself. `Wrap` registers type-based (`AddScoped<IDataQualityValidator, TComposite>()`), never by factory, so the descriptor keeps its `ImplementationType` and a later `Wrap` can recognise the marker and "already `TComposite`"; the composite is scoped because it needs the scoped registry and assessor, and grep of `src` finds no consumer of `IDataQualityValidator` outside the package's own stub and interface, so no singleton consumer fails `ValidateScopes` (the stub, re-registered under the key as a singleton, stays valid). `Wrap` handles four states of the current `IDataQualityValidator` descriptor: (1) none yet (a satellite registered before `AddEncinaAIAct`): it registers the stub `DefaultDataQualityValidator` under the composite's key and the composite as the validator, and the later `TryAddSingleton<IDataQualityValidator, DefaultDataQualityValidator>` of `AddEncinaAIAct` is then skipped because a descriptor exists, which is harmless since the stub is already the inner; (2) the stub or a type that implements the marker: the previous descriptor is re-registered under the composite's key (its implementation type, so its own keyed inner keeps working) and the composite replaces it; (3) the composite is already in the chain: the descriptor is `TComposite`, or a keyed descriptor for `InnerOf(typeof(TComposite))` already exists (the sequence #837, #838, #837 would otherwise build a keyed cycle, because the top descriptor is then the bias composite): no-op, so a composite never wraps itself; (4) any other descriptor (an application's own type, instance or factory): left alone, the composite is not installed. Chains stack in any order: with #837 then #838 the validator is the bias composite, whose inner (its key) is the governance composite, whose inner (its key) is the stub; with #838 then #837 the reverse; each composite owns one method (this one `ValidateTrainingDataAsync`, #838's `DetectBiasAsync`) and delegates the other to its inner. #838's plan on `main` has no adoption yet, only the earlier agreement to follow choice 2: what #838 must do is implement the marker on `BiasAwareDataQualityValidator`, replace its "replace only while it is still the stub" rule with `Wrap<BiasAwareDataQualityValidator>`, and take its inner by its own key (to be added to #838's plan by its owner before its PR 5b is briefed; the comment is the orchestrator's). `Wrap` also records its outcome per composite type (`Installed`, `AlreadyPresent` or `LeftAlone`) in a singleton `DataQualityValidatorWrapOutcome` that it registers with `TryAddSingleton`; the `GovernanceStartupLogger` of PR-7c reads it and logs once when the outcome is `LeftAlone`, so governance validation is not silently absent. #838's composite must also be registered scoped and resolve its inner at run time through its own key, as this one does. A DI test row per order and per state (including #837, #838, #837) proves it, plus a row with an application-registered validator (left alone, composites not installed) and a double registration** | Agrees with the recommended option of #838 (its Dilemma 2); no unused abstraction beyond one marker and one helper; an application's own validator is never overridden; works in every order | A small core addition (PR-7a) and one handshake both satellites adopt |
| **B — Core ports: the core `DefaultDataQualityValidator` composes an optional `IDataQualityAssessor` and an optional `IBiasDetector`, and with no assessor returns `Left(aiact.data_quality_not_assessed)`** | No replacement races; the stub's fail-open answer disappears | The core owns abstractions nobody uses until a satellite is installed; moves #838's recommended A to its alternative B |
| **C — Leave the seam alone** | Smallest | The stub keeps answering "meets the requirements" in applications that installed this package |

### Chosen Option: **A — Composite with an inner validator** (recommended, pending the maintainer)

### Rationale

A is the same question as #838's choice 2 and is answered once with it; if the maintainer chooses B there, this plan's PR-7a and PR-7b become the core change of B (ports in the core, fail-closed default) and nothing else moves. The seam passes a `string datasetId` and no profile, so the composite maps it: a value that parses as a `Guid` is the dataset id, any other value is looked up as `ExternalReference` in the tenant-scoped read model (not found is `aiact.dataset_not_found`), and the profile is `DataGovernanceOptions.DefaultProfile`; the same mapping serves `DetectBiasAsync` and the string `datasetId` of #838's `IBiasObservationSource`. Where neither satellite is installed, the core stub stays fail open (issue #4684 tracks the stubs); that is the cost of the pay-for-what-you-use rule, not a defect of A. C is excluded under both: a seam that says "compliant" for an unassessed dataset is a gate that fails open (`AGENTS.md` section 3), `DefaultDataQualityValidator.cs:64`.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. What `MeetsAIActRequirements` may say</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — True only on evidence: any missing input (no source, a failed read, a missing tenant) is a `Left`, never a pass, and the report is true only when the configured profile (choice 10) is met; the XML docs state the report is a measurement against the profile, not a legal determination** | Cannot pass by default; the profile makes the claim reproducible | Needs a profile |
| **B — True unless a measure fails (default pass)** | Easy to adopt | The stub's defect, now with numbers |

### Chosen Option: **A — Pass only on evidence**

### Rationale

Art. 10(3) asks the data sets to be relevant, sufficiently representative and, to the best extent possible, free of errors and complete in view of the intended purpose; a report that passes with no evidence is a fail-open gate.

**Class:** Settled
**Settled by:** Regulation (EU) 2024/1689 Art. 10(3); `AGENTS.md` section 3 (compliance gates fail closed)

</details>

<details>
<summary><strong>7. Representativeness needs reference proportions</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — The caller passes `TargetGroup(name, expectedProportion)` and the profile source supplies the dataset counts; the ratio is dataset share over expected share, judged against a tolerance band in the profile** | The ratio is defined and reproducible | The caller must know the population shares |
| **B — Group names only (issue signature) and the shares taken from the dataset** | Smaller API | The ratio would compare the dataset with itself |

### Chosen Option: **A — Reference proportions supplied**

### Rationale

The issue's own `GroupRepresentation` has `PopulationProportion`; it cannot be filled from names alone.

**Class:** Settled
**Settled by:** Regulation (EU) 2024/1689 Art. 10(3) (statistical properties as regards the persons or groups of persons); issue #837 (model `GroupRepresentation`)

</details>

<details>
<summary><strong>8. Who performed a step: the identifier in the lineage</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — `PerformedBy` is an opaque actor reference from the application's identity system (no name or e-mail); the XML docs and the validator reject values that look like an e-mail address; erasure is done by deleting the mapping outside this store** | The immutable stream holds no directly identifying data; no crypto-shredding dependency | The mapping lives elsewhere; a value that is a name in disguise passes |
| **B — Crypto-shred `PerformedBy` per dataset key with `Encina.Marten.GDPR` (the pattern of #842)** | Erasure inside the store | A second key lifecycle for a field; an erased actor makes the lineage unreadable for who did what |

### Chosen Option: **A — Opaque actor reference** (recommended, pending the maintainer)

### Rationale

A wins when the application already pseudonymizes staff; B wins when staff identifiers are directly identifying and the legal retention (technical documentation kept for ten years, Art. 18) conflicts with an erasure request.

**Class:** Dilemma

</details>

<details>
<summary><strong>9. Tenant scope</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — Stamp `TenantId` and `ModuleId` on every event and read model; scope every read and write by the ambient tenant through the shared `AIActTenantScope` of #836 (`Resolve(bool? requireTenant)` with `AIActOptions.RequireTenantContext` of #845); fail closed with the one existing code `aiact.tenant_context_required` (#847), no second code and no package option; every write loads by `Guid` and compares the aggregate's `TenantId` with the scope, a mismatch answering not found** | No cross-tenant read or write from day one; no stream migration later; one error code | Waits for #836 PR-4 |
| **B — An internal copy of the logic in this package** | Independent | A fourth copy of the same 30 lines |
| **C — No tenant scope** | Smallest | A multi-tenant host shares one register |

### Chosen Option: **A — Stamp, scope and fail closed** (recommended, pending the maintainer)

### Rationale

The same question as #836 choice 9, answered once for the family, including its option D (wait for `ITenantScopeResolver` of #1257, which the #845 plan names as the shared resolver). Stream ids are random GUIDs and nothing is keyed by tenant, so no tenant-qualified id exists and the reserved `default` segment does not apply; another tenant's dataset id reads as not found.

**Class:** Dilemma

</details>

<details>
<summary><strong>10. The default profile and the open-gap rule</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — `DataGovernanceOptions.DefaultProfile` ships documented defaults (completeness at least 0.95, error rate at most 0.05, representativeness ratio within 0.8 to 1.25, minimum 1,000 records); a dataset is approvable only with no open gap of severity `High` or `Critical`; every number is an option the application overrides per request** | A working default; the thresholds are visible and replaceable | The numbers follow no cited standard (Art. 10 prescribes none) |
| **B — No default: the application must pass a profile on every call** | No unjustified number | Every caller must invent thresholds before the first assessment, and the seam of choice 5 has no profile to pass |

### Chosen Option: **A — Documented defaults, overridable** (recommended, pending the maintainer)

### Rationale

Art. 10(3) asks for "sufficiently representative" and "to the best extent possible" free of errors without numbers; A wins for a usable seam, B wins if the maintainer prefers that no default be mistaken for a legal threshold.

**Class:** Dilemma

</details>

<details>
<summary><strong>11. Who approves or rejects a dataset</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — The approver is the authenticated caller (`RequestContext.UserId`, through `IRequestContextAccessor`), recorded as an opaque reference; none is `aiact.dataset_unauthenticated` (`Unauthenticated`, R6); `ApproveDatasetAsync(Guid, rationale, ct)` has no person parameter** | A person cannot approve in another's name; the record shows who | A job or an assistant acting for a named person needs another route |
| **B — The approver is a parameter** | Works for delegates and jobs | Unverifiable: an approval can be recorded in someone else's name |

### Chosen Option: **A — The authenticated caller** (recommended, pending the maintainer)

### Rationale

Approving a dataset for training is an accountable decision (Art. 10(2), Art. 18 keeps the record); A wins for it, B wins when an assistant records for a named person (then an `OnBehalfOf` field is added). The same rule as #836's acceptance of a risk.

**Class:** Dilemma

</details>

---

## Implementation Phases

Eleven pull requests (table in the Summary). Phase 7 is delivered inside PR-7a, PR-7b and PR-9, Phase 8 inside PR-7b.

### Phase 1: Skeleton, vocabulary and lineage records (PR-1)

<details>
<summary>Tasks</summary>

1. `src/Encina.Compliance.AIAct.DataGovernance/Encina.Compliance.AIAct.DataGovernance.csproj` (new; references `Encina`, `Encina.DomainModeling`, `Encina.Marten`, `Encina.Compliance.AIAct`), two `PublicAPI` files, `Encina.slnx` entry, manifest generated with `.github/scripts/generate-coverage-manifest.cs`, `Encina.UnitTests.csproj` reference.
2. `Model/DatasetType.cs` (`Training`, `Validation`, `Testing`, `Combined`), `Model/DataPreparationAction.cs` (the issue's nine plus `Updating`), `Model/DatasetStatus.cs` (`Registered`, `QualityAssessed`, `BiasAssessed`, `Approved`, `Rejected`, `Reassessing`).
3. `Model/DatasetMetadata.cs`, `Model/DataPreparationStep.cs` (the issue's members, `Guid` ids with `ExternalReference`, `OriginalCollectionPurpose`, `TenantId`); `DataLineage` moves to PR-2.
4. `DataGovernanceErrors.cs`: codes with ADR-062 categories: `aiact.dataset_not_found` (`NotFound`), `aiact.dataset_invalid_input` (`Validation`), `aiact.dataset_invalid_transition` (`Conflict`), `aiact.dataset_profile_source_missing` (`Internal`, a missing configuration entry, R1), `aiact.dataset_unauthenticated` (`Unauthenticated`, R6: approving needs an identity); the missing-tenant case reuses the one existing `aiact.tenant_context_required` of #847; an unknown system reuses `AIActErrors.SystemNotRegisteredCode`; every store `Left` is returned unchanged (`marten.*`, `Internal`, R4).
5. Tests: errors (code, category, no message leak) and the records.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina issue #837, plan docs/plans/aiact-data-governance-implementation-plan-837.md, Phase 1. New package, Marten event sourcing, modelled on src/Encina.Compliance.Consent.
TASK: Create the skeleton, the three enums, the three lineage and metadata records, the errors class and their unit tests.
KEY RULES: every error carries an ADR-062 category (EncinaErrors.Create with category:); no exception message in an error or a log; XML docs cite the Art. 10 paragraph letters of the plan; PublicAPI.Unshipped.txt for every public symbol; manifest generated then per-file targets through mechanical-fixer; Edit/Write only.
REFERENCE FILES: src/Encina.Compliance.Consent/Encina.Compliance.Consent.csproj, src/Encina.Compliance.Consent/ConsentErrors.cs, src/Encina.Compliance.AIAct/Model/DataGap.cs, .github/scripts/generate-coverage-manifest.cs
```

</details>

### Phase 2: Analysis records and the quality calculators (PR-2)

<details>
<summary>Tasks</summary>

1. `Model/TargetGroup.cs`, `Model/GroupRepresentation.cs`, `Model/DataRepresentativenessReport.cs`, `Model/DataLineage.cs`, `Model/DataGapAnalysis.cs` (reuses the core `DataGap`), `Model/DataQualityProfile.cs` (required fields, completeness floor, error ceiling, tolerance band of the representativeness ratio, minimum record count; defaults from options), `Model/DatasetProfile.cs` (record count, per-field missing and invalid counts, duplicate count, per-group counts).
2. `Quality/QualityCalculators.cs` (internal static, small methods): completeness, error rate to accuracy, duplicate share to consistency, representativeness ratio and verdict, gap derivation with a severity per breach and a recommended mitigation text from a closed table.
3. Tests: boundary tables for every calculator (exactly at the threshold passes or fails as documented), a property file is in PR-8.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Encina issue #837, plan docs/plans/aiact-data-governance-implementation-plan-837.md, Phase 2 (choices 4, 6, 7).
TASK: Add the analysis records and the internal calculators with boundary-table unit tests.
KEY RULES: a missing input is an error, never a passing value; no division by zero (an empty group or dataset is a gap, not NaN); pure functions with no clock; CRAP <= 10 per method; the records hold no personal data.
REFERENCE FILES: src/Encina.Compliance.AIAct/Model/DataQualityReport.cs, src/Encina.Compliance.AIAct/DefaultDataQualityValidator.cs
```

</details>

### Phase 3: Events and the dataset aggregate (PR-3)

<details>
<summary>Tasks</summary>

1. `Events/DatasetGovernanceEvents.cs` (sealed records, `INotification`, `AtUtc` timestamps): `DatasetRegistered`, `DataQualityAssessed` (the report snapshot), `DataGapsAnalyzed`, `RepresentativenessAssessed`, `BiasAssessmentLinked` (reference to a `BiasReport`, from #838), `PreparationStepRecorded`, `DatasetApproved` (approver, rationale), `DatasetRejected`, `DatasetReassessmentStarted`.
2. `Aggregates/DatasetGovernanceAggregate.cs` (`AggregateBase`): factory `Register`, one command per event; `Approve` requires a quality assessment whose report met the profile and no open `High` or `Critical` gap (choice 10), and a rationale. Per ADR-053 (accepted 2026-10-22) every command returns `Either<EncinaError, Unit>` and `Register` returns `Either<EncinaError, DatasetGovernanceAggregate>`; an invalid transition is a `Left` with `aiact.dataset_invalid_transition`, decided before `RaiseEvent`, no event is raised on a violation, no exception is thrown on the rule path, and the services have no `catch (InvalidOperationException)` (they compose with `Bind` and `Match`); argument guards stay exceptions.
3. Unit and guard tests; `PublicAPI`, manifest rows, `Encina.GuardTests.csproj` reference.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: Encina issue #837, plan docs/plans/aiact-data-governance-implementation-plan-837.md, Phase 3 (choices 3 and 6).
TASK: Write the events and DatasetGovernanceAggregate with its transition table and tests.
KEY RULES: ADR-053: commands return Either<EncinaError, Unit>, the factory Either<EncinaError, DatasetGovernanceAggregate>, the rule code is decided before RaiseEvent, no exception on the rule path; no DateTime.UtcNow (timestamps are parameters); one test per transition row asserting the Left code and that no event is raised; Apply as one switch (crap-exempt comment allowed); guards with ArgumentException.ThrowIfNullOrWhiteSpace; immutable records; CRAP <= 10.
REFERENCE FILES: src/Encina.Compliance.Consent/Aggregates/ConsentAggregate.cs, src/Encina.Compliance.DPIA/Aggregates/DPIAAggregate.cs, src/Encina.DomainModeling/AggregateBase.cs
```

</details>

### Phase 4: Read model and projection (PR-4)

<details>
<summary>Tasks</summary>

1. `ReadModels/DatasetReadModel.cs` (`IReadModel`: system id, type, status, counts, latest quality report, open gaps, lineage as a serialized list, tenant, module, `LastModifiedAtUtc`) with `ToMetadata()` and `ToLineage()`.
2. `ReadModels/DatasetProjection.cs` (creator for `DatasetRegistered`, handlers for the rest; dependencies by constructor or `IDocumentOperations`, never `IServiceProvider`).
3. Unit tests: replay equals aggregate state; a guard test file (`DatasetProjectionGuardTests.cs`: constructor and handler null arguments) because the projection carries a guard target; `PublicAPI`, manifest rows. `DatasetReadModel` also carries the lifecycle state, so the services of PR-5 can enforce it.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: Encina issue #837, plan docs/plans/aiact-data-governance-implementation-plan-837.md, Phase 4.
TASK: Create the read model, the inline projection and their unit tests.
KEY RULES: projections never take IServiceProvider; the read model carries TenantId; no personal data beyond the opaque actor reference; UTC timestamps end in AtUtc.
REFERENCE FILES: src/Encina.Compliance.Consent/ReadModels/ConsentProjection.cs, src/Encina.Compliance.DPIA/ReadModels/DPIAProjection.cs
```

</details>

### Phase 5: Registry, lineage and the lifecycle services (PR-5)

<details>
<summary>Tasks</summary>

1. `Abstractions/IDatasetRegistry.cs`, a surface that reaches every aggregate command (the issue's three methods plus the lifecycle the issue's persistence note describes): `RegisterDatasetAsync(DatasetMetadata, ct)` returning the `Guid`, `GetDatasetAsync(Guid, ct)`, `GetDatasetsBySystemAsync(string systemId, ct)`, `FindDatasetByExternalReferenceAsync(string externalReference, ct)` (the lookup the seam composite uses for a non-`Guid` dataset id, tenant scoped), `RecordQualityAssessmentAsync(Guid, DataQualityReport, ct)`, `RecordGapAnalysisAsync(Guid, DataGapAnalysis, ct)` and `RecordRepresentativenessAsync(Guid, DataRepresentativenessReport, ct)` (the write path of the three snapshot commands; the assessor of PR-6 calls them, each loads by `Guid` and compares the aggregate's `TenantId`), `LinkBiasAssessmentAsync(Guid datasetId, BiasReportReference, ct)` (the caller, or the seam composite after calling #838's detector, passes a reference to the `BiasReport`), `ApproveDatasetAsync(Guid, string rationale, ct)` and `RejectDatasetAsync(Guid, string rationale, ct)` (the approver is the authenticated caller, an opaque reference from `RequestContext.UserId`; none is `aiact.dataset_unauthenticated`), `StartReassessmentAsync(Guid, string reason, ct)`; `Abstractions/IDataLineageTracker.cs` (`RecordPreparationStepAsync`, `GetLineageAsync`).
2. `Services/MartenDatasetRegistry.cs` and `Services/MartenDataLineageTracker.cs` (scoped; over `IAggregateRepository`, `IReadModelRepository`, `IAISystemService`, `AIActTenantScope`, `IRequestContextAccessor` (the approver, `UserId`), `IOptions<AIActOptions>` (the tenant override), `TimeProvider`; no logger until PR-7b, where the registration logs the explicit tenant opt-out once at start-up as #847 requires): a dataset is registered only for a registered system; every write loads by `Guid` and compares the aggregate's `TenantId` with the scope, a mismatch answering not found; a store failure is returned unchanged; only the two not-found codes map to `aiact.dataset_not_found`; commands compose with `Bind` and `Match`.
3. Unit and guard tests (each lifecycle method, tenant isolation on write and read, the rejected-dataset rule); `PublicAPI`, manifest rows.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: Encina issue #837, plan docs/plans/aiact-data-governance-implementation-plan-837.md, Phase 5. #836 PR-4 (AIActTenantScope) and #847 are merged; if either is missing, stop and report.
TASK: Implement the registry with its lifecycle methods, the lineage tracker and their interfaces with tests.
KEY RULES: ADR-053 (no catch of InvalidOperationException; compose Either results); same tenant, cancellation and fail-closed rules as everywhere (cancellation rethrown, never a Left; a missing tenant in a multi-tenant host denies); an unknown system is Left(aiact.system_not_registered); a lineage step on a rejected dataset is an invalid transition; PerformedBy and the approver are opaque references; no scoped service in a singleton; public constructors take public types and guard arguments; time through TimeProvider; no EncinaError.Message in logs.
REFERENCE FILES: src/Encina.Compliance.Consent/Services/DefaultConsentService.cs, src/Encina.Marten/Projections/IReadModelRepository.cs
```

</details>

### Phase 6: The assessor, its profile source and options (PR-6)

<details>
<summary>Tasks</summary>

1. `Abstractions/IDataQualityAssessor.cs` (`AssessQualityAsync(Guid datasetId, DataQualityProfile, ct)`, `AnalyzeGapsAsync`, `AssessRepresentativenessAsync(Guid, IReadOnlyList<TargetGroup>, ct)`), `Abstractions/IDatasetProfileSource.cs`.
2. `Services/DefaultDataQualityAssessor.cs` (scoped; `IDatasetRegistry` of PR-5, `IDatasetProfileSource`, `AIActTenantScope`, `TimeProvider`): loads the dataset (tenant scoped), asks the source, runs the calculators, records each snapshot through the registry's `RecordQualityAssessmentAsync`, `RecordGapAnalysisAsync` and `RecordRepresentativenessAsync` (PR-5); its dependencies also list `IRequestContextAccessor` and `IOptions<AIActOptions>` (the `RequireTenantContext` override passed to `Resolve`); no registered source is `aiact.dataset_profile_source_missing`; a source `Left` is returned unchanged.
3. `DataGovernanceOptions.cs` (`DefaultProfile` with the documented defaults of choice 10, tolerance band, page size; no tenant option) and `DataGovernanceOptionsValidator.cs`.
4. Unit and guard tests; `PublicAPI`, manifest rows. PR-6 builds alone because it consumes PR-5's interface.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT: Encina issue #837, plan docs/plans/aiact-data-governance-implementation-plan-837.md, Phase 6. PR-5 (the registry) is merged.
TASK: Implement the assessor, the profile source port, the options and validator with tests.
KEY RULES: fail closed (no source, a failed read or a missing tenant creates no passing report); cancellation is rethrown, never a Left; no scoped service in a singleton; public constructors take public types and guard arguments; IOptions<T>; time through TimeProvider; no EncinaError.Message in logs.
REFERENCE FILES: src/Encina.Compliance.Consent/Services/DefaultConsentService.cs, src/Encina.Compliance.AIAct/AIActOptionsValidator.cs
```

</details>

### Phase 7: Seam, DI, health check and cross-cutting integration (PR-7a, PR-7b, PR-9)

<details>
<summary>Tasks</summary>

0. PR-7a (core, 9 files, adding `DataQualityValidatorWrapOutcome.cs`, the singleton record `Wrap` fills and the start-up logger reads, with its row in the target table: unit 100, guard 30, contract 0, integration 0, the guard file of PR-7a reaching its `Type` argument check): `Abstractions/IDataQualityValidatorComposite.cs` (marker with `IDataQualityValidator Inner`), `DataQualityValidatorRegistration.cs` (the `Wrap<TComposite>` helper, which registers type-based and handles the four descriptor states) and `DataQualityValidatorKeys.cs` (`InnerOf(Type)`; a composite takes `IKeyedServiceProvider` and resolves `GetRequiredKeyedService<IDataQualityValidator>(DataQualityValidatorKeys.InnerOf(GetType()))` at run time, because `[FromKeyedServices]` needs a constant), their unit and guard tests, core `PublicAPI.Unshipped.txt`, core manifest rows; no behavior change for an application that installs neither satellite.
1. PR-7b: `DatasetGovernanceDataQualityValidator.cs` (choice 5A, with the string-to-`Guid`-or-`ExternalReference` mapping and `DefaultProfile`) and `AddEncinaAIActDataGovernance(...)`: options, validator, services (scoped), `AddAggregateRepository<DatasetGovernanceAggregate>()`, `AddProjection<,>()`, the `Wrap` call, `TimeProvider`, `AIActTenantScope` (`TryAdd`, singleton); one call registers everything it resolves; the DI test builds with `ValidateOnBuild` and `ValidateScopes`, with `AddEncinaAIAct`, the bias satellite and this one in every order and with an application-registered validator (left alone); a guard test file (`DataGovernanceRegistrationGuardTests.cs`) for the registration and the health check constructor.
2. `Health/DataGovernanceHealthCheck.cs` (Marten reachable; the probe has no ambient tenant, so it uses a cross-tenant count that returns one number and no row, the only unscoped read).
3. PR-9: `Evidence/DataGovernanceEvidenceSource.cs` for the port of #844 (Art. 10: `Met` only when the system has an approved training dataset and no unapproved one is used; a failed read is a `Left`) and the adapter for #840's port (Annex IV point 2(d), data requirements).

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT: Encina issue #837, plan docs/plans/aiact-data-governance-implementation-plan-837.md, Phase 7 (choice 5). The handshake is the marker and the Wrap helper of choice 5 (PR-7a), adopted by #838's composite; PR-9 needs the ports of #844 and #840 on main, otherwise stop and report.
TASK: Write the composite validator, the registration, the health check and (PR-9) the evidence adapters with the DI and unit tests.
KEY RULES: the specialized implementation wins over the default in any registration order and never overrides an application's own validator; registration completeness with ValidateOnBuild and ValidateScopes; distinct service type per TryAddEnumerable; a failed read is never "met".
REFERENCE FILES: src/Encina.Compliance.AIAct/ServiceCollectionExtensions.cs, docs/plans/aiact-bias-detection-implementation-plan-838.md, src/Encina.Compliance.AIAct/Health/AIActHealthCheck.cs
```

</details>

### Phase 8: Observability (PR-7b)

<details>
<summary>Tasks</summary>

1. `Diagnostics/DataGovernanceDiagnostics.cs`: `ActivitySource` and `Meter` named `Encina.Compliance.AIAct.DataGovernance`; counters `aiact.dataset.registered`, `aiact.dataset.assessments`, `aiact.dataset.gaps` tagged by outcome and severity; tenant tag only with multi-tenancy (ADR-054 D4); no dataset name, field name or message in a tag.
2. `Diagnostics/DataGovernanceLogMessages.cs` (`[LoggerMessage]`): 14 events packed without gaps: dataset registered, analysis recorded (quality, gaps, representativeness or bias link, a tag), step recorded, governance validation not installed (an application's own validator was left in place, warning), approved, rejected, reassessment started, unauthenticated (`aiact.dataset_unauthenticated`), tenant opt-out (`RequireTenantContext = false` in a multi-tenant host, warning, once at start-up by the `GovernanceStartupLogger` of PR-7c, since an `AddEncina*` method has no logger), invalid transition, not found, tenant required, profile source missing, store failure. EventIds: 53064-53077 (14 ids) of `ComplianceAIActExtended` (53050-53149); this PR adds the rows `EventIdRegistryAgreementTests` needs in `docs/engineering/eventid-block-registry.md` (the claims row and, when this plan registers the block, the registered-ranges and Blocks-table rows) and the architecture-test map row; the block range is registered in `EventIdRanges.cs` (and the core `PublicAPI.Unshipped.txt`) by whichever plan of the family lands first.

</details>

<details>
<summary>Prompt for AI Agents — Phase 8</summary>

```text
CONTEXT: Encina issue #837, plan docs/plans/aiact-data-governance-implementation-plan-837.md, Phase 8. The ids are 53064-53077 of ComplianceAIActExtended; never use another id.
TASK: Add the diagnostics, the log messages and the architecture-test map entry.
KEY RULES: ADR-021 (registered range, packed ids, XML line naming the range); ADR-054; error code or exception type only, exceptions through ForLogging(); run the EventId architecture tests.
REFERENCE FILES: src/Encina.Compliance.AIAct/Diagnostics/AIActDiagnostics.cs, tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs
```

</details>

### Phase 9: Testing (PR-8)

<details>
<summary>Tasks</summary>

1. Integration (`tests/Encina.IntegrationTests/Compliance/AIAct/DataGovernance/`, `[Collection(MartenCollection.Name)]`): register, assess with a fake profile source, record lineage, approve, reject, reassess; two tenants isolated; a missing tenant denied in a multi-tenant host; replay equals the projection.
2. Contract (`tests/Encina.ContractTests/Compliance/AIAct/DataGovernance/`): each service returns not found versus store failure distinctly and denies a missing tenant; the aggregate honours the `AggregateBase` contract; the composite honours `IDataQualityValidator` (no pass without evidence).
3. Property (`tests/Encina.PropertyTests/Compliance/AIAct/DataGovernance/`): the representativeness ratio is symmetric around 1, an empty group never yields a pass, completeness is monotonic in missing counts.
4. Two justification `.md` files for load and benchmark (low-rate registry, no hot path); three test-project references and manifest targets.

</details>

<details>
<summary>Prompt for AI Agents — Phase 9</summary>

```text
CONTEXT: Encina issue #837, plan docs/plans/aiact-data-governance-implementation-plan-837.md, Phase 9.
TASK: Write the integration, contract and property tests and the justification files.
KEY RULES: collection fixtures only; tests execute real package code; FakeTimeProvider, never Thread.Sleep; Shouldly through Encina.Testing.Shouldly; assert codes, never messages; the fake profile source is a hand-written test double, not a mock of the calculators.
REFERENCE FILES: tests/Encina.IntegrationTests/Infrastructure/Marten/Fixtures/MartenFixture.cs, tests/Encina.IntegrationTests/Compliance/Consent/, tests/Encina.ContractTests/Compliance/
```

</details>

### Phase 10: Documentation and finalization (PR-10)

<details>
<summary>Tasks</summary>

1. XML docs with examples; `docs-writer`: package `README.md`, `docs/features/aiact-data-governance.md`, `docs/INVENTORY.md` rows (the family ADR number is assigned when its pull request opens, owned by the #838 plan).
2. `changelog.d/837-aiact-data-governance.added.md` through `mechanical-fixer`.
3. Verification: `dotnet build --configuration Release` with zero warnings, the five test flags, per-flag measurement, `coverage-report.cs --check-justifications`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 10</summary>

```text
CONTEXT: Encina issue #837, plan docs/plans/aiact-data-governance-implementation-plan-837.md, Phase 10.
TASK: XML docs, hand pages to docs-writer and the fragment to mechanical-fixer, run the verification commands.
KEY RULES: documentation never types coverage figures by hand (covref markers); no client application is named; English only; state the Annex III and Annex I dates.
REFERENCE FILES: .claude/skills/encina-docs/SKILL.md, docs/features/, changelog.d/README.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Relevance |
|--------|-----------|
| Regulation (EU) 2024/1689 Art. 10(2)(a)-(h), 10(3), 10(4) | Governance practices, quality properties, statistical properties per group |
| Art. 4a (Reg. (EU) 2026/1744), Art. 18, Art. 43 | Special categories for bias detection, documentation kept ten years, conformity evidence |
| GDPR Art. 5(1)(b), 5(1)(c), Art. 17 | Original purpose recorded, minimal data in the lineage, erasure versus retention (choice 8) |
| ISO/IEC 25012, NIST AI 100-1 | Vocabulary for quality characteristics (issue references) |
| ADR-019, ADR-027, ADR-021, ADR-054, ADR-062 | Marten, EventIds, telemetry, error categories |
| SPEC-000 section 6.1, SPEC-002 DEC-006 | AI Act modules in 1.0; gates fail closed |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `IDataQualityValidator`, `DefaultDataQualityValidator`, `DataQualityReport`, `DataGap` | `src/Encina.Compliance.AIAct/` | The seam, the fail-open stub to replace and the reused vocabulary |
| `AggregateBase`, `IAggregateRepository<T>`, `IReadModelRepository<T>`, `AddAggregateRepository<T>`, `AddProjection<,>` | `src/Encina.DomainModeling/`, `src/Encina.Marten/` | Aggregate and read side |
| `ConsentAggregate`, `DefaultConsentService` | `src/Encina.Compliance.Consent/` | Reference shape and tenant handling |
| `AIActTenantScope` (#836), `IAISystemService` (#847) | core | Tenant gate, system existence |
| `BiasReport`, `IBiasDetector` (#838) | #838 plan | Linked bias assessment; the collaborating seam |
| `MartenCollection` | `tests/Encina.IntegrationTests/Infrastructure/Marten/Fixtures/MartenFixture.cs:112` | Integration collection |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Compliance.AIAct.DataGovernance` | 53064-53077 (14 ids) | New block `ComplianceAIActExtended` = (53050, 53149) in the Security and compliance zone, decided by the orchestrator and grep-verified free; #836 holds 53050-53063, #839 53078-53091, #844 53092-53103, #1965 53104-53109. `ComplianceAIAct` 9500-9599 is fully claimed and nothing below 10000 is assignable. PR-7b adds this plan's claims row to `docs/engineering/eventid-block-registry.md`; PR-1 to PR-6 do not wait for the ids |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Production | 38 | csproj, 2 `PublicAPI`, errors, 3 enums, 9 records, calculators, events, aggregate, read model, projection, 5 interfaces, 4 services, composite, options, validator, registration, health check, diagnostics, log messages, evidence adapters |
| Tests | 26 | unit (11), guard (5), contract (1), property (2), integration (2), 2 justification `.md`, DI test, health test, architecture map |
| Manifests, solution, csproj edits | 8 | package manifest, `Encina.slnx`, five test-project references |
| Documentation and changelog | 4 | README, feature page, INVENTORY rows, fragment |

Per-file coverage targets (new files; no row exists on `origin/main`; each target is set by the PR that adds its tests; baseline of the reference module is `Encina.Compliance.Consent.json`):

| File | Unit | Guard | Contract | Integration | Justification |
|------|------|-------|----------|-------------|---------------|
| `Quality/QualityCalculators.cs` (PR-2) | 100 | 0 | 0 | 0 | Pure internal functions with boundary tables; guard 0 because the type is internal and its arguments are value types or already validated records |
| `Aggregates/DatasetGovernanceAggregate.cs` (PR-3, PR-8) | 95 | 40 | 40 | 55 | One test per transition row; guard covers the string arguments; the contract class runs the `AggregateBase` contract; integration replays real streams (Consent: unit 98, integration 58) |
| `Events/DatasetGovernanceEvents.cs` (PR-3) | 60 | 0 | 0 | 0 | Positional records built by the aggregate tests; no argument checks, so guard 0 |
| `DataGovernanceErrors.cs` (PR-1) | 95 | 0 | 0 | 0 | Each factory is called by a test; no argument check |
| `Model/DatasetType.cs`, `DataPreparationAction.cs`, `DatasetStatus.cs` (PR-1; one row each) | 0 | 0 | 0 | 0 | Enums: no executable line, exempt |
| `Model/DatasetMetadata.cs`, `DataPreparationStep.cs`, `DataLineage.cs`, `TargetGroup.cs`, `GroupRepresentation.cs`, `DataRepresentativenessReport.cs`, `DataGapAnalysis.cs`, `DataQualityProfile.cs`, `DatasetProfile.cs`, `BiasReportReference.cs` (PR-1, PR-2, PR-3; one row each) | 60 | 0 | 0 | 0 | Records built by the calculator and service tests; no argument checks; no Encina-owned base |
| `ReadModels/DatasetReadModel.cs` (PR-4) | 95 | 0 | 0 | 0 | The `ToMetadata` and `ToLineage` mappings are asserted |
| `Abstractions/IDatasetRegistry.cs`, `IDataLineageTracker.cs`, `IDataQualityAssessor.cs`, `IDatasetProfileSource.cs` (PR-5, PR-6; one row each) | 0 | 0 | 0 | 0 | Interfaces with no default member: no executable line |
| `DataGovernanceOptions.cs` (PR-6) | 100 | 0 | 0 | 0 | A property bag with the documented defaults asserted by the validator tests |
| `Diagnostics/DataGovernanceDiagnostics.cs` (PR-7b) | 90 | 0 | 0 | 0 | Counters and tags asserted with a meter listener |
| `Diagnostics/DataGovernanceLogMessages.cs` (PR-7b) | 0 | 0 | 0 | 0 | Source-generated `[LoggerMessage]`, exempt |
| `DataQualityValidatorKeys.cs` in the core (PR-7a) | 100 | 0 | 0 | 0 | A static key factory asserted per composite type; no reference-type argument check |
| `GovernanceStartupLogger.cs` (PR-7c) | 90 | 20 | 0 | 0 | Opt-out, validator-not-installed and silent cases with a fake logger and a fake outcome record; the guard test file of PR-7c (`GovernanceStartupLoggerGuardTests.cs`) reaches the constructor null checks |
| `DataQualityValidatorWrapOutcome.cs` in the core (PR-7a) | 100 | 30 | 0 | 0 | A singleton record keyed by composite type, filled by every `Wrap` state in the unit tests; the guard file of PR-7a reaches the `Type` argument check of its recording method |
| `Abstractions/IDataQualityValidatorComposite.cs` and `DataQualityValidatorRegistration.cs` in the core (PR-7a) | 0 / 100 | 0 / 30 | 0 / 0 | 0 / 0 | The marker is an interface (exempt); the helper is driven by the four descriptor states (none, stub or composite, already this composite, application's own) in both orders; its guard test reaches the null check |
| `Evidence/DataGovernanceEvidenceSource.cs` (PR-9) | 90 | 30 | 40 | 0 | `Met`, `NotMet`, `Left` and tenant cases with fakes; the contract class asserts a failed read is never `Met` |
| `ReadModels/DatasetProjection.cs` (PR-4 unit and guard, PR-8 contract and integration) | 95 | 20 | 30 | 50 | Replay per event; the contract class replays through the creator and handler interfaces; integration replays real streams |
| `Services/DefaultDataQualityAssessor.cs` (PR-6, PR-8) | 90 | 30 | 40 | 50 | Fake source and mocked repositories drive every `Left` branch; the contract class asserts no passing report without evidence; integration runs a real assessment |
| `Services/MartenDatasetRegistry.cs` (PR-5, PR-8) | 85 | 40 | 45 | 55 | Mocks drive not found versus store failure and tenant isolation; integration on PostgreSQL |
| `Services/MartenDataLineageTracker.cs` (PR-5, PR-8) | 85 | 40 | 45 | 50 | Same reasoning, plus the rejected-dataset transition |
| `DatasetGovernanceDataQualityValidator.cs` (PR-7b, PR-8) | 90 | 30 | 45 | 0 | Delegation to the assessor and to the inner validator, both registration orders; the contract class is the `IDataQualityValidator` contract |
| `DataGovernanceOptionsValidator.cs` (PR-6) | 100 | 15 | 0 | 0 | Table of bounds; the guard test reaches the constructor and `Validate` null checks; `IValidateOptions` is a BCL interface |
| `ServiceCollectionExtensions.cs` (PR-7b) | 90 | 20 | 0 | 0 | The DI test in every order; the guard test file of PR-7b reaches the null check and the valid-services case |
| `Health/DataGovernanceHealthCheck.cs` (PR-7b) | 95 | 20 | 0 | 0 | Healthy and unhealthy paths with mocks; the same guard file reaches the constructor checks |

Implementers of changed interfaces: none (`IDataQualityValidator` is not changed; one new implementer is added and the stub stays as the default). `new DatasetGovernanceAggregate` sites are the services and tests. The CRAP of each added method is at most 10: the calculators are one small method per measure.

---

## Combined AI Agent Prompts

<details>
<summary>Combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina (pre-1.0, .NET 10, C# 14). Issue #837: Encina.Compliance.AIAct.DataGovernance implements EU AI Act Art. 10 as a Marten event-sourced dataset register with lineage, a profile-based quality and representativeness assessor and a composite for the IDataQualityValidator seam shared with #838. #847 and #836 PR-4 are prerequisites of the services; no in-memory store (AGENTS.md section 3).

IMPLEMENTATION OVERVIEW: (1) skeleton, enums, metadata and lineage records, errors; (2) analysis records and calculators; (3) events and aggregate; (4) read model and projection; (5) assessor, profile source, options; (6) registry and lineage services; (7) composite validator, DI, health check, evidence adapters; (8) diagnostics and log messages; (9) integration, contract and property tests; (10) documentation.

KEY PATTERNS: Either<EncinaError, T>; ADR-062 category on every code; store Left passes through unchanged; cancellation rethrown, never a Left; fail closed on missing evidence, missing source, missing tenant and failed lookup; the package never holds the data, only profiles; random GUID stream ids; tenant on events and read models; opaque actor references; unit tests mock IAggregateRepository, integration tests use MartenCollection; documentation to docs-writer, fragments, manifests and PublicAPI lines to mechanical-fixer.

REFERENCE FILES: src/Encina.Compliance.Consent/, src/Encina.Compliance.AIAct/DefaultDataQualityValidator.cs, docs/plans/aiact-bias-detection-implementation-plan-838.md, docs/plans/aiact-marten-event-sourcing-implementation-plan-847.md, docs/architecture/adr/062-error-category-contract.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Dataset records are read rarely and a stale "approved" status would be a compliance error; no cache (the issue deferred it) |
| 2 | OpenTelemetry | ✅ | Phase 8: source, meter, counters tagged by outcome and severity; tenant tag only with multi-tenancy (ADR-054 D4) |
| 3 | Structured Logging | ✅ | Phase 8: 14 `[LoggerMessage]` events, ids assigned by the orchestrator |
| 4 | Health Checks | ✅ | Phase 7: Marten reachable (the issue deferred it; there is a store to check) |
| 5 | Validation | ✅ | Guards, options validator, `aiact.dataset_invalid_input`, opaque actor reference rule |
| 6 | Resilience | ⏭️ | Opt-in decoration of the closed Marten registrations by `AddEncinaMartenResilience()` (#764); the profile source is the application's own call and carries its own policy |
| 7 | Distributed Locks | ❌ | Optimistic concurrency on the stream version; conflicts returned unchanged |
| 8 | Transactions | ❌ | One aggregate save per state change with the expected version; no cross-aggregate transaction |
| 9 | Idempotency | ✅ | The id is chosen before `CreateAsync`; a retried registration is `stream_already_exists`, never a second dataset; an assessment snapshot is one event per run |
| 10 | Multi-Tenancy | ✅ | Choice 9; no tenant-qualified id is built, so the reserved `default` segment does not apply |
| 11 | Module Isolation | ⏭️ | `ModuleId` is stamped; module-scoped enforcement is #846 (open, to be confirmed when briefed) |
| 12 | Audit Trail | ✅ | The event stream, with lineage inside it, is the audit trail ("data lineage IS the audit trail"); no `OperationAuditEntry` is written |

---

## Prerequisites & Dependencies

| Prerequisite | State | Effect |
|--------------|-------|--------|
| #847 AIAct on Marten | Open, plan on `main` | PR-5 and later need `IAISystemService` |
| #836 PR-4 (`AIActTenantScope`) | Plan in open PR #4678, not on `main` | PR-5 and later; PR-1 to PR-4 need nothing |
| #838 bias detection | Plan on `main`, open; it has no `Wrap` adoption yet | The seam handshake (choice 5): its owner adds the marker, `Wrap` and its own inner key to #838's plan before its PR 5b is briefed; and the linked bias report |
| #1257 `ITenantScopeResolver` | Open, no implementation planned | Option D of choice 9 |
| Issue #4684 (the fail-open stubs of `DefaultDataQualityValidator`) | Open | The stub stays at the bottom of the chain |
| #844 PR-1, #840 | Plans on `main`/open | PR-9 only |
| #764 and the resilience foundation | Plans on `main` | Opt-in; nothing waits |
| Event ids 53064-53077 | Assigned by the orchestrator; the block is registered by the first plan of the family to land | PR-7b |
| Amendment of the #847 plan | Its Phase 3 still says aggregate commands throw `InvalidOperationException`, against ADR-053 | Tracked on #847 (open); this plan follows ADR-053 |

---

## Next Steps

1. Commit this plan, open its pull request and link it from #837.
2. When #837 is picked up, re-check the choices against today's code and #838's state, then ask the maintainer the Dilemmas (choices 3, 4, 5, 8, 9, 10 and 11; choices 5 and 9 are asked once with #838 and #836).
3. Brief PR-1 and PR-2 first (no prerequisite), then PR-3 and PR-4, then PR-5 to PR-7 after #847 and #836 PR-4.
