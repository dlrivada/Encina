# Implementation Plan: Compliance Dry-Run Evaluators for GDPR, LawfulBasis and DataSubjectRights

> **Issue**: [#5234](https://github.com/dlrivada/Encina/issues/5234)
> **Type**: Feature (compliance, tooling), batch 1 of 5 of the evaluators of the fourteen modules other than Consent
> **Parent**: #3112 (contract, service, Testing helper and CLI command; its plan is `docs/plans/compliance-dry-run-implementation-plan-3112.md`). Nothing of #3112 is on `main` yet: every type of its contract is a prerequisite, never an existing type
> **Related**: #3089 (EPIC) and its children #3105 (GDPR), #3104 (LawfulBasis), #3103 (DataSubjectRights); #3090; #2387 (DSR restriction behavior proceeds when its store fails); #2409 (GDPR `BlockUnregisteredProcessing` and the default validator); #1949 (LawfulBasis reads ignore `TenantId`); #1920 (no `IConsentStatusProvider` bridge to Encina.Compliance.Consent, and the RoPA purpose text is used as the consent purpose key); #5235 (sibling batch 2), SPEC-002 DEC-006, ADR-018, ADR-058
> **Complexity**: Medium (three small evaluators over extracted policy code; the care is in what each read path writes, in the tenant the DSR service really uses and in not changing any request outcome)
> **Estimated Scope**: about 6,200 changed lines (insertions plus deletions, as the pr-size gate counts them, because the extraction deletes code from the behaviors) across seven pull requests: per module an extraction pull request of 5 files (no behavior change) and an evaluator pull request of 12 files, plus one README pull request of 3 files; the largest is about 1,250 lines

---

## Summary

### What exists today (read on 2026-12-16, main `7839452e8`)

- **None of the #3112 contract exists.** `git grep` of `src`, `tests` and `docs/plans` on `origin/main` finds `IComplianceDryRunEvaluator` only in the #3112 plan. `IComplianceDryRunEvaluator`, `DryRunFinding`, `DryRunOutcome`, `ComplianceDryRunReport`, `ComplianceDryRunService`, `DryRunErrorCodes` and `AddEncinaComplianceDryRun()` are all created by #3112 (its phase 1, folder `src/Encina/Compliance/DryRun/`); `ConsentRequirement` and `ConsentDryRunEvaluator` are created by its phase 3. This plan uses their names and shapes as written in that plan and never redefines them.
- **The three decisions live inside the pipeline behaviors**, each as one `Handle` that interleaves attribute lookup, collaborator calls, enforcement and observability: `GDPRCompliancePipelineBehavior` (`src/Encina.Compliance.GDPR/GDPRCompliancePipelineBehavior.cs`, 250 lines), `LawfulBasisValidationPipelineBehavior` (`src/Encina.Compliance.LawfulBasis/Pipeline/LawfulBasisValidationPipelineBehavior.cs`, 449 lines) and `ProcessingRestrictionPipelineBehavior` (`src/Encina.Compliance.DataSubjectRights/ProcessingRestrictionPipelineBehavior.cs`, 383 lines). None of them checks anything after `nextStep()`: the dry-run never has to answer a check on a response.
- **The Warn-removal children are open** (#3105, #3104, #3103). Each still has its mode branch today: `GDPREnforcementMode.WarnOnly` (`GDPRCompliancePipelineBehavior.cs` lines 182-193), `LawfulBasisEnforcementMode.Warn` and `Disabled` (`LawfulBasisValidationPipelineBehavior.cs` lines 106-109 and 344-351), `DSREnforcementMode.Warn` and `Disabled` (`ProcessingRestrictionPipelineBehavior.cs` lines 138-142 and 297-313). Each evaluator is written for the behavior as that child leaves it (always enforcing) and merges after it.
- **Seven findings that shape the plan** (each is detailed with file and line in Research):
  1. All three collaborators are generic in the request type (`IGDPRComplianceValidator.ValidateAsync<TRequest>`, `ILawfulBasisSubjectIdExtractor.ExtractSubjectId<TRequest>`, `IDataSubjectIdExtractor.ExtractSubjectId<TRequest>`), while the evaluator contract receives `object`: the evaluator must call them with the runtime request type or a validator that switches on the static type would answer differently from the behavior.
  2. `DefaultDSRService` reads its tenant from the ambient `IRequestContextAccessor` (`DefaultDSRService.cs` line 137), not from the `IRequestContext` the evaluator receives, and the accessor's setter is identity-preserving. A dry-run context and the ambient context can disagree (Dilemma D2).
  3. The read paths the evaluators need are not pure: `DefaultLawfulBasisService` fills its cache on a read (lines 500 and 595, TTL 5 minutes, line 41) and `DefaultDSRService.HasActiveRestrictionAsync` fills a tenant-scoped cache (line 985, TTL 1 minute). A dry-run through the service writes to a cache and can read a value up to 5 minutes old, while the issue's caching row says "A dry-run must read current state" (Dilemma D4).
  4. `ProcessingRestrictionPipelineBehavior` proceeds when the restriction store fails (lines 213-219), against `AGENTS.md` section 3; #2387 owns the fix. The evaluator reports a denial (`WouldDeny` after #2387), never `WouldAllow`, so the report is already fail closed.
  5. `LawfulBasisValidationPipelineBehavior` turns a failed registration lookup into "no basis declared" (lines 194-198), conflating an outage with a missing declaration; the evaluator reports `Indeterminate` with its own code for the outage.
  6. `IConsentStatusProvider` has no implementation in `src/`: the interface documentation names a `ConsentStatusProviderAdapter` that does not exist (`src/Encina.Compliance.GDPR/Abstractions/IConsentStatusProvider.cs` line 17). A request declaring the Consent basis is denied (`gdpr.consent_provider_not_registered`) unless the application registers its own provider. The evaluator reports exactly that; the gap is #1920, which also covers a second defect that reaches the evaluator: the consent purposes come from the RoPA purpose text (`LawfulBasisValidationPipelineBehavior.cs` line 436), so a Consent-basis finding is meaningful only after #1920.
  7. `ComplianceResult.Errors` and `.Warnings` are validator-supplied free text, and the default subject of the DSR extractor (when the request names none) and always of the LawfulBasis extractor (`ILawfulBasisSubjectIdExtractor.cs` line 59) is the authenticated caller (`context.UserId`): findings carry counts and fixed tokens only, and a dry-run under an operator identity checks the operator. Also, the in-memory RoPA registry is filled by a hosted service at startup (`GDPRAutoRegistrationHostedService.cs`), so a provider whose hosted services never started shows an empty registry.
- The issue's own table marks the evaluator functions with Caching, OpenTelemetry, Logging, Health, Resilience, Locks, Transactions, Idempotency, Module isolation and Audit as not applicable; this plan re-evaluates all twelve in the matrix and keeps Validation and Multi-tenancy.

### What this plan delivers

- **Three evaluators, each `public sealed`, implementing `IComplianceDryRunEvaluator` (created by #3112) over an `internal static` policy class extracted from its behavior**, so the behavior and the evaluator call the same decision code (the pattern of `ConsentRequirement` and `ConsentDryRunEvaluator`, #3112 phase 3):
  - `GDPRRequirement` and `GDPRDryRunEvaluator` in `Encina.Compliance.GDPR`, `Control` = `gdpr` (Article 30 RoPA registration and the application's compliance validator);
  - `LawfulBasisRequirement` and `LawfulBasisDryRunEvaluator` in `Encina.Compliance.LawfulBasis`, `Control` = `lawfulbasis` (Article 6 declaration, consent status and legitimate-interests assessment);
  - `ProcessingRestrictionRequirement` and `DataSubjectRightsDryRunEvaluator` in `Encina.Compliance.DataSubjectRights`, `Control` = `dsr` (Article 18 processing restriction).
- Each evaluator is registered with `TryAddEnumerable` (scoped) in the module's `ServiceCollectionExtensions`, writes nothing, never calls the handler, `IEncina` or a mutating service member, and returns a finding per evaluation with a code taken from the module's existing error codes where the behavior has one, plus `*.dry_run.*` codes for the cases the behavior does not report as errors. Every code is listed in Research.
- **Contract shape implemented** (as written in the #3112 plan): `ValueTask<Either<EncinaError, IReadOnlyList<DryRunFinding>>> EvaluateAsync(object request, IRequestContext context, CancellationToken cancellationToken)`; each evaluator returns a one-element list (a list so that D3 option B stays a small change), and builds the finding with `DryRunFinding.Create` over `Control`, outcome, `Code`, `Category` and `Detail`; the type of `Category` is #3112's, and this plan fills it with the `ErrorCategory` of the matching error.
- A contract test per module proves that the behavior and the evaluator decide equally for the same inputs and that the evaluator calls no mutating member of the module's services.
- **Not delivered**: the contract, service, Testing helper and CLI command (#3112); the removal of any Warn mode (#3105, #3104, #3103); the evaluators of the other eleven modules (#5235 and the later batches); the fixes of #2387, #2409, #1949 and #4664, which the evaluators follow rather than hide.
- Affected packages: `Encina.Compliance.GDPR`, `Encina.Compliance.LawfulBasis`, `Encina.Compliance.DataSubjectRights`. Provider category: none (the evaluators read through each module's own abstractions and add no provider-specific code, which the issue's Provider Implementation Matrix states).
- **The whole plan assumes Design Choice 1 is answered A** (evaluators over shared policy code). Under B or C the three pull requests change as described in that choice.

**Dilemma D1: How dry-run evaluators reuse policy code.** Inherited from Design Choice 1 of #3112, still pending the maintainer. Recommended A (evaluators over shared policy code). Recorded once here with what changes in this batch under each answer; it is not decided here.

**Dilemma D2: Which tenant the DSR evaluator (and, after #1949, the LawfulBasis evaluator) evaluates under.** `DefaultDSRService` reads the ambient tenant; the evaluator receives a context. Recommended A: compare both (with the service's own null-equals-empty normalization, `DefaultDSRService.cs` line 1066) and report `Indeterminate` on a mismatch, never set the ambient context. Consequence stated plainly: the #3112 Testing helper and CLI build a standalone context, so under A they only get usable DSR answers if #3112 phases 2 and 4 run each evaluation inside `IRequestContextScopeFactory` (the only supported way to bind an identity and a tenant to the ambient context; the accessor setter refuses any other change), with the tenant in `IdentityScopeOptions.TenantId`; otherwise every DSR finding is `Indeterminate`. The amendment text for #3112 is in Next Steps.

**Dilemma D3: One finding per module (the first denying check) or every check.** The behaviors stop at the first denial. Recommended A: the same calls in the same order as the behavior, one finding (the issue's criterion "a finding for each applicable control" is read with control = module, which is what `Control` is).

**Dilemma D4: Reading through the services' caches, against "a dry-run must read current state".** The read members the behaviors use fill and read a cache (5 minutes and 1 minute). Recommended A: call exactly the members the behavior calls, reading the issue's sentence as "the evaluator adds no cache of its own"; the maintainer confirms that reading or picks B (uncached reads). The finding detail makes no claim about the cache.

**Dilemma D5: A DSR request the behavior skips because no subject resolves.** Recommended B: `Indeterminate`, so a green report never rests on a check that did not run.

**Dilemma D6: What a module evaluator does with a `Left` of a collaborator it calls.** Answered once for #5234 and #5235. Recommended A: a `WouldDeny` finding with the `Left`'s own code where the behavior returns that error; `Indeterminate` only where the behavior does not deny with it (the LawfulBasis registration-lookup outage).

---

## Design Choices

<details>
<summary><strong>1. How the dry-run reuses the policy code (D1, inherited from #3112)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One evaluator per module over policy code extracted from the behavior, so the behavior and the evaluator call the same method; the #3112 service runs the evaluators and never the pipeline** | No runtime dry-run branch in any behavior (the principle of #3089); the contract test can assert equal decisions; each module keeps its own semantics | A small extraction per module (three here: about 150 to 250 lines moved each) |
| **B) Run the real behaviors in a recording mode switched by a dry-run flag in the request context** | No extraction; the real code path | Re-creates the runtime mode #3089 removes in every behavior; the first denial stops the chain so later controls are never evaluated; every collaborator write (cache fill, counters, activity) happens for real |
| **C) Static reading of the `[ProcessingActivity]`, `[LawfulBasis]` and `[RestrictProcessing]` attributes** | No evaluation code | Reports which controls apply, never what would be decided for a subject, tenant or identity |

### Chosen Option: **A — Evaluators over shared policy code** (recommended, pending the maintainer)

### Rationale

- A wins when no runtime dry-run branch may exist in any behavior; B wins only if a permanent dry-run branch is accepted in every behavior; C wins for a documentary inventory of controls.
- What changes here: under **A** the three pull requests are as planned. Under **B** this plan is replaced: no evaluator, `*Requirement` or contract test exists, each of the three behaviors gets a recording branch instead, and the findings of this plan (generic dispatch, ambient tenant, cache writes) become properties of the real behavior path. Under **C** each pull request shrinks to an attribute reader per module (the same attribute resolution as `ResolveAttributeInfo` in each behavior), no collaborator is called, and no finding is ever `WouldDeny`, `WouldAllow` or `Indeterminate` for a subject.
- The answer is the same as for #3112 and is asked once, when work on either issue starts.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Which tenant the DataSubjectRights evaluator evaluates under (D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The evaluator compares `context.TenantId` with the tenant of the ambient `IRequestContextAccessor` (what `DefaultDSRService` reads) and returns an `Indeterminate` finding with code `dsr.dry_run.tenant_context_mismatch` when they differ; it never sets the ambient context** | No change to the #3112 contract; no identity or tenant is minted here; fail closed; a host or helper that already runs inside the right ambient context needs nothing | A caller that builds a standalone context (the #3112 Testing helper builds one with `TestRequestContext.For`) must also establish the ambient one, through `IRequestContextScopeFactory` (the accessor setter accepts only an identity- and origin-preserving context), or every DSR answer is `Indeterminate`; so the helper and the CLI each need that scope, which is a #3112 amendment |
| **B) #3112's `ComplianceDryRunService` establishes the ambient context for the duration of each evaluator** | One place, every module that reads the ambient tenant works (Retention and others in later batches read it too) | Changes #3112's contract and security design; the accessor setter is identity- and origin-preserving and refuses a tenant change during a dispatch (`src/Encina/Abstractions/IRequestContextAccessor.cs`), and running as another identity is only possible through `IRequestContextScopeFactory`, a security-sensitive path |
| **C) The evaluator ignores the context's tenant and evaluates under the ambient one** | Simplest; equals the real behavior | The report says it evaluated for a tenant the caller never named; an unset ambient tenant is read as "no tenant" |

### Chosen Option: **A — Compare and fail closed on a mismatch** (recommended, pending the maintainer)

### Rationale

- A wins now because it adds no minting path and is fail closed; B wins if several modules in later batches need the ambient tenant (it fixes them once, in the service), which makes it a #3112 amendment to be decided with the later batches; C wins only for a single-tenant application, where it is equal to A.
- What changes here: under A the DSR evaluator has the extra dependency `IRequestContextAccessor` (already registered by `AddEncinaDataSubjectRights`, `ServiceCollectionExtensions.cs` line 98), the LawfulBasis evaluator has it too once #1949 makes its reads tenant-aware (PR-2b registers it with `TryAddSingleton` as DSR does, if #1949 has not), and each has one more finding code; under B those dependencies and codes disappear and each evaluator pull request shrinks by about 60 lines; under C only the codes disappear. The comparison sits after a subject is resolved and immediately before the service call, so a request with no subject still reports the D5 finding.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. One finding (the first denying check) or every check per module (D3)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The policy stops at the first denying or indeterminate check, in the behavior's order, and the evaluator returns that one finding** | The evaluator calls exactly the collaborators the behavior would call in that state, so "the same inputs give the same decisions" is provable by the contract test; no collaborator is called in a state the pipeline never reaches | An operator fixes failures one at a time (for GDPR: unregistered activity first, then the validator); satisfies the issue's "a finding for each applicable control" only with control = module |
| **B) The policy runs every check and the evaluator returns one finding per check** | The operator sees all failures at once | Calls the application's validator in a state the pipeline never reaches (the GDPR validator after an unregistered activity, only when `BlockUnregisteredProcessing` is true, behavior lines 147-157); a second decision path to keep equal to the behavior; LawfulBasis (consent versus LIA by basis) and DSR (missing subject versus restriction) checks are exclusive, so B changes exactly one pair of checks in GDPR |

### Chosen Option: **A — First denying check** (recommended, pending the maintainer)

### Rationale

- A wins for fidelity and a small contract surface; B wins for a pre-flight audience that wants the full list of gaps before an application is switched on. B's cost is mostly GDPR (two sequential checks), so a later change from A to B touches one module.
- What changes here: under B the GDPR policy returns a list of decisions and the behavior reads only the first denying one, `GDPRRequirement` grows by about 40 lines, and the contract test compares the first denial and the any-denial flag.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Reading through the services' caches (D4)</strong></summary>

The issue's cross-cutting row 1 (Caching, not applicable) says: "A dry-run must read current state." The behaviors read through the services' caches, so "the same answer as the behavior" and "current state" conflict for up to the cache TTL.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Call exactly the members the behavior calls (`GetRegistrationByRequestTypeAsync`, `HasApprovedLIAAsync`, `HasActiveRestrictionAsync`), which read and fill the cache; the issue's sentence is read as "the evaluator adds no cache of its own"; no cache claim is made in any finding** | The dry-run answers what the behavior would answer now, including a cached value; no change to a public interface; the cache fill is the one the next real request would do anyway | A dry-run can fill the cache and read a value up to 5 minutes (LawfulBasis) or 1 minute (DSR) old, which is not "current state" read literally; the maintainer must confirm the reading |
| **B) Add uncached read members to `ILawfulBasisService` and `IDSRService` for the evaluators** | Reports the stored truth; writes nothing, not even to a cache | A public interface change with every custom implementer; the dry-run can now disagree with the behavior for up to the TTL, so the contract test of equal decisions needs a cache reset step |

### Chosen Option: **A — The behavior's own members** (recommended, pending the maintainer)

### Rationale

- A wins when the report is meant to predict the next real request (the operator asks "what would this request do now"); B wins when the operator has just changed a restriction or an assessment and needs the stored truth, or when the issue's sentence is read literally. A reads a cache entry the pipeline would also read, so its decision equals the behavior's by construction.
- What changes here: under B the DSR and LawfulBasis pull requests each add a public interface member (PublicAPI lines, guard and contract tests, about 90 lines each), `DefaultDSRService` and `DefaultLawfulBasisService` each add an uncached query, and the issue's "writes nothing to the module's stores" is then literally true; under A it is true for the stores and false only for a cache entry, which the contract test names.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. A DSR request the behavior skips because no subject resolves (D5)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `WouldAllow` with code `dsr.dry_run.check_skipped`, as the behavior proceeds (`ProcessingRestrictionPipelineBehavior.cs` lines 252-256)** | Equal to the behavior by construction; the contract test compares directly | A run with no identity (CLI or helper with an anonymous context) on a `[ProcessesPersonalData]` request resolves no subject (the default extractor returns `context.UserId`, `DefaultDataSubjectIdExtractor.cs` line 74), so a green report and exit code 0 say nothing about a restriction that was never looked up |
| **B) `Indeterminate` with code `dsr.dry_run.subject_not_resolved` when no subject is resolved (including a `[RestrictProcessing]` request with `FailClosedOnMissingSubjectId` false; an anonymous context with an explicit `SubjectIdProperty` resolves a subject and the check runs); `WouldAllow` only for a resolved subject that is not restricted** | A pre-flight report never goes green for a check that did not run (fail closed) | Differs from the behavior, which proceeds; the contract test must treat this scenario explicitly (behavior proceeds, report denies) |

### Chosen Option: **B — Indeterminate when the check did not run** (recommended, pending the maintainer)

### Rationale

- B wins for an operator or test using the report as a gate; A wins where the report must predict exactly what the pipeline does for the marker attributes. Under A the finding code `dsr.dry_run.check_skipped` is used; under B `dsr.dry_run.subject_not_resolved` replaces it and the table below follows the recommendation.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. What a module evaluator does with a Left of a collaborator it calls (D6)</strong></summary>

Answered once for #5234 and #5235 (the sibling plan has the same Dilemma D6 for its modules). Collaborators here: the processing-activity registry, the application validator, the consent provider, the legitimate-interests lookup, the registration lookup and the restriction lookup.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A finding: `WouldDeny` with the `Left`'s own code (`encina.unknown` when it has none), where the behavior returns that error (registry, validator, consent provider, LIA lookup, and the restriction lookup after #2387); `Indeterminate` with a module code only where the behavior does not deny with that error (the LawfulBasis registration-lookup outage, which the behavior reads as "not declared", `LawfulBasisValidationPipelineBehavior.cs` lines 194-198)** | The report keeps the findings of every other control and module; the code names the failure; mirrors the behavior | The evaluator turns a module error into a finding, which #3112 does not require; a store outage reads as a denial |
| **B) Return the `Left` from `EvaluateAsync` unchanged** | What register row C1 of the #3112 plan states for an evaluator `Left` ("returned unchanged"); no new outcome | The whole run becomes a `Left` and no report is produced, so one store outage hides every other finding |
| **C) `Indeterminate` with the `Left`'s own code** | Fail closed and keeps the report; says the answer is unknown, not denied | Diverges from the behavior, which denies with that error; the label is weaker than the behavior's |

### Chosen Option: **A — `WouldDeny` with the `Left`'s own code** (recommended, pending the maintainer)

### Rationale

- A mirrors the behavior and keeps the report complete. B wins if the maintainer reads C1 of #3112 as the rule for every module `Left` and prefers one failure signal for a broken store. C wins for operators who want to tell a policy denial from a store failure in the label (the code already does). Both A and C count as a denial in the #3112 report.
- What changes here: under A the findings table below is as written; under B the module evaluators return the `Left` and the rows `gdpr.registry_lookup_failed`, the validator, consent and LIA rows and the DSR store row disappear; under C the same rows keep the same codes (the `Left`'s own code) with outcome `Indeterminate` instead of `WouldDeny`. D5 (no subject resolved, not a `Left`) and C10 (a thrown extraction failure) are independent of D6.

**Class:** Dilemma

</details>

### Register of defaults and semantics

| Id | Choice | Class | Settled by | Verified |
|----|--------|-------|------------|----------|
| C1 | Type names follow the package convention: `GDPRRequirement`, `GDPRDryRunEvaluator`, `LawfulBasisRequirement`, `LawfulBasisDryRunEvaluator`, `ProcessingRestrictionRequirement`, `DataSubjectRightsDryRunEvaluator`; the issue's `GdprDryRunEvaluator` snippet is illustrative | Trivial | Package convention: ten `GDPR*` types and no `Gdpr*` type in `src/Encina.Compliance.GDPR` (`GDPROptions.cs`, `GDPRErrors.cs`, `GDPRCompliancePipelineBehavior.cs`); `DSRErrors.cs` and `DefaultDSRService.cs` for DSR | adversarial-reviewer 2026-12-16 |
| C2 | `Control` ids are `gdpr`, `lawfulbasis` and `dsr`: lowercase and stable. A finding reuses the code of the error the behavior returns (so `lawfulbasis` findings carry `gdpr.*` codes); a code the behavior does not emit is `<control>.dry_run.<case>`. The Control id and the code prefix are independent | Trivial | Issue #5234 Proposed Solution (`Control => "gdpr"`, "stable lowercase `Control` id"); `GDPRErrors.cs` lines 21-60 (`gdpr.` codes returned by the LawfulBasis behavior), `DSRErrors.cs` line 24, `LawfulBasisErrors.cs` (`lawfulbasis.` prefix, not used by the behavior for these denials) | adversarial-reviewer 2026-12-16 |
| C3 | The policy classes are `internal static`, carry no logging, metrics, activity or `ILogger`, and return a small internal decision record that holds the existing `EncinaError` for a denial plus whatever the behavior still needs to log and tag (the `ProcessingActivity?`, the `ComplianceResult?`, the LIA reference), which only the behavior reads; the evaluator reads only counts and enum names from it; the behaviors keep their observability and map the decision to the same `Left` they return today (same error object, so no behavior change) | Trivial | Applies under D1 = A only (the whole plan does). Issue #5234 Proposed Solution ("extract the decision code of the pipeline behavior into an internal policy class that both the behavior and a new public evaluator call"); `AGENTS.md` section 7 (no `[LoggerMessage]`, so no EventId); the same shape as `ConsentRequirement` in the #3112 plan phase 3 is a consistency choice, not the basis | adversarial-reviewer 2026-12-16 |
| C4 | The evaluator calls the generic collaborators with the runtime request type, never `ValidateAsync<object>` | Settled | Issue #5234 Proposed Solution (the contract test proves behavior and evaluator "decide equally for the same inputs"); `IGDPRComplianceValidator.cs` line 52, `ILawfulBasisSubjectIdExtractor.cs` line 44, `IDataSubjectIdExtractor.cs` line 65 are generic; `AGENTS.md` section 9 (tests execute real code) | adversarial-reviewer 2026-12-16 |
| C14 | Mechanism of C4: a delegate per runtime request type built once with `MakeGenericMethod` and cached in a `ConcurrentDictionary<Type, ...>` (an implementation detail; an equivalent compiled delegate is acceptable) | Trivial | The behaviors already cache per request type (`GDPRCompliancePipelineBehavior.cs` line 63, a `ConcurrentDictionary<Type, ...>`) | adversarial-reviewer 2026-12-16 |
| C5 | A collaborator that throws (not `OperationCanceledException`, which propagates) becomes an `Indeterminate` finding with code `<module>.dry_run.collaborator_threw` and the exception type name as `Detail`, returned in `Right` (the evaluator catches although the #3112 service already turns a throwing evaluator into `evaluator_failed`, because only the evaluator can give the module-specific code). A null argument throws `ArgumentNullException` as the behaviors do. `Indeterminate` counts as a denial in `WouldDeny`. What a `Left` returned by a collaborator becomes is Dilemma D6 | Trivial | #3112 plan Summary "Fail closed" (a throwing evaluator is `Indeterminate` and counts as a denial); `AGENTS.md` section 3 (cancellation propagates; gates fail closed) | adversarial-reviewer 2026-12-16 |
| C6 | Findings carry only a code, a category (the `ErrorCategory` of the existing error, read with `GetCategory`, or `Internal` for a `*.dry_run.*` code), an outcome and a `Detail` of fixed tokens (`basis=<enum name>`, `errors=<n>`, `warnings=<n>`, an inner error code, an exception type name). Never `EncinaError.Message`, a subject id, a user id, a claim value, a validator error string, a tenant id or a request property | Settled | `AGENTS.md` section 3 (`EncinaError.Message` never reaches logs, tags or stored output); #3112 C4 | adversarial-reviewer 2026-12-16 |
| C7 | Each evaluator is registered scoped with `TryAddEnumerable(ServiceDescriptor.Scoped<IComplianceDryRunEvaluator, X>())` in the module's `ServiceCollectionExtensions`; a DI test builds the provider with `ValidateOnBuild` and `ValidateScopes` | Settled | `AGENTS.md` section 3 (registration completeness, `ValidateScopes`); the collaborators are scoped (`IGDPRComplianceValidator` `ServiceCollectionExtensions.cs` line 84 of GDPR, `ILawfulBasisService` line 100 of LawfulBasis, `IDSRService` line 101 of DSR); issue #5234 Proposed Solution (`TryAddEnumerable`) | adversarial-reviewer 2026-12-16 |
| C8 | The evaluators call only read members: `GetActivityByRequestTypeAsync`, `IGDPRComplianceValidator.ValidateAsync`, `GetRegistrationByRequestTypeAsync`, `HasApprovedLIAAsync`, `CheckConsentAsync`, `HasActiveRestrictionAsync`, the extractors; the contract tests use hand-written fakes that throw on every member not in this list (or assert with `ReceivedCalls()` that only these were called), because a bare NSubstitute returns defaults instead of failing | Settled | Issue #5234 Proposed Solution ("the evaluator writes nothing to the module's stores"); `AGENTS.md` section 9 | adversarial-reviewer 2026-12-16 |
| C9 | A `[RestrictProcessing]` request with no subject is `WouldDeny` with `dsr.subject_id_missing` (when `FailClosedOnMissingSubjectId`); the skip of the other requests is Dilemma D5 | Settled | The only option that equals the behavior and the issue's "decide equally": `ProcessingRestrictionPipelineBehavior.cs` lines 235-245, `DSRErrors.SubjectIdMissing` | adversarial-reviewer 2026-12-16 |
| C10 | A thrown extraction failure (a `[RestrictProcessing(SubjectIdProperty)]` naming a missing property, `ProcessingRestrictionPipelineBehavior.cs` line 279, or an unsupported id type in `SubjectIdConversion`) is an `Indeterminate` finding `dsr.dry_run.subject_extraction_failed` with the exception type name as detail; the behavior keeps throwing | Trivial | `AGENTS.md` section 3 ("Compliance and security gates fail closed": a lookup that cannot be answered denies); C5 (a collaborator exception is `Indeterminate`) | adversarial-reviewer 2026-12-16 |
| C11 | Delivery is, per module, an extraction pull request (the `*Requirement` class and the behavior edit, no behavior change, no public API) and an evaluator pull request, plus a README pull request; every pull request stays within 15 files and 1500 lines counted as insertions plus deletions with a margin; each pair merges after the Warn-removal child of its module (the same behavior file) and after the open fixes named in Prerequisites | Settled | Issue #5234 Alternatives Considered items 2 and 3; `AGENTS.md` section 11 (a worker's issue is one pull request of at most 15 files and 1500 lines); the child list of #3089 | adversarial-reviewer 2026-12-16 |
| C12 | No provider matrix, no property tests, no load tests, no benchmarks and no integration test file: an `.md` justification for integration, load and benchmark per module; decisions are table-driven | Settled | Issue #5234 Test Matrix and Provider Implementation Matrix; `AGENTS.md` section 5 (the database rule covers provider-dependent features) and section 9 (non-database features justify a skipped test type) | adversarial-reviewer 2026-12-16 |
| C13 | The tenant rule of the DSR evaluator mirrors the behavior: a `dsr.tenant_required` error from the service is `WouldDeny` with the existing code (behavior lines 203-210). GDPR reads no tenant. LawfulBasis reads none today; #1949 makes its reads use the ambient tenant, so #1949 is a required prerequisite of PR-2b (the extraction PR-2a touches no tenant code and does not wait for it), and PR-2b applies the same context/ambient comparison as D2 (constructor `IRequestContextAccessor`, code `lawfulbasis.dry_run.tenant_context_mismatch`, registration, tests) | Trivial | `ProcessingRestrictionPipelineBehavior.cs` lines 200-211; `DefaultLawfulBasisService.cs` line 479 (cache key without tenant today); issue #1949 Expected Behavior | adversarial-reviewer 2026-12-16 |

---

## Implementation Phases

### Delivery order and size

The pr-size gate counts insertions plus deletions and excludes nothing, and the extraction moves 150 to 300 lines out of each behavior (deleted there, added in the `*Requirement` file). Each module is therefore two pull requests: an extraction pull request `PR-na` (the `*Requirement` class and the behavior edit, no behavior change, no public API, so the existing behavior tests stay green and are the proof) and an evaluator pull request `PR-nb`; then one README pull request. Each builds and passes alone. The extraction merges after the module's Warn-removal child (the same behavior file); the evaluator merges after the extraction and after #3112 phase 1 (the contract). PR-na and PR-nb of a module both edit the module's coverage manifest (different entries): they merge in order, PR-na first, and PR-nb is rebased on it before it is pushed. If a measured size exceeds 1,400 lines, the tests of `PR-nb` split into a second pull request; nothing is added to a pull request already at 12 files.

| PR | Phase | Content | Files |
|----|-------|---------|-------|
| PR-1a | 1 | GDPR extraction (after #3105) | 5 |
| PR-1b | 1 | GDPR evaluator | 12 |
| PR-2a | 2 | LawfulBasis extraction (after #3104) | 5 |
| PR-2b | 2 | LawfulBasis evaluator | 12 |
| PR-3a | 3 | DataSubjectRights extraction (after #3103) | 5 |
| PR-3b | 3 | DataSubjectRights evaluator (after #2387) | 12 |
| PR-4 | 4 | Package READMEs of the three modules | 3 |

Phase 5 has no pull request (verification and finalization). In every phase, the PublicAPI lines, the coverage-manifest entries (after the measured per-flag run) and the changelog fragment go to `mechanical-fixer`; the `ServiceCollectionExtensions.cs` registration is written by the worker with its DI test; every new public type and member carries XML documentation (`<summary>`, `<param>`, `<returns>`, and the operator caveats of Phase 4 in `<remarks>` on the evaluator), which zero warnings (CS1591) enforces.

### Phase 1: GDPR Evaluator (pull requests PR-1a and PR-1b)

<details>
<summary><strong>Tasks</strong></summary>

PR-1a (extraction, 5 files) is tasks 1, 3 and 5a plus its manifest entries; PR-1b (evaluator, 12 files) is tasks 2, 4, 5 and 6.

1. **Create** `src/Encina.Compliance.GDPR/GDPRRequirement.cs` (`internal static class`): `Resolve(Type)` (the attribute lookup of the behavior, `ProcessingActivityAttribute` and `ProcessesPersonalDataAttribute`, cached in a `ConcurrentDictionary<Type, GDPRAttributeInfo?>`), `EvaluateAsync<TRequest>(TRequest request, IRequestContext context, IProcessingActivityRegistry registry, IGDPRComplianceValidator validator, GDPROptions options, CancellationToken cancellationToken)` returning `ValueTask<GDPRDecision>`, and `EvaluateAsync(object request, ...)` which dispatches to the generic method through a cached delegate per runtime type (C4). `GDPRDecision` is a `readonly record struct` with a `GDPRDecisionKind` (`NotApplicable`, `RegistryLookupFailed`, `UnregisteredBlocked`, `ValidatorFailed`, `NonCompliant`, `Compliant`), the `EncinaError?` of a denial, the looked-up `ProcessingActivity?`, the `ComplianceResult?` and an activity-registered flag (the behavior still logs from them; the evaluator reads only counts and enum names, C3). No logging, metrics or `System.Diagnostics.Activity` in this file (C3).
2. **Create** `src/Encina.Compliance.GDPR/GDPRDryRunEvaluator.cs` (`public sealed class GDPRDryRunEvaluator : IComplianceDryRunEvaluator`; constructor `(IProcessingActivityRegistry registry, IGDPRComplianceValidator validator, IOptions<GDPROptions> options)`, each argument checked with `ArgumentNullException.ThrowIfNull`; `Control` = `"gdpr"`; `EvaluateAsync(object request, IRequestContext context, CancellationToken cancellationToken)` maps the decision to one finding (table in Research) through `DryRunFinding.Create`; a collaborator exception becomes an `Indeterminate` finding as C5 says and a collaborator `Left` as Dilemma D6 (recommended option A: `WouldDeny` with the `Left`'s own code) (C6); XML documentation with the operator caveats in `<remarks>`).
3. **Modify** `src/Encina.Compliance.GDPR/GDPRCompliancePipelineBehavior.cs`: steps 1, 3, 4 and 6 to 7 call `GDPRRequirement` and map the decision to the same `Left` values, logs and counters as today (the existing behavior tests pass unchanged); the behavior keeps `RecordPassed`, `RecordFailed`, the `Activity` and the skip counter.
4. **Modify** `src/Encina.Compliance.GDPR/ServiceCollectionExtensions.cs` (`TryAddEnumerable` of the scoped evaluator next to the behavior registration at line 87), `src/Encina.Compliance.GDPR/PublicAPI.Unshipped.txt` and `.github/coverage-manifest/Encina.Compliance.GDPR.json` (per-file entries of the table in Research, each new file with `contract` added to its `defaultTests`) and add `changelog.d/5234-gdpr-dry-run-evaluator.added.md`: the `ServiceCollectionExtensions.cs` edit is the worker's, the other three go to `mechanical-fixer`. PR-1a edits the manifest for `GDPRRequirement.cs` and the behavior only and has no changelog fragment (no user-visible change).
5a. Tests of PR-1a: `tests/Encina.UnitTests/Compliance/GDPR/GDPRRequirementTests.cs` (the object overload dispatches with the runtime type; attribute resolution) and `tests/Encina.GuardTests/Compliance/GDPR/GDPRRequirementGuardTests.cs`; the existing `GDPRCompliancePipelineBehaviorTests` and its guard and contract siblings stay unchanged and green.
5. Tests of PR-1b: `tests/Encina.UnitTests/Compliance/GDPR/GDPRDryRunEvaluatorTests.cs` (every finding of the table; no attributes; registry `Left`; unregistered with `BlockUnregisteredProcessing` true and false; validator compliant, compliant with warnings, non-compliant, `Left`; a validator that switches on the static request type gets the runtime type; a throwing registry), `tests/Encina.UnitTests/Compliance/GDPR/GDPRDryRunRegistrationTests.cs` (provider built with `ValidateOnBuild` and `ValidateScopes`, evaluator resolved through `IEnumerable<IComplianceDryRunEvaluator>`, registration twice leaves one), `tests/Encina.GuardTests/Compliance/GDPR/GDPRDryRunEvaluatorGuardTests.cs` (null registry, validator, options, request, context), `tests/Encina.ContractTests/Compliance/GDPR/GDPRDryRunEvaluatorContractTests.cs` (the real behavior and the evaluator over the same registry, validator and options for each scenario: the finding code equals the behavior's `Left` code for every `WouldDeny` finding, and for an `Indeterminate` finding (D6 option A: only exceptions, the LawfulBasis registration-lookup outage, the D5 no-subject case, the D2 tenant mismatch and the DSR extraction failure) the behavior denies, except in the explicitly asserted scenarios where it proceeds (D5 no subject, D2 tenant mismatch) or throws (DSR extraction failure), so the behavior proceeds exactly when the report's `WouldDeny` flag is false (the DSR no-subject scenario of D5 is asserted explicitly); the registry is a hand-written fake that throws on `RegisterActivityAsync` and `UpdateActivityAsync`, and `GetAllActivitiesAsync` is not called either).
6. Justifications (not code): `tests/Encina.IntegrationTests/Compliance/GDPR/GDPRDryRunEvaluator.md`, `tests/Encina.LoadTests/Compliance/GDPR/GDPRDryRunEvaluator.md` and `tests/Encina.BenchmarkTests/Compliance/GDPR/GDPRDryRunEvaluator.md`, written in the format of `AGENTS.md` section 9 (operator-invoked, no provider-specific code, adequate coverage from unit, guard and contract tests).
7. Merge order: PR-1a after #3105 (WarnOnly removal in the same file); PR-1b after PR-1a and #3112 phase 1; #2409 may land before or after (the evaluator reads the same options).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT:
Encina (.NET 10, C# 14, pre-1.0). Issue #5234, plan docs/plans/dry-run-evaluators-gdpr-lawfulbasis-dsr-implementation-plan-5234.md, phase 1.
Prerequisites merged: #3112 phase 1 (IComplianceDryRunEvaluator, DryRunFinding, DryRunOutcome in core Encina) and #3105 (WarnOnly removed from GDPRCompliancePipelineBehavior).

TASK:
1. PR-1a: extract GDPRRequirement from GDPRCompliancePipelineBehavior (no behavior change). PR-1b: add GDPRDryRunEvaluator over it; register the evaluator scoped with TryAddEnumerable.
2. PublicAPI lines, coverage manifest entries and the changelog fragment through mechanical-fixer only (the ServiceCollectionExtensions registration is yours); unit, DI, guard and contract tests; three justification .md files.

KEY RULES:
- XML documentation on every new public type and member; zero warnings.
- Hand-written fakes that throw on every non-read member in the contract tests.
- The behavior's observable behavior must not change: same Left error objects, same logs and counters; existing tests stay green.
- The policy class has no logging, metrics or Activity; it never writes; call the validator with the runtime request type (cached MakeGenericMethod delegate).
- A collaborator exception is an Indeterminate finding in Right and a collaborator Left is a WouldDeny finding with the Left's own code (Dilemma D6 recommended option, pending the maintainer); never WouldAllow for an unanswered check; no EncinaError.Message, validator error string, subject or tenant value in a finding (counts and fixed tokens only).
- CRAP <= 10 on every added or changed method (split decisions into small methods; unit tests reach every branch); guard tests for every public constructor and method argument.

REFERENCE FILES:
- src/Encina.Compliance.GDPR/GDPRCompliancePipelineBehavior.cs, GDPRErrors.cs, ServiceCollectionExtensions.cs, Abstractions/IGDPRComplianceValidator.cs, Abstractions/IProcessingActivityRegistry.cs
- docs/plans/compliance-dry-run-implementation-plan-3112.md (phase 3 is the pattern)
```

</details>

---

### Phase 2: LawfulBasis Evaluator (pull requests PR-2a and PR-2b)

<details>
<summary><strong>Tasks</strong></summary>

PR-2a (extraction, 5 files) is tasks 1, 3 and 4a plus its manifest entries; PR-2b (evaluator, 12 files) is tasks 2, 3b, 4 and 5. Only PR-2b waits for #1949 (required): after it the registration reads depend on the ambient tenant; the extraction touches no tenant code, so PR-2a waits for #3104 only. A Consent-basis finding is meaningful only after #1920 (until then it reports `gdpr.consent_provider_not_registered`, as the behavior does, and the consent purposes are the RoPA purpose text).

1. **Create** `src/Encina.Compliance.LawfulBasis/LawfulBasisRequirement.cs` (`internal static class`): `Resolve(Type)` (the moved `ResolveAttributeInfo`: `LawfulBasisAttribute`, `ProcessingActivityAttribute`, `ProcessesPersonalDataAttribute`, conflict detection and priority, cached per type), `EvaluateAsync<TRequest>(TRequest request, IRequestContext context, ILawfulBasisService service, ILawfulBasisSubjectIdExtractor extractor, IConsentStatusProvider? consentProvider, LawfulBasisOptions options, CancellationToken cancellationToken)` returning `ValueTask<LawfulBasisDecision>`, the object overload with the cached generic delegate (C4), and the private steps `NoBasisDeclared`, `ConsentCheck` and `LiaCheck` (the moved bodies of the behavior, without logs or counters). `LawfulBasisDecision` is a `readonly record struct` with a kind (`NotApplicable`, `BasisDeclared`, `NotDeclared`, `RegistrationLookupFailed`, `ConsentProviderMissing`, `ConsentMissing`, `ConsentCheckFailed`, `LiaNotFound`, `LiaNotApproved`, `LiaCheckFailed`), the declared `GDPR.LawfulBasis?` and its source, the denial `EncinaError?`, the inner error code and the attribute-conflict flag.
2. **Create** `src/Encina.Compliance.LawfulBasis/LawfulBasisDryRunEvaluator.cs` (`public sealed class`, constructor `(ILawfulBasisService service, ILawfulBasisSubjectIdExtractor subjectIdExtractor, IRequestContextAccessor contextAccessor, IOptions<LawfulBasisOptions> options, IConsentStatusProvider? consentProvider = null)`; `Control` = `"lawfulbasis"`; one finding per evaluation, table in Research; the context/ambient tenant comparison of D2 and C13 sits immediately before the first service call and returns `lawfulbasis.dry_run.tenant_context_mismatch` as `Indeterminate`; XML documentation with the operator caveats in `<remarks>`).
3. **Modify** `src/Encina.Compliance.LawfulBasis/Pipeline/LawfulBasisValidationPipelineBehavior.cs` to call `LawfulBasisRequirement` and map the decision to the same `Left` and logs as today (the static `CachedAttributeInfo` field keeps its per-closed-generic caching by calling `Resolve(typeof(TRequest))` once). PR-2a edits this file and the manifest only.
3b. **Modify** (PR-2b) `src/Encina.Compliance.LawfulBasis/ServiceCollectionExtensions.cs` (`TryAddEnumerable` of the scoped evaluator near line 105, and `TryAddSingleton<IRequestContextAccessor, RequestContextAccessor>()` as DSR does at its line 98 when #1949 has not added it; written by the worker with its DI test), `src/Encina.Compliance.LawfulBasis/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.LawfulBasis.json` (each new file with `contract` in its `defaultTests`) and add `changelog.d/5234-lawfulbasis-dry-run-evaluator.added.md` (the last three through `mechanical-fixer`).
4a. Tests of PR-2a: `tests/Encina.UnitTests/Compliance/LawfulBasisModule/Pipeline/LawfulBasisRequirementTests.cs` (object overload dispatch with the runtime type; every attribute combination of the moved resolver) and `tests/Encina.GuardTests/Compliance/LawfulBasis/LawfulBasisRequirementGuardTests.cs`; the existing behavior tests stay unchanged and green.
4. Tests of PR-2b: `tests/Encina.UnitTests/Compliance/LawfulBasisModule/Pipeline/LawfulBasisDryRunEvaluatorTests.cs` (no attributes; marker only with `RequireDeclaredBasis` true and false; registry basis found, not found, lookup `Left`; each basis; Consent with provider missing, subject missing, valid, invalid, provider `Left`, `ValidateConsentForConsentBasis` false; LIA with reference blank, approved, not approved, lookup `Left`, `ValidateLIAForLegitimateInterests` false; attribute conflict; anonymous context; tenant mismatch, equal tenants and null-equals-empty), `tests/Encina.UnitTests/Compliance/LawfulBasisModule/Pipeline/LawfulBasisDryRunRegistrationTests.cs` (`ValidateOnBuild` and `ValidateScopes`; the registration called twice), `tests/Encina.GuardTests/Compliance/LawfulBasis/LawfulBasisDryRunEvaluatorGuardTests.cs` (null service, extractor, accessor, options, request, context; a null `consentProvider` is valid and yields the provider-missing denial for a Consent request), `tests/Encina.ContractTests/Compliance/LawfulBasis/LawfulBasisDryRunEvaluatorContractTests.cs` (behavior and evaluator agree for every scenario; the service is a hand-written fake that throws on every mutating member).
5. Justifications: `tests/Encina.IntegrationTests/Compliance/LawfulBasis/LawfulBasisDryRunEvaluator.md`, `tests/Encina.LoadTests/Compliance/LawfulBasis/LawfulBasisDryRunEvaluator.md`, `tests/Encina.BenchmarkTests/Compliance/LawfulBasis/LawfulBasisDryRunEvaluator.md`.
6. Merge order: PR-2a after #3104 (Warn and Disabled removal and the `TryAddEnumerable` switch in the same files); PR-2b after PR-2a, #1949 (required) and #3112 phase 1.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT:
Encina (.NET 10, C# 14, pre-1.0). Issue #5234, plan docs/plans/dry-run-evaluators-gdpr-lawfulbasis-dsr-implementation-plan-5234.md, phase 2.
Prerequisites merged: #3112 phase 1, #3104 (Warn and Disabled removed from LawfulBasisValidationPipelineBehavior; the registration uses TryAddEnumerable) and #1949 (tenant-aware reads).

TASK:
1. PR-2a: extract LawfulBasisRequirement from LawfulBasisValidationPipelineBehavior (no behavior change). PR-2b: add LawfulBasisDryRunEvaluator over it (with the context/ambient tenant comparison and its IRequestContextAccessor dependency); register it scoped with TryAddEnumerable.
2. PublicAPI lines, manifest entries and the changelog fragment through mechanical-fixer only (the ServiceCollectionExtensions registration is yours); unit, DI, guard and contract tests; three justification .md files.

KEY RULES:
- XML documentation on every new public type and member; zero warnings; contract tests use hand-written fakes that throw on every mutating member.
- A Consent-basis finding is meaningful only after #1920; until then it reports gdpr.consent_provider_not_registered as the behavior does.
- The behavior's observable behavior must not change: same Left error objects (GDPRErrors.*), same logs and counters; the per-closed-generic attribute cache stays.
- Policy code has no logging, metrics or Activity and never writes; the extractor is called with the runtime request type (cached MakeGenericMethod delegate).
- A failed registration lookup is Indeterminate (lawfulbasis.dry_run.registration_lookup_failed), not "not declared"; a consent or LIA lookup Left is a WouldDeny finding with the Left's own code (Dilemma D6 recommended option, pending the maintainer); never WouldAllow on an unanswered check.
- No subject id, LIA reference, request type name beyond the enum name of the basis, or EncinaError.Message in a finding; nullable consentProvider gets a valid-result guard test.
- CRAP <= 10 on every added or changed method; the moved ResolveAttributeInfo is covered by tests for every attribute combination.

REFERENCE FILES:
- src/Encina.Compliance.LawfulBasis/Pipeline/LawfulBasisValidationPipelineBehavior.cs, ServiceCollectionExtensions.cs, Services/DefaultLawfulBasisService.cs
- src/Encina.Compliance.GDPR/GDPRErrors.cs, Abstractions/IConsentStatusProvider.cs, Abstractions/ILawfulBasisSubjectIdExtractor.cs
```

</details>

---

### Phase 3: DataSubjectRights Evaluator (pull requests PR-3a and PR-3b)

<details>
<summary><strong>Tasks</strong></summary>

PR-3a (extraction, 5 files) is tasks 1, 3 and 4a plus its manifest entries; PR-3b (evaluator, 12 files) is tasks 2, 3b, 4 and 5.

1. **Create** `src/Encina.Compliance.DataSubjectRights/ProcessingRestrictionRequirement.cs` (`internal static class`): `Resolve(Type)` (the moved `ResolveAttributeInfo`, three attributes, `RestrictionAttributeInfo` kept private), `ExtractSubjectId<TRequest>(...)` (the moved extraction: explicit property, configuration error, then `IDataSubjectIdExtractor`), `EvaluateAsync<TRequest>(TRequest request, IRequestContext context, IDSRService service, IDataSubjectIdExtractor extractor, DataSubjectRightsOptions options, CancellationToken cancellationToken)` returning `ValueTask<RestrictionDecision>`, and the object overload with the cached generic delegate (C4). `RestrictionDecision` is a `readonly record struct` with a kind (`NotApplicable`, `SubjectMissingBlocked`, `CheckSkipped`, `NotRestricted`, `Restricted`, `TenantRequired`, `RestrictionUnknown`), the denial `EncinaError?` and the inner error code.
2. **Create** `src/Encina.Compliance.DataSubjectRights/DataSubjectRightsDryRunEvaluator.cs` (`public sealed class`, constructor `(IDSRService dsrService, IDataSubjectIdExtractor subjectIdExtractor, IRequestContextAccessor contextAccessor, IOptions<DataSubjectRightsOptions> options)`; `Control` = `"dsr"`; under D2 option A it compares `context.TenantId` with `contextAccessor.RequestContext?.TenantId` before calling the service after a subject is resolved and immediately before `HasActiveRestrictionAsync`, using the service's null-equals-empty normalization (`DefaultDSRService.cs` line 1066), and returns `dsr.dry_run.tenant_context_mismatch` as `Indeterminate` on a difference, so a request with no subject still reports `dsr.dry_run.subject_not_resolved` (D5); a thrown extraction failure is `dsr.dry_run.subject_extraction_failed`, C10; XML documentation with the operator caveats in `<remarks>`).
3. **Modify** `src/Encina.Compliance.DataSubjectRights/ProcessingRestrictionPipelineBehavior.cs` (steps 3 to 8 call the requirement; the static `CachedAttributeInfo` caching, logs, counters and `Activity` stay in the behavior; the behavior still throws for the extraction failures). PR-3a edits this file and the manifest only.
3b. **Modify** (PR-3b) `src/Encina.Compliance.DataSubjectRights/ServiceCollectionExtensions.cs` (`TryAddEnumerable` of the scoped evaluator next to the behavior registration at line 113; written by the worker with its DI test), `src/Encina.Compliance.DataSubjectRights/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.DataSubjectRights.json` (each new file with `contract` in its `defaultTests`; the existing per-file targets are kept) and `changelog.d/5234-dsr-dry-run-evaluator.added.md` (the last three through `mechanical-fixer`).
4a. Tests of PR-3a: `tests/Encina.UnitTests/Compliance/DataSubjectRights/ProcessingRestrictionRequirementTests.cs` (object overload dispatch; subject extraction paths; attribute resolution) and `tests/Encina.GuardTests/Compliance/DataSubjectRights/ProcessingRestrictionRequirementGuardTests.cs`; the existing behavior tests stay unchanged and green.
4. Tests of PR-3b: `tests/Encina.UnitTests/Compliance/DataSubjectRights/DataSubjectRightsDryRunEvaluatorTests.cs` (no attributes; each of the three attributes; explicit property; configured property that does not exist; subject missing for a `[RestrictProcessing]` request with `FailClosedOnMissingSubjectId` true and false; subject missing for the marker attributes; not restricted; restricted; `dsr.tenant_required`; store error; tenant mismatch; anonymous operator context), `tests/Encina.UnitTests/Compliance/DataSubjectRights/DataSubjectRightsDryRunRegistrationTests.cs` (`ValidateOnBuild` and `ValidateScopes`; registration twice), `tests/Encina.GuardTests/Compliance/DataSubjectRights/DataSubjectRightsDryRunEvaluatorGuardTests.cs`, `tests/Encina.ContractTests/Compliance/DataSubjectRights/DataSubjectRightsDryRunEvaluatorContractTests.cs` (behavior and evaluator agree on blocked, allowed, tenant-required, missing-subject, store-error scenarios; the `IDSRService` is a hand-written fake that throws on every mutating member; the D5 no-subject scenario is asserted explicitly).
5. Justifications: `tests/Encina.IntegrationTests/Compliance/DataSubjectRights/DataSubjectRightsDryRunEvaluator.md`, `tests/Encina.LoadTests/Compliance/DataSubjectRights/DataSubjectRightsDryRunEvaluator.md`, `tests/Encina.BenchmarkTests/Compliance/DataSubjectRights/DataSubjectRightsDryRunEvaluator.md`.
6. Merge order: PR-3a after #3103 (removal of `RestrictionEnforcementMode`, same file); PR-3b after PR-3a, #3112 phase 1 and #2387 (so the behavior and the evaluator agree on a store error: both deny).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT:
Encina (.NET 10, C# 14, pre-1.0). Issue #5234, plan docs/plans/dry-run-evaluators-gdpr-lawfulbasis-dsr-implementation-plan-5234.md, phase 3.
Prerequisites merged: #3112 phase 1, #3103 (Warn and Disabled removed from ProcessingRestrictionPipelineBehavior) and #2387 (a restriction store failure denies in the behavior).

TASK:
1. PR-3a: extract ProcessingRestrictionRequirement from ProcessingRestrictionPipelineBehavior (no behavior change). PR-3b: add DataSubjectRightsDryRunEvaluator over it; register it scoped with TryAddEnumerable.
2. PublicAPI lines, manifest entries and the changelog fragment through mechanical-fixer only (the ServiceCollectionExtensions registration is yours); unit, DI, guard and contract tests; three justification .md files.

KEY RULES:
- XML documentation on every new public type and member; zero warnings; contract tests use hand-written fakes that throw on every mutating member.
- No subject resolved is Indeterminate dsr.dry_run.subject_not_resolved (Dilemma D5 recommended option); the tenant comparison goes after subject resolution and before the service call.
- The behavior's observable behavior must not change; its existing targets (unit 100, guard 10, contract 76) never go down.
- DefaultDSRService reads the tenant from the ambient IRequestContextAccessor, not from the context argument: compare both and return Indeterminate dsr.dry_run.tenant_context_mismatch on a difference (Dilemma D2 recommended option; never set the ambient context).
- Call IDSRService.HasActiveRestrictionAsync only; the finding never carries the subject id; the default subject is the authenticated caller, so document that a request with no subject property checks the operator.
- Extraction failures (missing configured property, unsupported id type) are Indeterminate with the exception type name; fail closed; CRAP <= 10 per method; guard tests for every public constructor and method argument.

REFERENCE FILES:
- src/Encina.Compliance.DataSubjectRights/ProcessingRestrictionPipelineBehavior.cs, DefaultDataSubjectIdExtractor.cs, SubjectIdConversion.cs, DSRErrors.cs, ServiceCollectionExtensions.cs, Services/DefaultDSRService.cs
- src/Encina/Abstractions/IRequestContextAccessor.cs
```

</details>

---

### Phase 4: Package READMEs (pull request PR-4)

<details>
<summary><strong>Tasks</strong></summary>

1. Through `docs-writer`: one short section in each of `src/Encina.Compliance.GDPR/README.md`, `src/Encina.Compliance.LawfulBasis/README.md` and `src/Encina.Compliance.DataSubjectRights/README.md`: the evaluator, its `Control` id, the findings it reports (code list of Research), what it never does (writes, calls the handler) and the operator caveats (the default subject is the authenticated caller; the DSR evaluator needs the ambient context to carry the tenant; reads fill and use the services' caches; the application's own validator and consent provider are called and are assumed read-only; hosted services must have started so the registries are filled). Documentation never types coverage figures by hand. The guide, the ADR, `docs/INVENTORY.md` and `ROADMAP.md` lines belong to #3112 phase 5.
2. The PR waits for PR-1b, PR-2b and PR-3b merged (or lands with the last of them). The README text is documentation, so it goes through `docs-writer`, not the worker.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT:
Encina issue #5234, plan docs/plans/dry-run-evaluators-gdpr-lawfulbasis-dsr-implementation-plan-5234.md, phase 4. PR-1b, PR-2b and PR-3b merged.

TASK:
1. Ask docs-writer to add the evaluator section to the READMEs of Encina.Compliance.GDPR, Encina.Compliance.LawfulBasis and Encina.Compliance.DataSubjectRights.

KEY RULES:
- Follow .claude/skills/encina-docs/SKILL.md; identifiers must exist in src/; list every finding code of the plan's Research section; no hand-typed coverage figures; no private client names.

REFERENCE FILES:
- src/Encina.Compliance.GDPR/README.md, src/Encina.Compliance.LawfulBasis/README.md, src/Encina.Compliance.DataSubjectRights/README.md
```

</details>

---

### Phase 5: Cross-Cutting Integration, Observability and Finalization (no pull request)

<details>
<summary><strong>Tasks</strong></summary>

1. In each module pull request: build with zero warnings, including missing XML documentation on every new public type and member (`dotnet build --configuration Release`), run the five test projects for the touched packages (`dotnet test tests\Encina.UnitTests`, `tests\Encina.GuardTests`, `tests\Encina.ContractTests`) with `--collect "XPlat Code Coverage"`, run `dotnet run --file .github/scripts/coverage-report.cs -- --input artifacts/coverage --output artifacts/coverage-report` and `--check-justifications`, and report measured per-file coverage against the targets of Research in the PR body.
2. Produce the local CRAP table for the changed methods (`.github/scripts/` crap tooling as in `docs/engineering/crap-gate-design.md`); every added or changed method at or below 10.
3. Confirm the matrix: Validation and Multi-tenancy are the only integrated functions; no `[LoggerMessage]` and no EventId is added by any pull request (the `EventIdRanges.cs` file is untouched).
4. Open the follow-up issues of Next Steps.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```text
CONTEXT:
Encina issue #5234, plan docs/plans/dry-run-evaluators-gdpr-lawfulbasis-dsr-implementation-plan-5234.md, phase 5. Run inside each module pull request before it is pushed.

TASK:
1. Build with zero warnings; run unit, guard and contract tests; measure per-file coverage and the CRAP table.
2. Report measured values against the per-file targets of the plan; list any method above CRAP 10.

KEY RULES:
- Never lower a target in .github/coverage-manifest; no push before every applicable flag reaches its target.
- No new [LoggerMessage]; no EventId claimed.

REFERENCE FILES:
- docs/testing/coverage-measurement-methodology.md, docs/engineering/crap-gate-design.md, .github/coverage-manifest/
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Provision | Use in this feature |
|--------|-----------|---------------------|
| GDPR Article 30 | Records of processing activities | The check of `gdpr.unregistered_activity` in the GDPR evaluator |
| GDPR Article 6(1) and recital 47 | Lawful basis; legitimate interests assessment | The declaration, consent and LIA checks of the LawfulBasis evaluator |
| GDPR Article 18(2) | Restriction of processing | The check of `dsr.restriction_active` in the DSR evaluator |
| #3089 and SPEC-002 DEC-006 | A compliance control is never optional; gates fail closed | The reason the report treats an unanswerable check as a denial |
| ADR-018 | Cross-cutting integration check | The 12-function matrix below |
| #3112 plan | Contract, service, `Indeterminate` semantics, finding fields | Names and semantics this plan implements |
| `AGENTS.md` sections 3, 7 and 9 | Fail closed; no message in output; EventIds; tests execute real code | C5, C6, C8, the no-EventId decision and the contract tests |

### Pipeline behavior analysis (read on `origin/main`, whole files)

**GDPR (`src/Encina.Compliance.GDPR/GDPRCompliancePipelineBehavior.cs`)**

| Question | Answer |
|----------|--------|
| Order of checks | Attributes (lines 102-113); none: skip (116-124); registry lookup (132-134), `Left` fails (137-142); unregistered activity, fails only when `GDPROptions.BlockUnregisteredProcessing` (147-157); validator (163-165), `Left` fails (168-173); non-compliant fails when `EnforcementMode` is `Enforce` (178-187, the `WarnOnly` branch 189-193 goes with #3105); warnings and the Article 5(2) log (197-206); `nextStep` (210) |
| Attributes that trigger it | `ProcessingActivityAttribute` or `ProcessesPersonalDataAttribute` on the request type (lines 104-110) |
| Collaborators | `IProcessingActivityRegistry.GetActivityByRequestTypeAsync` (read), `IGDPRComplianceValidator.ValidateAsync<TRequest>` (application code, default `DefaultGDPRComplianceValidator` always compliant), `GDPROptions` |
| Writes | Logs, `GDPRDiagnostics` counters (lines 119, 221-224, 237-239) and the `Activity`; no store write. The application's validator is user code and could write: documented, not controllable (C8 tests use a read-only substitute) |
| After the handler | Nothing: `nextStep()` is the last statement (line 210). No response check exists, so no `NotApplicable`-for-response case arises |
| Without HTTP context, tenant or principal | The behavior reads none of them; it only passes `context` to the validator (line 164). The evaluator therefore needs no context of its own |
| Mode branches removed by #3105 | `EnforcementMode` and `WarnOnly` (lines 182-193); `BlockUnregisteredProcessing` stays (its default and the default validator are #2409) |

**LawfulBasis (`src/Encina.Compliance.LawfulBasis/Pipeline/LawfulBasisValidationPipelineBehavior.cs`)**

| Question | Answer |
|----------|--------|
| Order of checks | `Disabled`: no-op (106-109); no attributes: skip (115-119); basis not declared (126-131) goes to `HandleNoBasisDeclaredAsync` (176-223): `RequireDeclaredBasis` false passes (182-186), registration lookup by `AssemblyQualifiedName` (189-192), a `Left` is read as "none" (194-198), none: `gdpr.lawful_basis_not_declared` (210-223); declared basis (133): the conflict is only logged (136-139); `Consent` when `ValidateConsentForConsentBasis` (147-150): provider missing (237-242), subject from the extractor (245-253), `CheckConsentAsync` (259-261), no valid consent or `Left` (263-286); `LegitimateInterests` when `ValidateLIAForLegitimateInterests` (152-154): blank reference (298-304), `HasApprovedLIAAsync` (308-310), not approved or `Left` (312-335); any other basis passes (156); `nextStep` (169) |
| Attributes that trigger it | `LawfulBasisAttribute` (priority), `ProcessingActivityAttribute`, `ProcessesPersonalDataAttribute` (lines 386-437) |
| Collaborators | `ILawfulBasisService` (read members only), `ILawfulBasisSubjectIdExtractor` (default returns `context.UserId`, `ILawfulBasisSubjectIdExtractor.cs` line 59), optional `IConsentStatusProvider` (no implementation in `src/`, finding 6, #1920), `LawfulBasisOptions` |
| Writes | Logs, `LawfulBasisDiagnostics` counters and `Activity` in the behavior; through the service, a cache fill on a read (`DefaultLawfulBasisService.cs` lines 500 and 595, TTL line 41); no store write |
| After the handler | Nothing (`nextStep()` at lines 108, 118, 185, 206, 222 and 169 is always the last statement of its path) |
| Without HTTP context, tenant or principal | No tenant is read (the registration queries ignore `TenantId`, #1949). An anonymous context has a null `UserId`, so a Consent request is denied (`gdpr.consent_not_found`): fail closed |
| Mode branches removed by #3104 | `Disabled` (106-109), `Warn` in `ApplyEnforcement` (342-352); `RequireDeclaredBasis`, `ValidateConsentForConsentBasis` and `ValidateLIAForLegitimateInterests` are not mode branches and stay |

**DataSubjectRights (`src/Encina.Compliance.DataSubjectRights/ProcessingRestrictionPipelineBehavior.cs`)**

| Question | Answer |
|----------|--------|
| Order of checks | `Disabled`: no-op (138-142); no attributes: skip (147-151); subject extraction (156, 263-287); blank subject: `HandleMissingSubjectIdAsync` (161-165, 229-257): `[RestrictProcessing]` with `FailClosedOnMissingSubjectId` fails in `Block` (235-245), otherwise skip; `HasActiveRestrictionAsync` (168-170); not restricted: proceed (175-181); restricted: `dsr.restriction_active` (184-190); `Left`: `dsr.tenant_required` fails in `Block` (203-211), any other `Left` proceeds (213-219, #2387); `nextStep` is the last statement of each path |
| Attributes that trigger it | `RestrictProcessingAttribute`, `ProcessesPersonalDataAttribute` or `ProcessingActivityAttribute` (lines 320-331) |
| Collaborators | `IDSRService.HasActiveRestrictionAsync` (`DefaultDSRService.cs` lines 945-996: tenant at 952, cache read 963, Marten read-model query 969, cache write 985), `IDataSubjectIdExtractor` (default falls back to `context.UserId`, `DefaultDataSubjectIdExtractor.cs` line 74), `DataSubjectRightsOptions` |
| Writes | Logs, counters and `Activity` in the behavior; through the service, a tenant-scoped cache write (`DefaultDSRService.cs` line 985, TTL 1 minute); no store write |
| After the handler | Nothing |
| Without HTTP context, tenant or principal | The service resolves the tenant from the ambient `IRequestContextAccessor` (`DefaultDSRService.cs` line 137): missing tenant in a multi-tenant application returns `dsr.tenant_required` (`TryResolveTenantScope`, line 1074); an anonymous caller with no subject property has a null subject: `dsr.subject_id_missing` for `[RestrictProcessing]` |
| Mode branches removed by #3103 | `RestrictionEnforcementMode` `Disabled` (138-142), `Warn` (240-250, 308-313), the `Block` test at 204 and 297 |

### Findings the evaluators report (every code)

Existing codes are the module's own and are built with the same `GDPRErrors`, `DSRErrors` factory the behavior uses; the finding takes `Code` and `Category` from `GetCode()` and `GetCategory()` of that error. `*.dry_run.*` codes are new and carry category `Internal`.

| Control | Outcome | Code | Source in the behavior |
|---------|---------|------|------------------------|
| `gdpr` | `NotApplicable` | `gdpr.dry_run.not_applicable` (new) | no attribute (line 116) |
| `gdpr` | `WouldDeny` | `gdpr.unregistered_activity` | line 151, `BlockUnregisteredProcessing` |
| `gdpr` | `WouldDeny` | `gdpr.registry_lookup_failed` (D6 option A) | lines 137-142; detail: inner error code |
| `gdpr` | `WouldDeny` | `gdpr.compliance_validation_failed` | lines 178-187; detail `errors=<n>` |
| `gdpr` | `WouldDeny` | the validator `Left`'s own code (`encina.unknown` when none; D6 option A; under C the same code with outcome `Indeterminate`) | lines 168-173 |
| `gdpr` | `WouldAllow` | `gdpr.dry_run.compliant` (new) | line 208; detail `warnings=<n>` and `activity=registered` or `activity=unregistered_tolerated` |
| `lawfulbasis` | `NotApplicable` | `lawfulbasis.dry_run.not_applicable` (new) | line 115 |
| `lawfulbasis` | `WouldDeny` | `gdpr.lawful_basis_not_declared` | line 210 |
| `lawfulbasis` | `Indeterminate` | `lawfulbasis.dry_run.registration_lookup_failed` (new) | lines 194-198 |
| `lawfulbasis` | `WouldDeny` | `gdpr.consent_provider_not_registered` | line 239 |
| `lawfulbasis` | `WouldDeny` | `gdpr.consent_not_found` | lines 248 and 274 |
| `lawfulbasis` | `WouldDeny` | the consent provider `Left`'s own code (D6 option A; under C the same code with outcome `Indeterminate`) | lines 280-286 |
| `lawfulbasis` | `WouldDeny` | `gdpr.lia_not_found` | line 300 |
| `lawfulbasis` | `WouldDeny` | `gdpr.lia_not_approved` | line 323 |
| `lawfulbasis` | `WouldDeny` | the LIA lookup `Left`'s own code (D6 option A; under C the same code with outcome `Indeterminate`) | lines 329-335 |
| `lawfulbasis` | `WouldAllow` | `lawfulbasis.dry_run.basis_declared` (new) | line 169; detail `basis=<enum name>`, `source=attribute` or `registry`, `attribute_conflict=true` when detected, `consent_check=disabled` or `lia_check=disabled` when the option skips it |
| `dsr` | `NotApplicable` | `dsr.dry_run.not_applicable` (new) | line 147 |
| `dsr` | `WouldDeny` | `dsr.subject_id_missing` | lines 240-244 |
| `dsr` | `Indeterminate` | `dsr.dry_run.subject_not_resolved` (new, D5 option B; under A it is `WouldAllow` `dsr.dry_run.check_skipped`) | lines 252-256; detail `reason=no_subject` |
| `gdpr`, `lawfulbasis`, `dsr` | `Indeterminate` | `gdpr.dry_run.collaborator_threw`, `lawfulbasis.dry_run.collaborator_threw`, `dsr.dry_run.collaborator_threw` (new) | a collaborator threw (not cancellation); detail: exception type name |
| `lawfulbasis` | `WouldAllow` | `lawfulbasis.dry_run.basis_not_required` (new) | lines 182-186 (`RequireDeclaredBasis` false, no basis) |
| `lawfulbasis` | `Indeterminate` | `lawfulbasis.dry_run.tenant_context_mismatch` (new, after #1949) | context tenant differs from the ambient tenant, as D2 |
| `dsr` | `WouldDeny` | `dsr.restriction_active` | lines 184-190 |
| `dsr` | `WouldAllow` | `dsr.dry_run.not_restricted` (new) | lines 175-181 |
| `dsr` | `WouldDeny` | `dsr.tenant_required` | lines 203-211 |
| `dsr` | `WouldDeny` | the same error the behavior returns after #2387 (D6 option A, valid because PR-3b merges after #2387, which makes the behavior deny; before #2387 the behavior proceeds, so the row would be `Indeterminate` `dsr.dry_run.restriction_unknown`; under option C the same code with outcome `Indeterminate`) | lines 213-219 |
| `dsr` | `Indeterminate` | `dsr.dry_run.tenant_context_mismatch` (new, D2 option A) | context tenant differs from the ambient tenant |
| `dsr` | `Indeterminate` | `dsr.dry_run.subject_extraction_failed` (new) | line 279 and `SubjectIdConversion`; detail: exception type name |

The detail tokens make no claim about caching: the evaluator cannot know whether a cache was enabled or hit (D4).

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `GDPRCompliancePipelineBehavior` | `src/Encina.Compliance.GDPR/GDPRCompliancePipelineBehavior.cs` | Source of the decision code extracted into a shared policy class |
| `IProcessingActivityRegistry` (`GetActivityByRequestTypeAsync`) | `src/Encina.Compliance.GDPR/Abstractions/IProcessingActivityRegistry.cs` | Read-only RoPA lookup by request type |
| `IGDPRComplianceValidator` | `src/Encina.Compliance.GDPR/Abstractions/IGDPRComplianceValidator.cs` | Application validator, called with the runtime request type |
| `LawfulBasisValidationPipelineBehavior` | `src/Encina.Compliance.LawfulBasis/Pipeline/LawfulBasisValidationPipelineBehavior.cs` | Source of the Article 6 decision code |
| `ILawfulBasisService` (`GetRegistrationByRequestTypeAsync`, `HasApprovedLIAAsync`) | `src/Encina.Compliance.LawfulBasis/Abstractions/ILawfulBasisService.cs` | Read-only registration and legitimate-interests-assessment lookups |
| `IConsentStatusProvider` | `src/Encina.Compliance.GDPR/Abstractions/IConsentStatusProvider.cs` | Read-only consent status check for the Consent basis |
| `ProcessingRestrictionPipelineBehavior` | `src/Encina.Compliance.DataSubjectRights/ProcessingRestrictionPipelineBehavior.cs` | Source of the Article 18 decision code |
| `IDSRService` (`HasActiveRestrictionAsync`) | `src/Encina.Compliance.DataSubjectRights/Abstractions/IDSRService.cs` | Read-only restriction lookup scoped by the ambient tenant |
| `IDataSubjectIdExtractor` and `SubjectIdConversion` | `src/Encina.Compliance.DataSubjectRights/Abstractions/IDataSubjectIdExtractor.cs` | Resolve the data subject of the request |
| `IRequestContextAccessor` | `src/Encina/Abstractions/IRequestContextAccessor.cs` | Ambient context the DSR service reads its tenant from (D2) |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Compliance.GDPR`, `Encina.Compliance.LawfulBasis`, `Encina.Compliance.DataSubjectRights` | none | No new `[LoggerMessage]` code: findings are returned data (register row C3); no block of `docs/engineering/eventid-block-registry.md` and no line of `src/Encina/Diagnostics/EventIdRanges.cs` is claimed or changed. The behaviors keep their existing EventIds; the Warn-removal children delete the unused ones |

### Estimated File Count

| PR | Content | New src | Changed src | New tests | Edited tests | Manifest | Other | File count | Lines (est.) |
|----|---------|---------|-------------|-----------|--------------|----------|-------|------------|--------------|
| PR-1a | GDPR extraction | 1 | 1 (behavior) | 2 | 0 | 1 | 0 | 5 | ~600 |
| PR-1b | GDPR evaluator | 1 | 2 (`ServiceCollectionExtensions.cs`, `PublicAPI.Unshipped.txt`) | 4 | 0 | 1 | 4 (changelog, three justification `.md`) | 12 | ~1,100 |
| PR-2a | LawfulBasis extraction | 1 | 1 | 2 | 0 | 1 | 0 | 5 | ~950 |
| PR-2b | LawfulBasis evaluator | 1 | 2 | 4 | 0 | 1 | 4 | 12 | ~1,250 |
| PR-3a | DataSubjectRights extraction | 1 | 1 | 2 | 0 | 1 | 0 | 5 | ~950 |
| PR-3b | DataSubjectRights evaluator | 1 | 2 | 4 | 0 | 1 | 4 | 12 | ~1,250 |
| PR-4 | READMEs | 0 | 0 | 0 | 0 | 0 | 3 (READMEs) | 3 | ~90 |
| **Total** | | **6** | **9** | **18** | **0** | **6** | **15** | **54** | **~6,190** |

Columns sum: 6 + 9 + 18 + 0 + 6 + 15 = 54 = 3 x 5 + 3 x 12 + 3. Lines count insertions plus deletions (the pr-size gate excludes nothing): an extraction pull request is the new `*Requirement` file (150 to 300 lines) plus the same amount deleted from the behavior plus its tests; the largest row is about 1,250 of 1,500 and the largest file count is 12 of 15, so a margin of 17 percent on lines and 3 files remains. The estimates are recounted with `git diff --shortstat` when each pull request is briefed. Existing tests are not edited: the behaviors keep their constructors, a grep of `tests` on `origin/main` finds the behavior tests `GDPRCompliancePipelineBehaviorTests`, `LawfulBasisValidationPipelineBehaviorTests`, `ProcessingRestrictionPipelineBehaviorTests`, their guard and contract siblings, and none changes. `IComplianceDryRunEvaluator` is new in #3112, so no existing implementer or `new X(` site of it changes.

### Pull Request Split

| PR | Files | Lines |
|----|-------|-------|
| PR-1a | `src/Encina.Compliance.GDPR/GDPRRequirement.cs`, `src/Encina.Compliance.GDPR/GDPRCompliancePipelineBehavior.cs`, `.github/coverage-manifest/Encina.Compliance.GDPR.json`, `tests/Encina.UnitTests/Compliance/GDPR/GDPRRequirementTests.cs`, `tests/Encina.GuardTests/Compliance/GDPR/GDPRRequirementGuardTests.cs` | 600 |
| PR-1b | `src/Encina.Compliance.GDPR/GDPRDryRunEvaluator.cs`, `src/Encina.Compliance.GDPR/ServiceCollectionExtensions.cs`, `src/Encina.Compliance.GDPR/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.GDPR.json`, `changelog.d/5234-gdpr-dry-run-evaluator.added.md`, `tests/Encina.UnitTests/Compliance/GDPR/GDPRDryRunEvaluatorTests.cs`, `tests/Encina.UnitTests/Compliance/GDPR/GDPRDryRunRegistrationTests.cs`, `tests/Encina.GuardTests/Compliance/GDPR/GDPRDryRunEvaluatorGuardTests.cs`, `tests/Encina.ContractTests/Compliance/GDPR/GDPRDryRunEvaluatorContractTests.cs`, `tests/Encina.IntegrationTests/Compliance/GDPR/GDPRDryRunEvaluator.md`, `tests/Encina.LoadTests/Compliance/GDPR/GDPRDryRunEvaluator.md`, `tests/Encina.BenchmarkTests/Compliance/GDPR/GDPRDryRunEvaluator.md` | 1100 |
| PR-2a | `src/Encina.Compliance.LawfulBasis/LawfulBasisRequirement.cs`, `src/Encina.Compliance.LawfulBasis/Pipeline/LawfulBasisValidationPipelineBehavior.cs`, `.github/coverage-manifest/Encina.Compliance.LawfulBasis.json`, `tests/Encina.UnitTests/Compliance/LawfulBasisModule/Pipeline/LawfulBasisRequirementTests.cs`, `tests/Encina.GuardTests/Compliance/LawfulBasis/LawfulBasisRequirementGuardTests.cs` | 950 |
| PR-2b | `src/Encina.Compliance.LawfulBasis/LawfulBasisDryRunEvaluator.cs`, `src/Encina.Compliance.LawfulBasis/ServiceCollectionExtensions.cs`, `src/Encina.Compliance.LawfulBasis/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.LawfulBasis.json`, `changelog.d/5234-lawfulbasis-dry-run-evaluator.added.md`, `tests/Encina.UnitTests/Compliance/LawfulBasisModule/Pipeline/LawfulBasisDryRunEvaluatorTests.cs`, `tests/Encina.UnitTests/Compliance/LawfulBasisModule/Pipeline/LawfulBasisDryRunRegistrationTests.cs`, `tests/Encina.GuardTests/Compliance/LawfulBasis/LawfulBasisDryRunEvaluatorGuardTests.cs`, `tests/Encina.ContractTests/Compliance/LawfulBasis/LawfulBasisDryRunEvaluatorContractTests.cs`, `tests/Encina.IntegrationTests/Compliance/LawfulBasis/LawfulBasisDryRunEvaluator.md`, `tests/Encina.LoadTests/Compliance/LawfulBasis/LawfulBasisDryRunEvaluator.md`, `tests/Encina.BenchmarkTests/Compliance/LawfulBasis/LawfulBasisDryRunEvaluator.md` | 1250 |
| PR-3a | `src/Encina.Compliance.DataSubjectRights/ProcessingRestrictionRequirement.cs`, `src/Encina.Compliance.DataSubjectRights/ProcessingRestrictionPipelineBehavior.cs`, `.github/coverage-manifest/Encina.Compliance.DataSubjectRights.json`, `tests/Encina.UnitTests/Compliance/DataSubjectRights/ProcessingRestrictionRequirementTests.cs`, `tests/Encina.GuardTests/Compliance/DataSubjectRights/ProcessingRestrictionRequirementGuardTests.cs` | 950 |
| PR-3b | `src/Encina.Compliance.DataSubjectRights/DataSubjectRightsDryRunEvaluator.cs`, `src/Encina.Compliance.DataSubjectRights/ServiceCollectionExtensions.cs`, `src/Encina.Compliance.DataSubjectRights/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.DataSubjectRights.json`, `changelog.d/5234-dsr-dry-run-evaluator.added.md`, `tests/Encina.UnitTests/Compliance/DataSubjectRights/DataSubjectRightsDryRunEvaluatorTests.cs`, `tests/Encina.UnitTests/Compliance/DataSubjectRights/DataSubjectRightsDryRunRegistrationTests.cs`, `tests/Encina.GuardTests/Compliance/DataSubjectRights/DataSubjectRightsDryRunEvaluatorGuardTests.cs`, `tests/Encina.ContractTests/Compliance/DataSubjectRights/DataSubjectRightsDryRunEvaluatorContractTests.cs`, `tests/Encina.IntegrationTests/Compliance/DataSubjectRights/DataSubjectRightsDryRunEvaluator.md`, `tests/Encina.LoadTests/Compliance/DataSubjectRights/DataSubjectRightsDryRunEvaluator.md`, `tests/Encina.BenchmarkTests/Compliance/DataSubjectRights/DataSubjectRightsDryRunEvaluator.md` | 1250 |
| PR-4 | `src/Encina.Compliance.GDPR/README.md`, `src/Encina.Compliance.LawfulBasis/README.md`, `src/Encina.Compliance.DataSubjectRights/README.md` | 90 |

New files: `tests/Encina.UnitTests/Compliance/GDPR/GDPRRequirementTests.cs`, `tests/Encina.GuardTests/Compliance/GDPR/GDPRRequirementGuardTests.cs`, `tests/Encina.UnitTests/Compliance/LawfulBasisModule/Pipeline/LawfulBasisRequirementTests.cs`, `tests/Encina.GuardTests/Compliance/LawfulBasis/LawfulBasisRequirementGuardTests.cs`, `tests/Encina.UnitTests/Compliance/DataSubjectRights/ProcessingRestrictionRequirementTests.cs`, `tests/Encina.GuardTests/Compliance/DataSubjectRights/ProcessingRestrictionRequirementGuardTests.cs`, `src/Encina.Compliance.GDPR/GDPRRequirement.cs`, `src/Encina.Compliance.GDPR/GDPRDryRunEvaluator.cs`, `src/Encina.Compliance.LawfulBasis/LawfulBasisRequirement.cs`, `src/Encina.Compliance.LawfulBasis/LawfulBasisDryRunEvaluator.cs`, `src/Encina.Compliance.DataSubjectRights/ProcessingRestrictionRequirement.cs`, `src/Encina.Compliance.DataSubjectRights/DataSubjectRightsDryRunEvaluator.cs`

New types: `GDPRRequirement`, `GDPRDryRunEvaluator`, `LawfulBasisRequirement`, `LawfulBasisDryRunEvaluator`, `ProcessingRestrictionRequirement`, `DataSubjectRightsDryRunEvaluator`

The contract types below are created by #3112 (phase 1, folder `src/Encina/Compliance/DryRun/`), not by this plan; they are listed only so the plan checker knows them, and every one of them is a prerequisite:

New types: `ComplianceDryRunService`

### Coverage targets (per flag, per file)

The targets below are proposals for the new and touched files; each pull request measures them (commands in Phase 5) and reports the measured values; a target is raised to the largest multiple of 5 below the measured value when it is higher, and no existing target is lowered.

Current targets `Encina.Compliance.GDPR`: unit 70, guard 20, contract 15, property 15

Current targets `Encina.Compliance.LawfulBasis`: unit 70, guard 20, contract 15, property 15

Current targets `Encina.Compliance.DataSubjectRights`: unit 70, guard 20, contract 15, property 15, integration 65

Current targets `cov:Encina.Compliance.DataSubjectRights/ProcessingRestrictionPipelineBehavior.cs`: unit 100, guard 10, contract 76

Current targets `cov:Encina.Compliance.DataSubjectRights/ServiceCollectionExtensions.cs`: unit 100, guard 100

The behavior files of GDPR and LawfulBasis and their `ServiceCollectionExtensions.cs` have no per-file entry today (the package targets above apply by default), so the entries below are new.

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
Each 0 below has its reason in the row or in the legend: **P0** = property 0 (decisions are table-driven, the issue's Test Matrix marks PropertyTests No); **I0** = integration 0 (the file touches no store; the evaluator calls the module's service, whose Marten path the existing integration suite of the service covers, and the justification `.md` of the evaluator pull request says so); **C0** = contract 0 (the file has no behavior a contract test can compare). Guard values are the 15 to 40 range the manifests show for whole files (`GDPRErrors.cs` 26, `ProcessingRestrictionPipelineBehavior.cs` 10); each pull request sets the value at the measured level, never below what it proposes here.

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `Encina.Compliance.GDPR/GDPRRequirement.cs` | 95 | 20 | 40 | 0 | 0 | Decision table driven by the unit tests; guard reaches the argument checks; the contract test drives it through the behavior; P0, I0 |
| `Encina.Compliance.GDPR/GDPRDryRunEvaluator.cs` | 95 | 30 | 70 | 0 | 0 | Every finding of the table is unit tested, guard covers the constructor and both method arguments, the contract test compares it with the behavior; P0, I0 |
| `Encina.Compliance.GDPR/GDPRCompliancePipelineBehavior.cs` | 90 | 10 | 35 | 0 | 0 | `Handle` keeps its mapping, logging and counters; the decision lines moved to the requirement; set at measured (the DSR behavior holds unit 100 with the same tests); P0, I0 |
| `Encina.Compliance.GDPR/ServiceCollectionExtensions.cs` | 85 | 40 | 0 | 0 | 0 | The DI test covers the registration, the guard test the null argument; C0, P0, I0 |
| `Encina.Compliance.LawfulBasis/LawfulBasisRequirement.cs` | 95 | 20 | 40 | 0 | 0 | Every basis, consent and LIA path and every attribute combination of the moved resolver are unit tested; P0, I0 |
| `Encina.Compliance.LawfulBasis/LawfulBasisDryRunEvaluator.cs` | 95 | 30 | 70 | 0 | 0 | Each finding of the table and the tenant comparison; guard covers the constructor (a null `consentProvider` is valid) and both method arguments; P0, I0 |
| `Encina.Compliance.LawfulBasis/Pipeline/LawfulBasisValidationPipelineBehavior.cs` | 90 | 10 | 35 | 0 | 0 | The mapping and observability remain in the behavior; decision code is covered through the requirement; set at measured; P0, I0 |
| `Encina.Compliance.LawfulBasis/ServiceCollectionExtensions.cs` | 85 | 40 | 0 | 0 | 0 | The DI test covers the registration (including the accessor) and the double-registration case; C0, P0, I0 |
| `Encina.Compliance.DataSubjectRights/ProcessingRestrictionRequirement.cs` | 95 | 20 | 40 | 0 | 0 | Subject extraction paths (explicit property, missing property, extractor), restriction outcomes and tenant outcomes are unit tested; P0, I0 |
| `Encina.Compliance.DataSubjectRights/DataSubjectRightsDryRunEvaluator.cs` | 95 | 30 | 70 | 0 | 0 | Each finding of the table, the tenant comparison of D2 and the extraction failures; guard covers constructor and method arguments; P0, I0 |
| `Encina.Compliance.DataSubjectRights/ProcessingRestrictionPipelineBehavior.cs` | 100 | 10 | 76 | 0 | 0 | The current targets are kept; the file shrinks and its remaining lines stay reachable at the same level; P0, I0 |
| `Encina.Compliance.DataSubjectRights/ServiceCollectionExtensions.cs` | 100 | 100 | 0 | 0 | 0 | The current targets are kept; one more registration line is covered by the DI test; C0, P0, I0 |

The coverage-manifest entries of the new files add `contract` to their `defaultTests` (the default rule for `*.cs` is unit and guard), so the contract flag counts their lines.

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
You are implementing issue #5234 - the compliance dry-run evaluators of GDPR, LawfulBasis and DataSubjectRights - in six module
pull requests (an extraction PR-na and an evaluator PR-nb per module) and a README pull request (PR-4). Each PR-na merges after the
Warn-removal child of its module (#3105, #3104, #3103); each PR-nb after its PR-na and #3112 phase 1 (the
contract); PR-2b also after #1949 and PR-3b also after #2387.

PROJECT CONTEXT:
- Encina .NET 10 / C# 14, pre-1.0, no [Obsolete], no compatibility layers. Edit with Edit/Write only; PublicAPI, manifests and
  changelog fragments through mechanical-fixer; READMEs through docs-writer.
- The dry-run never dispatches the request, never writes, and never becomes a runtime mode; it reuses each module's policy code
  through an internal static requirement class that the behavior and the evaluator both call.
- Nothing of #3112 is on main until its phase 1 merges: use its names (IComplianceDryRunEvaluator, DryRunFinding.Create,
  DryRunOutcome) exactly as in docs/plans/compliance-dry-run-implementation-plan-3112.md.

IMPLEMENTATION OVERVIEW:
1. PR-1a / PR-1b: GDPRRequirement extraction, then GDPRDryRunEvaluator (Control "gdpr").
2. PR-2a / PR-2b: LawfulBasisRequirement extraction, then LawfulBasisDryRunEvaluator (Control "lawfulbasis"; compares the context tenant with the ambient one).
3. PR-3a / PR-3b: ProcessingRestrictionRequirement extraction, then DataSubjectRightsDryRunEvaluator (Control "dsr"; compares the context tenant with the ambient one).
4. PR-4: README sections (docs-writer).
5. Each PR-nb: evaluator registered scoped with TryAddEnumerable; unit, DI, guard and contract tests with hand-written fakes; integration, load and benchmark justification .md files; PublicAPI, manifest and changelog through mechanical-fixer only; XML documentation on every new public member.

KEY PATTERNS:
- Fail closed: a collaborator exception (collaborator_threw, not cancellation) is an Indeterminate finding returned in Right, a collaborator Left is a WouldDeny finding with its own code (Dilemma D6 recommended option, pending the maintainer); Indeterminate counts as a denial; never WouldAllow for an unanswered check.
- Findings carry only a code, a category, an outcome and fixed-token detail (counts, enum names, inner error codes, exception type names): never EncinaError.Message, validator error strings, subject, user, tenant or claim values.
- Call generic collaborators with the runtime request type (cached MakeGenericMethod delegate).
- The behavior's observable behavior must not change: same Left error objects, logs and counters; existing tests stay green; DSR targets (unit 100, guard 10, contract 76) never go down.
- Guard tests for every public constructor and method argument; a nullable parameter that accepts null gets a valid-result test; CRAP <= 10 on changed methods; no new [LoggerMessage], no EventId.

REFERENCE FILES:
- src/Encina.Compliance.GDPR/GDPRCompliancePipelineBehavior.cs, src/Encina.Compliance.LawfulBasis/Pipeline/LawfulBasisValidationPipelineBehavior.cs, src/Encina.Compliance.DataSubjectRights/ProcessingRestrictionPipelineBehavior.cs
- src/Encina.Compliance.DataSubjectRights/Services/DefaultDSRService.cs, src/Encina.Compliance.LawfulBasis/Services/DefaultLawfulBasisService.cs
- docs/plans/compliance-dry-run-implementation-plan-3112.md (phase 3)
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | The evaluators add no cache of their own (the issue says "A dry-run must read current state"); they read through services that already cache (LawfulBasis 5 minutes, DSR 1 minute), and whether that satisfies the issue's sentence is Dilemma D4, pending the maintainer |
| 2 | OpenTelemetry | ❌ N/A | The result is returned data and an operator-invoked evaluation; the policy classes carry no counters or `Activity` on purpose, so a dry-run does not change the production metrics of the behaviors |
| 3 | Structured Logging | ❌ N/A | The report is the output; no `[LoggerMessage]` and no EventId (register row C3) |
| 4 | Health Checks | ❌ N/A | An evaluation is not a checkable dependency; the modules keep their own health checks |
| 5 | Validation | ✅ Phases 1-3 | Argument checks on every public constructor and method, `DryRunFinding.Create` validation of every finding, and a validated request type per evaluator; a missing or unsupported input is a finding or `Left`, never an unchecked path |
| 6 | Resilience | ❌ N/A | The evaluators call the module's own services and add no external call; a collaborator failure is a finding (D6; an exception is `Indeterminate`) |
| 7 | Distributed Locks | ❌ N/A | Read-only; no shared state is written |
| 8 | Transactions | ❌ N/A | Read-only; no unit of work is opened |
| 9 | Idempotency | ❌ N/A | Repeating an evaluation changes nothing except a cache entry the next request would also create |
| 10 | Multi-Tenancy | ✅ Phases 2-3 | The DSR evaluator fails closed on a missing tenant (`dsr.tenant_required`) and on a context/ambient mismatch (D2); the LawfulBasis evaluator does the same comparison once #1949 (a required prerequisite) makes its reads tenant-aware; GDPR reads no tenant |
| 11 | Module Isolation | ❌ N/A | The compliance packages are not application modules; `ModuleId` is stored on the LawfulBasis read model but never read by the behavior or the evaluator |
| 12 | Audit Trail | ❌ N/A | The evaluators read RoPA, lawful-basis and restriction state through the modules' own read members; the audit of a CLI run is the host's, owned by #3112 Design Choice 4, and the Testing helper is not audited |

---

## Prerequisites & Dependencies

### Required Prerequisites

| Prerequisite | Status | Notes |
|-------------|--------|-------|
| #3112 phase 1 (D1: `IComplianceDryRunEvaluator`, `DryRunFinding`, `DryRunOutcome`, `ComplianceDryRunService`, `AddEncinaComplianceDryRun()`) | Open, plan on main, nothing implemented | Every module pull request needs the contract; none of its types exists on `main` |
| #3105 (GDPR Warn-removal child) | Open | PR-1a merges after it (same behavior file) |
| #3104 (LawfulBasis Warn-removal child) | Open | PR-2a merges after it (same behavior and registration files) |
| #1949 (LawfulBasis reads ignore `TenantId`) | Open `[BUG]` | PR-2b merges after it (C13): the evaluator then compares the context and ambient tenants; PR-2a does not wait for it |
| #3103 (DataSubjectRights Warn-removal child) | Open | PR-3a merges after it (same behavior file) |
| #2387 (DSR behavior proceeds when the restriction store fails) | Open `[BUG]` | PR-3b merges after it so behavior and evaluator agree on a store error |

### Recommended (Not Blocking)

| Dependency | Issue | Notes |
|-----------|-------|-------|
| No `IConsentStatusProvider` bridge; consent purposes taken from the RoPA purpose text | #1920 | A Consent-basis finding of PR-2b is meaningful only after it; until then it reports `gdpr.consent_provider_not_registered` as the behavior does |
| GDPR `BlockUnregisteredProcessing` and the default validator | #2409 | The evaluator reads the same option; a default change needs no evaluator change |
| Sibling evaluator batches | #5235 and the later batches of the title prefix "Compliance dry-run evaluators:" | Same pattern; Dilemma D2 is the one that is shared with the later modules that read the ambient tenant |
| `#3112` phases 2 to 5 | #3112 | The helper, the command and the guide that consume these findings; not needed to merge the evaluators |

---

## Next Steps

1. Link this plan from #5234 and ask the maintainer to answer Dilemmas D1 to D6 when work starts (D1 together with #3112; D6 together with #5235, which has the same Dilemma).
2. Implement, once #3112 phase 1 and the module's child have merged: PR-1a then PR-1b (GDPR), PR-2a then PR-2b (LawfulBasis, PR-2b after #1949), PR-3a then PR-3b (DataSubjectRights, PR-3b after #2387), then PR-4 (READMEs).
3. Open one sub-issue per module (the extraction and evaluator pull requests of a module share it), each linked to #5234 as its parent (the feature-plan check accepts a `[FEATURE]` through its parent's plan): "[FEATURE] GDPR dry-run evaluator (PR-1a and PR-1b of #5234)", "[FEATURE] LawfulBasis dry-run evaluator (PR-2a and PR-2b of #5234)", "[FEATURE] DataSubjectRights dry-run evaluator (PR-3a and PR-3b of #5234)", with the files, lines and per-file targets of the Pull Request Split and Coverage targets tables, and a "[DEBT]" sub-issue for PR-4 (the README pull request is outside the issue's documentation checklist).
4. The missing `IConsentStatusProvider` bridge (finding 6) is #1920; no new issue is opened for it.
5. The per-file targets for the GDPR and LawfulBasis behavior files are re-measured in PR-1a and PR-2a and set at the measured level (the DSR behavior holds unit 100 today with the same kind of tests). The #3112 amendment of D2 option A is in step 6.
6. Text for the orchestrator to post on #3112 (this plan never comments on an issue; nothing in it is decided): "Design question for #3112 phases 2 and 4, depends on the open Dilemma D2 of the #5234 plan. `DefaultDSRService` (and, after #1949, the LawfulBasis service) read the tenant from the ambient `IRequestContextAccessor`, not from the `IRequestContext` passed to an evaluator, and the accessor's setter refuses any change of identity or origin. If the maintainer chooses D2 option A (each evaluator compares the evaluated tenant with the ambient one), the Testing helper (phase 2) and the command (phase 4) must run each evaluation inside `IRequestContextScopeFactory` with the evaluated tenant in `IdentityScopeOptions.TenantId`, and pass the scope's context to the evaluators (the scope's identity, not the caller's, is then the default subject of the LawfulBasis and DSR extractors; the helper needs a declared service identity or a principal, and a scope opened inside an in-flight user request is refused). Without that, a dry-run for a tenant that differs from the ambient one reports `Indeterminate` (`dsr.dry_run.tenant_context_mismatch`, a code that exists only under option A). If the maintainer chooses D2 option B, `ComplianceDryRunService` establishes that scope for every evaluator instead and the evaluators carry no comparison. Plan: docs/plans/dry-run-evaluators-gdpr-lawfulbasis-dsr-implementation-plan-5234.md (#5245)." The same consequence (the default subject becomes the scope's identity) goes into the operator caveats of the README (Phase 4). Maintainer decision: whether D2 option B is wanted for all later modules before batches 2 to 5 are planned in detail, and the amendment of rows 10 and 12 of #3112's table.
