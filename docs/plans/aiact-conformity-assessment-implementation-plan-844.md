# Implementation Plan: `Encina.Compliance.AIAct.ConformityAssessment` — AI Act Conformity Assessment Support (Art. 43, 47, 48)

> **Issue**: [#844](https://github.com/dlrivada/Encina/issues/844) (child of [#881](https://github.com/dlrivada/Encina/issues/881), milestone v0.16.0 — AI Act, `p0-mandatory`)
> **Type**: Feature
> **Complexity**: High (11 phases, ten pull requests, 1 new package, 1 core port, Marten event sourcing, ~55 files)
> **Estimated Scope**: ~1,800-2,200 lines of production code + ~2,100-2,600 lines of tests
> **Prerequisites**: [#847](https://github.com/dlrivada/Encina/issues/847) (`IAISystemService`) and [#836](https://github.com/dlrivada/Encina/issues/836) PR-4 (`AIActTenantScope`); the core port (PR-1) has none

---

## Summary

Support the conformity assessment that the provider of a high-risk AI system carries out before placing it on the market (Art. 43): select the procedure the Regulation requires (internal control of Annex VI, or a notified body under Annex VII), build the checklist of the requirements to verify, collect and evaluate evidence for each item, mark the assessment passed or failed, detect when a substantial modification calls for a new assessment (Art. 43(4)), draw up the EU declaration of conformity with the content of Annex V (Art. 47) and derive the eligibility for the CE marking (Art. 48). The package supports the provider's process and records it; it never certifies anything and never applies a mark. State is event sourced on Marten (ADR-019, ADR-027). Evidence flows in through one core port that the requirement modules (#836, #837, #839, and later #840, #841, #842) implement, so a checklist item can be proven by the module that owns the requirement.

### What is in the code today (verified on `origin/main` `e6d03e23d`, 2026-12-01)

| Item | Location | State |
|---|---|---|
| Package `Encina.Compliance.AIAct.ConformityAssessment`, engine, checklist, declaration generator, evidence port | none | `src/` holds only `Encina.Compliance.AIAct` |
| Risk level and category | `src/Encina.Compliance.AIAct/Model/AIRiskLevel.cs` (`Prohibited`, `HighRisk`, `LimitedRisk`, `MinimalRisk`), `Model/AISystemCategory.cs` (`BiometricIdentification` to `GeneralPurposeAI`, 12 values) | Done; the category maps to the Annex III point (choice 4) |
| Registry | `InMemoryAISystemRegistry.cs` (replaced by `IAISystemService` in the #847 plan), reclassification published as `AISystemReclassifiedNotification` (becomes the `AISystemReclassified` event) | Open prerequisite |
| Attestation | `src/Encina.Compliance.Attestation/Abstractions/IAuditAttestationProvider.cs` (`AttestAsync`), `Model/AuditRecord.cs` | Done; #803 is closed |
| Requirement modules | #836, #837 and #839: plans in open PRs #4678, #4679 and #4680, not on `main`; #840, #841, #842: plans on `main`, issues open. No plan on `main` mentions `IConformityEvidenceSource`; the adapter pull request of each of #836 (its PR-8), #837 (its PR-9) and #839 (its PR-8) is where it appears once those plans merge | None built |
| Marten building blocks, tenant signal, reference module | see the #836 plan (`IAggregateRepository.cs:19`, `ServiceCollectionExtensions.cs:138` and `:214`, `MultiTenancyMarker`, `src/Encina.Compliance.Consent/`) | Done |
| EventIds | `ComplianceAIAct` 9500-9599 fully claimed; the new block `ComplianceAIActExtended` (53050-53149) is the orchestrator's decision | See Research |

### Deviations from the issue text (each is a choice below or follows a binding rule)

- **No in-memory default** (choice 3): the issue asks for in-memory implementations; `AGENTS.md` section 3 forbids them for event-sourced compliance modules.
- **The procedure is not "biometrics means notified body" alone** (choice 4): Art. 43(1) lets the provider choose between Annex VI and Annex VII for the biometric systems of Annex III point 1 when harmonised standards or common specifications were applied in full, and requires Annex VII otherwise (also for the part of a standard published with a restriction, Art. 43(1)(d)). For Annex III points 2 to 8 Art. 43(2) prescribes Annex VI, "which does not provide for the involvement of a notified body": a notified body cannot be chosen there. The market surveillance authority acts as the notified body only where the Annex VII procedure applies to a system put into service by law enforcement, immigration or asylum authorities or by Union institutions (last subparagraph of Art. 43(1)); law enforcement and migration systems (Annex III points 6 and 7) otherwise follow Annex VI and stay supported. `ConformityProcedureInput` therefore carries the intended user authority (none, law enforcement, immigration or asylum authority, Union institution), and the package returns `procedure_unsupported` only when Annex VII applies to such a system.
- **`DeclarationOfConformity` carries all eight points of Annex V**, not seven fields (choice 7).
- **Legal reading not verifiable here.** The Regulation text was read as adopted (Reg. (EU) 2024/1689); this session could not reach the consolidated text, so whether Reg. (EU) 2026/1744 amended Art. 43, Art. 44 or Annex V is unverified. The worker re-reads the consolidated text before writing the mapping and the catalog (Phase 3 key rules).
- **Checklist items name the requirement, not free text.** The issue's `ConformityCheckItem.Requirement` string becomes a `ConformityRequirement` value plus an article reference, so an evidence source can answer for it (choice 2).
- **`Expired` is derived** from the certificate validity of an Annex VII assessment (Art. 44(2)), never set by hand (choice 6).
- **Dates.** Annex III high-risk obligations apply from 2 Dec 2027 and Annex I from 2 Aug 2028 (Reg. (EU) 2026/1744, SPEC-002 section 3.2). The package carries no date logic of its own; XML docs and the feature page state the dates. Annex I systems follow the conformity procedure of their sector legislation (Art. 43(3)) and are not supported (choice 4).

### Scope per pull request (one worker issue = one PR, `AGENTS.md` section 11)

About 55 files and 4,700 lines, so ten sequential pull requests; counts include tests, `PublicAPI`, manifests and test-project references.

| PR | Phases | Content | Files | Lines (est.) |
|---|---|---|---|---|
| 1 | 1 | Core: `IConformityEvidenceSource`, `ConformityRequirement`, `ConformityEvidenceFinding`, its status enum, `PublicAPI`, core manifest rows, unit and guard tests | 9 | ~500 |
| 2 | 2 | Package skeleton (csproj, 2 `PublicAPI`, `Encina.slnx`, manifest), 2 enums, 3 records (assessment, evidence, check item), errors, unit tests (2 files), `Encina.UnitTests.csproj` reference (14 by name: 5 skeleton, 2 enums, 3 records, errors, 2 tests, csproj reference) | 14 | ~800 |
| 3 | 3 | `IntendedUserAuthority` enum, `ConformityProcedureInput`, `ConformityResult`, `ConformityChecklist` records, Annex III mapping and procedure selection (internal), checklist catalog, `IConformityChecklistProvider` and its implementation, unit tests (2), `PublicAPI`, manifest (12 by name) | 12 | ~1,050 |
| 4 | 4 | Events, `ConformityAssessmentAggregate`, unit and guard tests, `PublicAPI`, manifest, `Encina.GuardTests.csproj` reference | 8 | ~1,100 |
| 5 | 5 | Read model, projection, DTO mapping, unit tests, `PublicAPI`, manifest | 6 | ~600 |
| 6 | 6 | `IConformityAssessmentEngine`, `DefaultConformityAssessmentEngine` (evaluation, substantial-modification derivation), options and validator, unit and guard tests, `PublicAPI`, manifest | 11 | ~1,300 |
| 7 | 7 | `IDeclarationOfConformityGenerator`, declaration record, generator with attestation (choice 8), unit and guard tests, `PublicAPI`, project reference, manifest | 9 | ~900 |
| 8 | 8, 9 | Registration, health check, diagnostics, log messages, DI test, health test, architecture map, registry claims row, `PublicAPI`, manifest (12 files plus the registry doc; 2 more when it also registers the block range) | 13 | ~1,000 |
| 9 | 10 | Marten integration suite, contract class, property tests, two justification files, test-project references, manifest targets | 11 | ~1,200 |
| 10 | 11 | Documentation (`docs-writer`), changelog fragment | 5 | ~500 |

**Affected packages**: `Encina.Compliance.AIAct.ConformityAssessment` (new), `Encina.Compliance.AIAct` (PR-1 only: one interface, one enum, one record, one status enum).

**Provider category**: event sourcing (Marten on PostgreSQL), ADR-019 and ADR-027. The 10-provider database rule does not apply; no caching, transport, lock or validation matrix applies.

**Family coordination (AI Act modules #836, #837, #839, #844, #1965).** The ownership table and the order are in the plan of #836 and apply here: #847 first; #836 owns `AIActTenantScope`; **this plan owns `IConformityEvidenceSource` and its types (core, PR-1)**, which #836, #837 and #839 implement in their evidence-adapter pull requests after PR-1 merges; the requirement types of those plans are not redefined here; #764 and #1965 own the Marten resilience. The order for this plan: PR-1 right after #847 starts (it needs nothing), then the adapters of the other three, then PR-2 to PR-10. EventIds: this plan takes 53092-53103 of the new block `ComplianceAIActExtended` (53050-53149), assigned by the orchestrator (Research).

---

## Design Choices

<details>
<summary><strong>1. Package placement</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — New package `Encina.Compliance.AIAct.ConformityAssessment`** | Matches the issue title, `new-package` label and EPIC #881; opt-in; the requirement modules need no reference to this package | One more package |
| **B — Folder in the core** | One assembly | The core grows by ~35 files for an opt-in feature; no pipeline hook needs it |

### Chosen Option: **A — New package**

### Rationale

The package has no pipeline behavior, so nothing forces it into the core. Where the evidence port lives is choice 2, a separate decision; this choice settles only the package placement.

**Class:** Settled
**Settled by:** issue #844 (title, `new-package` label); EPIC #881; `AGENTS.md` section 1 (pay-for-what-you-use)

</details>

<details>
<summary><strong>2. How evidence reaches a checklist item</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — One port `IConformityEvidenceSource.GetEvidenceAsync(string systemId, ConformityRequirement requirement, ct)` in the core, answering `Met`, `NotMet` or `NotApplicable` with an evidence reference and a short summary (no personal data); each requirement module implements it for its Article (`TryAddEnumerable`); a checklist item with no source is satisfied by manual evidence** | Modules prove their own requirement; no dependency from a module to this package; manual evidence still works | A new public abstraction in the core |
| **B — This package references each requirement module and reads its registry** | No port | Four hard package references; blocked until four open issues land; a module without a package (Art. 15, Art. 17) has no reader anyway |
| **C — Manual evidence only** | Ships immediately | The provider re-types what a module already knows; evidence can contradict the register |

### Chosen Option: **A — A core port** (recommended, pending the maintainer)

### Rationale

A wins when two or more requirement modules are installed; B wins if the modules are always installed together and the maintainer prefers no new core type; C is the fallback inside A. The port is separate from the Annex IV evidence port of #840: that one returns documentation content for a section, this one returns a verdict for a requirement.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Persistence: Marten event sourcing, no in-memory store</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — `ConformityAssessmentAggregate` on Marten; unit tests mock `IAggregateRepository`, integration tests run on PostgreSQL** | Durable evidence of the assessment and of the declaration; same shape as the other compliance modules | Requires PostgreSQL |
| **B — In-memory default replaced by a Marten store (issue text)** | Runs without a database | A volatile assessment can be mistaken for evidence |

### Chosen Option: **A — Marten, no in-memory store**

### Rationale

`AGENTS.md` section 3 rules B out, and the issue's persistence note of March 2026 names the aggregate lifecycle.

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (event-sourced compliance modules have no InMemory stores); ADR-019; ADR-027; the issue's persistence note

</details>

<details>
<summary><strong>4. Which procedure applies</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — Derive from the category as Art. 43 says: Annex III points 2 to 8 use Annex VI and nothing else (Art. 43(2); a request for Annex VII there is `aiact.conformity_invalid_input`); point 1 (biometrics) uses Annex VI or Annex VII at the provider's choice when the provider declares that harmonised standards (Art. 40) or common specifications (Art. 41) were applied in full, and Annex VII otherwise, including for any part of a standard published with a restriction (Art. 43(1)(d)); Annex I systems, the case where Annex VII applies to a system whose intended user is a law enforcement, immigration or asylum authority or a Union institution (the market surveillance authority then acts as notified body, last subparagraph of Art. 43(1); the same systems under Annex VI stay supported) and categories outside Annex III return `aiact.conformity_procedure_unsupported`; the declaration is an input of `StartAssessmentAsync`** | Follows the text of Art. 43(1)-(3); no stricter than the law | The provider must state whether standards were applied and in full |
| **B — The issue's rule: biometric categories always use a notified body, all others internal control** | Simple; stricter for point 1 | Not what Art. 43(1) says when standards were applied; it ignores the cases of Art. 43(1)(d) and of the market surveillance authority |

### Chosen Option: **A — The procedure the Article gives** (recommended, pending the maintainer)

### Rationale

A wins when harmonised standards exist and the provider applied them; B wins while none is cited in the Official Journal, as a conservative default (it is what A yields for point 1 without the declaration). The mapping of `AISystemCategory` to Annex III is one table: `BiometricIdentification`, `EmotionRecognition` and `RealTimeBiometricPublic` to point 1; `CriticalInfrastructure` 2; `EducationVocationalTraining` 3; `EmploymentWorkersManagement` 4; `EssentialServices` 5; `LawEnforcement` 6; `MigrationAsylumBorderControl` 7; `JusticeAdministration` 8; `SocialScoring` and a `Prohibited` level can never pass (Art. 5); `GeneralPurposeAI` is Chapter V (#843), not Art. 43. The table is checked against the consolidated text when the worker is briefed.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. How an assessment is evaluated</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — An item is satisfied when its sources report `Met` (and none reports `NotMet`) or, with no source, when a person recorded manual evidence; manual evidence never overrides a `NotMet` from a source; an item whose source returns a `Left` makes `EvaluateAsync` return that `Left`; the assessment passes only when every mandatory item is satisfied** | Fail closed; a missing or failing proof cannot pass; the register and the evidence cannot disagree silently | A temporary source outage blocks an evaluation (it can be repeated) |
| **B — Any evidence counts; a source `Left` is skipped** | Never blocks | A failed read becomes a pass |

### Chosen Option: **A — Pass only on evidence, fail closed**

### Rationale

A conformity gate that passes on an unreadable source is a gate that fails open.

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (compliance gates fail closed); SPEC-002 DEC-006; Regulation (EU) 2024/1689 Annex VI points 1-3

</details>

<details>
<summary><strong>6. Re-assessment after a substantial modification (Art. 43(4)) and expiry</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — Derived on read: an assessment is `NeedsReassessment` when the system was reclassified after the assessment passed (the registry's last reclassification time is later than `PassedAtUtc`) or when a person declared a substantial modification (`SubstantialModificationDeclared` event with a description); `Expired` is derived from `CertificateValidUntilUtc` of an Annex VII assessment; no handler, no background work** | Deterministic; nothing to fail silently; the person decides what is "substantial" (Art. 3(23)) | A change that does not reclassify is found only when declared |
| **B — A handler of `AISystemReclassified` appends the event automatically** | Reacts at once | A handler failure is far from its cause and easy to swallow; reclassification is not the only substantial modification |
| **C — Manual only** | Simplest | Nothing links the registry to the assessment |

### Chosen Option: **A — Derived plus explicit declaration** (recommended, pending the maintainer)

### Rationale

A wins because the judgment of "substantial" belongs to a person and the registry signal is enough to flag the common case; B wins when the maintainer wants the status written into the stream as it happens. A derived `NeedsReassessment` or `Expired` makes the CE-marking eligibility false (choice 9).

**Class:** Dilemma

</details>

<details>
<summary><strong>7. Content of the declaration of conformity</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — A structured `DeclarationOfConformity` with all eight points of Annex V (point numbers as adopted, re-read against the consolidated text when briefed): (1) AI system name, type and an unambiguous reference for identification and traceability; (2) name and address of the provider or authorised representative; (3) the statement that the declaration is issued under the sole responsibility of the provider; (4) the statement that the system conforms to the Regulation and, where applicable, to any other Union law that provides for an EU declaration; (5) where personal data are processed, the statement of compliance with Regulation (EU) 2016/679, Regulation (EU) 2018/1725 and Directive (EU) 2016/680; (6) references to the harmonised standards or common specifications used; (7) where applicable, the name and identification number of the notified body, the description of the conformity assessment procedure performed and the certificate; (8) place and date of issue, name and function of the signatory, for or on behalf of whom the person signed, and the signature. The generator refuses to issue when a mandatory point is missing (`aiact.conformity_invalid_input`); a reference number defaults to the declaration's GUID unless the provider supplies one; the issued declaration is immutable (there is one declaration per assessment, so a change to a declaration needs a new assessment, which gets its own declaration id; the aggregate refuses a second declaration with `aiact.conformity_declaration_already_issued`)** | Complete and checkable; Art. 47(1) keeps it for ten years, which an immutable stream satisfies | More inputs than the issue's seven fields |
| **B — The issue's seven fields** | Smaller | Not a declaration under Annex V; could be mistaken for one |

### Chosen Option: **A — Annex V content**

### Rationale

Art. 47 and Annex V define what the declaration says; no sequence store is needed because the Regulation prescribes no numbering scheme.

**Class:** Settled
**Settled by:** Regulation (EU) 2024/1689 Art. 47 and Annex V; the issue's acceptance criterion "`IDeclarationOfConformityGenerator` for Art. 47 compliance"

</details>

<details>
<summary><strong>8. Attestation of the declaration (#803)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — When an `IAuditAttestationProvider` is registered, the generator attests first and stores the receipt id in `DeclarationIssued`. The declaration (stream) id is a name-based UUID of the assessment id, so there is one declaration per assessment; the attestation record id is a name-based UUID of the assessment id and the SHA-256 of the canonical declaration content (record type `aiact.declaration_of_conformity`). The providers return the stored receipt for a known `RecordId` whatever the content, so a retry with identical content correctly reuses its receipt, and a retry with corrected content has a new record id and never receives the old receipt. A failed attestation issues nothing and returns the provider's `Left` (fail closed, the application chose tamper evidence). An attestation whose later save failed and was never retried stays behind: it proves that a content existed at a time, not that a declaration was issued, which the documentation states; the PR-7 tests add "attested, save failed, retried with the same content" and "retried with corrected content"** | The declaration carries its proof; no stale receipt; no unattested declaration where attestation is configured | A provider outage blocks issuance; an unissued content can have an orphan attestation |
| **B — Issue first, attest after, report a failure to the caller (as in #839 choice 10)** | Issuance never blocked | A declaration can exist without the proof the application asked for |

### Chosen Option: **A — Attest before issuing** (recommended, pending the maintainer)

### Rationale

A wins because a declaration is a legal act and its proof is part of it; B wins for a provider whose attestation backend is unreliable and who accepts re-attesting later.

**Class:** Dilemma

</details>

<details>
<summary><strong>9. CE-marking eligibility</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — `CEMarkingEligible` is derived: assessment `Passed`, not `NeedsReassessment` or `Expired`, and a declaration issued for that assessment; never a settable flag; the package never applies the mark** | Cannot be true without the Art. 43 and Art. 47 steps; reproducible | The registration under Art. 49 is not part of the derivation |
| **B — A stored boolean set by the provider** | Simple | A flag nobody can verify |

### Chosen Option: **A — Derived**

### Rationale

Art. 48 lets the provider affix the CE marking to a system after the conformity assessment and the declaration; eligibility is a consequence of recorded facts.

**Class:** Settled
**Settled by:** Regulation (EU) 2024/1689 Art. 43, Art. 47 and Art. 48

</details>

<details>
<summary><strong>10. Tenant scope</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — Stamp `TenantId` and `ModuleId` on every event and read model; scope reads and writes by the ambient tenant through `AIActTenantScope` of #836; fail closed with the existing code `aiact.tenant_context_required` (#847) and the existing option `AIActOptions.RequireTenantContext` (#845), no second code or option here, in a multi-tenant application with no tenant; the evidence port is called with the system id of the same tenant scope; the health probe uses a cross-tenant count that returns one number and no row** | No cross-tenant read; an assessment of one tenant cannot be fed by evidence of another; no duplicate vocabulary | Waits for #836 PR-4 |
| **B — An internal copy of the logic** | Independent | A fourth copy of the same 30 lines |
| **C — No tenant scope** | Smallest | A multi-tenant host shares one assessment register |

### Chosen Option: **A — Stamp, scope and fail closed** (recommended, pending the maintainer)

### Rationale

The same question as #836 choice 9, answered once for the family. Assessment ids are random GUIDs and nothing is keyed by tenant, so no tenant-qualified id exists and the reserved `default` segment does not apply; another tenant's assessment id reads as not found.

**Class:** Dilemma

</details>

<details>
<summary><strong>11. Who submits manual evidence</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — The submitter is the authenticated caller (`RequestContext.UserId`, `src/Encina/Identity/RequestContextIdentityExtensions.cs:25`), recorded as an opaque `SubmittedBy` on `ConformityEvidenceSubmitted`; no identity is `Unauthenticated` (`aiact.conformity_unauthenticated`, R6)** | Evidence has an accountable person; cannot be filed in another's name | A scheduled job without a user needs a service identity |
| **B — The submitter is a parameter the application sets** | Works for jobs | Unverifiable; evidence of conformity with no accountable person |

### Chosen Option: **A — The authenticated caller** (recommended, pending the maintainer)

### Rationale

A wins for human-submitted evidence (the common case under Annex VI point 2, where a person examines the documentation); B wins for automated evidence, which is the evidence-source port's job, not the manual path.

**Class:** Dilemma

</details>

---

## Implementation Phases

Ten pull requests (table in the Summary). Phase 11 is documentation.

### Phase 1: The evidence port in the core (PR-1)

<details>
<summary>Tasks</summary>

1. `Encina.Compliance.AIAct/Model/ConformityRequirement.cs` (enum: `RiskManagement` Art. 9, `DataGovernance` Art. 10, `TechnicalDocumentation` Art. 11, `RecordKeeping` Art. 12, `Transparency` Art. 13, `HumanOversight` Art. 14, `AccuracyRobustnessCybersecurity` Art. 15, `QualityManagementSystem` Art. 17, `PostMarketMonitoring` Art. 72), `Model/ConformityEvidenceStatus.cs` (`Met`, `NotMet`, `NotApplicable`), `Model/ConformityEvidenceFinding.cs` (status, evidence reference, short summary, `ObservedAtUtc`).
2. `Abstractions/IConformityEvidenceSource.cs`: `ValueTask<Either<EncinaError, ConformityEvidenceFinding>> GetEvidenceAsync(string systemId, ConformityRequirement requirement, CancellationToken cancellationToken = default)` and `ConformityRequirement Requirement { get; }` (the requirement this source answers).
3. Tests (a fake source, record behavior, guard tests for the finding constructor), `PublicAPI.Unshipped.txt`, core manifest rows (mechanical-fixer).

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina issue #844, plan docs/plans/aiact-conformity-assessment-implementation-plan-844.md, Phase 1 (choice 2). The port lives in the core so the requirement modules never reference the conformity package.
TASK: Add the two enums, the finding record and IConformityEvidenceSource with unit and guard tests.
KEY RULES: the summary field must not hold personal data (stated in the XML docs); XML docs cite the Article of each requirement; PublicAPI.Unshipped.txt for every public symbol; Edit/Write only; this phase needs nothing from #847.
REFERENCE FILES: src/Encina.Compliance.AIAct/Abstractions/IAIActClassifier.cs, src/Encina.Compliance.AIAct/Model/DataQualityReport.cs
```

</details>

### Phase 2: Package skeleton, vocabulary and errors (PR-2)

<details>
<summary>Tasks</summary>

1. `src/Encina.Compliance.AIAct.ConformityAssessment/Encina.Compliance.AIAct.ConformityAssessment.csproj` (new; references `Encina`, `Encina.DomainModeling`, `Encina.Marten`, `Encina.Compliance.AIAct`), two `PublicAPI` files, `Encina.slnx` entry, manifest generated with `.github/scripts/generate-coverage-manifest.cs`, `Encina.UnitTests.csproj` reference.
2. `Model/ConformityAssessmentType.cs` (`InternalControl`, `ThirdPartyNotifiedBody`), `Model/ConformityStatus.cs` (the issue's seven plus `Superseded`), `Model/ConformityAssessment.cs`, `Model/ConformityEvidence.cs`, `Model/ConformityCheckItem.cs`; `ConformityProcedureInput` (harmonised standards applied in full, references, the Annex VII choice allowed only for point 1), `ConformityResult` (`Passed`, `Failed`, the failed item list) and `ConformityChecklist` (the return type of `IConformityChecklistProvider` in the issue) move to PR-3.
3. `ConformityAssessmentErrors.cs`: codes with ADR-062 categories: `aiact.conformity_not_found` (`NotFound`), `aiact.conformity_invalid_transition` (`Conflict`), `aiact.conformity_invalid_input` (`Validation`), `aiact.conformity_not_applicable` (`FailedPrecondition`, HTTP 409 per #3420 D4), `aiact.conformity_procedure_unsupported` (`FailedPrecondition`), `aiact.conformity_not_passed` (`FailedPrecondition`), `aiact.conformity_reassessment_required` (`FailedPrecondition`), `aiact.conformity_declaration_already_issued` (`AlreadyExists`, R2), `aiact.conformity_unauthenticated` (`Unauthenticated`, R6); the missing-tenant case reuses `aiact.tenant_context_required` of #847; an unknown system reuses `AIActErrors.SystemNotRegisteredCode`; every store or evidence-source `Left` is returned unchanged (`marten.*` is `Internal`, R4).
4. Unit tests: errors (code, category, no message leak) and records.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Encina issue #844, plan docs/plans/aiact-conformity-assessment-implementation-plan-844.md, Phase 2. New package modelled on src/Encina.Compliance.Consent.
TASK: Create the skeleton, the enums, the records, the errors class and their unit tests.
KEY RULES: every error carries an ADR-062 category (EncinaErrors.Create with category:); no exception message in an error or a log; ids are Guid with an optional ExternalReference; XML docs cite Art. 43, 47, 48 and the annex; PublicAPI.Unshipped.txt; manifest generated then per-file targets through mechanical-fixer.
REFERENCE FILES: src/Encina.Compliance.Consent/Encina.Compliance.Consent.csproj, src/Encina.Compliance.Consent/ConsentErrors.cs, .github/scripts/generate-coverage-manifest.cs
```

</details>

### Phase 3: Procedure selection and the checklist (PR-3)

<details>
<summary>Tasks</summary>

1. `Procedure/AnnexIIIMapping.cs` (internal static): the category to Annex III point table of choice 4 and `ConformityAssessmentType`/`aiact.conformity_procedure_unsupported` selection from the category, the risk level and `ConformityProcedureInput`.
2. `Checklist/ChecklistCatalog.cs` (internal static): the closed list of items per procedure: Annex VI point 2 quality management system (Art. 17), point 3 technical documentation examined (Annex IV, Art. 11) and the requirements of Section 2 of Chapter III (Arts. 9-15), point 4 design, development and post-market monitoring consistent with the documentation (Art. 72) (point numbers as adopted, re-read when briefed); Annex VII adds the notified body certificate item; each with `ConformityRequirement`, article reference and `IsMandatory`.
3. `Abstractions/IConformityChecklistProvider.cs` and `Checklist/DefaultConformityChecklistProvider.cs`: `GetChecklistAsync(AIRiskLevel, AISystemCategory, ConformityProcedureInput, ct)`; a level other than `HighRisk` returns `aiact.conformity_not_applicable`.
4. `Model/IntendedUserAuthority.cs` (`None`, `LawEnforcement`, `ImmigrationOrAsylum`, `UnionInstitution`), a field of `ConformityProcedureInput` (choice 4): the selection returns `procedure_unsupported` only when Annex VII applies to a system whose authority is not `None`.
5. Tests: a table over every category and level, the two Annex VII cases of point 1, the unsupported cases, and the authority cases (a law enforcement or migration system under Annex VI is supported; the same under Annex VII is `procedure_unsupported`); `PublicAPI`, manifest rows (including the enum's).

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: Encina issue #844, plan docs/plans/aiact-conformity-assessment-implementation-plan-844.md, Phase 3 (choice 4).
TASK: Implement the Annex III mapping, the checklist catalog and the checklist provider with table-driven tests.
KEY RULES: the catalog is data in code, closed and reviewed; an unsupported or prohibited case is a Left, never an empty checklist; re-read the Annex III and Annex VI text against the consolidated Regulation before writing the table and cite the paragraph in the XML docs; CRAP <= 10.
REFERENCE FILES: src/Encina.Compliance.AIAct/Model/AISystemCategory.cs, src/Encina.Compliance.AIAct/Model/AIRiskLevel.cs, src/Encina.Compliance.AIAct/DefaultAIActClassifier.cs
```

</details>

### Phase 4: Events and the assessment aggregate (PR-4)

<details>
<summary>Tasks</summary>

1. `Events/ConformityAssessmentEvents.cs` (sealed records, `INotification`, `AtUtc` timestamps, `TenantId` and `ModuleId` on the first): `ConformityAssessmentStarted` (system id, type, procedure input, checklist snapshot), `ConformityEvidenceSubmitted`, `ConformityNotifiedBodyCertificateRecorded` (name, number, reference, valid until), `ConformityAssessmentSubmittedForReview`, `ConformityAssessmentEvaluated` (result, failed items), `SubstantialModificationDeclared`, `DeclarationIssued` (declaration content, receipt id), `ConformityAssessmentSuperseded`.
2. `Aggregates/ConformityAssessmentAggregate.cs` (`AggregateBase`): `Start` factory and one command per event; `Evaluate` records the outcome computed by the engine (the aggregate does not read sources); `IssueDeclaration` only from `Passed` and only while no declaration exists: the assessment stays `Passed` after issuing, so the aggregate refuses a second one with `aiact.conformity_declaration_already_issued` (`AlreadyExists`), decided before `RaiseEvent`, and a test asserts the `Left` and that no event is raised; per ADR-053 (accepted 2026-10-22) every command returns `Either<EncinaError, Unit>` and a static factory `Either<EncinaError, ConformityAssessmentAggregate>`; an invalid transition is a `Left` with `aiact.conformity_invalid_transition`, decided before `RaiseEvent`, and no exception is thrown on the rule path; the engine composes the results with `Bind` and `Match` and has no `catch (InvalidOperationException)`.
3. Unit and guard tests; `PublicAPI`, manifest rows, `Encina.GuardTests.csproj` reference.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: Encina issue #844, plan docs/plans/aiact-conformity-assessment-implementation-plan-844.md, Phase 4 (choices 5, 6, 7).
TASK: Write the events and ConformityAssessmentAggregate with its transition table and tests.
KEY RULES: no DateTime.UtcNow (timestamps are parameters); ADR-053: commands return Either<EncinaError, Unit>, the rule code is decided before RaiseEvent, no exception on the rule path; one test per transition row; Apply as one switch (crap-exempt comment allowed); guards with ArgumentException.ThrowIfNullOrWhiteSpace; a declaration is immutable once issued; CRAP <= 10.
REFERENCE FILES: src/Encina.Compliance.Consent/Aggregates/ConsentAggregate.cs, src/Encina.Compliance.DPIA/Aggregates/DPIAAggregate.cs, src/Encina.DomainModeling/AggregateBase.cs
```

</details>

### Phase 5: Read model and projection (PR-5)

<details>
<summary>Tasks</summary>

1. `ReadModels/ConformityAssessmentReadModel.cs` (`IReadModel`: system id, type, status as stored, checklist and evidence, certificate validity, declaration summary, `PassedAtUtc`, tenant, module, `LastModifiedAtUtc`) with `ToAssessment(DateTimeOffset now, DateTimeOffset? lastReclassifiedAtUtc)` computing the derived `Expired` and `NeedsReassessment` (choice 6) and `CEMarkingEligible` (choice 9).
2. `ReadModels/ConformityAssessmentProjection.cs` (creator and handlers; dependencies by constructor or `IDocumentOperations`, never `IServiceProvider`).
3. Unit tests: replay equals state; derivation table over reclassification, declaration, expiry; `PublicAPI`, manifest rows.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: Encina issue #844, plan docs/plans/aiact-conformity-assessment-implementation-plan-844.md, Phase 5 (choices 6 and 9).
TASK: Create the read model, the inline projection and the derivation with unit tests.
KEY RULES: derived values take the clock as a parameter (no DateTime.UtcNow); projections never take IServiceProvider; the read model carries TenantId; no personal data beyond the signatory name and function the declaration requires (stated in the XML docs).
REFERENCE FILES: src/Encina.Compliance.Consent/ReadModels/ConsentProjection.cs, src/Encina.Compliance.DPIA/ReadModels/DPIAProjection.cs
```

</details>

### Phase 6: The engine (PR-6)

<details>
<summary>Tasks</summary>

1. `Abstractions/IConformityAssessmentEngine.cs`: `StartAssessmentAsync(string systemId, ConformityProcedureInput, ct)` returning the assessment, `SubmitEvidenceAsync(Guid assessmentId, ConformityEvidence, ct)`, `RecordNotifiedBodyCertificateAsync`, `SubmitForReviewAsync`, `EvaluateAsync(Guid, ct)`, `DeclareSubstantialModificationAsync(Guid, string description, ct)`, `GetAssessmentAsync(Guid, ct)` (derived fields), `GetAssessmentsBySystemAsync`.
2. `Services/DefaultConformityAssessmentEngine.cs` (over `IAggregateRepository<ConformityAssessmentAggregate>`, `IReadModelRepository<ConformityAssessmentReadModel>`, `IAISystemService`, `IEnumerable<IConformityEvidenceSource>`, `IConformityChecklistProvider`, `AIActTenantScope`, `TimeProvider`, `ILogger`): the evaluation of choice 5, the registry reclassification time for the derivation, a store failure returned unchanged, cancellation rethrown, duplicate evidence for the same item and reference is idempotent.
3. `ConformityAssessmentOptions.cs` (page size; the tenant option is `AIActOptions.RequireTenantContext` of #845) and `ConformityAssessmentOptionsValidator.cs`; manual evidence records `SubmittedBy` from the authenticated caller (choice 11).
4. Unit and guard tests; `PublicAPI`, manifest rows.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT: Encina issue #844, plan docs/plans/aiact-conformity-assessment-implementation-plan-844.md, Phase 6 (choices 5, 6, 10). #847 and #836 PR-4 are merged; if missing, stop and report.
TASK: Implement the engine, its interface, the options and validator with tests.
KEY RULES: fail closed (a failed source read, a missing system, a missing tenant never passes); manual evidence never overrides a source NotMet; no scoped service in a singleton; public constructors take public types and guard arguments; IOptions<T>; time through TimeProvider; no EncinaError.Message in logs; unit tests mock the Marten abstractions and use hand-written fake sources.
REFERENCE FILES: src/Encina.Compliance.Consent/Services/DefaultConsentService.cs, src/Encina.Compliance.AIAct/DefaultAIActComplianceValidator.cs
```

</details>

### Phase 7: The declaration generator and attestation (PR-7; gated on the consolidated-text re-read of Annex V, see Prerequisites)

<details>
<summary>Tasks</summary>

1. `Model/DeclarationOfConformity.cs` (Annex V content, choice 7) and `Abstractions/IDeclarationOfConformityGenerator.cs` (`GenerateAsync(Guid assessmentId, DeclarationInput, ct)`; the issue's `(systemId, result)` signature becomes the assessment id because the declaration belongs to one passed assessment).
2. `Services/DefaultDeclarationOfConformityGenerator.cs`: requires `Passed`, not `NeedsReassessment` or `Expired` (`aiact.conformity_not_passed`, `aiact.conformity_reassessment_required`); validates the Annex V parts; checks first whether a declaration already exists for the assessment and, if so, refuses with `aiact.conformity_declaration_already_issued` before any attestation call, so a repeat never creates a second attested record (a test asserts the provider fake is not called); only then attests when `IAuditAttestationProvider` is registered (choice 8) with the project reference added in this PR.
3. Unit and guard tests (Annex V part table, attestation success, failure and repeat); `PublicAPI`, manifest rows.

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT: Encina issue #844, plan docs/plans/aiact-conformity-assessment-implementation-plan-844.md, Phase 7 (choices 7, 8, 9).
TASK: Implement the declaration record, the generator and the attestation step with tests.
KEY RULES: attest before issuing and store the receipt id in the event; a failed attestation issues nothing and returns the provider's Left; the AuditRecord holds the declaration content and no more; the declaration is immutable; CEMarkingEligible is derived, never settable.
REFERENCE FILES: src/Encina.Compliance.Attestation/Abstractions/IAuditAttestationProvider.cs, src/Encina.Compliance.Attestation/Model/AuditRecord.cs
```

</details>

### Phase 8: Configuration, DI, health check and cross-cutting integration (PR-8)

<details>
<summary>Tasks</summary>

1. `ServiceCollectionExtensions.cs` (`AddEncinaAIActConformityAssessment(this IServiceCollection, Action<ConformityAssessmentOptions>? configure = null)`): options, validator, engine, checklist provider, generator, `AddAggregateRepository<ConformityAssessmentAggregate>()`, `AddProjection<,>()`, `TimeProvider` and `AIActTenantScope` (`TryAdd`); the evidence sources are discovered as `IEnumerable<IConformityEvidenceSource>` and none is required; the DI test builds with `ValidateOnBuild` and `ValidateScopes`, with and without sources, in both registration orders.
2. `Health/ConformityAssessmentHealthCheck.cs`: Marten reachable; `Degraded` when an assessment that is not `Superseded` has a past certificate or a stored substantial-modification declaration (a superseded assessment keeps its declaration event, so it is excluded and the check recovers after remediation; a health test covers it; the probe cannot know which systems are registered). The probe has no ambient tenant, so it uses a cross-tenant count path of the read model (one number, no row; the only unscoped read, documented and tested), not the tenant-scoped engine. That count can see only what the read model stores or can compare with the clock: assessments whose `CertificateValidUntilUtc` is past and assessments with a stored `SubstantialModificationDeclared`. A `NeedsReassessment` derived from the registry's reclassification time needs the system service per tenant and is not in the probe; this limit is documented, and the tenant-scoped engine reports it.
3. Cross-cutting: tenant gate (choice 10), evidence adapters live in the modules (see Prerequisites).

</details>

<details>
<summary>Prompt for AI Agents — Phase 8</summary>

```text
CONTEXT: Encina issue #844, plan docs/plans/aiact-conformity-assessment-implementation-plan-844.md, Phase 8. Registration completeness is a binding rule (AGENTS.md section 3).
TASK: Write AddEncinaAIActConformityAssessment, the health check and the DI and health tests.
KEY RULES: one call registers everything it resolves; IOptions<T>; no factory for open generics; the DI test uses ValidateOnBuild and ValidateScopes; the Marten store is the application's (`AddEncinaMarten`), not registered here.
REFERENCE FILES: src/Encina.Compliance.Consent/ServiceCollectionExtensions.cs, src/Encina.Compliance.Consent/ConsentMartenExtensions.cs, src/Encina.Compliance.AIAct/Health/AIActHealthCheck.cs
```

</details>

### Phase 9: Observability (PR-8)

<details>
<summary>Tasks</summary>

1. `Diagnostics/ConformityAssessmentDiagnostics.cs`: `ActivitySource` and `Meter` named `Encina.Compliance.AIAct.ConformityAssessment`; counters `aiact.conformity.started`, `aiact.conformity.evaluations` (by result), `aiact.conformity.declarations`; tenant tag only with multi-tenancy (ADR-054 D4); no system name, evidence reference or message in a tag.
2. `Diagnostics/ConformityAssessmentLogMessages.cs` (`[LoggerMessage]`): 12 events packed without gaps: assessment started, evidence submitted, certificate recorded, submitted for review, evaluated passed, evaluated failed, substantial modification declared, declaration issued, declaration refused, attestation failed, tenant required, store failure. EventIds: 53092-53103 of `ComplianceAIActExtended` (53050-53149); the claims row in `docs/engineering/eventid-block-registry.md` and the architecture-test map row.

</details>

<details>
<summary>Prompt for AI Agents — Phase 9</summary>

```text
CONTEXT: Encina issue #844, plan docs/plans/aiact-conformity-assessment-implementation-plan-844.md, Phase 9. The ids are 53092-53103 of ComplianceAIActExtended; never use another id.
TASK: Add the diagnostics, the log messages and the architecture-test map entry.
KEY RULES: ADR-021 (registered range, packed ids, XML line naming the range); ADR-054; error code or exception type only, exceptions through ForLogging(); run the EventId architecture tests.
REFERENCE FILES: src/Encina.Compliance.AIAct/Diagnostics/AIActDiagnostics.cs, tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs
```

</details>

### Phase 10: Testing (PR-9)

<details>
<summary>Tasks</summary>

1. Integration (`tests/Encina.IntegrationTests/Compliance/AIAct/ConformityAssessment/`, `[Collection(MartenCollection.Name)]`): the internal-control path with fake sources and manual evidence to `Passed`, a failing source blocks it, a notified-body path with a certificate, expiry with a fake clock, a reclassification makes it `NeedsReassessment`, the declaration is issued once, two tenants isolated, a missing tenant denied, replay equals the projection.
2. Contract (`tests/Encina.ContractTests/Compliance/AIAct/ConformityAssessment/`): the engine distinguishes not found from a store failure and a source `Left` from `NotMet`; the generator never issues without a pass; the aggregate honours the `AggregateBase` contract; the checklist provider is total over every category and level.
3. Property (`tests/Encina.PropertyTests/Compliance/AIAct/ConformityAssessment/`): the evaluation is monotonic in evidence (adding `Met` evidence never turns a pass into a fail, adding `NotMet` never turns a fail into a pass), and the procedure selection is total.
4. Two justification `.md` files (load and benchmark: provider-rate operation, no hot path); test-project references and manifest targets.

</details>

<details>
<summary>Prompt for AI Agents — Phase 10</summary>

```text
CONTEXT: Encina issue #844, plan docs/plans/aiact-conformity-assessment-implementation-plan-844.md, Phase 10.
TASK: Write the integration, contract and property tests and the justification files.
KEY RULES: collection fixtures only; tests execute real package code; FakeTimeProvider, never Thread.Sleep; Shouldly through Encina.Testing.Shouldly; assert codes and categories, never messages; sources are hand-written fakes.
REFERENCE FILES: tests/Encina.IntegrationTests/Infrastructure/Marten/Fixtures/MartenFixture.cs, tests/Encina.IntegrationTests/Compliance/Consent/, tests/Encina.ContractTests/Compliance/
```

</details>

### Phase 11: Documentation and finalization (PR-10)

<details>
<summary>Tasks</summary>

1. XML docs with examples; `docs-writer`: package `README.md`, `docs/features/aiact-conformity-assessment.md` (the procedures, the evidence port, the declaration and the dates), `docs/INVENTORY.md` rows (the family ADR number is assigned when its pull request opens, owned by the #838 plan).
2. `changelog.d/844-aiact-conformity-assessment.added.md` through `mechanical-fixer`.
3. Verification: `dotnet build --configuration Release` with zero warnings, the five test flags, per-flag measurement, `coverage-report.cs --check-justifications`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 11</summary>

```text
CONTEXT: Encina issue #844, plan docs/plans/aiact-conformity-assessment-implementation-plan-844.md, Phase 11.
TASK: XML docs, hand pages to docs-writer and the fragment to mechanical-fixer, run the verification commands.
KEY RULES: documentation never types coverage figures by hand (covref markers); no client application is named; English only; state that the package supports the provider's process and certifies nothing, and state the Annex III and Annex I dates.
REFERENCE FILES: .claude/skills/encina-docs/SKILL.md, docs/features/, changelog.d/README.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Relevance |
|--------|-----------|
| Regulation (EU) 2024/1689 Art. 43(1)-(4), Annex VI, Annex VII | Procedure selection, internal control checklist, notified body procedure, re-assessment on substantial modification |
| Art. 44(2), Art. 47 and Annex V, Art. 48, Art. 49 | Certificate validity, declaration content and ten-year keeping, CE marking, registration (not in scope) |
| Art. 17, Art. 40, Art. 41, Art. 72, Art. 3(23) | Quality management system, harmonised standards and common specifications, post-market monitoring, definition of substantial modification |
| Reg. (EU) 2026/1744, SPEC-002 section 3.2 | Annex III obligations from 2 Dec 2027, Annex I from 2 Aug 2028 |
| ADR-019, ADR-027, ADR-021, ADR-054, ADR-062 | Marten, EventIds, telemetry, error categories (`FailedPrecondition` with HTTP 409 per #3420 D4) |
| SPEC-000 section 6.1, SPEC-002 DEC-006 | AI Act modules in 1.0; gates fail closed |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `AIRiskLevel`, `AISystemCategory`, `AIActErrors` | `src/Encina.Compliance.AIAct/` | Procedure selection and the unknown-system code |
| `IAISystemService` (#847) | core | System existence, last reclassification time |
| `IAuditAttestationProvider`, `AuditRecord` | `src/Encina.Compliance.Attestation/` | Attestation of the declaration |
| `AIActTenantScope` (#836), `MultiTenancyMarker` | core | Tenant gate |
| `AggregateBase`, `AddAggregateRepository<T>`, `AddProjection<,>`, `MartenCollection` | `src/Encina.DomainModeling/`, `src/Encina.Marten/`, `tests/Encina.IntegrationTests/Infrastructure/Marten/Fixtures/MartenFixture.cs:112` | Aggregate, registration, integration collection |
| Requirement modules #836, #837, #839 (and #840, #841, #842) | their plans | Implementers of `IConformityEvidenceSource` |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Compliance.AIAct.ConformityAssessment` | 53092-53103 (12 ids) | New block `ComplianceAIActExtended` = (53050, 53149) in the Security and compliance zone, decided by the orchestrator and grep-verified free; #836 holds 53050-53063, #837 53064-53077, #839 53078-53091, #1965 53104-53109. `ComplianceAIAct` 9500-9599 is fully claimed and nothing below 10000 is assignable. PR-8 adds this plan's claims row to `docs/engineering/eventid-block-registry.md`; the block range itself is registered by the first plan of the family to land |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Production, package | 34 | csproj, 2 `PublicAPI`, 7 enums, 7 records, errors, mapping, catalog, 3 interfaces, 3 services, options, validator, events, aggregate, read model, projection, registration, health check, diagnostics, log messages |
| Production, core | 4 | port, requirement enum, status enum, finding record (no other core change) |
| Tests | 26 | unit (12), guard (4), contract (1), property (2), integration (2), 2 justification `.md`, DI test, health test, architecture map |
| Manifests, solution, csproj edits | 8 | package manifest, core manifest rows, `Encina.slnx`, five test-project references |
| Documentation and changelog | 4 | README, feature page, INVENTORY rows, fragment |

Per-file coverage targets (new files; no row exists on `origin/main`; each target is set by the PR that adds its tests; baseline of the reference module is `Encina.Compliance.Consent.json`):

| File | Unit | Guard | Contract | Integration | Justification |
|------|------|-------|----------|-------------|---------------|
| `Procedure/AnnexIIIMapping.cs` (PR-3) | 100 | 0 | 0 | 0 | A table over every category and level; internal, no reference-type argument check |
| `Checklist/DefaultConformityChecklistProvider.cs` (PR-3, PR-9) | 95 | 30 | 40 | 0 | Table over procedures; the contract class asserts it is total over every category and level |
| `Aggregates/ConformityAssessmentAggregate.cs` (PR-4, PR-9) | 95 | 40 | 40 | 55 | One test per transition row; the contract class runs the `AggregateBase` contract; integration replays real streams (Consent: unit 98, integration 58) |
| `ReadModels/ConformityAssessmentReadModel.cs` (PR-5) | 95 | 0 | 0 | 0 | The derivation table (reclassification, declaration, expiry); guard 0 because the type has no method with a reference-type parameter check beyond the clock value |
| `ReadModels/ConformityAssessmentProjection.cs` (PR-5, PR-9) | 95 | 20 | 30 | 50 | Replay per event; contract and integration as the other modules |
| `Services/DefaultConformityAssessmentEngine.cs` (PR-6, PR-9) | 90 | 40 | 45 | 55 | Fake sources and mocked repositories drive pass, fail, source `Left`, manual evidence, tenant and idempotent evidence; the contract class asserts fail closed; integration runs the full path |
| `Services/DefaultDeclarationOfConformityGenerator.cs` (PR-7, PR-9) | 90 | 40 | 45 | 50 | Annex V part table and attestation outcomes with a fake provider; contract asserts no issue without a pass |
| `ConformityAssessmentOptionsValidator.cs` (PR-6) | 100 | 15 | 0 | 0 | Table of bounds; the guard test reaches the constructor and `Validate` null checks |
| `ServiceCollectionExtensions.cs` (PR-8) | 90 | 20 | 0 | 0 | The DI test in both orders, with and without sources; guard reaches the null check and the valid-services case |
| `Health/ConformityAssessmentHealthCheck.cs` (PR-8) | 95 | 20 | 0 | 0 | Healthy, degraded and unhealthy paths with mocks |
| `Abstractions/IConformityEvidenceSource.cs` (PR-1) | 0 | 0 | 0 | 0 | An interface with no default member: no executable line, so a 0 is exempt (`--check-zeros`) |
| `Model/ConformityEvidenceFinding.cs` (PR-1) | 100 | 30 | 0 | 0 | A record built by a fake source in the unit test; guard reaches the constructor checks |

Implementers of changed interfaces: none (every interface is new). `new ConformityAssessmentAggregate` sites are the engine and tests. The CRAP of each added method is at most 10: the evaluation is one small method per rule and the mapping is a single table lookup (`// crap-exempt: single-question switch` allowed only for the Annex III table).

---

## Combined AI Agent Prompts

<details>
<summary>Combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina (pre-1.0, .NET 10, C# 14). Issue #844: Encina.Compliance.AIAct.ConformityAssessment supports the Art. 43 conformity assessment, the Art. 47 declaration (Annex V) and the Art. 48 CE-marking eligibility as a Marten event-sourced assessment with a checklist, a core evidence port and fail-closed evaluation. No in-memory store (AGENTS.md section 3). #847 and #836 PR-4 are prerequisites of the services; the evidence port is owned here.

IMPLEMENTATION OVERVIEW: (1) core evidence port; (2) skeleton, vocabulary, errors; (3) Annex III mapping, checklist; (4) events and aggregate; (5) read model, projection, derived status; (6) engine; (7) declaration generator with attestation; (8) DI, health check, diagnostics; (9) integration, contract and property tests; (10) documentation.

KEY PATTERNS: Either<EncinaError, T>; ADR-062 category on every code; store and source Left pass through unchanged; cancellation rethrown, never a Left; fail closed on unreadable evidence, missing tenant and failed lookup; manual evidence never overrides NotMet; CE-marking eligibility derived; declaration immutable and attested first; random GUID ids; no EncinaError.Message in logs; unit tests mock IAggregateRepository, integration tests use MartenCollection; documentation to docs-writer, fragments, manifests and PublicAPI lines to mechanical-fixer.

REFERENCE FILES: src/Encina.Compliance.Consent/, docs/plans/aiact-marten-event-sourcing-implementation-plan-847.md, docs/plans/aiact-technical-documentation-implementation-plan-840.md, src/Encina.Compliance.Attestation/Abstractions/IAuditAttestationProvider.cs, docs/architecture/adr/062-error-category-contract.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | An assessment is a stateful workflow whose read decides a legal step; no cache |
| 2 | OpenTelemetry | ✅ | Phase 9: counters by result; tenant tag only with multi-tenancy (ADR-054 D4) |
| 3 | Structured Logging | ✅ | Phase 9: 12 `[LoggerMessage]` events, ids 53092-53103 |
| 4 | Health Checks | ✅ | Phase 8: Marten reachable, `Degraded` on a non-superseded assessment with a past certificate or a stored substantial-modification declaration (the probe has no tenant and cannot see the `NeedsReassessment` derived from the registry's reclassification time; the tenant-scoped engine reports that one) (the issue marked it not applicable for a stateless engine; with a store there is a dependency) |
| 5 | Validation | ✅ | Guards, options validator, `aiact.conformity_invalid_input`, the Annex V part table |
| 6 | Resilience | ⏭️ | Marten calls decorated opt-in by `AddEncinaMartenResilience()` (#764) through the closed registrations; the evidence sources are in-process calls to other modules |
| 7 | Distributed Locks | ❌ | Optimistic concurrency on the assessment stream (the issue deferred a lock; a stale transition is a `Conflict`) |
| 8 | Transactions | ❌ | One aggregate save per state change; attestation precedes the declaration save and is idempotent by record id |
| 9 | Idempotency | ✅ | Duplicate evidence for the same item and reference is a no-op; a second declaration is `AlreadyExists`; a retried create reuses the id chosen before the call |
| 10 | Multi-Tenancy | ✅ | Choice 10; no tenant-qualified id is built, so the reserved `default` segment does not apply |
| 11 | Module Isolation | ⏭️ | `ModuleId` is stamped; module-scoped enforcement is #846 (open) |
| 12 | Audit Trail | ✅ | The event stream is the audit trail and the declaration is attested when a provider is registered; no `OperationAuditEntry` is written |

---

## Prerequisites & Dependencies

| Prerequisite | State | Effect |
|--------------|-------|--------|
| #847 AIAct on Marten | Open, plan on `main` | PR-6 and later need `IAISystemService` (system existence, reclassification time) |
| #836 PR-4 (`AIActTenantScope`) | Plan in open PR #4678 (#837: #4679), not on `main` | PR-6 and later |
| #803 attestation | Closed, on `main` | PR-7 |
| Adapters of #836, #837, #839 for the port | Their plans are open PRs #4678, #4679 and #4680; each has an evidence-adapter pull request (PR-8, PR-9, PR-8) | Optional; a checklist works with manual evidence without them |
| Adapters for Art. 11, 12 and 13 | Belong to #840, #842 and #841 (open) | Until they exist those items use manual evidence; Art. 15 and Art. 17 have no module and always use manual evidence |
| #764 and the resilience foundation | Plans on `main` | Opt-in; nothing waits |
| Event ids 53092-53103 | Assigned by the orchestrator | PR-8 |
| Amendment of the #847 plan | Its Phase 3 still says aggregate commands throw `InvalidOperationException`, against ADR-053 | Amendment posted on #847 (open): https://github.com/dlrivada/Encina/issues/847#issuecomment-7318600691; this plan follows ADR-053 |
| Legal re-read (a gate, not a note) | Annex V, Art. 43, Art. 44 and Annex VI/VII were read as adopted; the consolidated text, and whether Reg. (EU) 2026/1744 amended any of them, is unverified | PR-3 (mapping and catalog) and PR-7 (declaration content) are not briefed until the orchestrator has recorded a re-read of the consolidated text in the brief |

---

## Next Steps

1. Commit this plan, open its pull request and link it from #844.
2. When #844 is picked up, re-check the choices against today's code, the harmonised-standards situation and #847's state, then ask the maintainer the Dilemmas (choices 2, 4, 6, 8, 10 and 11; choice 10 is asked once for the family).
3. Brief PR-1 first (no prerequisite), then PR-2 and PR-3, then PR-4 to PR-10 after #847 and #836 PR-4.
