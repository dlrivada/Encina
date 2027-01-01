# Implementation Plan: Compliance Dry-Run Evaluators for CrossBorderTransfer, ProcessorAgreements and DPIA (Evaluators Over Policy Code Shared With the Pipeline Behaviors)

> **Issue**: [#5260](https://github.com/dlrivada/Encina/issues/5260)
> **Type**: Feature (compliance, tooling), batch 3 of 5 of the evaluators of the modules other than Consent
> **Related**: #3112 (the dry-run contract, service, helper and CLI command; plan `docs/plans/compliance-dry-run-implementation-plan-3112.md`, none of its code is on `main` yet), #3089 (EPIC: compliance controls are never optional) and its children #3102 (CrossBorderTransfer), #3096 (ProcessorAgreements) and #3093 (DPIA), #3090, #3395 (the CrossBorderTransfer route lookups always return not found), #3135 and #3398 (the DPIA service is not tenant scoped), #3517 (ProcessorAgreements tenant scoping), #4716 (error code split), #4920 (ProcessorAgreements docs), ADR-018, ADR-054, ADR-058, ADR-062, SPEC-002 DEC-006
> **Complexity**: Medium (three small extractions and three read-only evaluators; the care is in the tenant the ProcessorAgreements service reads, in the reads that go through service caches, and in never being more permissive than the behaviors)
> **Estimated Scope**: ~500 lines of production code and ~4,800 lines of tests, manifests, justification files and documentation (insertions plus deletions, about 5,700 in total), in eight pull requests (an extraction and an evaluator per module, a real-service tenant test for ProcessorAgreements, and one for documentation), each at most 13 files and 1,240 lines

---

## Summary

### What exists today (read on 2026-12-16, main `575980a0c`; re-read on `7fbddb273` on 2026-12-17: the three behavior files are identical on both, only `DefaultDPIAService` differs)

- The three behaviors are present and none has an evaluator. Each is an `IPipelineBehavior<TRequest, TResponse>` that decides **before** the handler runs and does nothing with the response: `TransferBlockingPipelineBehavior` (`src/Encina.Compliance.CrossBorderTransfer/Pipeline/TransferBlockingPipelineBehavior.cs`), `ProcessorValidationPipelineBehavior` (`src/Encina.Compliance.ProcessorAgreements/ProcessorValidationPipelineBehavior.cs`) and `DPIARequiredPipelineBehavior` (`src/Encina.Compliance.DPIA/DPIARequiredPipelineBehavior.cs`). All three cache the attribute lookup in a `static readonly ConcurrentDictionary<Type, ...>` of the closed generic type (lines 69, 77 and 71). CrossBorderTransfer registers its behavior with `AddTransient` (`ServiceCollectionExtensions.cs` line 102), the other two with `TryAddEnumerable` (lines 106 and 133).
- **CrossBorderTransfer** (`TransferBlockingPipelineBehavior.cs`). Order: step 1 `Disabled` returns the handler result (125-130); step 2 a request type with no `[RequiresCrossBorderTransfer]` is skipped (132-144); step 3 the destination is the request property named by `DestinationProperty`, else `Destination` of the attribute, and the source is the `SourceProperty` value (146-148); an empty destination returns `crossborder.transfer_blocked` (150-157); the recipient certification is asked only when the destination region `RequiresRecipientCertification` (176-182); the `TransferRequest` is built with `source ?? DefaultSourceCountryCode`, the category, `context.TenantId`, the ambient module id and the certification flag, and never sets `ProcessorId` (184-192); step 5 `ITransferValidator.ValidateAsync` (204-207); a `Left` is returned (210-215); a blocked outcome is `Block` (returned, 224-230) or `Warn` (continues, 232-236); an allowed outcome logs its warnings (239-243) and continues (245-249). It reads no principal and no HTTP context and writes to no store (it emits an activity, counters and logs, lines 160-171 and 266-312).
- **ProcessorAgreements** (`ProcessorValidationPipelineBehavior.cs`). Order: step 1 `Disabled` (129-134); step 2 no `[RequiresProcessor]` is skipped (136-149); `ProcessorId` must parse as a `Guid`, else `processor.invalid_processor_reference` (151-159); the whole check runs inside one `try` (181-188); `IDPAService.HasValidDPAAsync` (215-218); a `Left` is `Block` (returned) or `Warn` (continues) (221-254); `true` continues (228-234); `false` runs `ValidateDPAAsync` and builds the error in the order missing (316-319), expired (322-328), incomplete (331-334), generic `processor.validation_failed` (337-340) (256-276, 300-341); an exception is `processor.store_error` in Block (285-298). It reads the tenant only for a trace tag (197-199); the tenant that filters the reads is the **ambient** one: `DefaultDPAService` resolves it from `IRequestContextAccessor.RequestContext` (`Services/ProcessorAgreementTenantScope.cs` line 112) and, when `ProcessorAgreementOptions.RequireTenantContext` (default: on when `Encina.Tenancy` is registered, line 51) is set, a missing tenant returns `processor.tenant_required` (lines 125-143), in both calls (`DefaultDPAService.cs` lines 412-415 and 445-448).
- **DPIA** (`DPIARequiredPipelineBehavior.cs`). Order: step 1 `Disabled` (124-129); step 2 no `[RequiresDPIA]` is skipped (131-144); the lookup key is `requestType.FullName` (166); `IDPIAService.GetAssessmentByRequestTypeAsync` (172-174); `dpia.assessment_not_found` is the denial `dpia.assessment_required` (252-264) and any other `Left` is returned in Block (266-276); an assessment whose status is not `Approved` is `dpia.assessment_rejected` when `Rejected` and `dpia.assessment_required` for `Draft`, `InReview`, `RequiresRevision` and `Expired` (214-227); an approved assessment is `dpia.assessment_expired` when `ReviewRequired` and `NextReviewAtUtc` is not after `TimeProvider.GetUtcNow()` (230-238, 246-247); otherwise it continues (240-243); an exception is `dpia.store_error` in Block (279-292). It uses no tenant (a trace tag only, 195-198), principal or HTTP context.
- **Two of the three read through service caches.** On the baseline read for this plan (`575980a0c`) `DefaultDPIAService.GetAssessmentByRequestTypeAsync` read and filled `dpia:type:{name}`; commit `9e68ead90` (#5090, #5133) has since removed the cache from that service, and on current `origin/main` (`7fbddb273`) the method (`Services/DefaultDPIAService.cs` lines 492-526) is a plain query by `RequestTypeName` only, so it is not tenant scoped (#3135, #3398). The briefs re-read it on `main`; `DefaultDPAService.FindCurrentDPAAsync` reads and fills a tenant-scoped key for five minutes (`DefaultDPAService.cs` lines 45, 584-630); the CrossBorderTransfer route lookups only read a cache key that no code ever writes (`DefaultApprovedTransferService.cs` lines 196-229, `DefaultTIAService.cs` lines 327-358, `DefaultSCCService.cs` lines 221-245, issue #3395), so every non-adequate destination is blocked today.
- The children of #3089 (#3102, #3096, #3093, all open) delete the enum, the `Warn` and `Disabled` branches and keep `Block`; `ProcessorAgreementOptions` and `DPIAOptions` default to `Warn` today, `CrossBorderTransferOptions` to `Block`. This plan is written for the `Block`-only behaviors and each module's pull requests merge after its child.
- #3517 is still open, but on `main` the DPA and processor reads are already scoped to the ambient tenant (commits for #3679 and #3680); this plan reads the code as it is and inherits it.
- #3112 provides the contract this plan implements and its code does not exist on `main`. It is listed as a prerequisite, never as existing: `IComplianceDryRunEvaluator` (`Control`, `EvaluateAsync(object request, IRequestContext context, CancellationToken)` returning `Either<EncinaError, IReadOnlyList<DryRunFinding>>`), `DryRunFinding`, `DryRunOutcome` (`WouldAllow`, `WouldDeny`, `NotApplicable`, `Indeterminate`), `ComplianceDryRunService` (runs every registered evaluator, an exception becomes `Indeterminate`, `Indeterminate` counts as a denial in the report, a missing tenant with multi-tenancy on is a `Left`, an evaluator `Left` is returned unchanged) and the reference evaluator `ConsentDryRunEvaluator` over `ConsentRequirement` (its phase D3).

### What this plan delivers

- Per module, in the module's own package and no new project: an `internal static` requirement class holding the decision code extracted from the behavior that the behavior and the evaluator both call, and a `public sealed` evaluator implementing `IComplianceDryRunEvaluator`, registered scoped with `TryAddEnumerable`. Controls: `cross-border-transfer`, `processor-agreements`, `dpia`.
- A contract test per module proving the behavior and the evaluator decide equally for the same inputs (an `Indeterminate` counts as a denial) and that the evaluator calls only the read members the behavior calls.
- A finding catalogue per module (Phase 1 to 3). Every finding code is listed there; a finding carries an outcome, a code, a category read from the existing error, and a detail made of fixed tokens, counts and enum names, never `EncinaError.Message`, a subject id, a user id, a claim value or a request property value.
- Not delivered: the contract, service, helper and CLI (#3112), removal of any `Warn` mode (the children of #3089), the evaluators of the other eleven modules (batches 1, 2, 4 and 5), and the fixes of the gaps found below (#3395, #3135, #3398, and the CrossBorderTransfer follow-up in Next Steps).
- Affected packages: `Encina.Compliance.CrossBorderTransfer`, `Encina.Compliance.ProcessorAgreements`, `Encina.Compliance.DPIA`. Provider category: none (the evaluators read policy through each module's own abstractions; no provider-specific code, so the 10-provider database rule of AGENTS.md section 5 does not apply).

### Where a module does not fit the #3112 contract (findings)

1. **No check on the response.** Unlike Retention and Anonymization (batch 2), all three behaviors decide before `nextStep()` and do nothing with the response (CrossBorderTransfer 249, ProcessorAgreements 233, DPIA 243 only call the handler). A dry-run that never calls the handler loses nothing: no finding of this batch is "answerable only after the handler", and no `Indeterminate` is used for that reason.
2. **The tenant ProcessorAgreements reads is the ambient one, not the `context` argument.** `EvaluateAsync` receives an `IRequestContext`, but `DefaultDPAService` reads `IRequestContextAccessor.RequestContext`. In production they are the same object (the dispatcher seeds the accessor, `IRequestContextAccessor.cs` lines 16-21); in a dry-run they can differ. The only supported way to set the ambient context is `IRequestContextScopeFactory` (`src/Encina/Identity/IRequestContextScopeFactory.cs`); the accessor setter is host infrastructure and refuses an identity or origin change. Dilemma D2.
3. **A failing collaborator.** The CrossBorderTransfer behavior lets an exception escape; ProcessorAgreements and DPIA turn it into `*.store_error` in Block; a `Left` of a collaborator is returned by all three. #3112 returns an evaluator `Left` unchanged and turns an exception into `evaluator_failed`. The `Left` is Dilemma D3, the exception the Trivial entry T5.
4. **Reading through the services' caches** versus the issue's own sentence "A dry-run must read current state" (its caching row). Dilemma D4.
5. **The DPIA read is not tenant scoped**, so the assessment of another tenant can decide (#3135, #3398). The evaluator changes nothing in the service; whether it reports `WouldAllow` on another tenant's approved assessment is Dilemma D5 (`DPIAReadModel.TenantId` is nullable, so the check applies only to an assessment of a different, non-null tenant).
6. **The pipeline-built `TransferRequest` carries inputs nobody uses.** `TenantId` and `ModuleId` are set by the behavior (lines 189-190) and read by no default service (`DefaultTransferValidator.cs`, `DefaultApprovedTransferService.cs`, `DefaultTIAService.cs` and `DefaultSCCService.cs` only copy them into read models), and `ProcessorId` is never set, so the SCC step of the validator (`DefaultTransferValidator.cs` lines 181-184) cannot run through the pipeline. The evaluator mirrors the behavior; the gap is the follow-up issue file in Next Steps (the route lookups are #3395).
7. **Documentation drift.** The XML docs of `RequiresProcessorAttribute` say a missing processor returns `processor.not_found`, but the behavior never calls `IProcessorService` (#4920 is open); the evaluator follows the code.
8. **The documented `ProcessorId` example is always denied.** The XML-doc example `[RequiresProcessor(ProcessorId = "stripe-payments")]` (`ProcessorValidationPipelineBehavior.cs` line 64 and the attribute docs) is not a `Guid`, and the behavior requires one (lines 151-159), so it returns `processor.invalid_processor_reference`. The evaluator reports `WouldDeny` with that code for it, as the behavior does.
9. **Two separate reads.** `HasValidDPAAsync` and `ValidateDPAAsync` are two independent calls, each reading (and filling) the cache and the store (`DefaultDPAService.cs` lines 406-431 and 439-464). The state can change between them, so after a `false` the detailed result can look valid and the behavior returns the generic `processor.validation_failed` (lines 337-340). The evaluator makes the same two calls in the same order and maps them with the same requirement code, so the report equals the behavior's answer for the same two reads; it does not take a snapshot.
10. **`TransferRequest` inputs.** `TenantId` and `ModuleId` set by the CrossBorderTransfer behavior and read by no default service, and a `ProcessorId` that is never set, are issue #5282 (open); this plan changes none of it.

Dilemma D1: How the dry-run reuses policy code (inherited from Design Choice 1 of #3112, still pending the maintainer; this plan does not decide it).
Dilemma D2: Which tenant the ProcessorAgreements evaluator evaluates under: the `context` argument, the ambient one, or both compared.
Dilemma D3: What an evaluator does with a `Left` returned by a module service (a finding, or the `Left` unchanged as #3112 says); answered once for #5234, #5235, #5260 and #5272.
Dilemma D4: Whether the evaluators may read through the services' caches, against "a dry-run must read current state".
Dilemma D5: Whether the DPIA evaluator is `Indeterminate` on an assessment of another tenant (recommended) or mirrors the behavior's unscoped read.

---

## Design Choices

<details>
<summary><strong>1. How the dry-run reuses the policy code (inherited from #3112, Design Choice 1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One evaluator per module over `<Module>Requirement`, policy code both the behavior and the evaluator call; the service runs the evaluators and never the pipeline** | No runtime dry-run branch in any behavior (the principle of #3089); a contract test can assert equal decisions; each module keeps its own semantics | A small extraction per module: here the attribute scan moves to a `Type`-keyed cache and the route, reference-parsing and error-selection code become static members |
| **B) Run the real behaviors in a recording mode switched by a dry-run flag in the request context** | No extraction | Re-creates a runtime mode in every behavior, which #3089 removes; the first denial stops the chain, so later controls are never evaluated; each behavior would also have to stop before `nextStep()` and suppress its own activity, counters and logs |
| **C) Static reading of the attributes** | No evaluation code | Reports which controls apply, never what the validator, the DPA service or the assessment store would decide |

### Chosen Option: **A - Evaluators over shared policy code** (recommended, pending the maintainer)

### Rationale

- Same reasoning as #3112: A wins when no runtime dry-run branch may exist in any behavior. Under A this plan is as written. Under B the extraction pull requests (PR-1a, PR-2a, PR-3a) disappear and each behavior gains a recording branch around its collaborator calls and a way to stop before the handler; the contract test is replaced by a test of the flag, and the three evaluator pull requests shrink by about 450 lines each. Under C each evaluator becomes an attribute inventory with no collaborator, no tenant comparison and no cache question, so D2 to D5 vanish, at the cost of answering none of the questions the report exists for.
- The plan waits for the maintainer's answer on #3112 before any of the six code pull requests is briefed.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Which tenant the ProcessorAgreements evaluator evaluates under (D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The evaluator compares `context.TenantId` with the tenant of the ambient `IRequestContextAccessor` (what `DefaultDPAService` reads), both normalized so `null` and `""` are the same, and returns an `Indeterminate` finding `processor.dry_run.tenant_context_mismatch` when they differ; it never sets the ambient context** | No change to the #3112 contract; no identity or tenant is minted here; fail closed; a host or helper already running inside the right ambient context needs nothing | A caller that builds a standalone context (the #3112 Testing helper uses `TestRequestContext.For`) must also establish the ambient one through `IRequestContextScopeFactory` (for example `RunAsPrincipalAsync` with `IdentityScopeOptions(TenantId: ...)`), or every tenant-bound answer is `Indeterminate`; that is a #3112 amendment for the helper and the CLI |
| **B) #3112's `ComplianceDryRunService` establishes the ambient context for the duration of each evaluator** | One place; every module that reads the ambient tenant works (batch 1 DSR and LawfulBasis read it too) | Changes #3112's contract and security design; `IRequestContextScopeFactory` only runs as a declared service, a principal, an inbound request or a restored identity, and refuses a user identity already in the chain, so it cannot adopt an arbitrary `IRequestContext` |
| **C) The evaluator ignores `context.TenantId` and evaluates under the ambient tenant** | Simplest; equals the real behavior | The report says it evaluated for a tenant the caller never named; an unset ambient tenant reads as "no tenant" and, with tenancy registered, every answer is `processor.tenant_required` |

### Chosen Option: **A - Compare and fail closed on a mismatch** (recommended, pending the maintainer)

### Rationale

- A wins now because it adds no minting path and is fail closed; B wins if several modules need the ambient tenant, which makes it a #3112 amendment decided once for every batch; C wins only for a single-tenant application, where it equals A. The comparison sits after the attribute and `ProcessorId` checks and immediately before the first service call, so a request with no attribute or an invalid reference still reports its own finding.
- What changes here: under A the evaluator takes `IRequestContextAccessor` (registered by `AddEncinaProcessorAgreements`, `ServiceCollectionExtensions.cs` line 99) and has one more finding code; under B the dependency and the code disappear and PR-2b shrinks by about 60 lines; under C only the code disappears. CrossBorderTransfer and DPIA are not affected: neither reads the ambient tenant today (a custom `ITransferValidator` or `IDPIAService` that does is not covered, and the guide says so).

**Class:** Dilemma

</details>

<details>
<summary><strong>3. How an evaluator reports a failing collaborator (D3)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A finding: `WouldDeny` with the `Left`'s own code (`encina.unknown` when it has none), as the behavior returns that error (CrossBorderTransfer 210-215, ProcessorAgreements 221-224 and 265-269, DPIA 266-276)** | The report still carries the findings of every other control and module; the code names the failure; the same shape as every other denial of the catalogue | The evaluator turns a module error into a finding, which #3112 does not require; a store outage reads as a denial |
| **B) Return the `Left` from `EvaluateAsync` unchanged** | What register row C1 of the #3112 plan states for an evaluator `Left` ("returned unchanged"); no new outcome | The whole run becomes a `Left` and no report is produced, so one store outage hides every other finding |
| **C) `Indeterminate` with the `Left`'s own code** | Fail closed and keeps the report; says the answer is unknown, not denied | Diverges from the behavior, which denies with that error; the label is weaker than the behavior's |

### Chosen Option: **A - `WouldDeny` finding with the `Left`'s own code** (recommended, pending the maintainer)

### Rationale

- This is the same Dilemma as D6 of #5235 and the matching one of #5234, answered once for #5234, #5235, #5260 and #5272. A mirrors the behavior and keeps the report complete. B wins if the maintainer reads C1 of #3112 as the rule for every module `Left` and prefers one failure signal for a broken store. C wins for operators who want to tell a policy denial from a store failure in the label (the code already does). Both outcomes count as a denial in the #3112 report.
- What changes here: under B the three evaluators return the `Left` and the contract test asserts it unchanged; under C they change one outcome constant. A thrown exception is not part of this choice: it is the Trivial entry T5.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Reading through the services' caches (D4)</strong></summary>

The issue's cross-cutting row 1 (Caching, not applicable) says: "A dry-run must read current state." The behaviors read through the services' caches, so "the same answer as the behavior" and "current state" conflict for up to the cache lifetime: five minutes for a DPA (`DefaultDPAService.cs` line 45), and for CrossBorderTransfer the cache is the only source of the route lookups (#3395). The DPIA service no longer caches on current `main` (#5090, #5133, which move gate reads to cache-free reads), so D4 is now about ProcessorAgreements and CrossBorderTransfer; the same direction is an argument for option B.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Call exactly the members the behavior calls (`ITransferValidator.ValidateAsync`, `IDPAService.HasValidDPAAsync` and `ValidateDPAAsync`, `IDPIAService.GetAssessmentByRequestTypeAsync`), which read and, for DPA, fill the cache; the issue's sentence is read as "the evaluator adds no cache of its own"; the guide states the staleness** | The dry-run answers what the behavior would answer now, including a cached value; no change to a public interface; the cache fill is the one the next real request would do anyway; a custom service behaves the same in behavior and evaluator | A dry-run can fill a cache and read a value up to five minutes old (DPA); not "current state" read literally; the maintainer must confirm the reading |
| **B) Add an uncached read member to `IDPAService` for the evaluator (DPIA has no cache on `main`; CrossBorderTransfer has nothing to bypass until #3395 lands)** | Reports the stored truth; writes nothing, not even to a cache | A public interface change with every custom implementer and every test fake; the dry-run can now disagree with the behavior for up to the cache lifetime, so the contract test needs a cache reset step; two members per check to keep equal |

### Chosen Option: **A - The behavior's own members** (recommended, pending the maintainer)

### Rationale

- A wins for fidelity and size and because "no write to any store" holds: a cache is not a module store. B wins for an operator who dry-runs right after changing a DPA or a DPIA and must see the new state at once, and for a deployment where the cache is shared and a fill by an operator tool is unwanted. Under B PR-2b gains about 120 lines (interface member, implementation, public API, tests of both) and a public API change that touches a third and fourth file; PR-3b is unchanged.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Whether the DPIA evaluator reports another tenant's assessment as a pass (D5)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Mirror the behavior: the lookup is by request type name only and the latest assessment of any tenant decides; the finding carries no tenant data** | Evaluator and behavior decide equally (the contract test passes); no tenant model is decided while the spike #3398 (does an assessment belong to the application or to a tenant) is open; the fix is #3135 and changes behavior and evaluator together | The report can say `WouldAllow` because another tenant's assessment is approved, exactly as the behavior would allow: the only finding in this batch that can be greener than the correct answer; a reader must know it from the guide |
| **B) Return `Indeterminate` (`dpia.dry_run.tenant_scope_unresolved`) when the read assessment carries a tenant (`DPIAReadModel.TenantId`, nullable) that differs from `context.TenantId`; an assessment with no tenant is application level and is not flagged** | Never reads as a pass on another tenant's assessment; fail closed, as the batch 1 plan's D5 does when a check did not run | Diverges from the behavior, which allows, so the contract test needs one named exception (the same case as the tenant mismatch of D2); fires only for an assessment stamped with a different, non-null tenant, and if #3398 decides assessments belong to the application it never fires for them and is removed together with #3135 |

### Chosen Option: **B - `Indeterminate` on an assessment of another tenant** (recommended, pending the maintainer)

### Rationale

- B fails closed where the behavior's defect (#3135) would let another tenant's approval turn the report green, and it does not decide the tenant model: it only refuses to say `WouldAllow` for an assessment that names another tenant, and a null-tenant assessment (application level) is untouched, so the answer for #3398's outcome "application level" is unchanged. A wins when the maintainer wants evaluator and behavior to decide equally until #3135 fixes both together (as batch 2's D4 does for `[NoCrossBorderTransfer]`). Under B the tenant check lives in the evaluator only (never in `DPIARequirement` or the behavior, which must not use it) and compares `null` and `""` as equal, as D2 does, so an assessment tenant of `""` is application level; PR-3b grows by about 40 lines and the contract test carries the named exception; under A neither. The gap is recorded in the multi-tenancy row of the matrix (Defer #3135, #3398).

**Class:** Dilemma

</details>

### Register of settled and trivial choices

| Id | Choice | Class | Settled by | Verified |
|----|--------|-------|------------|----------|
| S1 | Package placement: the requirement classes and the evaluators live in each module's own package and namespace; no new project and no csproj edit (the three csproj already grant `InternalsVisibleTo` to `Encina.UnitTests`, `Encina.GuardTests` and `Encina.ContractTests`) | Settled | Issue #5260 "Proposed Solution" (evaluator in the module, registered in its `ServiceCollectionExtensions`) | **Verified:** adversarial-reviewer 2026-12-17 |
| S2 | Fail closed: a check that cannot be answered is `Indeterminate`, never `WouldAllow`, and an evaluator is never more permissive than its behavior: `WouldAllow` only where the behavior continues for the same inputs, `WouldDeny` only where it returns an error. An evaluator that throws is turned into `Indeterminate` by the service of #3112 | Settled | `AGENTS.md` section 3 ("Compliance and security gates fail closed") | **Verified:** adversarial-reviewer 2026-12-17 |
| S3 | A finding carries the outcome, a code, a category (read from the existing error with `GetCategory`, `Internal` for a `*.dry_run.*` code) and a detail of fixed tokens (`reason=...`, `status=<enum name>`, `basis=<enum name>`, counts, an exception type name); never `EncinaError.Message`, a block reason, a country code taken from a request property, a processor id, a subject id, a user id, a tenant id or a claim value | Settled | ADR-054 settled point 2 (no message in outputs, as cited by register row C4 of the #3112 plan) and `AGENTS.md` section 3 (`EncinaError.Message` never reaches logs, tags, health checks or plaintext storage) | **Verified:** adversarial-reviewer 2026-12-17 |
| S4 | Evaluators call read members only and write to no module store: never an `IApprovedTransferService`, `ITIAService`, `ISCCService`, `IDPAService` or `IDPIAService` mutation, never `IEncina.Send`, never the handler; the requirement classes carry no logging, metrics, activity or `ILogger`, which stay in the behaviors | Settled | Issue #5260 "Proposed Solution" ("the evaluator writes nothing to the module's stores"); the DPA service's own cache fill on a read is the one write and belongs to D4 | **Verified:** adversarial-reviewer 2026-12-17 |
| S5 | The evaluators mirror the `Block` branch only; each module's pull requests merge after its child of #3089 (#3102, #3096, #3093), because both change the same behavior file | Settled | Issue #5260 "Alternatives Considered" 3 (the child list of #3089, where #3112 "merges after the children above") | **Verified:** adversarial-reviewer 2026-12-17 |
| S6 | Lifetimes: the three evaluators are scoped, like `ComplianceDryRunService` of #3112 and the services they call (`ITransferValidator`, `IDPAService` and `IDPIAService` are scoped, `ServiceCollectionExtensions.cs` lines 97, 103 and 118), so a singleton would fail `ValidateScopes` | Trivial | Lifetimes of those registrations and `AGENTS.md` section 3 ("Registration completeness", DI test with `ValidateOnBuild` and `ValidateScopes`) | **Verified:** adversarial-reviewer 2026-12-17 |
| T1 | Control ids `cross-border-transfer`, `processor-agreements`, `dpia`: the suffix of the module health check names (`CrossBorderTransferHealthCheck.cs` line 42, `ProcessorAgreementHealthCheck.cs` line 42, `DPIAHealthCheck.cs` line 44) without the `encina-` prefix, as `consent` for Consent in #3112; the issue's snippet `Control => "dpia"` agrees | Trivial | The three `DefaultName` constants and the issue snippet | **Verified:** adversarial-reviewer 2026-12-17 |
| T2 | Finding codes: the module's existing error code constant when the behavior returns that error (`CrossBorderTransferErrors.TransferBlockedCode`, `ProcessorAgreementErrors.DPAMissingCode` and siblings, `DPIAErrors.AssessmentRequiredCode` and siblings); a new code only for a finding with no behavior error, spelled `<prefix>.dry_run.<name>` with the module's own prefix (`crossborder.`, `processor.`, `dpia.`); the codes are read from the constants, so a later split of a code (the `ProcessorAgreementErrors` constants are read by name) changes the constant, not the evaluator | Trivial | `CrossBorderTransferErrors.cs` lines 51-70, `ProcessorAgreementErrors.cs` lines 40-110, `DPIAErrors.cs` lines 29-56 | **Verified:** adversarial-reviewer 2026-12-17 |
| T3 | One decisive finding per evaluated request, in the behavior's order of checks (attribute, then reference, then lookup, then outcome): each behavior is a single sequential decision, so the evaluator stops at the first denying or non-applicable check and calls only the collaborators the behavior would call in that state. Unlike #5234 (its Design Choice 3, a Dilemma) there is no alternative here: each later check needs the result of the earlier one (the destination, the parsed processor id, the assessment), so "every check" cannot be built for these modules; if the maintainer picks "every check" for #5234, nothing changes in this plan | Trivial | The sequential structure of the three behaviors (lines cited in the Summary) | **Verified:** adversarial-reviewer 2026-12-17 |
| T4 | `<Module>Requirement` is `internal static`, holds a `ConcurrentDictionary<Type, ...>` attribute cache and the decision helpers, validates its arguments with `ArgumentNullException.ThrowIfNull`, and the behavior keeps its constructor and public surface, so no `new <Behavior><` site changes (counted on `origin/main`: 8, 12 and 13 sites, all in tests; `git grep "new <Behavior><" -- src tests`); the evaluator uses `request.GetType()`, the type Encina dispatches by, where the behaviors use the closed generic `typeof(TRequest)` | Trivial | Reference evaluator `ConsentRequirement` of #3112 phase D3; the counted sites | **Verified:** adversarial-reviewer 2026-12-17 |
| T5 | `OperationCanceledException` from a collaborator propagates; any other exception thrown by a collaborator is an `Indeterminate` finding `<module>.dry_run.collaborator_threw` whose detail is the exception type name, so the failure stays visible and counts as a denial (the service of #3112 would otherwise report the generic `evaluator_failed`) | Trivial | `DefaultApprovedTransferService.cs` line 188 uses `catch (Exception ex) when (ex is not OperationCanceledException)` for the same reason; `AGENTS.md` section 3 (cancellation is not an error) | **Verified:** adversarial-reviewer 2026-12-17 |
| T6 | The DPIA evaluator takes `TimeProvider` by injection (registered with `TryAddSingleton(TimeProvider.System)`, `ServiceCollectionExtensions.cs` line 115) and the CrossBorderTransfer and ProcessorAgreements evaluators read no clock | Settled | `AGENTS.md` section 3 (time comes from `TimeProvider`) | **Verified:** adversarial-reviewer 2026-12-17 |
| T7 | Contract tests assert "reads only" with `ReceivedCalls()` on the collaborator substitutes (a bare NSubstitute returns defaults and would not fail on a write member) and compare the allow or deny class and the code with the real behavior; an `Indeterminate` counts as a denial | Trivial | `AGENTS.md` section 9 (tests execute real code); the contract-test shape of #3112 phase D3 | **Verified:** adversarial-reviewer 2026-12-17 |
| T8 | One pull request per extraction and one per evaluator for each module, one for the real-service tenant test of ProcessorAgreements (PR-2c) and one for documentation, because a module in one pull request exceeds the 15 files and 1,500 lines (insertions plus deletions) of `AGENTS.md` section 11; tests, manifest entries, PublicAPI lines, the changelog fragment and the four justification files land in the PR that adds the code; the registration is written by the worker, PublicAPI, manifest and changelog by `mechanical-fixer`, documentation by `docs-writer`; the XML-docs rule applies in every phase | Trivial | `AGENTS.md` section 11 (15 files and 1,500 lines per pull request, insertions plus deletions, as the pr-size gate counts them) and sections 8 and 9; the issue's "one pull request per module" (Alternatives Considered 2) cannot be met within those limits | **Verified:** adversarial-reviewer 2026-12-17 |

---

## Implementation Phases

### Delivery order and size

The pr-size gate counts insertions plus deletions, and extracting policy code from a behavior deletes lines there (about 60 in CrossBorderTransfer, 110 in ProcessorAgreements, 50 in DPIA). A module in one pull request would reach about 1,540 to 1,750 lines with 15 or more files, so each module is two pull requests: an extraction (no behavior change, no contract needed) and the evaluator. The largest, PR-2b, is about 1,240 lines and 13 files.

Eight pull requests besides this plan (PR-1a, PR-1b, PR-2a, PR-2b, PR-2c, PR-3a, PR-3b, PR-4), each building and passing alone. PR-1a and PR-1b merge after #3102, PR-2a and PR-2b after #3096, PR-3a and PR-3b after #3093 (same behavior files); the module chains are independent of each other and each "b" follows its "a". The "b" pull requests also need the contract of #3112 (its phase D1, merged). PR-4 follows #3112 phase D5 (the guide it extends).

### Finding catalogue (every code of the three evaluators)

Outcomes are `DryRunOutcome` of #3112. "Behavior" is the position the finding mirrors. A code without the `dry_run` segment is an existing constant. A detail is a fixed token list.

**CrossBorderTransfer, control `cross-border-transfer`** (reads `ITransferValidator.ValidateAsync`, `IRecipientCertificationResolver.IsCertifiedAsync` and the static `RegionRegistry`; the module id from `IModuleExecutionContext` when registered, as the behavior does)

| Code | Outcome | When | Behavior |
|------|---------|------|----------|
| `crossborder.dry_run.no_transfer_attribute` | NotApplicable | the request type has no `[RequiresCrossBorderTransfer]` | 132-144 |
| `crossborder.transfer_blocked` | WouldDeny | destination empty after `DestinationProperty` then `Destination`; detail `reason=destination_unresolved;destination_source=property\|attribute\|none` | 146-157 |
| `crossborder.transfer_blocked` | WouldDeny | the validator returned a blocked outcome; detail `reason=validator_blocked` (the block reason text is never copied) | 219-230 |
| the `Left`'s own code (for example `crossborder.store_error`, `encina.unknown` when it has none) | WouldDeny | the validator returned a `Left` (D3) | 210-215 |
| `crossborder.dry_run.transfer_allowed` | WouldAllow | the outcome is allowed; detail `basis=<TransferBasis name>;tia_required=<bool>;measures=<n>;warnings=<n>` | 239-249 |
| `crossborder.dry_run.collaborator_threw` | Indeterminate | the validator or the certification resolver threw (T5); detail is the exception type name | not in the behavior (the exception escapes) |

**ProcessorAgreements, control `processor-agreements`** (reads `IDPAService.HasValidDPAAsync` and `ValidateDPAAsync` and the ambient tenant of `IRequestContextAccessor`)

| Code | Outcome | When | Behavior |
|------|---------|------|----------|
| `processor.dry_run.no_processor_attribute` | NotApplicable | the request type has no `[RequiresProcessor]` | 136-149 |
| `processor.invalid_processor_reference` | WouldDeny | `ProcessorId` is not a `Guid` | 151-159 |
| `processor.dry_run.tenant_context_mismatch` | Indeterminate | the ambient tenant differs from `context.TenantId` (D2) | not in the behavior |
| `processor.dry_run.dpa_valid` | WouldAllow | `HasValidDPAAsync` is `true` | 228-234 |
| `processor.dpa_missing` | WouldDeny | `HasValidDPAAsync` is `false` and `ValidateDPAAsync` has no DPA id | 316-319 |
| `processor.dpa_expired` | WouldDeny | the validated DPA is expired (status `Expired` or expiry not after the validation time) | 322-328, 370-371 |
| `processor.dpa_incomplete` | WouldDeny | the DPA has missing mandatory terms | 331-334 |
| `processor.validation_failed` | WouldDeny | the first call said `false` and the detailed result carries a DPA, no expiry and no missing term (the generic fallback) | 337-340 |
| the `Left`'s own code (`processor.tenant_required`, `processor.store_error`, `encina.unknown`) | WouldDeny | either call returned a `Left` (D3) | 221-224, 265-269, 305-308 |
| `processor.dry_run.collaborator_threw` | Indeterminate | either call threw (T5); the behavior returns `processor.store_error` in Block | 285-298 |

**DPIA, control `dpia`** (reads `IDPIAService.GetAssessmentByRequestTypeAsync` and `TimeProvider`; the lookup key is `requestType.FullName ?? Name`)

| Code | Outcome | When | Behavior |
|------|---------|------|----------|
| `dpia.dry_run.no_dpia_attribute` | NotApplicable | the request type has no `[RequiresDPIA]` | 131-144 |
| `dpia.assessment_required` | WouldDeny | no assessment (`dpia.assessment_not_found`), detail `reason=not_found`; or a status other than `Approved` and `Rejected`, detail `status=<Draft\|InReview\|RequiresRevision\|Expired>` | 214-227, 252-264 |
| `dpia.assessment_rejected` | WouldDeny | the status is `Rejected` | 217-219 |
| `dpia.assessment_expired` | WouldDeny | `Approved`, `ReviewRequired` and `NextReviewAtUtc` not after `GetUtcNow()` | 230-238, 246-247 |
| `dpia.dry_run.tenant_scope_unresolved` | Indeterminate | the assessment is approved and unexpired but carries a tenant different from `context.TenantId`, both normalized so `null` and `""` are equal (D5, option B; not in the behavior); every denial above is still reported as the behavior reports it | not in the behavior |
| `dpia.dry_run.assessment_approved` | WouldAllow | `Approved`, not expired and (D5 B) not of another tenant; detail `review_required=<bool>` | 240-243 |
| the `Left`'s own code (`dpia.store_error`, `encina.unknown`) | WouldDeny | the lookup returned a `Left` other than not found (D3) | 266-276 |
| `dpia.dry_run.collaborator_threw` | Indeterminate | the lookup threw (T5); the behavior returns `dpia.store_error` in Block | 279-292 |

### Phase 1: CrossBorderTransfer Evaluator (pull requests PR-1a and PR-1b)

<details>
<summary><strong>Tasks</strong></summary>

Split: PR-1a carries task 1, the behavior delegation of task 3, its unit tests and the manifest entries of the two files; PR-1b carries everything else. The same split applies to Phases 2 and 3.

1. **Create** `src/Encina.Compliance.CrossBorderTransfer/Pipeline/CrossBorderTransferRequirement.cs` (`internal static`): `Resolve(Type requestType)` returning the cached `RequiresCrossBorderTransferAttribute?`, `ResolveRoute(object request, Type requestType, RequiresCrossBorderTransferAttribute attribute)` returning the source and destination (the body of `ExtractProperty` and the `??` fallback, lines 146-148 and 252-264, with a `ConcurrentDictionary<(Type, string), PropertyInfo?>`), `ResolveRecipientCertificationAsync` (lines 176-182), `BuildTransferRequest` (184-192) and `Decide(Either<EncinaError, TransferValidationOutcome>)` returning a small decision record (blocked with reason, validator error, or allowed with the outcome); the behavior calls these and keeps its tracing, counters, logging and `Left` values.
2. **Create** `src/Encina.Compliance.CrossBorderTransfer/Pipeline/CrossBorderTransferDryRunEvaluator.cs` (`public sealed`, `IComplianceDryRunEvaluator`, `Control` = `"cross-border-transfer"`, constructor `(ITransferValidator validator, IRecipientCertificationResolver certificationResolver, IOptions<CrossBorderTransferOptions> options, IServiceProvider serviceProvider)`, public `const string` codes of the catalogue): `EvaluateAsync(object request, IRequestContext context, CancellationToken cancellationToken)` validates its arguments, builds the same `TransferRequest` as the behavior (tenant from `context.TenantId`, module from the optional `IModuleExecutionContext`), calls the validator and returns the finding of the catalogue; the method is split into one method per check so each stays at or under cyclomatic complexity 6 (CRAP gate).
3. **Modify** `TransferBlockingPipelineBehavior.cs` (the two static caches and the private helpers delegate to `CrossBorderTransferRequirement`; no behavior change, the existing unit, guard and contract tests pass unchanged), `ServiceCollectionExtensions.cs` (`services.TryAddEnumerable(ServiceDescriptor.Scoped<IComplianceDryRunEvaluator, CrossBorderTransferDryRunEvaluator>())` next to the behavior registration at line 102), `PublicAPI.Unshipped.txt` and `.github/coverage-manifest/Encina.Compliance.CrossBorderTransfer.json` (per-file targets of the table in Research), the last two and the changelog fragment `changelog.d/5260-cross-border-transfer-dry-run-evaluator.added.md` through `mechanical-fixer`. XML documentation on every public member.
4. Tests: new `CrossBorderTransferRequirementTests.cs` (PR-1a), new `CrossBorderTransferDryRunEvaluatorTests.cs` (every code of the catalogue: no attribute, static and property destination, missing property, source default, allowed with each basis, blocked, validator `Left`, exception, certification asked only for a region that requires it), cases added in `tests/Encina.UnitTests/Compliance/CrossBorderTransfer/ServiceCollectionExtensionsTests.cs` (provider built with `ValidateOnBuild` and `ValidateScopes`; the evaluator is resolved next to the service of #3112), new `CrossBorderTransferDryRunEvaluatorGuardTests.cs` (null constructor arguments, request and context; the requirement members; a null token-less call is valid), new `CrossBorderTransferDryRunContractTests.cs` (the real behavior and the evaluator agree on every case through a substitute validator; the validator is the only collaborator called, with `ReceivedCalls()`).
5. Justification files `tests/Encina.IntegrationTests/Compliance/CrossBorderTransfer/DryRunEvaluator.md`, `tests/Encina.LoadTests/Compliance/CrossBorderTransfer/DryRunEvaluator.md`, `tests/Encina.BenchmarkTests/Encina.Benchmarks/Compliance/CrossBorderTransfer/DryRunEvaluator.md` and `tests/Encina.PropertyTests/Compliance/CrossBorderTransfer/DryRunEvaluator.md` (the evaluator calls the module's abstractions and no database; it is operator invoked; its decisions are table-driven; the services keep their own Marten integration tests).
6. Merge order: after #3102, after #4479 (the decomposition of `Handle`, a firm prerequisite of PR-1a: the extraction moves methods that already pass the CRAP gate, so PR-1a stays at about 600 lines) and after the contract of #3112. Line numbers in this phase are of main `7fbddb273`; resolve by member name (`Handle`, `ExtractProperty`) after the children merge. The evaluator uses `request.GetType()`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT:
Encina (.NET 10, C# 14, pre-1.0). Issue #5260, plan docs/plans/dry-run-evaluators-crossborder-processoragreements-dpia-implementation-plan-5260.md, phase 1.
Prerequisites merged: the contract of #3112 (IComplianceDryRunEvaluator, DryRunFinding, DryRunOutcome) and #3102 (CrossBorderTransfer is Block only).

TASK:
1. PR-1a: extract CrossBorderTransferRequirement from TransferBlockingPipelineBehavior; no behavior change.
2. PR-1b: add CrossBorderTransferDryRunEvaluator with the findings of the catalogue; register it as scoped with TryAddEnumerable.
3. PublicAPI, coverage manifest and the changelog fragment through mechanical-fixer. Unit, DI, guard and contract tests; four justification .md files (integration, load, benchmark, property). XML documentation on every public member.

KEY RULES:
- The behavior's observable behavior must not change: same Left values, same logs and counters; existing tests stay green; behavior and evaluator call the same Requirement members.
- The evaluator calls ITransferValidator.ValidateAsync and, only when the destination region requires it, IRecipientCertificationResolver.IsCertifiedAsync; never a service mutation, never IEncina.Send; a finding never carries EncinaError.Message, the block reason, a country code from a request property or a tenant id.
- An unanswerable check is Indeterminate, never WouldAllow; WouldAllow only where the behavior continues. A validator Left is WouldDeny with its own code, an exception Indeterminate crossborder.dry_run.collaborator_threw (both pending the maintainer, D3).
- Guard tests for every public constructor and method argument; coverage targets per flag from the plan; CRAP of every changed method at or below 10.

REFERENCE FILES:
- src/Encina.Compliance.CrossBorderTransfer/Pipeline/TransferBlockingPipelineBehavior.cs, Services/DefaultTransferValidator.cs, Errors/CrossBorderTransferErrors.cs, ServiceCollectionExtensions.cs
- docs/plans/compliance-dry-run-implementation-plan-3112.md (phase 3, the pattern)
```

</details>

---

### Phase 2: ProcessorAgreements Evaluator (pull requests PR-2a and PR-2b)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.Compliance.ProcessorAgreements/ProcessorAgreementRequirement.cs` (`internal static`): `Resolve(Type requestType)` with the `Type`-keyed cache, `TryParseProcessorId`, and the error selection extracted from the behavior: `BuildInvalidDPAError`, `BuildFailureReason` and `IsExpired` (lines 313-371), expressed as a decision record the behavior maps to the same `EncinaError` values and the evaluator maps to the finding of the catalogue (the expired check keeps its order before the incomplete check, line 321 comment).
2. **Create** `src/Encina.Compliance.ProcessorAgreements/ProcessorAgreementDryRunEvaluator.cs` (`public sealed`, `Control` = `"processor-agreements"`, constructor `(IDPAService dpaService, IRequestContextAccessor requestContextAccessor)`, public `const string` codes): attribute, `ProcessorId` parse, the tenant comparison of D2 (both normalized as `ProcessorAgreementTenantScope.Matches` does, `Services/ProcessorAgreementTenantScope.cs` line 99), `HasValidDPAAsync`, then `ValidateDPAAsync` only when the first answer is `false`, exactly the behavior's two-step sequence; one private method per check, each at most 8 complexity (CRAP gate); the evaluator uses `request.GetType()`.
3. **Modify** `ProcessorValidationPipelineBehavior.cs` (delegates the scan and the error selection; keeps the calls, tracing, counters and logging), `ServiceCollectionExtensions.cs` (`TryAddEnumerable(ServiceDescriptor.Scoped<IComplianceDryRunEvaluator, ProcessorAgreementDryRunEvaluator>())` next to line 106), `PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.ProcessorAgreements.json` and the changelog fragment `changelog.d/5260-processor-agreements-dry-run-evaluator.added.md`, the last three through `mechanical-fixer`. XML documentation on every public member.
4. Tests: new `ProcessorAgreementRequirementTests.cs` (PR-2a), new `ProcessorAgreementDryRunEvaluatorTests.cs` (every code: no attribute, invalid reference, mismatch of tenant with null and empty normalization, valid, missing, expired, incomplete, generic fallback, `tenant_required` Left, store Left, exception), added cases in `tests/Encina.UnitTests/Compliance/ProcessorAgreements/ServiceCollectionExtensionsTests.cs` (provider built with `ValidateOnBuild` and `ValidateScopes`), new `ProcessorAgreementDryRunEvaluatorGuardTests.cs`, new `ProcessorAgreementDryRunContractTests.cs` (the real behavior and the evaluator agree for every DPA state and Left; only `HasValidDPAAsync` and `ValidateDPAAsync` are received).
5. Justification files `tests/Encina.IntegrationTests/Compliance/ProcessorAgreements/DryRunEvaluator.md`, `tests/Encina.LoadTests/Compliance/ProcessorAgreements/DryRunEvaluator.md`, `tests/Encina.BenchmarkTests/Encina.Benchmarks/Compliance/ProcessorAgreements/DryRunEvaluator.md` and `tests/Encina.PropertyTests/Compliance/ProcessorAgreements/DryRunEvaluator.md`; the existing `ProcessorAgreementPipelineIntegrationTests.cs` keeps covering the behavior against a real store.
6. PR-2c (one file, after PR-2b): new `tests/Encina.UnitTests/Compliance/ProcessorAgreements/ProcessorAgreementDryRunTenantTests.cs`, which builds the real `DefaultDPAService` over the in-memory read-model store of the existing two-tenant `DefaultDPAService` unit tests and runs the behavior and the evaluator: ambient tenant A with `context.TenantId` A (same decision); `context.TenantId` B (evaluator `Indeterminate` `processor.dry_run.tenant_context_mismatch`, service never called); both null with `RequireTenantContext` on (`processor.tenant_required`, `WouldDeny`); a DPA that exists only for tenant B (missing for A). It proves D2 against what the real service reads; it is its own PR because adding it to PR-2b leaves a margin of about 110 lines (and choosing D4 option B would exceed 1,500).
7. Merge order: after #3096, after #4476 (the two builder methods at complexity 12 and 10, a firm prerequisite of PR-2a: the extraction moves methods that already pass the CRAP gate, so PR-2a stays at about 540 lines) and after the contract of #3112; the error code split of #4716 (its #4780 part is closed, #4943) is already on `main` for `processor.validation_failed`. Line numbers in this phase are of main `7fbddb273`; resolve by member name (`RunCheckAsync`, `BuildInvalidDPAError`) after the children merge.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT:
Issue #5260, plan docs/plans/dry-run-evaluators-crossborder-processoragreements-dpia-implementation-plan-5260.md, phase 2.
Prerequisites merged: the contract of #3112 and #3096 (ProcessorAgreements is Block only). Phase 1 is the pattern.

TASK:
1. PR-2a: extract ProcessorAgreementRequirement from ProcessorValidationPipelineBehavior; no behavior change.
2. PR-2b: add ProcessorAgreementDryRunEvaluator with the findings of the catalogue; register it as scoped with TryAddEnumerable.
3. PublicAPI, manifest and changelog fragment through mechanical-fixer; unit, DI, guard and contract tests; four justification .md files. XML documentation on every public member.

KEY RULES:
- Same two-step call order as the behavior: HasValidDPAAsync, then ValidateDPAAsync only on false. Never any other IDPAService member.
- The tenant the service reads is the ambient one (IRequestContextAccessor), not the context argument: compare them (null and empty are equal) and report processor.dry_run.tenant_context_mismatch as Indeterminate; never set the ambient context and never use the accessor setter (D2, pending the maintainer).
- A Left is WouldDeny with its own code, an exception is Indeterminate processor.dry_run.collaborator_threw (D3, pending the maintainer); never put EncinaError.Message, a processor id, a DPA id or a tenant id in a finding.
- The behavior's observable behavior must not change; the existing manifest targets of the behavior (unit 95, guard 9, contract 70) and of ServiceCollectionExtensions.cs (unit 95, guard 90) are not lowered.
- One private method per check in the evaluator, each at most 8 complexity (CRAP gate); the evaluator uses request.GetType(); PR-2a and PR-2c as in the tasks; line numbers are of main 7fbddb273, resolve by member name after #3102, #3096 and #3093 merge.

REFERENCE FILES:
- src/Encina.Compliance.ProcessorAgreements/ProcessorValidationPipelineBehavior.cs, ProcessorAgreementErrors.cs, ServiceCollectionExtensions.cs, Services/DefaultDPAService.cs, Services/ProcessorAgreementTenantScope.cs
- src/Encina/Abstractions/IRequestContextAccessor.cs, src/Encina/Identity/IRequestContextScopeFactory.cs
```

</details>

---

### Phase 3: DPIA Evaluator (pull requests PR-3a and PR-3b)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.Compliance.DPIA/DPIARequirement.cs` (`internal static`): `Resolve(Type requestType)` with the `Type`-keyed cache, `FullTypeName(Type)` (`FullName ?? Name`, line 166), `IsNotFound(EncinaError)` (252-254), `IsExpired` (246-247) and `Evaluate(DPIAReadModel, RequiresDPIAAttribute, DateTimeOffset nowUtc, string fullTypeName)` returning a decision record (approved, rejected, required with the status, expired) that holds the existing `EncinaError` for a denial; the behavior maps it to the same `Left` values and keeps its logs and counters.
2. **Create** `src/Encina.Compliance.DPIA/DPIADryRunEvaluator.cs` (`public sealed`, `Control` = `"dpia"`, constructor `(IDPIAService service, TimeProvider timeProvider)`, public `const string` codes): attribute, lookup, then `DPIARequirement.Evaluate`, then the tenant check of D5; one private method per check, each at most 8 complexity (CRAP gate); the evaluator uses `request.GetType()`.
3. **Modify** `DPIARequiredPipelineBehavior.cs` (delegates; no behavior change), `ServiceCollectionExtensions.cs` (`TryAddEnumerable(ServiceDescriptor.Scoped<IComplianceDryRunEvaluator, DPIADryRunEvaluator>())` next to line 133), `PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.DPIA.json` and the changelog fragment `changelog.d/5260-dpia-dry-run-evaluator.added.md`, the last three through `mechanical-fixer`. XML documentation on every public member.
4. Tests: new `DPIARequirementTests.cs` (PR-3a), new `DPIADryRunEvaluatorTests.cs` (every code and every `DPIAAssessmentStatus`; expiry on and off with `FakeTimeProvider` at, before and after `NextReviewAtUtc`; `ReviewRequired` false; not found; store `Left`; exception; the D5 cases: an approved assessment of another tenant is `Indeterminate` `dpia.dry_run.tenant_scope_unresolved`, one with a null or `""` tenant is `WouldAllow`, one of the same tenant is `WouldAllow`, a null context tenant against an assessment with a tenant is `Indeterminate`, and a denial of another tenant's assessment is still the behavior's denial), new `DPIADryRunEvaluatorRegistrationTests.cs` (the module has no `ServiceCollectionExtensions` unit test file: a provider built with `ValidateOnBuild` and `ValidateScopes` resolves the evaluator next to the service of #3112), new `DPIADryRunEvaluatorGuardTests.cs`, new `DPIADryRunContractTests.cs` (the real behavior and the evaluator agree for every status and `Left`; only `GetAssessmentByRequestTypeAsync` is received; the one named exception is the D5 case of an approved assessment of another tenant, where the behavior allows and the evaluator is `Indeterminate`).
5. Justification files `tests/Encina.IntegrationTests/Compliance/DPIA/DryRunEvaluator.md`, `tests/Encina.LoadTests/Compliance/DPIA/DryRunEvaluator.md`, `tests/Encina.BenchmarkTests/Encina.Benchmarks/Compliance/DPIA/DryRunEvaluator.md` and `tests/Encina.PropertyTests/Compliance/DPIA/DryRunEvaluator.md`.
6. Merge order: after #3093 and the contract of #3112. Line numbers in this phase are of main `7fbddb273`; resolve by member name (`EvaluateAssessment`, `HandleLookupError`) after the children merge.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT:
Issue #5260, plan docs/plans/dry-run-evaluators-crossborder-processoragreements-dpia-implementation-plan-5260.md, phase 3.
Prerequisites merged: the contract of #3112 and #3093 (DPIA is Block only). Phases 1 and 2 are the pattern.

TASK:
1. PR-3a: extract DPIARequirement from DPIARequiredPipelineBehavior; no behavior change.
2. PR-3b: add DPIADryRunEvaluator with the findings of the catalogue; register it as scoped with TryAddEnumerable.
3. PublicAPI, manifest and changelog fragment through mechanical-fixer; unit, DI, guard and contract tests; four justification .md files. XML documentation on every public member.

KEY RULES:
- Only IDPIAService.GetAssessmentByRequestTypeAsync is called, with requestType.FullName ?? Name as the behavior does; time comes from the injected TimeProvider, never DateTime.UtcNow.
- An approved, unexpired assessment whose non-null TenantId differs from context.TenantId is Indeterminate dpia.dry_run.tenant_scope_unresolved, never WouldAllow; a null assessment tenant is not flagged (D5, pending the maintainer; the lookup itself stays the behavior's unscoped one, #3135); a Left is WouldDeny with its own code and an exception Indeterminate dpia.dry_run.collaborator_threw (D3, pending the maintainer).
- Findings carry the status name, a boolean and codes only: never EncinaError.Message, an assessment id, a tenant id or a request type name taken from client input.
- The behavior's observable behavior must not change; ServiceCollectionExtensions.cs keeps its existing targets (unit 89, guard 2).
- One private method per check in the evaluator, each at most 8 complexity (CRAP gate); the evaluator uses request.GetType(); line numbers are of main 7fbddb273, resolve by member name after #3102, #3096 and #3093 merge.

REFERENCE FILES:
- src/Encina.Compliance.DPIA/DPIARequiredPipelineBehavior.cs, DPIAErrors.cs, ServiceCollectionExtensions.cs, Services/DefaultDPIAService.cs, ReadModels/DPIAReadModel.cs
```

</details>

---

### Phase 4: Documentation and Finalization (pull request PR-4)

<details>
<summary><strong>Tasks</strong></summary>

1. Through `docs-writer`: a section "Dry-run evaluator" in `src/Encina.Compliance.ProcessorAgreements/README.md` and `src/Encina.Compliance.DPIA/README.md` (control id, what it reads, what it never does, the finding codes by pointer to the guide, the ambient tenant rule of D2, the cache staleness of D4), the finding tables of the three modules in `docs/features/compliance-dry-run.md` (created by #3112 phase 5), a short section in `docs/features/cross-border-transfer.md` (the module has no README), and a short "Dry-run evaluator" section in `docs/features/processor-agreements.md` and `docs/features/dpia.md` pointing to the guide (both pages still document `Warn`; the processor-agreements section is limited to the evaluator and does not touch the drift of #4920). Documentation never types coverage figures by hand.
2. Build with zero warnings; every flag of each pull request reaches its target. `docs/INVENTORY.md` and `ROADMAP.md`: not touched (two classes per package, no new package or module).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT:
Issue #5260 plan docs/plans/dry-run-evaluators-crossborder-processoragreements-dpia-implementation-plan-5260.md, phase 4. PR-1a to PR-3b and #3112 phase 5 merged.

TASK:
1. Ask docs-writer for the README sections, the sections of the cross-border-transfer, processor-agreements and dpia feature pages and the guide tables of the finding codes.
2. Report the measured per-file coverage of PR-1a to PR-3b against the plan's targets.

KEY RULES:
- Public text never names a private client application; no hand-typed coverage figures (covref markers).
- Finding codes are copied from the evaluators' public constants, never typed from memory.

REFERENCE FILES:
- .claude/skills/encina-docs/SKILL.md, docs/features/compliance-dry-run.md, docs/features/processor-agreements.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Provision | Use in this feature |
|--------|-----------|---------------------|
| GDPR Chapter V (Articles 44-49) and Schrems II | Transfers to third countries: adequacy, SCCs, TIA | CrossBorderTransfer: the cascade the validator decides |
| GDPR Article 28(3) | Processing by a processor governed by a contract | ProcessorAgreements: a valid DPA with the mandatory terms |
| GDPR Article 35(1) and (11) | DPIA before high-risk processing and its periodic review | DPIA: an approved, unexpired assessment |
| #3089 and SPEC-002 DEC-006 | A compliance control is never optional | Why the dry-run replaces `Warn` and stays out of the request path |
| #3112 plan (code not merged) | Contract, service, register rows C1 to C10 | The contract the evaluators implement; not redefined here |
| ADR-018 | Cross-cutting integration check | The 12-function matrix below |
| ADR-054, ADR-062 | No message in outputs; `ErrorCategory` | Content and category of a finding |
| `AGENTS.md` sections 3 and 9 | Fail closed; tests execute real code | Indeterminate semantics; contract tests |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `TransferBlockingPipelineBehavior`, `ITransferValidator`, `IRecipientCertificationResolver` | `src/Encina.Compliance.CrossBorderTransfer/` | Source of `CrossBorderTransferRequirement`; the validator and resolver are read members of the evaluator |
| `ProcessorValidationPipelineBehavior`, `IDPAService`, `ProcessorAgreementTenantScope` | `src/Encina.Compliance.ProcessorAgreements/` | Source of `ProcessorAgreementRequirement`; the DPA service is the read member; the tenant scope defines the ambient rule |
| `DPIARequiredPipelineBehavior`, `IDPIAService` | `src/Encina.Compliance.DPIA/` | Source of `DPIARequirement`; the service is the read member |
| `CrossBorderTransferErrors`, `ProcessorAgreementErrors`, `DPIAErrors` | the three packages | Codes and categories of the findings that mirror a behavior error |
| `IRequestContextAccessor`, `IRequestContextScopeFactory` | `src/Encina/Abstractions/IRequestContextAccessor.cs`, `src/Encina/Identity/IRequestContextScopeFactory.cs` | The ambient tenant of D2 and the only supported way to set it (by the host, the helper or the CLI of #3112) |
| `RegionRegistry`, `IAdequacyDecisionProvider` | `src/Encina.Compliance.DataResidency/` | Region metadata the CrossBorderTransfer requirement uses for the certification step |
| `ConsentRequirement`, `ConsentDryRunEvaluator`, `ComplianceDryRunService` | created by #3112, not on `main` | The pattern and the runner |

New types: `CrossBorderTransferRequirement`, `CrossBorderTransferDryRunEvaluator`, `ProcessorAgreementRequirement`, `ProcessorAgreementDryRunEvaluator`, `DPIARequirement`, `DPIADryRunEvaluator`
New types: `IComplianceDryRunEvaluator`, `ComplianceDryRunService`, `ConsentDryRunEvaluator` (these three are created by #3112, not by this plan; they are prerequisites)

New files: `src/Encina.Compliance.CrossBorderTransfer/Pipeline/CrossBorderTransferRequirement.cs`, `src/Encina.Compliance.CrossBorderTransfer/Pipeline/CrossBorderTransferDryRunEvaluator.cs`, `src/Encina.Compliance.ProcessorAgreements/ProcessorAgreementRequirement.cs`, `src/Encina.Compliance.ProcessorAgreements/ProcessorAgreementDryRunEvaluator.cs`, `src/Encina.Compliance.DPIA/DPIARequirement.cs`, `src/Encina.Compliance.DPIA/DPIADryRunEvaluator.cs`

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Compliance.CrossBorderTransfer`, `Encina.Compliance.ProcessorAgreements`, `Encina.Compliance.DPIA` | none | No new `[LoggerMessage]` code: the result is returned data (AGENTS.md section 7 claims a range only for logging code); no block of `docs/engineering/eventid-block-registry.md` is claimed |

### Estimated File Count

| PR | Content | New src | Changed src | New tests | Edited tests | Manifest | Other | File count | Lines (est.) |
|----|---------|---------|-------------|-----------|--------------|----------|-------|------------|--------------|
| PR-0 | this plan | 0 | 0 | 0 | 0 | 0 | 1 | 1 | 592 |
| PR-1a | CrossBorderTransfer requirement extraction | 1 | 1 | 1 | 0 | 1 | 0 | 4 | 600 |
| PR-1b | CrossBorderTransfer evaluator | 1 | 2 | 3 | 1 | 1 | 5 | 13 | 1180 |
| PR-2a | ProcessorAgreements requirement extraction | 1 | 1 | 1 | 0 | 1 | 0 | 4 | 540 |
| PR-2b | ProcessorAgreements evaluator | 1 | 2 | 3 | 1 | 1 | 5 | 13 | 1240 |
| PR-2c | ProcessorAgreements real-service tenant test | 0 | 0 | 1 | 0 | 0 | 0 | 1 | 150 |
| PR-3a | DPIA requirement extraction | 1 | 1 | 1 | 0 | 1 | 0 | 4 | 410 |
| PR-3b | DPIA evaluator | 1 | 2 | 4 | 0 | 1 | 5 | 13 | 1170 |
| PR-4 | documentation | 0 | 0 | 0 | 0 | 0 | 6 | 6 | 400 |
| **Total** |  | 6 | 9 | 14 | 2 | 6 | 22 | 59 | 6282 |

Columns sum: 6 + 9 + 14 + 2 + 6 + 22 = 59 = 1 + 4 + 13 + 4 + 13 + 1 + 4 + 13 + 6. Lines count insertions plus deletions, as the pr-size gate does: each extraction pull request deletes about 50 to 110 lines of the behavior and adds about 25 to 30 back, which is included above. The largest pull request is PR-2b at about 1,240 lines and 13 files, with a margin of about 260 lines and two files. The PR-1a and PR-2a figures assume #4479 and #4476 merged first (the extraction then moves methods that already pass the CRAP gate); without them `Handle` of CrossBorderTransfer (complexity 54) must be decomposed inside PR-1a, which rewrites most of the 313-line behavior and costs about 900 to 1,000 lines, still inside the limits, which is why they are firm prerequisites and not alternatives. The real-service tenant test is PR-2c because adding it to PR-2b leaves a margin of about 110 lines. Interfaces: `IComplianceDryRunEvaluator` is a prerequisite and these are among its first implementers after `ConsentDryRunEvaluator`; no existing implementer or `new` site changes (T4).

### Pull Request Split

| PR | Files | Lines |
|----|-------|-------|
| PR-0 (this plan) | `docs/plans/dry-run-evaluators-crossborder-processoragreements-dpia-implementation-plan-5260.md` | 592 |
| PR-1a | `src/Encina.Compliance.CrossBorderTransfer/Pipeline/CrossBorderTransferRequirement.cs`, `src/Encina.Compliance.CrossBorderTransfer/Pipeline/TransferBlockingPipelineBehavior.cs`, `.github/coverage-manifest/Encina.Compliance.CrossBorderTransfer.json`, `tests/Encina.UnitTests/Compliance/CrossBorderTransfer/Pipeline/CrossBorderTransferRequirementTests.cs` | 600 |
| PR-1b | `src/Encina.Compliance.CrossBorderTransfer/Pipeline/CrossBorderTransferDryRunEvaluator.cs`, `src/Encina.Compliance.CrossBorderTransfer/ServiceCollectionExtensions.cs`, `src/Encina.Compliance.CrossBorderTransfer/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.CrossBorderTransfer.json`, `tests/Encina.UnitTests/Compliance/CrossBorderTransfer/Pipeline/CrossBorderTransferDryRunEvaluatorTests.cs`, `tests/Encina.UnitTests/Compliance/CrossBorderTransfer/ServiceCollectionExtensionsTests.cs`, `tests/Encina.GuardTests/Compliance/CrossBorderTransfer/CrossBorderTransferDryRunEvaluatorGuardTests.cs`, `tests/Encina.ContractTests/Compliance/CrossBorderTransfer/CrossBorderTransferDryRunContractTests.cs`, `tests/Encina.IntegrationTests/Compliance/CrossBorderTransfer/DryRunEvaluator.md`, `tests/Encina.LoadTests/Compliance/CrossBorderTransfer/DryRunEvaluator.md`, `tests/Encina.BenchmarkTests/Encina.Benchmarks/Compliance/CrossBorderTransfer/DryRunEvaluator.md`, `tests/Encina.PropertyTests/Compliance/CrossBorderTransfer/DryRunEvaluator.md`, `changelog.d/5260-cross-border-transfer-dry-run-evaluator.added.md` | 1180 |
| PR-2a | `src/Encina.Compliance.ProcessorAgreements/ProcessorAgreementRequirement.cs`, `src/Encina.Compliance.ProcessorAgreements/ProcessorValidationPipelineBehavior.cs`, `.github/coverage-manifest/Encina.Compliance.ProcessorAgreements.json`, `tests/Encina.UnitTests/Compliance/ProcessorAgreements/ProcessorAgreementRequirementTests.cs` | 540 |
| PR-2b | `src/Encina.Compliance.ProcessorAgreements/ProcessorAgreementDryRunEvaluator.cs`, `src/Encina.Compliance.ProcessorAgreements/ServiceCollectionExtensions.cs`, `src/Encina.Compliance.ProcessorAgreements/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.ProcessorAgreements.json`, `tests/Encina.UnitTests/Compliance/ProcessorAgreements/ProcessorAgreementDryRunEvaluatorTests.cs`, `tests/Encina.UnitTests/Compliance/ProcessorAgreements/ServiceCollectionExtensionsTests.cs`, `tests/Encina.GuardTests/Compliance/ProcessorAgreements/ProcessorAgreementDryRunEvaluatorGuardTests.cs`, `tests/Encina.ContractTests/Compliance/ProcessorAgreements/ProcessorAgreementDryRunContractTests.cs`, `tests/Encina.IntegrationTests/Compliance/ProcessorAgreements/DryRunEvaluator.md`, `tests/Encina.LoadTests/Compliance/ProcessorAgreements/DryRunEvaluator.md`, `tests/Encina.BenchmarkTests/Encina.Benchmarks/Compliance/ProcessorAgreements/DryRunEvaluator.md`, `tests/Encina.PropertyTests/Compliance/ProcessorAgreements/DryRunEvaluator.md`, `changelog.d/5260-processor-agreements-dry-run-evaluator.added.md` | 1240 |
| PR-2c | `tests/Encina.UnitTests/Compliance/ProcessorAgreements/ProcessorAgreementDryRunTenantTests.cs` | 150 |
| PR-3a | `src/Encina.Compliance.DPIA/DPIARequirement.cs`, `src/Encina.Compliance.DPIA/DPIARequiredPipelineBehavior.cs`, `.github/coverage-manifest/Encina.Compliance.DPIA.json`, `tests/Encina.UnitTests/Compliance/DPIA/DPIARequirementTests.cs` | 410 |
| PR-3b | `src/Encina.Compliance.DPIA/DPIADryRunEvaluator.cs`, `src/Encina.Compliance.DPIA/ServiceCollectionExtensions.cs`, `src/Encina.Compliance.DPIA/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.DPIA.json`, `tests/Encina.UnitTests/Compliance/DPIA/DPIADryRunEvaluatorTests.cs`, `tests/Encina.UnitTests/Compliance/DPIA/DPIADryRunEvaluatorRegistrationTests.cs`, `tests/Encina.GuardTests/Compliance/DPIA/DPIADryRunEvaluatorGuardTests.cs`, `tests/Encina.ContractTests/Compliance/DPIA/DPIADryRunContractTests.cs`, `tests/Encina.IntegrationTests/Compliance/DPIA/DryRunEvaluator.md`, `tests/Encina.LoadTests/Compliance/DPIA/DryRunEvaluator.md`, `tests/Encina.BenchmarkTests/Encina.Benchmarks/Compliance/DPIA/DryRunEvaluator.md`, `tests/Encina.PropertyTests/Compliance/DPIA/DryRunEvaluator.md`, `changelog.d/5260-dpia-dry-run-evaluator.added.md` | 1170 |
| PR-4 | `src/Encina.Compliance.ProcessorAgreements/README.md`, `src/Encina.Compliance.DPIA/README.md`, `docs/features/cross-border-transfer.md`, `docs/features/processor-agreements.md`, `docs/features/dpia.md`, `docs/features/compliance-dry-run.md` | 400 |

### Coverage Targets

Current targets `Encina.Compliance.CrossBorderTransfer`: contract 15, guard 20, property 15, unit 70
Current targets `Encina.Compliance.ProcessorAgreements`: contract 15, guard 20, property 15, unit 70
Current targets `Encina.Compliance.DPIA`: contract 15, guard 20, property 15, unit 70
Current targets `cov:Encina.Compliance.ProcessorAgreements/ProcessorValidationPipelineBehavior.cs`: unit 95, guard 9, contract 70
Current targets `cov:Encina.Compliance.ProcessorAgreements/ServiceCollectionExtensions.cs`: unit 95, guard 90
Current targets `cov:Encina.Compliance.DPIA/ServiceCollectionExtensions.cs`: unit 89, guard 2

The CrossBorderTransfer and DPIA behaviors and the CrossBorderTransfer `ServiceCollectionExtensions.cs` list only `defaultTests` (no per-file targets); the new files have no entry. Each pull request adds entries for the files it creates or touches and never lowers a target above. Flags are the ones the files' `defaultTests` give (unit, guard, contract); property, integration, load and benchmark are justified in four `.md` files per module (decisions are table-driven; the evaluator reads module abstractions, no database or concurrency).

Proposed targets for the three modules (a touched file is raised to the measured baseline when that is higher, measured at briefing with the command of AGENTS.md section 9):

| File (per module) | Unit | Guard | Contract | Justification |
|-------------------|------|-------|----------|---------------|
| `<Module>Requirement.cs` | 90 (set in the "a" PR) | 25 (set in the "b" PR) | 50 (set in the "b" PR) | Extracted decision code, internal, with `ThrowIfNull` on its public-to-assembly members that the guard file of the "b" PR reaches; the "a" PR ships only a unit test, so the guard and contract entries come with the tests of the "b" PR, which never lower the "a" values |
| `CrossBorderTransferDryRunEvaluator.cs` | 90 | 30 | 60 | Every code of the catalogue is unit tested; guard reaches the four constructor checks and the two `EvaluateAsync` checks plus a valid-argument call; the contract test compares it with the behavior |
| `ProcessorAgreementDryRunEvaluator.cs` | 90 | 30 | 60 | Same reasoning with the two constructor checks of this evaluator and the tenant comparison driven by unit tests |
| `DPIADryRunEvaluator.cs` | 90 | 30 | 60 | Same reasoning with the two constructor checks; expiry driven by `FakeTimeProvider` |
| `TransferBlockingPipelineBehavior.cs`, `DPIARequiredPipelineBehavior.cs` (touched, no entry today) | measured at briefing | measured at briefing | measured at briefing | Each flag is set to the value measured at briefing with the command of AGENTS.md section 9, rounded down, with a one-sentence justification; the sibling behavior measured guard 9.6 and contract 74.0, so no number is proposed here without a measurement |
| `ProcessorValidationPipelineBehavior.cs` (touched) | 95 | 9 | 70 | The existing targets, kept as they are (measured 97.95%, 9.6% and 74.0% in the manifest justifications) |
| `ServiceCollectionExtensions.cs` (touched) | 70 (CrossBorderTransfer), 95 (ProcessorAgreements), 89 (DPIA) | 20 (CrossBorderTransfer), 90 (ProcessorAgreements), 2 (DPIA) | 0 | One registration line proven by the DI test with `ValidateOnBuild` and `ValidateScopes`; ProcessorAgreements and DPIA keep their current entries; the contract flag has no coverable line here because the contract tests do not call the registration |

The guard targets are the share of the evaluator's coverable lines that argument validation reaches; they are re-measured with the command of AGENTS.md section 9 when each pull request is briefed, and each is set to the measured value (never to a padded one) with its one-sentence justification. No existing manifest target is lowered.

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
You are implementing issue #5260 - the compliance dry-run evaluators of CrossBorderTransfer, ProcessorAgreements and DPIA - in six
module pull requests (an extraction PR-1a, PR-2a, PR-3a with no behavior change, then the evaluator PR-1b, PR-2b, PR-3b) and one
documentation pull request (PR-4). PR-1x merges after #3102, PR-2x after #3096, PR-3x after #3093; the evaluator pull requests
wait for the contract of #3112 (IComplianceDryRunEvaluator, DryRunFinding, DryRunOutcome).

PROJECT CONTEXT:
- Encina .NET 10 / C# 14, pre-1.0, no [Obsolete], no compatibility layers. Edit with Edit/Write only; PublicAPI, manifests and
  changelog fragments through mechanical-fixer; READMEs and the guide through docs-writer; the registration is written by the worker.
- The dry-run never dispatches the request and never becomes a runtime mode; each module reuses its policy code through an
  internal <Module>Requirement that the behavior and the evaluator both call.

IMPLEMENTATION OVERVIEW:
1. PR-1a then PR-1b CrossBorderTransfer: CrossBorderTransferRequirement; CrossBorderTransferDryRunEvaluator (validator, certification resolver, options, service provider; scoped), contract test.
2. PR-2a then PR-2b ProcessorAgreements: ProcessorAgreementRequirement; ProcessorAgreementDryRunEvaluator (DPA service, request context accessor; scoped), contract test.
3. PR-3a then PR-3b DPIA: DPIARequirement; DPIADryRunEvaluator (DPIA service, time provider; scoped), contract test.
4. PR-4: README sections, the cross-border-transfer page and the finding tables in the guide of #3112.

KEY PATTERNS:
- Fail closed: an unanswerable check is Indeterminate and the evaluator is never more permissive than its behavior; a collaborator
  Left is WouldDeny with its own code and an exception is Indeterminate (D3); the ProcessorAgreements evaluator compares the
  context tenant with the ambient one and is Indeterminate on a mismatch (D2); the DPIA evaluator is Indeterminate on an assessment of another tenant (D5).
- Findings carry codes, outcomes, categories and fixed tokens only: never EncinaError.Message, a block reason, ids or claim values.
- The evaluators call read members only; every contract test asserts, with ReceivedCalls(), that only the behavior's own read
  members were called.
- Guard tests for every public constructor and method argument; a DI test with ValidateOnBuild and ValidateScopes; CRAP of changed
  methods at or below 10; XML documentation on every public API.
- Do not fix #3395, #3135 or #3398 in these pull requests, and do not set an ambient request context from an evaluator.

REFERENCE FILES:
- src/Encina.Compliance.CrossBorderTransfer/Pipeline/TransferBlockingPipelineBehavior.cs
- src/Encina.Compliance.ProcessorAgreements/ProcessorValidationPipelineBehavior.cs
- src/Encina.Compliance.DPIA/DPIARequiredPipelineBehavior.cs
- docs/plans/compliance-dry-run-implementation-plan-3112.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | The evaluators add no cache; they read through the DPA service's and the CrossBorderTransfer route caches (the DPIA service has none on `main`), which the issue's own row ("a dry-run must read current state") contradicts: Dilemma D4 |
| 2 | OpenTelemetry | ❌ N/A | The result is returned data; no new span or meter, and the requirement classes carry none, so the behaviors' counters and activity stay with the behaviors; the services emit no counter on these read paths (DPIA's `ServiceOperationErrors` only on an exception) |
| 3 | Structured Logging | ❌ N/A | The report is the output; no `[LoggerMessage]` and no EventId (Research, Event ID Allocation) |
| 4 | Health Checks | ❌ N/A | An evaluation is not a checkable dependency; the module health checks are unchanged |
| 5 | Validation | ✅ Phases 1 to 3 | Argument checks on the request and context, constructor guards, `ThrowIfNull` in the requirement members; a request that does not resolve is a finding, never a pass; guard tests |
| 6 | Resilience | ❌ N/A | No new external call: the CrossBorderTransfer evaluator makes the validator and certification calls the behavior already makes; a transient failure shows as a denial or `Indeterminate`, with no retry |
| 7 | Distributed Locks | ❌ N/A | Read-only; no shared state is written |
| 8 | Transactions | ❌ N/A | Read-only; no unit of work is opened |
| 9 | Idempotency | ❌ N/A | Repeating a dry-run changes nothing |
| 10 | Multi-Tenancy | ✅ Phase 2 | Integrate: the ProcessorAgreements tenant comparison (D2). Deferred, not implemented here: #3135 and #3398 (DPIA reads are not tenant scoped, the lookup is inherited; the evaluator's answer for another tenant's assessment is D5) and the CrossBorderTransfer `TransferRequest` inputs, #5282 (the tenant and module are unused). The tenant rule of the report is enforced once by the #3112 service (a missing tenant with multi-tenancy on is a `Left`); the only tenant logic these PRs implement is the ambient-versus-context comparison of the ProcessorAgreements evaluator; the DPA reads are already scoped to the ambient tenant on `main` |
| 11 | Module Isolation | ❌ N/A | Compliance packages, not application modules; the CrossBorderTransfer evaluator passes the ambient module id to the validator as the behavior does, without enforcing anything |
| 12 | Audit Trail | ❌ N/A | The evaluators write no audit entry and read no personal data (types, configuration, an assessment status, a DPA state, a transfer outcome); the CLI run is audited by #3112 (its Design Choice 4) |

Deferred items: row 10, #3135 and #3398 (open) and the CrossBorderTransfer `TransferRequest` inputs, #5282 (Next Steps, item 3). No `[FEATURE]` follow-up is found inside this plan.

---

## Prerequisites & Dependencies

### Required Prerequisites

| Prerequisite | Status | Notes |
|-------------|--------|-------|
| #3112 D1 (contract, service, registration) | Open; plan on `main`, code not | All three evaluators implement its `IComplianceDryRunEvaluator`; none of its types is on `main` |
| #3102, #3096, #3093 (Warn removal) | Open | Each module's PRs merge after its child (same behavior file, S5) |
| #4479 (CrossBorderTransfer `Handle` at cyclomatic complexity 54) and #4476 (ProcessorAgreements `BuildBlockError` 12, `BuildFailureReason` 10) | Open | Firm prerequisites, not alternatives, and only for the methods the PRs touch, not the whole backlog of those issues: PR-1a is briefed only after the `Handle` row of #4479 and PR-2a after the two builder rows of #4476 (`BuildBlockError`, `BuildFailureReason`) are merged (the `crap-gate` fails a PR that changes a method above CRAP 10, whatever its coverage, and a moved method counts as new), or after a measured CRAP table of the behavior, taken after #3102 and #3096, shows every changed method at 10 or less; each moved or new `Requirement` method is at complexity 10 or less. They edit the same behavior files as the Warn-removal children, so the merge order of those is fixed before briefing. These PRs merge to `main` before the carrier migration of their package; the migration converts them with the rest of the package (ADR-064, order of the work, item 3) |
| Maintainer answer to Design Choice 1 of #3112 (D1 here) | Pending | The six code PRs are briefed only after it |

### Recommended (Not Blocking)

| Dependency | Issue | Notes |
|-----------|-------|-------|
| #3112 D3 (`ConsentDryRunEvaluator`) | #3112 | The pattern these three follow |
| #3112 D5 (guide) | #3112 | PR-4 extends it |
| CrossBorderTransfer route lookups always not found | #3395 | The evaluator reports `crossborder.transfer_blocked` for every non-adequate destination until it is fixed, as the behavior does |
| DPIA service not tenant scoped; assessment ownership | #3135, #3398 | D5; inherited by the evaluator |
| ProcessorAgreements tenant scoping | #3517 (open; the DPA and processor reads are scoped on `main`) | D2 relies on the ambient tenant the service reads |
| Error code split | #4716 | The constants change, not the evaluator (T2) |
| ProcessorAgreements docs drift | #4920 | Finding 7 |
| Compliance services report a failed load as not found | #4664 | A store outage may read as a plain denial through the same `NotFound` path; not changed here |

---

## Next Steps

1. Link this plan from #5260 and ask the maintainer to answer Design Choices 1 to 5 when work starts; D1 is answered once on #3112 and applies here. The recommendations of D2 to D5 in the phase prompts are pending the maintainer. Tell the maintainer that D2 option A needs the #3112 helper and CLI to establish the ambient tenant through `IRequestContextScopeFactory`, and that D2 option B is a #3112 amendment decided once for every batch.
2. Open one sub-issue per pull request under the parent #5260, grouped per module: PR-1a and PR-1b (CrossBorderTransfer), PR-2a and PR-2b (ProcessorAgreements), PR-3a and PR-3b (DPIA) and PR-4 (documentation), each with at most 15 files and 1,500 lines (insertions plus deletions) and the targets of Research; PR-2c is a sub-issue under PR-2b; each "b" is briefed only after the contract of #3112 and its Warn-removal child are merged. After the sub-issues are opened, edit item 2 and the Size paragraph of #5260 to say eight pull requests (the issue says three). One sub-issue per module is not possible because a module in one pull request exceeds the limits (Delivery order and size).
3. The `TransferRequest` inputs of CrossBorderTransfer (finding 6 and 10) are issue #5282 (open); the route lookups themselves are #3395.
4. Dilemma D3 is answered once for #5234, #5235, #5260 and #5272 and changes the outcome constants or the return of the three evaluators only; D4 and D5 are answered when PR-2b and PR-3b are briefed; D2 when PR-2b is briefed.
5. Unverified assumptions to settle at briefing: whether the CLI host of #2983 can run an evaluator under an ambient tenant, and how the DI tests satisfy the Marten and cache dependencies of `AddEncinaProcessorAgreements`, `AddEncinaDPIA` and `AddEncinaCrossBorderTransfer`.