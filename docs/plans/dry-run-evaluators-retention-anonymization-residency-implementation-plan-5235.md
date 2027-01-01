# Implementation Plan: Compliance Dry-Run Evaluators for Retention, Anonymization and DataResidency (Evaluators Over Policy Code Shared With the Pipeline Behaviors)

> **Issue**: [#5235](https://github.com/dlrivada/Encina/issues/5235)
> **Type**: Feature (compliance, tooling), batch 2 of 5 of the evaluators of the modules other than Consent
> **Related**: #3112 (the dry-run contract, service, helper and CLI command; plan `docs/plans/compliance-dry-run-implementation-plan-3112.md`, nothing of it is on `main` yet), #3089 (EPIC: compliance controls are never optional) and its children #3098 (Retention), #3100 (Anonymization) and #3092 (DataResidency), #3090, #1921 (a changed `[DataResidency]` attribute has no effect once its policy exists), #686 (applicability resolver), ADR-018, ADR-054, ADR-062, SPEC-002 DEC-006
> **Complexity**: Medium (three small extractions and three read-only evaluators; the care is in what a check on the response means before the handler runs, and in not changing what the behaviors decide)
> **Estimated Scope**: ~700 lines of production code and ~4,200 lines of tests, manifests, justification files and documentation (insertions plus deletions, about 4,900 in total), in seven pull requests (an extraction and an evaluator per module, and one for documentation), each at most 13 files and 1,050 lines

---

## Summary

### What exists today (read on 2026-12-16, main `7839452e8`)

- The three behaviors are present and none has an evaluator. All three are `IPipelineBehavior<TRequest, TResponse>` registered with `TryAddEnumerable` as transient open generics in each module's `ServiceCollectionExtensions.cs`, and all three cache their attribute scan in `static readonly` fields of the closed generic type (`RetentionValidationPipelineBehavior.cs` line 79, `AnonymizationPipelineBehavior.cs` line 79, `DataResidencyPipelineBehavior.cs` lines 66-79). A dry-run has only a request object, so the scan must also be callable by `Type`.
- **Retention** (`RetentionValidationPipelineBehavior.cs`) works on the response, after the handler. Order: step 1 `Disabled` returns the handler result (lines 135-139); step 2 a response type with no `[RetentionPeriod]` with a positive period is skipped (lines 144-147); step 3 the handler runs (153); step 4 a handler `Left` passes through (156-163); step 5 for every decorated field `TrackRetentionRecordAsync` (242-271) resolves the entity id from the response's `EntityId` or `Id` property (400-415, 470-487), blocks when it is blank (`HandleMissingEntityId`, 343-355), takes the period from the attribute (365-368) and **writes** a record with `IRetentionRecordService.TrackEntityAsync` carrying `context?.TenantId` and the module id (292-301). A failure is `Block` (return the error) or `Warn` (log and let the response through) in `BuildEnforcementResult` (326-337). It reads no principal and needs no tenant.
- **Anonymization** (`AnonymizationPipelineBehavior.cs`) also works on the response. Order: `Disabled` (133-137); no `[Anonymize]`, `[Pseudonymize]` or `[Tokenize]` on a readable and writable property (142-146, 458-461); handler (149); handler `Left` passes through (152-155); then per field, only when the property value is not null (240-244): `[Anonymize]` needs a registered `IAnonymizationTechnique` for the technique (286-290) that `CanApply` the property type (292-297), then `ApplyAsync`; `[Pseudonymize]` needs a string value (310-315) and a key id from the attribute or `IKeyProvider.GetActiveKeyIdAsync` (319-336), then `IPseudonymizer`; `[Tokenize]` needs a string value (351-356), then `ITokenizer.TokenizeAsync`, which **writes** a token mapping with `ITokenMappingStore.StoreAsync` (`DefaultTokenizer.cs` line 108). A failure is `Block` or `Warn` in `ApplyEnforcement` (376-394). It needs no tenant, principal or HTTP context.
- **DataResidency** (`DataResidencyPipelineBehavior.cs`) works on the request, before the handler. Order: `Disabled`, or neither `[DataResidency]` nor `[NoCrossBorderTransfer]` (`ShouldSkipEnforcement`, 177-189); current region from `IRegionContextProvider.GetCurrentRegionAsync` (163), a `Left` is `Block` (return it) or `Warn` (continue) (239-255); `[DataResidency]` only: `IResidencyPolicyService.IsAllowedAsync(category, region)` (300), a `Left` (331-344) or a `false` (346-363) is `Block` or `Warn`, then, when `RequireAdequacyDecision`, `IRecipientCertificationResolver.IsCertifiedAsync` and `IAdequacyDecisionProvider.HasAdequacy` (365-409), a miss is `Block`, or `Warn` which continues; `[NoCrossBorderTransfer]` is only logged (`LogNoCrossBorderConstraint`, 221-229); the handler runs (212); on success with `TrackDataLocations` it **writes** a location with `IDataLocationService.RegisterLocationAsync` (415-438). The region comes from `IRegionContextProvider`, whose method takes no request context (`IRegionContextProvider.cs`); the default reads `DataResidencyOptions.DefaultRegion` (`DefaultRegionContextProvider.cs` lines 54-74).
- The children of #3089 (#3098, #3100, #3092) delete the enum, the property and the `Warn` and `Disabled` branches and keep `Block` (their Expected Behavior sections). This plan is written for the `Block`-only behaviors: it mirrors the `Block` branch, and each module's pull request merges after its child.
- #3112 provides the contract this plan implements and does not exist on `main`. It is listed here as a prerequisite, never as existing: `IComplianceDryRunEvaluator` (`Control`, `EvaluateAsync(object request, IRequestContext context, CancellationToken)` returning `Either<EncinaError, IReadOnlyList<DryRunFinding>>`), `DryRunFinding`, `DryRunOutcome` (`WouldAllow`, `WouldDeny`, `NotApplicable`, `Indeterminate`), `ComplianceDryRunService` (runs every registered evaluator, an exception becomes `Indeterminate`, `Indeterminate` counts as a denial in the report, a missing tenant with multi-tenancy on is a `Left`) and the reference evaluator `ConsentDryRunEvaluator` over `ConsentRequirement` (its phase D3).

### What this plan delivers

- Per module, in the module's own package and no new project: an `internal static <Module>Requirement` holding the decision code extracted from the behavior (attribute scan by `Type`, the static checks, the shared decision helpers) that the behavior and the evaluator both call, and a `public sealed <Module>DryRunEvaluator : IComplianceDryRunEvaluator` registered with `TryAddEnumerable`. Controls: `retention`, `anonymization`, `data-residency`.
- A contract test per module proving the behavior and the evaluator decide equally for the same inputs and that the evaluator writes nothing (the substitutes of `TrackEntityAsync`, `TokenizeAsync` and `RegisterLocationAsync` receive no call).
- A finding catalogue per module (below). Every finding code is listed there; a finding carries a code, a category, an outcome and a constant detail or a property or type name, never `EncinaError.Message`, a subject id, a user id or a claim value.
- Not delivered: the contract and service (#3112), removal of any `Warn` mode (the children of #3089), the evaluators of the other eleven modules (batches 1, 3, 4 and 5), and any fix of the three defects found below (#5246, #5247, #5248).
- Affected packages: `Encina.Compliance.Retention`, `Encina.Compliance.Anonymization`, `Encina.Compliance.DataResidency`. Provider category: none (the evaluators read policy through each module's own abstractions; no provider-specific code, so the 10-provider database rule of AGENTS.md section 5 does not apply).

### Where a module does not fit the #3112 contract (findings)

1. **Checks on the response.** Retention and Anonymization decide after the handler, from the response value (the entity id of the response, the populated fields, the result of `TrackEntityAsync` and of the transformations). A dry-run that never calls the handler cannot answer them. The evaluator reports `Indeterminate` for that part and answers everything it can from types and configuration. Because #3112 counts `Indeterminate` as a denial, every request whose response is decorated shows `WouldDeny` in the report; #3112 has no outcome for "applies, answerable only after the handler". This is Dilemma D2.
2. **`EvaluateAsync` receives the request, the behaviors key on the response type.** The evaluator resolves `TResponse` from the single `IRequest<TResponse>` of the request type (Trivial T3); none or several is `Indeterminate`.
3. **The region is the one of the process that runs the dry-run.** `IRegionContextProvider.GetCurrentRegionAsync` takes no `IRequestContext` and a request carries no region, so the only region an evaluator can see is the provider's ambient or default one (`DataResidencyOptions.DefaultRegion` for the default provider, `DefaultRegionContextProvider.cs` lines 54-74). A `WouldAllow` therefore means "the region of this process is allowed", not "the request would be allowed where it runs", and a custom provider that reads an ambient `HttpContext` or tenant finds none when the CLI of #3112 runs the evaluator. Dilemma D5; the finding detail names the region source.
4. **`[NoCrossBorderTransfer]` was never enforced** (`DataResidencyPipelineBehavior.cs` lines 221-229 and 257-272 on the parent: it selected the data category and wrote a debug log). Dilemma D4; defect recorded in issue #5247, fixed by a separate pull request that denies the request outside `DefaultRegion`.
5. **A `[RetentionPeriod]` with a `DataCategory` and no `Days` or `Years` is dropped** by the scan (`RetentionValidationPipelineBehavior.cs` lines 431 and 450), so the policy fallback at line 365 is unreachable and the response is not tracked, against the attribute's documentation. The evaluator mirrors the behavior (`NotApplicable` with its own code); defect recorded in issue #5248.
6. **A metric increment.** `DefaultResidencyPolicyService.IsAllowedAsync` adds to `DataResidencyDiagnostics.PolicyChecksTotal` (`DefaultResidencyPolicyService.cs` line 328) when it finds a non-empty policy; an evaluator calling it counts one policy check. Dilemma D3.
7. **The residency policy read is not tenant-filtered** (`DefaultResidencyPolicyService.cs` lines 249-251 query by category and `IsActive` only), the same read the behavior makes; the evaluator changes nothing and inherits the result (defect recorded in issue #5246). Issue #1921 shows the other side: the stored policy, not the attribute, decides, in the behavior and so in the evaluator.

Dilemma D1: How the dry-run reuses policy code (inherited from Design Choice 1 of #3112, still pending the maintainer; this plan does not decide it).
Dilemma D2: What an evaluator reports for a check that exists but can only be answered after the handler (Retention and Anonymization).
Dilemma D3: Whether the DataResidency evaluator may increment `PolicyChecksTotal` by calling `IResidencyPolicyService.IsAllowedAsync`.
Dilemma D4: What the DataResidency evaluator reports for `[NoCrossBorderTransfer]`, which the behavior enforces against the home region (`DefaultRegion`).
Dilemma D5: Which region the DataResidency evaluator evaluates, and what it reports when that region cannot be resolved.
Dilemma D6: What the DataResidency evaluator does with a `Left` of the policy lookup (a finding, or the `Left` returned unchanged as row C1 of #3112 says for an evaluator).

---

## Design Choices

<details>
<summary><strong>1. How the dry-run reuses the policy code (inherited from #3112, Design Choice 1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One evaluator per module over `<Module>Requirement`, policy code both the behavior and the evaluator call; the service runs the evaluators and never the pipeline** | No runtime dry-run branch in any behavior (the principle of #3089); a contract test can assert equal decisions; the evaluator can answer the remaining checks when the handler is not run | A small extraction per module: here the attribute scan moves from `static readonly` fields of the closed generic type to a `Type`-keyed cache, and the decision helpers become static members |
| **B) Run the real behaviors in a recording mode switched by a dry-run flag in the request context** | No extraction | Re-creates a runtime mode in every behavior, which #3089 removes; for these modules it also cannot work: Retention and Anonymization decide after the handler and their only side effects are the very writes (`TrackEntityAsync`, `StoreAsync`, `RegisterLocationAsync`) a dry-run must not make, so each write would need a second recording branch |
| **C) Static reading of the attributes** | No evaluation code | Reports which controls apply, never what the policy store, the key provider or the region would decide |

### Chosen Option: **A - Evaluators over shared policy code** (recommended, pending the maintainer)

### Rationale

- Same reasoning as #3112: A wins when no runtime dry-run branch may exist (the principle of #3089). Under A this plan is as written: three `<Module>Requirement` classes and three evaluators. Under B the three pull requests change: no evaluator and no `Requirement`; each behavior gains a recording branch around every write (`TrackEntityAsync`, `ITokenizer`, `RegisterLocationAsync`) and a way to stop before the handler, the contract test is replaced by a test of the flag, and the `Indeterminate` of D2 disappears only if the recording mode runs the handler, which a dry-run must not. Under C each pull request shrinks to an attribute inventory (no key provider, region or policy read), at the cost of answering none of the questions the report exists for.
- The plan waits for the maintainer's answer on #3112 before any of the three pull requests is briefed.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. What an evaluator reports for a check answerable only after the handler</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Indeterminate`, with a distinct code per module (`retention.dry_run.record_tracking_after_handler`, `anonymization.dry_run.transformation_after_handler`); the statically answerable checks keep their own findings** | Fail closed (AGENTS.md section 3: an unanswerable check is never allowed); the report says exactly what was not decided | `Indeterminate` counts as a denial in #3112, so every request with a decorated response shows `WouldDeny`; an operator must read the codes to tell a defect from "decided after the handler" |
| **C) Ask #3112 for a fifth outcome (for example `DeferredToResponse`) that the report shows but does not count as a denial** | The report is both truthful and usable as a gate | Changes the contract and the plan of #3112, which this plan must not redefine; it needs the maintainer and an update of the contract test of every module |

`NotApplicable` is not an option: it would say a check that can deny the response (missing entity id, a failed `TrackEntityAsync`, a failed transformation) cannot, which is false and fails open.

### Chosen Option: **A - `Indeterminate` with distinct codes** (recommended, pending the maintainer)

### Rationale

- A follows the fail-closed rule of AGENTS.md section 3 and mirrors the parent's own treatment of an unanswerable evaluation. Its consequence, stated plainly: every request whose response is decorated with `[RetentionPeriod]`, `[Anonymize]`, `[Pseudonymize]` or `[Tokenize]` counts as a denial in the #3112 report, so `ShouldBeAllowed` of the #3112 helper can never pass for it and the CLI exit code is 2 for it. C wins when the report is used as a gate on applications that decorate responses; it costs a contract change, is raised in Next Steps for the maintainer and is not decided here. The three evaluators are written so that moving to C changes only the outcome and the `WouldDeny` aggregation, not the checks.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Whether the DataResidency evaluator may increment PolicyChecksTotal</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The evaluator calls `IResidencyPolicyService.IsAllowedAsync`, the member the behavior calls (`DataResidencyPipelineBehavior.cs` line 300); a dry-run adds to the in-process counter** | Behavior and evaluator go through the same service, including a custom `IResidencyPolicyService` registered by the application, so the contract test holds with any implementation; no change to the service; a counter is a metric, not a store | The operational "policy checks" counter includes operator-invoked dry-runs (rare, explicit) |
| **B) Add a read-only member to `IResidencyPolicyService` that decides without counting, and call it from the evaluator** | The counter stays operational only | A public interface change that every custom implementation must follow (a new member to implement, a PublicAPI change in a third file of the PR); the behavior would keep calling the other member, so two members must be kept equal |

### Chosen Option: **A - Call the same member** (recommended, pending the maintainer)

### Rationale

- A wins on equality of decisions with any registered service and on size. B wins when dashboards or alerts are built on the policy-check rate and a rare extra count is unacceptable; it needs its own interface decision and touches the third file `DefaultResidencyPolicyService.cs`. The brief's rule "no write to any store" holds under both: a counter is not a store.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. What the evaluator reports for [NoCrossBorderTransfer]</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Mirror the behavior: the home-region check of #5247 (`WouldDeny` with the code `residency.dry_run.region_not_home` when the provider's region is not `DataResidencyOptions.DefaultRegion`, or none is configured); when the region matches, `Indeterminate` with the code `residency.dry_run.home_region_unverified`, never `WouldAllow`** | Evaluator and behavior decide equally where the behavior denies (the contract test passes); a match is not reported as a pass, because the default provider always reports `DefaultRegion` and the dry-run cannot prove where the process runs | A matching region shows as `Indeterminate` (a denial in the #3112 report), so an operator must read the code to see why |
| **B) `Indeterminate` with the same code, so the report shows `WouldDeny`** | Never reads as a pass for a declared prohibition | Diverges from the behavior where it passes the home-region check (a matching region is `Indeterminate` here and passes at runtime); every marked request then shows a denial, and the contract test needs an exception for it |
| **C) Wait for the fix of the defect and add the finding then** | The evaluator matches the final behavior | The attribute is silently unreported in the dry-run until then, which hides exactly the gap an operator wants to see |

### Chosen Option: **A - Mirror the behavior and name the gap in the code** (recommended, pending the maintainer)

### Rationale

- The defect of issue #5247 (the attribute was never enforced) is fixed by a separate pull request: the behavior denies a `[NoCrossBorderTransfer]` request outside `DefaultRegion`. A keeps the one invariant the contract test checks (same decision) and never reports a pass it cannot prove; B (always `Indeterminate`) wins for a deployment that prefers a false alarm; C (report nothing until the fix lands) is obsolete once the fix is merged. The evaluator is not written here.
- Caveat of A: a matching region is `Indeterminate`, not `WouldAllow`, because the dry-run process reports the region of the provider (the default one always reports `DefaultRegion`), so the CLI and the guide must explain `residency.dry_run.home_region_unverified`.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Which region the DataResidency evaluator evaluates</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The region the provider resolves in the dry-run process; the finding detail is the constant `region_source=provider`; when the provider returns `Left` the check is `Indeterminate` (code `residency.dry_run.region_unresolvable`), never `WouldDeny`** | Same call as the behavior (`GetCurrentRegionAsync`), no new input; honest: without the request's ambient context the answer cannot be given; fail closed (counts as a denial in #3112) | A `WouldAllow` says "the region of this process", not of the request; a custom provider that reads headers always yields `Indeterminate` in the CLI |
| **B) `Left` is `WouldDeny` with the provider's own code, as the behavior returns it** | Mirrors the behavior when the process has the context (default provider, a static region) | In the CLI a provider that needs an ambient context returns `Left` where production would not, so the report denies what production allows |
| **C) The region is supplied through the request context or an argument of the #3112 contract** | Answers "what would region X get" for any region | Changes the #3112 contract (`IRequestContext` carries no region); needs its own design |

### Chosen Option: **A - Provider region, `Indeterminate` when unresolvable** (recommended, pending the maintainer)

### Rationale

- A wins when the dry-run runs in the application's own container with the default or a static provider, the case #3112 targets (ADR-058 D2). B wins for a deployment whose provider needs no ambient context and where an unresolved region really is a production denial. C wins for operators who want to rehearse a region before moving a deployment; it is not part of the issue. The policy-lookup `Left` is a separate choice (D6).

**Class:** Dilemma

</details>

<details>
<summary><strong>6. What the DataResidency evaluator does with a Left of the policy lookup</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A finding: `WouldDeny` with the `Left`'s own code (`encina.unknown` when it has none), as the behavior returns that error (`DataResidencyPipelineBehavior.cs` lines 331-344)** | The report still carries the findings of every other control and module; the code names the failure; the same shape as every other denial of the catalogue | The evaluator turns a module error into a finding, which #3112 does not require; a store outage reads as a denial |
| **B) Return the `Left` from `EvaluateAsync` unchanged** | What register row C1 of the #3112 plan states for an evaluator `Left` ("returned unchanged"); no new outcome | The whole run becomes a `Left` and no report is produced, so one store outage hides every other finding (the #3112 reference evaluator, phase D3, does not specify this case: its plan lists "validator `Left`" only as a test case) |
| **C) `Indeterminate` with the `Left`'s own code** | Fail closed and keeps the report; says the answer is unknown, not denied | Diverges from the behavior, which denies with that error; the label is weaker than the behavior's |

### Chosen Option: **A - `WouldDeny` finding with the `Left`'s own code** (recommended, pending the maintainer)

### Rationale

- A mirrors the behavior and keeps the report complete. B wins if the maintainer reads C1 of #3112 as the rule for every module `Left` and prefers one failure signal for a broken store. C wins for operators who want to tell a policy denial from a store failure in the label (the code already does). Both outcomes count as a denial in the #3112 report.

**Class:** Dilemma

</details>

### Register of settled and trivial choices

| Id | Choice | Class | Settled by | Verified |
|----|--------|-------|------------|----------|
| S1 | Package placement: `<Module>Requirement` and `<Module>DryRunEvaluator` live in each module's own package and namespace; no new project, no csproj edit (the three packages already grant `InternalsVisibleTo` to `Encina.GuardTests`, `Encina.UnitTests` and `Encina.ContractTests`) | Settled | Issue #5235 "Proposed Solution" (evaluator in the module's package, registered in its `ServiceCollectionExtensions`) | **Verified:** adversarial-reviewer 2026-12-16 |
| S2 | Fail closed: a check that cannot be answered is `Indeterminate`, never `WouldAllow`, and an evaluator is never more permissive than its behavior. A check whose answer depends on a value the evaluator never sees (a response field, a runtime value, whether a field is null) is `Indeterminate`; `WouldDeny` is used only when the behavior denies for every possible value. An evaluator that throws is turned into `Indeterminate` by the service of #3112 | Settled | `AGENTS.md` section 3 ("Compliance and security gates fail closed"; "Errors are NEVER swallowed in background infrastructure") | **Verified:** adversarial-reviewer 2026-12-16 |
| S3 | A finding carries the outcome, a code, a category and a constant detail or a property or type name; never `EncinaError.Message`, a subject id, a user id or a claim value | Settled | ADR-054 settled point 2 (no message in outputs, as cited by #3112 register row C4) and `AGENTS.md` section 3 (`EncinaError.Message` never reaches logs, tags or storage) | **Verified:** adversarial-reviewer 2026-12-16 |
| S4 | Evaluators call read members only: never `IEncina.Send`, `IRetentionRecordService.TrackEntityAsync`, `ITokenizer.TokenizeAsync` (it stores a mapping), `IPseudonymizer`, `IAnonymizationTechnique.ApplyAsync` or `IDataLocationService.RegisterLocationAsync`; the contract tests assert zero calls | Settled | Issue #5235 "Proposed Solution" ("the evaluator writes nothing to the module's stores") | **Verified:** adversarial-reviewer 2026-12-16 |
| S5 | The evaluators mirror the `Block` branch only; each module's pull request merges after its child of #3089 (#3098, #3100, #3092), because both change the same behavior file | Settled | Issue #5235 "Alternatives Considered" 3, the child list of #3089 | **Verified:** adversarial-reviewer 2026-12-16 |
| S6 | Lifetimes: all three evaluators are scoped, like `ComplianceDryRunService` of #3112 and the transient behaviors: `DataResidencyDryRunEvaluator` needs the scoped `IResidencyPolicyService` (`ServiceCollectionExtensions.cs` of DataResidency, line 90), and an application may replace `IKeyProvider` or add techniques with scoped services, which a singleton evaluator would reject under `ValidateScopes` | Trivial | Lifetime of the service of #3112 (scoped, its phase 1) and `AGENTS.md` section 3 ("Registration completeness", DI test with `ValidateOnBuild` and `ValidateScopes`) | **Verified:** adversarial-reviewer 2026-12-16 |
| T1 | Control ids `retention`, `anonymization`, `data-residency`: the kebab-case suffix of the module health check names (`RetentionHealthCheck.cs` line 43, `AnonymizationHealthCheck.cs` line 41, `DataResidencyHealthCheck.cs` line 40) without the `encina-` prefix, as `consent` for Consent in #3112 | Trivial | Existing health check `DefaultName` constants of the three modules | **Verified:** adversarial-reviewer 2026-12-16 |
| T2 | Finding codes: the module's existing error code constant when the behavior returns that error (`RetentionErrors.PipelineEntityIdNotFoundCode`, `AnonymizationErrors.TechniqueNotRegisteredCode`, `DataResidencyErrors.RegionNotAllowedCode` and siblings); new codes only for findings with no behavior error, spelled `<prefix>.dry_run.<name>` with the module's own prefix (`retention.`, `anonymization.`, `residency.`) | Trivial | `RetentionErrors.cs` lines 32-86, `AnonymizationErrors.cs` lines 33-75, `DataResidencyErrors.cs` lines 32-62 | **Verified:** adversarial-reviewer 2026-12-16 |
| T3 | The evaluator resolves the response type with local reflection over `IRequest<>` (exactly one, else `Indeterminate` with `<prefix>.dry_run.response_type_unresolved`) | Trivial | Four existing local copies: `RuntimeTypeRequestDispatcher.cs` line 58, `GrpcMediatorService.cs` line 250, `CompiledExpressionScheduledMessageDispatcher.cs` line 219, `EncinaPactProviderVerifier.cs` line 464 | **Verified:** adversarial-reviewer 2026-12-16 |
| T4 | `<Module>Requirement` is `internal static`, holds a `ConcurrentDictionary<Type, ...>` scan cache and the decision helpers; the behavior keeps its constructor and public surface, so no `new <Behavior><` site changes | Trivial | Reference evaluator `ConsentRequirement` of #3112 phase D3; constructor sites counted on `origin/main` (Retention 16, Anonymization 13, DataResidency 12, all in tests; grep `new <Behavior><` of `src` and `tests`) | **Verified:** adversarial-reviewer 2026-12-16 |
| T5 | One pull request per module plus one documentation pull request (Anonymization is split in two to keep a margin: the extraction, then the evaluator); tests, manifest entry, PublicAPI lines, changelog fragment and the four justification files land in the PR that adds the code | Trivial | Issue #5235 "Alternatives Considered" 2; `AGENTS.md` sections 9 and 11 | **Verified:** adversarial-reviewer 2026-12-16 |
| S7 | Multi-tenancy is enforced once, by the service of #3112 (a missing tenant with multi-tenancy on is a `Left`); the evaluators take no tenant argument and add no tenant filter; the residency policy read that ignores the tenant is a defect of the module (#5246), not of the evaluators | Settled | #3112 plan, register row C2 (ADR-058 D13); `AGENTS.md` section 3 fail-closed | **Verified:** adversarial-reviewer 2026-12-16 |

---

## Implementation Phases

### Delivery order and size

The pr-size gate counts insertions plus deletions, and extracting policy code from a behavior deletes lines there (the scan and decision members move out: about 150 lines in Retention and Anonymization and 120 in DataResidency). Counted that way a single module pull request reaches 1,400 to 1,450 lines, too close to 1,500, so each module is two pull requests: an extraction (no behavior change, no contract needed) and the evaluator.

Seven pull requests, each building and passing alone. PR-1a and PR-1b merge after #3098, PR-2a and PR-2b after #3100, PR-3a and PR-3b after #3092 (same behavior files); the module chains are independent of each other and each "b" follows its "a". The "b" pull requests also need the contract of #3112 (its phase D1, merged). PR-4 follows #3112 D5 (the guide it extends).

| PR | Phase | Content | Files |
|----|-------|---------|-------|
| PR-1a | 1 | Retention requirement extraction | 4 |
| PR-1b | 1 | Retention evaluator | 13 |
| PR-2a | 2 | Anonymization requirement extraction | 4 |
| PR-2b | 2 | Anonymization evaluator | 13 |
| PR-3a | 3 | DataResidency requirement extraction | 4 |
| PR-3b | 3 | DataResidency evaluator | 13 |
| PR-4 | 4 | Documentation | 3 |

### Finding catalogue (every code of the three evaluators)

Outcomes are `DryRunOutcome` of #3112. "Behavior" is the file position the finding mirrors. Codes in the first column without the `dry_run` segment already exist as constants.

**Retention, control `retention`** (no dependency; reads types only; never touches a store)

| Code | Outcome | When | Behavior |
|------|---------|------|----------|
| `retention.dry_run.no_retention_attribute` | NotApplicable | the response type has no `[RetentionPeriod]` on the class or a readable property | step 2, 144-147 |
| `retention.dry_run.attribute_without_period` | NotApplicable | `[RetentionPeriod]` present but no occurrence has a positive period, so the behavior skips it (defect #5248) | 431, 450 |
| `retention.pipeline_entity_id_not_found` | WouldDeny | decorated type with no readable `EntityId` or `Id` property | 343-355, 400-415 |
| `retention.dry_run.period_declared` | WouldAllow | decorated type with an id property; detail is the field count | 362-368 |
| `retention.dry_run.record_tracking_after_handler` | Indeterminate | always for a decorated type: the id value of the response and the `TrackEntityAsync` result exist only after the handler | 153-172, 252, 292-316 |
| `retention.dry_run.response_type_unresolved` | Indeterminate | the request does not implement exactly one `IRequest<TResponse>` | not in the behavior (T3) |

**Anonymization, control `anonymization`** (reads `IEnumerable<IAnonymizationTechnique>`, `IKeyProvider.GetActiveKeyIdAsync` and `IKeyProvider.GetKeyAsync`; never `IPseudonymizer`, `ITokenizer` or a technique's `ApplyAsync`). The evaluator sees types, never values, and the behavior skips a null field (240-244), so every check below that only applies to a populated field is reported `Indeterminate` with the code shown, never `WouldDeny`; the codes keep the names of the behavior's errors so a reader can see which error the behavior would return for a populated field. `WouldDeny` is used only for a failure the behavior reports whatever the value is (none in this catalogue). A property typed `object` (or any non-sealed type that can hold a string) passes the string check at run time (the behavior tests the value, 310 and 351), so its check is also `Indeterminate` (S2). The detail is the property name.

| Code | Outcome | When | Behavior |
|------|---------|------|----------|
| `anonymization.dry_run.no_anonymization_attribute` | NotApplicable | no readable and writable property with `[Anonymize]`, `[Pseudonymize]` or `[Tokenize]` | 142-146, 458-461 |
| `anonymization.technique_not_registered` | Indeterminate | `[Anonymize]` technique has no registered `IAnonymizationTechnique` | 286-290 |
| `anonymization.technique_not_applicable` | Indeterminate | `CanApply(property type)` is false | 292-297 |
| `anonymization.pseudonymization_failed` | Indeterminate | `[Pseudonymize]` on a property whose type is a sealed non-string type (a `string` property passes) | 310-315 |
| `anonymization.no_active_key` | Indeterminate | `[Pseudonymize]` with no `KeyId` and no active key, or `[Tokenize]` with no active key (the tokenizer asks for it first, `DefaultTokenizer.cs` line 63) | 319-336; `DefaultTokenizer.cs` 63-66 |
| `anonymization.key_not_found` | Indeterminate | `[Pseudonymize]` with an explicit `KeyId`, or the active key of `[Tokenize]`, that `GetKeyAsync` does not return or that fails `AesGcmEnvelope.IsValidKey` (stricter than the tokenizer when a mapping already exists, which is allowed: fail closed) | `DefaultTokenizer.cs` 69-93 |
| `anonymization.tokenization_failed` | Indeterminate | `[Tokenize]` on a property whose type is a sealed non-string type | 351-356 |
| `anonymization.dry_run.value_type_unknown` | Indeterminate | `[Pseudonymize]` or `[Tokenize]` on a property typed `object` or another type that can hold a string | 310, 351 |
| `anonymization.dry_run.field_configuration_valid` | WouldAllow | the static checks of one decorated field pass | 248-267 |
| `anonymization.dry_run.transformation_after_handler` | Indeterminate | always for a decorated type: the values and the transformation results exist after the handler | 149-174, 301-302, 338-343, 364-369 |
| `anonymization.dry_run.response_type_unresolved` | Indeterminate | the request does not implement exactly one `IRequest<TResponse>` | T3 |
| `anonymization.dry_run.technique_registry_invalid` | Indeterminate | two registered techniques share one `Technique` value | constructor, 112 |

**DataResidency, control `data-residency`** (reads `IRegionContextProvider`, `IResidencyPolicyService`, `IRecipientCertificationResolver`, `IAdequacyDecisionProvider`; never `IDataLocationService`; the codes of a `Left` are the `Left`'s own, `encina.unknown` when it has none)

| Code | Outcome | When | Behavior |
|------|---------|------|----------|
| `residency.dry_run.no_residency_attribute` | NotApplicable | neither `[DataResidency]` nor `[NoCrossBorderTransfer]` on the request type | 177-189 |
| `residency.dry_run.region_unresolvable` | Indeterminate | `GetCurrentRegionAsync` returned `Left` in the dry-run process (D5, finding 3); the behavior would return that `Left` with the request's own context | 163-170, 239-255 |
| `residency.policy_not_found`, `residency.service_error`, `residency.store_error` (the `Left`'s own code) | WouldDeny | `IsAllowedAsync` returned `Left` | 300-306, 331-344 |
| `residency.region_not_allowed` | WouldDeny | `IsAllowedAsync` returned `false` | 318-329, 346-363 |
| `residency.dry_run.region_allowed` | WouldAllow | `IsAllowedAsync` returned `true` | 326-327 |
| `residency.cross_border_denied` | WouldDeny | `RequireAdequacyDecision` and `HasAdequacy(region, isCertified)` is false | 365-409 |
| `residency.dry_run.adequacy_confirmed` | WouldAllow | `RequireAdequacyDecision` and `HasAdequacy` is true | 378-382 |
| `residency.dry_run.region_not_home` | WouldDeny | `[NoCrossBorderTransfer]` present and the provider's region is not `DefaultRegion`, or none is configured (D4, fix of #5247) | `ValidateHomeRegion` of the behavior after the fix of #5247 (line numbers to be re-read then) |
| `residency.dry_run.home_region_unverified` | Indeterminate | `[NoCrossBorderTransfer]` present and the provider's region is `DefaultRegion` (a match cannot prove where the process runs) | `ValidateHomeRegion` of the behavior after the fix of #5247 (line numbers to be re-read then) |

The data location recording after the handler (lines 274-286, 415-438) never denies (a failure is a logged warning) and the evaluator does not call it: no finding.

### Phase 1: Retention Evaluator (pull requests PR-1a and PR-1b)

<details>
<summary><strong>Tasks</strong></summary>

Split: PR-1a carries task 1, the behavior delegation of task 3, its unit tests (`tests/Encina.UnitTests/Compliance/Retention/RetentionRequirementTests.cs`) and the manifest entry for the two files; PR-1b carries everything else (the evaluator, registration, PublicAPI, changelog, tests and the four justification files). The same split applies to Phases 2 and 3.

1. **Create** `src/Encina.Compliance.Retention/RetentionRequirement.cs` (`internal static`): `Resolve(Type responseType)` returning the cached decorated fields and the entity id property (the body of `ResolveAttributeInfo` and `ResolveEntityIdProperty`, lines 421-487, with a `ConcurrentDictionary<Type, ...>`), `ResolveEntityId(object response, ...)` and the period selection of `ResolveRetentionPeriodAsync` (362-375); the behavior calls these and keeps its writes and logging.
2. **Create** `src/Encina.Compliance.Retention/RetentionDryRunEvaluator.cs` (`public sealed`, `IComplianceDryRunEvaluator`, `Control` = `"retention"`, parameterless constructor, public `const string` codes of the catalogue): resolves the response type (T3), calls `RetentionRequirement.Resolve`, and returns the findings of the catalogue in the order of the behavior; the method that builds findings is split so each stays at or under cyclomatic complexity 6 (CRAP gate).
3. **Modify** `RetentionValidationPipelineBehavior.cs` (the `CachedAttributeInfo` field and the private scan and entity-id methods delegate to `RetentionRequirement`; no behavior change, the existing contract, guard and leak tests pass unchanged), `ServiceCollectionExtensions.cs` (`services.TryAddEnumerable(ServiceDescriptor.Scoped<IComplianceDryRunEvaluator, RetentionDryRunEvaluator>())` next to the behavior registration), `PublicAPI.Unshipped.txt` and `.github/coverage-manifest/Encina.Compliance.Retention.json` (per-file targets of the table in Research), the last two and the changelog fragment `changelog.d/5235-retention-dry-run-evaluator.added.md` through `mechanical-fixer`.
4. Tests: new `tests/Encina.UnitTests/Compliance/Retention/RetentionDryRunEvaluatorTests.cs` (every code of the catalogue; response types with class-level, property-level, no-period and no-id decorations; unresolved and ambiguous response type), added cases in `tests/Encina.UnitTests/Compliance/Retention/ServiceCollectionExtensionsTests.cs` (provider built with `ValidateOnBuild` and `ValidateScopes`, the evaluator is resolved next to the service of #3112), new `tests/Encina.GuardTests/Compliance/Retention/RetentionDryRunEvaluatorGuardTests.cs` (null request, null context), new `tests/Encina.ContractTests/Compliance/Retention/RetentionDryRunContractTests.cs` (the real behavior and the evaluator agree on every static case; `TrackEntityAsync` and `GetRetentionPeriodAsync` substitutes receive no call from the evaluator).
5. Justification files `tests/Encina.IntegrationTests/Compliance/Retention/DryRunEvaluator.md`, `tests/Encina.LoadTests/Compliance/Retention/DryRunEvaluator.md`, `tests/Encina.BenchmarkTests/Compliance/Retention/DryRunEvaluator.md` and `tests/Encina.PropertyTests/Compliance/Retention/DryRunEvaluator.md` (the evaluator reads types only, is operator-invoked and its decisions are table-driven; no database feature).
6. Merge order: after #3098 and the contract of #3112.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT:
Encina (.NET 10, C# 14, pre-1.0). Issue #5235, plan docs/plans/dry-run-evaluators-retention-anonymization-residency-implementation-plan-5235.md, phase 1.
Prerequisites merged: the contract of #3112 (IComplianceDryRunEvaluator, DryRunFinding, DryRunOutcome) and #3098 (Retention is Block only).

TASK:
1. Extract RetentionRequirement from RetentionValidationPipelineBehavior; add RetentionDryRunEvaluator with the findings of the catalogue; register it as scoped with TryAddEnumerable.
2. PublicAPI, coverage manifest and the changelog fragment through mechanical-fixer. Unit, DI, guard and contract tests; four justification .md files (integration, load, benchmark, property).

KEY RULES:
- The behavior's observable behavior must not change; existing tests stay green; behavior and evaluator call the same Requirement members.
- The evaluator reads types only: never TrackEntityAsync, never IEncina.Send; a finding never carries EncinaError.Message, an entity id or a tenant id.
- An unanswerable check is Indeterminate (code retention.dry_run.record_tracking_after_handler), never WouldAllow.
- Guard tests for the public method arguments; coverage targets per flag from the plan; CRAP of every changed method at or below 10.

REFERENCE FILES:
- src/Encina.Compliance.Retention/RetentionValidationPipelineBehavior.cs, RetentionErrors.cs, ServiceCollectionExtensions.cs
- docs/plans/compliance-dry-run-implementation-plan-3112.md (phase 3, the pattern)
```

</details>

---

### Phase 2: Anonymization Evaluator (pull requests PR-2a and PR-2b)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.Compliance.Anonymization/AnonymizationRequirement.cs` (`internal static`): `Resolve(Type responseType)` with the `Type`-keyed cache (the body of `ResolveAttributeInfo`, lines 453-526), `BuildAnonymizationParameters` (424-447) and the per-field static checks as pure members: technique registered and applicable, string-typed pseudonymization and tokenization (a property typed `object` is "value type unknown"), key id selection, and the key checks (`[Tokenize]` needs an active key that `GetKeyAsync` returns and `AesGcmEnvelope.IsValidKey` accepts; an explicit `[Pseudonymize]` `KeyId` must exist).
2. **Create** `src/Encina.Compliance.Anonymization/AnonymizationDryRunEvaluator.cs` (`public sealed`, `Control` = `"anonymization"`, constructor `(IEnumerable<IAnonymizationTechnique> techniques, IKeyProvider keyProvider)`, public `const string` codes): one finding per decorated field for the static checks, one `transformation_after_handler` `Indeterminate` for the type. The technique map is built inside `EvaluateAsync`, never in the constructor: a duplicate `Technique` registration makes the behavior's constructor throw (line 112), but a throwing evaluator constructor would fail the resolution of `ComplianceDryRunService` and silence every module, so the evaluator reports the code `anonymization.dry_run.technique_registry_invalid` (Indeterminate) instead.
3. **Modify** `AnonymizationPipelineBehavior.cs` (delegates the scan and the static checks; keeps `ApplyAsync`, the pseudonymizer, the tokenizer and the logging), `ServiceCollectionExtensions.cs` (`TryAddEnumerable(ServiceDescriptor.Scoped<IComplianceDryRunEvaluator, AnonymizationDryRunEvaluator>())`), `PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.Anonymization.json`, and the changelog fragment `changelog.d/5235-anonymization-dry-run-evaluator.added.md`, the last three through `mechanical-fixer`.
4. Tests: new `tests/Encina.UnitTests/Compliance/Anonymization/AnonymizationDryRunEvaluatorTests.cs` (every code; registered, missing and inapplicable techniques; non-string pseudonymize and tokenize, `object`-typed property; explicit key id, active key, no active key, invalid key; every populated-field check is `Indeterminate`), added cases in `tests/Encina.UnitTests/Compliance/Anonymization/ServiceCollectionExtensionsTests.cs`, new `tests/Encina.GuardTests/Compliance/Anonymization/AnonymizationDryRunEvaluatorGuardTests.cs` (null techniques, key provider, request, context), new `tests/Encina.ContractTests/Compliance/Anonymization/AnonymizationDryRunContractTests.cs` (the behavior with a populated field and the evaluator agree on every static case; the pseudonymizer, tokenizer, token mapping store and technique substitutes receive no call from the evaluator).
5. Justification files `tests/Encina.IntegrationTests/Compliance/Anonymization/DryRunEvaluator.md`, `tests/Encina.LoadTests/Compliance/Anonymization/DryRunEvaluator.md`, `tests/Encina.BenchmarkTests/Compliance/Anonymization/DryRunEvaluator.md` and `tests/Encina.PropertyTests/Compliance/Anonymization/DryRunEvaluator.md`.
6. Merge order: after #3100 and the contract of #3112.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT:
Issue #5235, plan docs/plans/dry-run-evaluators-retention-anonymization-residency-implementation-plan-5235.md, phase 2.
Prerequisites merged: the contract of #3112 and #3100 (Anonymization is Block only). Phase 1 is the pattern.

TASK:
1. Extract AnonymizationRequirement from AnonymizationPipelineBehavior; add AnonymizationDryRunEvaluator with the findings of the catalogue; register it as scoped with TryAddEnumerable.
2. PublicAPI, manifest and changelog fragment through mechanical-fixer; unit, DI, guard and contract tests; four justification .md files (integration, load, benchmark, property). Deliver as PR-2a (requirement extraction, no behavior change) then PR-2b (evaluator).

KEY RULES:
- Never call IPseudonymizer, ITokenizer (it writes a token mapping), IAnonymizationTechnique.ApplyAsync or a store; only IKeyProvider.GetActiveKeyIdAsync, IKeyProvider.GetKeyAsync and CanApply are read.
- Findings carry the property name only: never a field value, a key id or EncinaError.Message.
- The evaluator is never more permissive than the behavior and sees no value: the checks that apply only to a populated field (technique, key, string type) are Indeterminate, because a null field is allowed as in the behavior, and they keep the behavior's error codes (anonymization.technique_not_registered, technique_not_applicable, pseudonymization_failed, no_active_key, key_not_found, tokenization_failed); [Tokenize] needs an active, valid key; a property typed object that may hold a string is Indeterminate (anonymization.dry_run.value_type_unknown); the transformation result is Indeterminate (anonymization.dry_run.transformation_after_handler). The contract test asserts that for a populated field the behavior returns the matching error code and the evaluator reports the same code as Indeterminate, and that for a null field the behavior allows.
- The behavior's observable behavior must not change; existing tests stay green.

REFERENCE FILES:
- src/Encina.Compliance.Anonymization/AnonymizationPipelineBehavior.cs, AnonymizationErrors.cs, ServiceCollectionExtensions.cs, InMemory/InMemoryKeyProvider.cs
```

</details>

---

### Phase 3: DataResidency Evaluator (pull requests PR-3a and PR-3b)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.Compliance.DataResidency/DataResidencyRequirement.cs` (`internal static`): `Resolve(Type requestType)` with the `Type`-keyed cache for both attributes (lines 458-485), `ResolveDataCategory` (231-237) and the pure decisions: the allowed-or-not mapping of the `IsAllowedAsync` result and the adequacy-with-certification decision (365-409), returning a small decision record with the error to return.
2. **Create** `src/Encina.Compliance.DataResidency/DataResidencyDryRunEvaluator.cs` (`public sealed`, `Control` = `"data-residency"`, constructor `(IRegionContextProvider regionContextProvider, IResidencyPolicyService residencyPolicyService, IAdequacyDecisionProvider adequacyProvider, IRecipientCertificationResolver certificationResolver, IOptions<DataResidencyOptions> options)` (the options give it `DefaultRegion` for the home-region comparison of D4), public `const string` codes): region, policy, adequacy, in the order of the behavior; a region `Left` is `Indeterminate` (`residency.dry_run.region_unresolvable`, D5: the region is the provider's in the dry-run process; the detail is the constant `region_source=provider`), a policy-lookup `Left` is a `WouldDeny` finding with its own code (D6).
3. **Modify** `DataResidencyPipelineBehavior.cs` (delegates the scan and the decisions; keeps the handler call, the location recording and the logging), `ServiceCollectionExtensions.cs` (`TryAddEnumerable(ServiceDescriptor.Scoped<IComplianceDryRunEvaluator, DataResidencyDryRunEvaluator>())`), `PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.DataResidency.json` and the changelog fragment `changelog.d/5235-data-residency-dry-run-evaluator.added.md`, the last three through `mechanical-fixer`.
4. Tests: new `tests/Encina.UnitTests/Compliance/DataResidency/DataResidencyDryRunEvaluatorTests.cs` (every code; no region, a provider that throws, no policy, region not allowed, adequacy missing and certification gap, `[NoCrossBorderTransfer]` only), added cases in `tests/Encina.UnitTests/Compliance/DataResidency/ServiceCollectionExtensionsTests.cs`, new `tests/Encina.GuardTests/Compliance/DataResidency/DataResidencyDryRunEvaluatorGuardTests.cs` (null constructor arguments, request, context), new `tests/Encina.ContractTests/Compliance/DataResidency/DataResidencyDryRunContractTests.cs` (behavior and evaluator agree for every case; `RegisterLocationAsync` and the handler are never called by the evaluator).
5. Justification files `tests/Encina.IntegrationTests/Compliance/DataResidency/DryRunEvaluator.md`, `tests/Encina.LoadTests/Compliance/DataResidency/DryRunEvaluator.md`, `tests/Encina.BenchmarkTests/Compliance/DataResidency/DryRunEvaluator.md` and `tests/Encina.PropertyTests/Compliance/DataResidency/DryRunEvaluator.md`.
6. Merge order: after #3092 and the contract of #3112. Do not fix #1921, #5246 or #5247 here.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT:
Issue #5235, plan docs/plans/dry-run-evaluators-retention-anonymization-residency-implementation-plan-5235.md, phase 3.
Prerequisites merged: the contract of #3112 and #3092 (DataResidency is Block only). Phases 1 and 2 are the pattern.

TASK:
1. Extract DataResidencyRequirement from DataResidencyPipelineBehavior; add DataResidencyDryRunEvaluator with the findings of the catalogue; register it as scoped with TryAddEnumerable.
2. PublicAPI, manifest and changelog fragment through mechanical-fixer; unit, DI, guard and contract tests; four justification .md files (integration, load, benchmark, property). Deliver as PR-3a (requirement extraction, no behavior change) then PR-3b (evaluator).

KEY RULES:
- Never call IDataLocationService.RegisterLocationAsync or the handler; call the same read members as the behavior so a custom service decides the same way.
- The region evaluated is the one the provider resolves in the dry-run process: a Left from the region provider is Indeterminate (residency.dry_run.region_unresolvable), never WouldDeny; a Left from the policy service is a WouldDeny finding with its own code (D6, pending the maintainer); never put EncinaError.Message, a region code of a subject or a tenant id in a finding.
- [NoCrossBorderTransfer] is reported as residency.dry_run.region_not_home (WouldDeny) or residency.dry_run.home_region_unverified (Indeterminate), never WouldAllow; do not change the behavior.
- The DI test builds the provider with ValidateOnBuild and ValidateScopes; the evaluator must be scoped.

REFERENCE FILES:
- src/Encina.Compliance.DataResidency/DataResidencyPipelineBehavior.cs, DataResidencyErrors.cs, ServiceCollectionExtensions.cs, Services/DefaultResidencyPolicyService.cs
```

</details>

---

### Phase 4: Documentation and Finalization (pull request PR-4)

<details>
<summary><strong>Tasks</strong></summary>

1. Through `docs-writer`: a section "Dry-run evaluator" in `src/Encina.Compliance.Retention/README.md` and `src/Encina.Compliance.DataResidency/README.md` (control id, what it reads, what it never does, the finding codes by pointer to the guide), and the finding tables of the three modules in `docs/features/compliance-dry-run.md` (created by #3112 phase 5). `Encina.Compliance.Anonymization` has no README: its section goes only into the guide. Documentation never types coverage figures by hand.
2. Build with zero warnings; every flag of each pull request reaches its target. `docs/INVENTORY.md` and `ROADMAP.md`: not touched (three classes per package, no new package or module).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT:
Issue #5235 plan docs/plans/dry-run-evaluators-retention-anonymization-residency-implementation-plan-5235.md, phase 4. PR-1a to PR-3b and #3112 phase 5 merged.

TASK:
1. Ask docs-writer for the README sections and the guide tables of the finding codes.
2. Report the measured per-file coverage of PR-1a to PR-3b against the plan's targets.

KEY RULES:
- Public text never names a private client application; no hand-typed coverage figures (covref markers).
- Finding codes are copied from the evaluators' public constants, never typed from memory.

REFERENCE FILES:
- .claude/skills/encina-docs/SKILL.md, docs/features/compliance-dry-run.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Provision | Use in this feature |
|--------|-----------|---------------------|
| GDPR Article 5(1)(e) | Storage limitation | Retention: what the behavior tracks and what a dry-run can say about it |
| GDPR Article 25 | Data protection by design and by default | Anonymization: transformations applied on the way out |
| GDPR Chapter V (Articles 44-49) | Transfers to third countries | DataResidency: region policy, adequacy, certification |
| #3089 and SPEC-002 DEC-006 | A compliance control is never optional | Why the dry-run replaces `Warn` and stays out of the request path |
| #3112 plan (not merged) | Contract, service, register rows C1 to C10 | The contract the evaluators implement; not redefined here |
| ADR-018 | Cross-cutting integration check | The 12-function matrix below |
| ADR-054, ADR-062 | No message in outputs; `ErrorCategory` | Content and category of a finding |
| `AGENTS.md` sections 3 and 9 | Fail closed; tests execute real code | Indeterminate semantics; contract tests |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `RetentionValidationPipelineBehavior` | `src/Encina.Compliance.Retention/RetentionValidationPipelineBehavior.cs` | Source of `RetentionRequirement` |
| `AnonymizationPipelineBehavior`, `IAnonymizationTechnique`, `IKeyProvider` | `src/Encina.Compliance.Anonymization/` | Source of `AnonymizationRequirement`; read members of the evaluator |
| `DataResidencyPipelineBehavior`, `IRegionContextProvider`, `IResidencyPolicyService`, `IAdequacyDecisionProvider`, `IRecipientCertificationResolver` | `src/Encina.Compliance.DataResidency/` | Source of `DataResidencyRequirement`; read members of the evaluator |
| `RetentionErrors`, `AnonymizationErrors`, `DataResidencyErrors` | the three packages | Codes of the findings that mirror a behavior error |
| `IRequest<TResponse>` | `src/Encina/Abstractions/IRequest.cs` | Response type resolution (T3) |
| `ConsentRequirement`, `ConsentDryRunEvaluator`, `ComplianceDryRunService` | created by #3112, not on `main` | The pattern and the runner |

New types: `RetentionRequirement`, `RetentionDryRunEvaluator`, `AnonymizationRequirement`, `AnonymizationDryRunEvaluator`, `DataResidencyRequirement`, `DataResidencyDryRunEvaluator`
New types: `IComplianceDryRunEvaluator`, `ComplianceDryRunService`, `ConsentDryRunEvaluator` (these three are created by #3112, not by this plan; they are prerequisites)

New files: `src/Encina.Compliance.Retention/RetentionRequirement.cs`, `src/Encina.Compliance.Retention/RetentionDryRunEvaluator.cs`, `src/Encina.Compliance.Anonymization/AnonymizationRequirement.cs`, `src/Encina.Compliance.Anonymization/AnonymizationDryRunEvaluator.cs`, `src/Encina.Compliance.DataResidency/DataResidencyRequirement.cs`, `src/Encina.Compliance.DataResidency/DataResidencyDryRunEvaluator.cs`

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Compliance.Retention`, `Encina.Compliance.Anonymization`, `Encina.Compliance.DataResidency` | none | No new `[LoggerMessage]` code: the result is returned data (AGENTS.md section 7 claims a range only for logging code); no block of `docs/engineering/eventid-block-registry.md` is claimed |

### Estimated File Count

| PR | Content | New src | Changed src | New tests | Edited tests | Manifest | Other | File count | Lines (est.) |
|----|---------|---------|-------------|-----------|--------------|----------|-------|------------|--------------|
| PR-1a | Retention extraction | 1 | 1 (behavior) | 1 | 0 | 1 | 0 | 4 | ~510 |
| PR-1b | Retention evaluator | 1 | 2 (`ServiceCollectionExtensions.cs`, `PublicAPI.Unshipped.txt`) | 3 | 1 | 1 | 5 (changelog, four justification files) | 13 | ~900 |
| PR-2a | Anonymization extraction | 1 | 1 | 1 | 0 | 1 | 0 | 4 | ~660 |
| PR-2b | Anonymization evaluator | 1 | 2 | 3 | 1 | 1 | 5 | 13 | ~1,050 |
| PR-3a | DataResidency extraction | 1 | 1 | 1 | 0 | 1 | 0 | 4 | ~500 |
| PR-3b | DataResidency evaluator | 1 | 2 | 3 | 1 | 1 | 5 | 13 | ~1,000 |
| PR-4 | Documentation | 0 | 0 | 0 | 0 | 0 | 3 | 3 | ~300 |
| **Total** | | **6** | **9** | **12** | **3** | **6** | **18** | **54** | **~4,900** |

Columns sum: 6 + 9 + 12 + 3 + 6 + 18 = 54 = 4 + 13 + 4 + 13 + 4 + 13 + 3. Lines count insertions plus deletions, as the pr-size gate does: each extraction pull request deletes about 120 to 170 lines of the behavior and adds about 30 back, which is included above. The largest pull request is PR-2b at about 1,050 lines, with a margin of about 450 lines and two files. Interfaces: `IComplianceDryRunEvaluator` is a prerequisite and these are among its first implementers after `ConsentDryRunEvaluator`; no existing implementer or `new` site changes (T4).

### Pull Request Split

| PR | Files | Lines |
|----|-------|-------|
| PR-0 (this plan) | `docs/plans/dry-run-evaluators-retention-anonymization-residency-implementation-plan-5235.md` | 600 |
| PR-1a | `src/Encina.Compliance.Retention/RetentionRequirement.cs`, `src/Encina.Compliance.Retention/RetentionValidationPipelineBehavior.cs`, `.github/coverage-manifest/Encina.Compliance.Retention.json`, `tests/Encina.UnitTests/Compliance/Retention/RetentionRequirementTests.cs` | 510 |
| PR-1b | `src/Encina.Compliance.Retention/RetentionDryRunEvaluator.cs`, `src/Encina.Compliance.Retention/ServiceCollectionExtensions.cs`, `src/Encina.Compliance.Retention/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.Retention.json`, `tests/Encina.UnitTests/Compliance/Retention/RetentionDryRunEvaluatorTests.cs`, `tests/Encina.UnitTests/Compliance/Retention/ServiceCollectionExtensionsTests.cs`, `tests/Encina.GuardTests/Compliance/Retention/RetentionDryRunEvaluatorGuardTests.cs`, `tests/Encina.ContractTests/Compliance/Retention/RetentionDryRunContractTests.cs`, `tests/Encina.IntegrationTests/Compliance/Retention/DryRunEvaluator.md`, `tests/Encina.LoadTests/Compliance/Retention/DryRunEvaluator.md`, `tests/Encina.BenchmarkTests/Compliance/Retention/DryRunEvaluator.md`, `tests/Encina.PropertyTests/Compliance/Retention/DryRunEvaluator.md`, `changelog.d/5235-retention-dry-run-evaluator.added.md` | 900 |
| PR-2a | `src/Encina.Compliance.Anonymization/AnonymizationRequirement.cs`, `src/Encina.Compliance.Anonymization/AnonymizationPipelineBehavior.cs`, `.github/coverage-manifest/Encina.Compliance.Anonymization.json`, `tests/Encina.UnitTests/Compliance/Anonymization/AnonymizationRequirementTests.cs` | 660 |
| PR-2b | `src/Encina.Compliance.Anonymization/AnonymizationDryRunEvaluator.cs`, `src/Encina.Compliance.Anonymization/ServiceCollectionExtensions.cs`, `src/Encina.Compliance.Anonymization/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.Anonymization.json`, `tests/Encina.UnitTests/Compliance/Anonymization/AnonymizationDryRunEvaluatorTests.cs`, `tests/Encina.UnitTests/Compliance/Anonymization/ServiceCollectionExtensionsTests.cs`, `tests/Encina.GuardTests/Compliance/Anonymization/AnonymizationDryRunEvaluatorGuardTests.cs`, `tests/Encina.ContractTests/Compliance/Anonymization/AnonymizationDryRunContractTests.cs`, `tests/Encina.IntegrationTests/Compliance/Anonymization/DryRunEvaluator.md`, `tests/Encina.LoadTests/Compliance/Anonymization/DryRunEvaluator.md`, `tests/Encina.BenchmarkTests/Compliance/Anonymization/DryRunEvaluator.md`, `tests/Encina.PropertyTests/Compliance/Anonymization/DryRunEvaluator.md`, `changelog.d/5235-anonymization-dry-run-evaluator.added.md` | 1050 |
| PR-3a | `src/Encina.Compliance.DataResidency/DataResidencyRequirement.cs`, `src/Encina.Compliance.DataResidency/DataResidencyPipelineBehavior.cs`, `.github/coverage-manifest/Encina.Compliance.DataResidency.json`, `tests/Encina.UnitTests/Compliance/DataResidency/DataResidencyRequirementTests.cs` | 500 |
| PR-3b | `src/Encina.Compliance.DataResidency/DataResidencyDryRunEvaluator.cs`, `src/Encina.Compliance.DataResidency/ServiceCollectionExtensions.cs`, `src/Encina.Compliance.DataResidency/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.DataResidency.json`, `tests/Encina.UnitTests/Compliance/DataResidency/DataResidencyDryRunEvaluatorTests.cs`, `tests/Encina.UnitTests/Compliance/DataResidency/ServiceCollectionExtensionsTests.cs`, `tests/Encina.GuardTests/Compliance/DataResidency/DataResidencyDryRunEvaluatorGuardTests.cs`, `tests/Encina.ContractTests/Compliance/DataResidency/DataResidencyDryRunContractTests.cs`, `tests/Encina.IntegrationTests/Compliance/DataResidency/DryRunEvaluator.md`, `tests/Encina.LoadTests/Compliance/DataResidency/DryRunEvaluator.md`, `tests/Encina.BenchmarkTests/Compliance/DataResidency/DryRunEvaluator.md`, `tests/Encina.PropertyTests/Compliance/DataResidency/DryRunEvaluator.md`, `changelog.d/5235-data-residency-dry-run-evaluator.added.md` | 1000 |
| PR-4 | `src/Encina.Compliance.Retention/README.md`, `src/Encina.Compliance.DataResidency/README.md`, `docs/features/compliance-dry-run.md` | 300 |

### Coverage Targets

Current targets `Encina.Compliance.Retention`: contract 15, guard 20, property 15, unit 70
Current targets `Encina.Compliance.Anonymization`: contract 15, guard 20, property 15, unit 70
Current targets `Encina.Compliance.DataResidency`: contract 15, guard 20, property 15, unit 70

The package manifests list the behaviors and `ServiceCollectionExtensions.cs` only with `defaultTests` (no per-file targets) and the new files have no entry; each pull request adds entries for the files it creates or touches, never lowering a package target. Flags are the ones the files' `defaultTests` give (unit, guard, contract); property, integration, load and benchmark are justified in four `.md` files per module (decisions are table-driven; the evaluator reads types and module abstractions, no database or concurrency).

Proposed targets for the three modules (the value of a touched file is raised to the measured baseline when that is higher, measured at briefing with the command of AGENTS.md section 9):

| File (per module) | Unit | Guard | Contract | Justification |
|-------------------|------|-------|----------|---------------|
| `<Module>Requirement.cs` | 90 (set in the "a" PR) | 0 (set in the "a" PR) | 50 (set in the "b" PR) | Extracted decision code, internal; the guard flag has no argument-validated public member; the "a" PR ships only a unit test, so the contract target is entered with the contract test of the "b" PR and the "b" entry never lowers the "a" values |
| `RetentionDryRunEvaluator.cs` | 90 | 10 | 60 | Every code of the catalogue is unit tested; the guard flag reaches only the two `EvaluateAsync` null checks and one valid-argument call of a class with no constructor argument; the contract test compares it with the behavior |
| `AnonymizationDryRunEvaluator.cs`, `DataResidencyDryRunEvaluator.cs` | 90 | 25 | 60 | Every code is unit tested; guard reaches the constructor null checks (two and four arguments) and the two `EvaluateAsync` checks, a small share of the file's lines; the contract test compares it with the behavior |
| `<Behavior>.cs` (touched) | 80 | 30 | 30 | The delegating members are covered by the existing behavior tests and the new contract test |
| `ServiceCollectionExtensions.cs` (touched) | 70 | 20 | 0 | One registration line proven by the DI test with `ValidateOnBuild` and `ValidateScopes`; guard keeps the existing null check |

The guard targets are the share of the evaluator's coverable lines that argument validation reaches; they are re-measured with the command of AGENTS.md section 9 when each pull request is briefed, and each is set to the measured value (never to a padded one) with its one-sentence justification. No existing manifest target is lowered: the three manifests have no per-file `targets` for the behaviors or `ServiceCollectionExtensions.cs`.

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
You are implementing issue #5235 - the compliance dry-run evaluators of Retention, Anonymization and DataResidency - in six
module pull requests (an extraction PR-1a, PR-2a, PR-3a with no behavior change, then the evaluator PR-1b, PR-2b, PR-3b) and one
documentation pull request (PR-4). PR-1x merges after #3098, PR-2x after #3100, PR-3x after #3092; the evaluator pull requests
wait for the contract of #3112 (IComplianceDryRunEvaluator, DryRunFinding, DryRunOutcome).

PROJECT CONTEXT:
- Encina .NET 10 / C# 14, pre-1.0, no [Obsolete], no compatibility layers. Edit with Edit/Write only; PublicAPI, manifests and
  changelog fragments through mechanical-fixer; READMEs and the guide through docs-writer.
- The dry-run never dispatches the request and never becomes a runtime mode; each module reuses its policy code through an
  internal <Module>Requirement that the behavior and the evaluator both call.

IMPLEMENTATION OVERVIEW:
1. PR-1a then PR-1b Retention: RetentionRequirement; RetentionDryRunEvaluator (no dependency, scoped), contract test.
2. PR-2a then PR-2b Anonymization: AnonymizationRequirement; AnonymizationDryRunEvaluator (techniques, key provider; scoped), contract test.
3. PR-3a then PR-3b DataResidency: DataResidencyRequirement; DataResidencyDryRunEvaluator (region, policy, adequacy, certification; scoped), contract test.
4. PR-4: README sections and the finding tables in the guide of #3112.

KEY PATTERNS:
- Fail closed: an unanswerable check is Indeterminate and the evaluator is never more permissive than its behavior; a policy-lookup
  Left is WouldDeny with its own code; a region Left in the dry-run process is Indeterminate (D5); a null field is allowed as in the
  behavior and a property typed object is Indeterminate (Anonymization).
- Findings carry codes, outcomes, categories and property or type names only: never EncinaError.Message, ids or claim values.
- The evaluators call read members only; every contract test asserts zero calls of TrackEntityAsync, ITokenizer, IPseudonymizer,
  technique ApplyAsync and RegisterLocationAsync.
- Guard tests for every public method argument; a DI test with ValidateOnBuild and ValidateScopes; CRAP of changed methods at or below 10.
- Do not fix #1921, #5246 (policy lookup ignores the tenant), #5247 (the [NoCrossBorderTransfer] home-region check, fixed by its own pull request) or #5248 ([RetentionPeriod] without a period) in these pull requests.

REFERENCE FILES:
- src/Encina.Compliance.Retention/RetentionValidationPipelineBehavior.cs
- src/Encina.Compliance.Anonymization/AnonymizationPipelineBehavior.cs
- src/Encina.Compliance.DataResidency/DataResidencyPipelineBehavior.cs
- docs/plans/compliance-dry-run-implementation-plan-3112.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | A dry-run must read current state; the Retention evaluator reads no policy and the policy services' own caches are untouched |
| 2 | OpenTelemetry | ❌ N/A | The result is returned data; no new span or meter. The one existing counter an evaluator can raise is `PolicyChecksTotal` (D3) |
| 3 | Structured Logging | ❌ N/A | The report is the output; no `[LoggerMessage]` and no EventId (Research, Event ID Allocation) |
| 4 | Health Checks | ❌ N/A | An evaluation is not a checkable dependency; the module health checks are unchanged |
| 5 | Validation | ✅ Phases 1 to 3 | Argument checks on the request and context, constructor guards, response type resolution that fails closed to `Indeterminate` (T3); guard tests |
| 6 | Resilience | ❌ N/A | No new external call; the DataResidency evaluator makes the calls the behavior already makes through its own abstractions |
| 7 | Distributed Locks | ❌ N/A | Read-only; no shared state is written |
| 8 | Transactions | ❌ N/A | Read-only; no unit of work is opened |
| 9 | Idempotency | ❌ N/A | Repeating a dry-run changes nothing |
| 10 | Multi-Tenancy | ⏭️ Defer #5246 (not applicable to the evaluator code itself) | The tenant rule is enforced once by the service of #3112 (a missing tenant with multi-tenancy on is a `Left`, S7); the evaluators take no tenant and add no filter. The residency policy lookup that ignores the tenant is a defect of the module, deferred to issue #5246 (open) |
| 11 | Module Isolation | ❌ N/A | Compliance packages, not application modules |
| 12 | Audit Trail | ❌ N/A | The evaluators write no audit entry and read no personal data (types, configuration, key id, region); the CLI run is audited by #3112 (its Design Choice 4) |

One deferred item (row 10, #5246). The other two defects found, #5247 and #5248, are bugs of the behaviors, not integrations of this feature.

---

## Prerequisites & Dependencies

### Required Prerequisites

| Prerequisite | Status | Notes |
|-------------|--------|-------|
| #3112 D1 (contract, service, registration) | Open, no plan merged | All three evaluators implement its `IComplianceDryRunEvaluator`; none of its types is on `main` |
| #3098, #3100, #3092 (Warn removal) | Open | Each module PR merges after its child (same behavior file, S5) |
| Maintainer answer to Design Choice 1 of #3112 (D1 here) | Pending | The three PRs are briefed only after it |

### Recommended (Not Blocking)

| Dependency | Issue | Notes |
|-----------|-------|-------|
| #3112 D3 (`ConsentDryRunEvaluator`) | #3112 | The pattern these three follow |
| #3112 D5 (guide) | #3112 | PR-4 extends it |
| `[NoCrossBorderTransfer]` home-region check | #5247 | D4; the evaluator mirrors the fixed behavior and never reports `WouldAllow` |
| `[RetentionPeriod]` without period ignored | #5248 | The evaluator reports `retention.dry_run.attribute_without_period` until fixed |
| DataResidency policy lookup ignores the tenant | #5246 | Inherited by the evaluator (S7) |
| #1921, #686 | open | Stored policy decides, not the attribute; territorial exemption may later make a control not applicable |

---

## Next Steps

1. Link this plan from #5235 and ask the maintainer to answer Design Choices 1 to 6 when work starts; D1 is answered once on #3112 and applies here. The recommendations of D2 to D6 in the phase prompts are pending the maintainer.
2. The three defects found are issues #5246, #5247 and #5248 (cited in the catalogue). Unverified assumptions to settle at briefing: whether the CLI host of #2983 starts hosted services (DataResidency policies are created from attributes by a hosted service, so without it every attributed request reports `residency.policy_not_found`), and how the DI test satisfies the Marten, cache and read-model dependencies of `AddEncinaDataResidency`.
3. Open one sub-issue per extraction and evaluator pull request of each module (PR-1a to PR-3b) and one for PR-4, each under the parent #5235 with at most 15 files and 1,500 lines (insertions plus deletions); each "b" is briefed only after the contract of #3112 and its Warn-removal child are merged.
4. Dilemma D2: tell the maintainer that with `Indeterminate` every decorated Retention or Anonymization request counts as a denial in the #3112 report, and that a fifth outcome would be a #3112 contract change (option C); no agent decides it.
5. Dilemmas D3, D4, D5 and D6 are answered when PR-3b is briefed.
