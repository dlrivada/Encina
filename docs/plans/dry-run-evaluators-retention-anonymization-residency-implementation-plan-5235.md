# Implementation Plan: Compliance Dry-Run Evaluators for Retention, Anonymization and DataResidency (Evaluators Over Policy Code Shared With the Pipeline Behaviors)

> **Issue**: [#5235](https://github.com/dlrivada/Encina/issues/5235)
> **Type**: Feature (compliance, tooling), batch 2 of 5 of the evaluators of the modules other than Consent
> **Related**: #3112 (the dry-run contract, service, helper and CLI command; plan `docs/plans/compliance-dry-run-implementation-plan-3112.md`, nothing of it is on `main` yet), #3089 (EPIC: compliance controls are never optional) and its children #3098 (Retention), #3100 (Anonymization) and #3092 (DataResidency), #3090, #1921 (a changed `[DataResidency]` attribute has no effect once its policy exists), #686 (applicability resolver), ADR-018, ADR-054, ADR-062, SPEC-002 DEC-006
> **Complexity**: Medium (three small extractions and three read-only evaluators; the care is in what a check on the response means before the handler runs, and in not changing what the behaviors decide)
> **Estimated Scope**: ~600 lines of production code and ~3,300 lines of tests, manifests and justification files, in four pull requests (one per module and one for documentation), each at most 15 files and 1,500 lines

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
- Not delivered: the contract and service (#3112), removal of any `Warn` mode (the children of #3089), the evaluators of the other eleven modules (batches 1, 3, 4 and 5), and any fix of the two defects found below (issue files).
- Affected packages: `Encina.Compliance.Retention`, `Encina.Compliance.Anonymization`, `Encina.Compliance.DataResidency`. Provider category: none (the evaluators read policy through each module's own abstractions; no provider-specific code, so the 10-provider database rule of AGENTS.md section 5 does not apply).

### Where a module does not fit the #3112 contract (findings)

1. **Checks on the response.** Retention and Anonymization decide after the handler, from the response value (the entity id of the response, the populated fields, the result of `TrackEntityAsync` and of the transformations). A dry-run that never calls the handler cannot answer them. The evaluator reports `Indeterminate` for that part and answers everything it can from types and configuration. Because #3112 counts `Indeterminate` as a denial, every request whose response is decorated shows `WouldDeny` in the report; #3112 has no outcome for "applies, answerable only after the handler". This is Dilemma D2.
2. **`EvaluateAsync` receives the request, the behaviors key on the response type.** The evaluator resolves `TResponse` from the single `IRequest<TResponse>` of the request type (Trivial T3); none or several is `Indeterminate`.
3. **Region without a context.** `IRegionContextProvider.GetCurrentRegionAsync` takes no `IRequestContext`, so a custom provider that reads an ambient `HttpContext` finds none when the CLI of #3112 runs the evaluator and returns `Left` (code `residency.region_not_resolved`): the evaluator reports `WouldDeny`, as the behavior would without a region. The default provider needs no context.
4. **`[NoCrossBorderTransfer]` is never enforced** (`DataResidencyPipelineBehavior.cs` lines 221-229 and 257-272: it selects the data category and writes a debug log). Dilemma D4; defect recorded in the issue file `artifacts/issues/datares-nocrossborder-unenforced.md`.
5. **A `[RetentionPeriod]` with a `DataCategory` and no `Days` or `Years` is dropped** by the scan (`RetentionValidationPipelineBehavior.cs` lines 431 and 450), so the policy fallback at line 365 is unreachable and the response is not tracked, against the attribute's documentation. The evaluator mirrors the behavior (`NotApplicable` with its own code); defect recorded in `artifacts/issues/retention-period-without-period-ignored.md`.
6. **A metric increment.** `DefaultResidencyPolicyService.IsAllowedAsync` adds to `DataResidencyDiagnostics.PolicyChecksTotal` (`DefaultResidencyPolicyService.cs` line 328) when it finds a non-empty policy; an evaluator calling it counts one policy check. Dilemma D3.
7. **The residency policy read is not tenant-filtered** (`DefaultResidencyPolicyService.cs` lines 249-251 query by category and `IsActive` only), the same read the behavior makes; the evaluator changes nothing and inherits the result. Issue #1921 shows the other side: the stored policy, not the attribute, decides, in the behavior and so in the evaluator.

Dilemma D1: How the dry-run reuses policy code (inherited from Design Choice 1 of #3112, still pending the maintainer; this plan does not decide it).
Dilemma D2: What an evaluator reports for a check that exists but can only be answered after the handler (Retention and Anonymization).
Dilemma D3: Whether the DataResidency evaluator may increment `PolicyChecksTotal` by calling `IResidencyPolicyService.IsAllowedAsync`.
Dilemma D4: What the DataResidency evaluator reports for `[NoCrossBorderTransfer]`, which the behavior does not enforce.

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
| **B) `NotApplicable` with the same distinct code** | The report stays usable as a gate (exit code 0 when nothing else is wrong) | The check does apply: the behavior can deny the response (missing entity id, a failed `TrackEntityAsync`, a failed transformation); `NotApplicable` says it cannot, which is false |
| **C) Ask #3112 for a fifth outcome (for example `DeferredToResponse`) that the report shows but does not count as a denial** | The report is both truthful and usable | Changes the contract and the plan of #3112, which this plan must not redefine; it needs the maintainer and an update of the contract test of every module |

### Chosen Option: **A - `Indeterminate` with distinct codes** (recommended, pending the maintainer)

### Rationale

- A follows the fail-closed rule of AGENTS.md section 3 and mirrors the parent's own treatment of an unanswerable evaluation. B wins when the report is used as a CI gate on applications that decorate responses: with A the exit code is always 2 for them. C wins in the same scenario without B's inaccuracy, at the cost of a contract change; it is raised in Next Steps for the maintainer, not decided here. The three evaluators are written so that moving to B or C changes only the outcome and the `WouldDeny` aggregation, not the checks.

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
| **A) Mirror the behavior: `WouldAllow` with the code `residency.dry_run.no_cross_border_not_enforced`, plus the region finding the behavior makes** | Evaluator and behavior decide equally (the contract test passes); the code tells the operator the attribute is declared and not enforced; no new behavior is invented | A reader of the outcome alone may believe the transfer is prevented; the code and the follow-up bug carry the truth |
| **B) `Indeterminate` with the same code, so the report shows `WouldDeny`** | Never reads as a pass for a declared prohibition | Diverges from the behavior, which allows; every request with the attribute shows a denial that does not occur at runtime, and the contract test needs an exception for it |
| **C) Wait for the fix of the defect and add the finding then** | The evaluator matches the final behavior | The attribute is silently unreported in the dry-run until then, which hides exactly the gap an operator wants to see |

### Chosen Option: **A - Mirror the behavior and name the gap in the code** (recommended, pending the maintainer)

### Rationale

- A keeps the one invariant the contract test checks (same decision) and is honest through the code; B wins for a deployment that treats the attribute as a binding promise and prefers a false alarm; C wins if the fix of the defect lands first (then the finding follows the fixed behavior, and A's code is removed in the same pull request as the fix). The defect itself is not fixed here (issue file `artifacts/issues/datares-nocrossborder-unenforced.md`).

**Class:** Dilemma

</details>

### Register of settled and trivial choices

| Id | Choice | Class | Settled by | Verified |
|----|--------|-------|------------|----------|
| S1 | Package placement: `<Module>Requirement` and `<Module>DryRunEvaluator` live in each module's own package and namespace; no new project, no csproj edit (the three packages already grant `InternalsVisibleTo` to `Encina.GuardTests`, `Encina.UnitTests` and `Encina.ContractTests`) | Settled | Issue #5235 "Proposed Solution" (evaluator in the module's package, registered in its `ServiceCollectionExtensions`) | pending |
| S2 | Fail closed: a check that cannot be answered is `Indeterminate`, never `WouldAllow`; an evaluator that throws is turned into `Indeterminate` by the service of #3112; a `Left` from a module read the behavior would return as an error (region, policy lookup) is `WouldDeny` with that error's own code | Settled | `AGENTS.md` section 3 ("Compliance and security gates fail closed"; "Errors are NEVER swallowed in background infrastructure") | pending |
| S3 | A finding carries the outcome, a code, a category and a constant detail or a property or type name; never `EncinaError.Message`, a subject id, a user id or a claim value | Settled | `AGENTS.md` section 3 (`EncinaError.Message` never reaches logs or output stores); the security rule of the brief of #5235 is the same rule | pending |
| S4 | Evaluators call read members only: never `IEncina.Send`, `IRetentionRecordService.TrackEntityAsync`, `ITokenizer.TokenizeAsync` (it stores a mapping), `IPseudonymizer`, `IAnonymizationTechnique.ApplyAsync` or `IDataLocationService.RegisterLocationAsync`; the contract tests assert zero calls | Settled | Issue #5235 "Proposed Solution" ("the evaluator writes nothing to the module's stores") | pending |
| S5 | The evaluators mirror the `Block` branch only; each module's pull request merges after its child of #3089 (#3098, #3100, #3092), because both change the same behavior file | Settled | Issue #5235 "Alternatives Considered" 3, the child list of #3089 | pending |
| S6 | Lifetimes: all three evaluators are scoped, like `ComplianceDryRunService` of #3112 and the transient behaviors: `DataResidencyDryRunEvaluator` needs the scoped `IResidencyPolicyService` (`ServiceCollectionExtensions.cs` of DataResidency, line 90), and an application may replace `IKeyProvider` or add techniques with scoped services, which a singleton evaluator would reject under `ValidateScopes` | Trivial | Lifetime of the service of #3112 (scoped, its phase 1) and `AGENTS.md` section 3 ("Registration completeness", DI test with `ValidateOnBuild` and `ValidateScopes`) | pending |
| T1 | Control ids `retention`, `anonymization`, `data-residency`: the kebab-case suffix of the module health check names (`RetentionHealthCheck.cs` line 43, `AnonymizationHealthCheck.cs` line 41, `DataResidencyHealthCheck.cs` line 40) without the `encina-` prefix, as `consent` for Consent in #3112 | Trivial | Existing health check `DefaultName` constants of the three modules | pending |
| T2 | Finding codes: the module's existing error code constant when the behavior returns that error (`RetentionErrors.PipelineEntityIdNotFoundCode`, `AnonymizationErrors.TechniqueNotRegisteredCode`, `DataResidencyErrors.RegionNotAllowedCode` and siblings); new codes only for findings with no behavior error, spelled `<prefix>.dry_run.<name>` with the module's own prefix (`retention.`, `anonymization.`, `residency.`) | Trivial | `RetentionErrors.cs` lines 32-86, `AnonymizationErrors.cs` lines 33-75, `DataResidencyErrors.cs` lines 32-62 | pending |
| T3 | The evaluator resolves the response type with local reflection over `IRequest<>` (exactly one, else `Indeterminate` with `<prefix>.dry_run.response_type_unresolved`) | Trivial | Four existing local copies: `RuntimeTypeRequestDispatcher.cs` line 58, `GrpcMediatorService.cs` line 250, `CompiledExpressionScheduledMessageDispatcher.cs` line 219, `EncinaPactProviderVerifier.cs` line 464 | pending |
| T4 | `<Module>Requirement` is `internal static`, holds a `ConcurrentDictionary<Type, ...>` scan cache and the decision helpers; the behavior keeps its constructor and public surface, so no `new <Behavior><` site changes | Trivial | Reference evaluator `ConsentRequirement` of #3112 phase D3; constructor sites counted on `origin/main` (Retention 16, Anonymization 13, DataResidency 12, all in tests; grep `new <Behavior><` of `src` and `tests`) | pending |
| T5 | One pull request per module plus one documentation pull request; tests, manifest entry, PublicAPI lines, changelog fragment and the three justification files land in the PR that adds the code | Trivial | Issue #5235 "Alternatives Considered" 2; `AGENTS.md` sections 9 and 11 | pending |
| S7 | Multi-tenancy is enforced once, by the service of #3112 (a missing tenant with multi-tenancy on is a `Left`); the evaluators take no tenant argument and add no tenant filter | Settled | #3112 plan, register row C2 (ADR-058 D13); `AGENTS.md` section 3 fail-closed | pending |

---

## Implementation Phases

### Delivery order and size

Four pull requests, each building and passing alone. Prerequisite for all: the contract of #3112 (D1, merged). PR-1 merges after #3098, PR-2 after #3100, PR-3 after #3092 (same behavior files); the three are independent of each other. PR-4 follows #3112 D5 (the guide it extends).

| PR | Phase | Content | Files |
|----|-------|---------|-------|
| PR-1 | 1 | Retention evaluator | 14 |
| PR-2 | 2 | Anonymization evaluator | 14 |
| PR-3 | 3 | DataResidency evaluator | 14 |
| PR-4 | 4 | Documentation | 3 |

### Finding catalogue (every code of the three evaluators)

Outcomes are `DryRunOutcome` of #3112. "Behavior" is the file position the finding mirrors. Codes in the first column without the `dry_run` segment already exist as constants.

**Retention, control `retention`** (no dependency; reads types only; never touches a store)

| Code | Outcome | When | Behavior |
|------|---------|------|----------|
| `retention.dry_run.no_retention_attribute` | NotApplicable | the response type has no `[RetentionPeriod]` on the class or a readable property | step 2, 144-147 |
| `retention.dry_run.attribute_without_period` | NotApplicable | `[RetentionPeriod]` present but no occurrence has a positive period, so the behavior skips it (defect, issue file) | 431, 450 |
| `retention.pipeline_entity_id_not_found` | WouldDeny | decorated type with no readable `EntityId` or `Id` property | 343-355, 400-415 |
| `retention.dry_run.period_declared` | WouldAllow | decorated type with an id property; detail is the field count | 362-368 |
| `retention.dry_run.record_tracking_after_handler` | Indeterminate | always for a decorated type: the id value of the response and the `TrackEntityAsync` result exist only after the handler | 153-172, 252, 292-316 |
| `retention.dry_run.response_type_unresolved` | Indeterminate | the request does not implement exactly one `IRequest<TResponse>` | not in the behavior (T3) |

**Anonymization, control `anonymization`** (reads `IEnumerable<IAnonymizationTechnique>` and `IKeyProvider.GetActiveKeyIdAsync`; never `IPseudonymizer`, `ITokenizer` or a technique's `ApplyAsync`). A `WouldDeny` here applies whenever the field is populated; the behavior skips a null value (240-244), so the null case is part of the post-handler check. The detail is the property name.

| Code | Outcome | When | Behavior |
|------|---------|------|----------|
| `anonymization.dry_run.no_anonymization_attribute` | NotApplicable | no readable and writable property with `[Anonymize]`, `[Pseudonymize]` or `[Tokenize]` | 142-146, 458-461 |
| `anonymization.technique_not_registered` | WouldDeny | `[Anonymize]` technique has no registered `IAnonymizationTechnique` | 286-290 |
| `anonymization.technique_not_applicable` | WouldDeny | `CanApply(property type)` is false | 292-297 |
| `anonymization.pseudonymization_failed` | WouldDeny | `[Pseudonymize]` on a property that is not `string`, or no `KeyId` and no active key | 310-315, 319-336 |
| `anonymization.tokenization_failed` | WouldDeny | `[Tokenize]` on a property that is not `string` | 351-356 |
| `anonymization.dry_run.field_configuration_valid` | WouldAllow | the static checks of one decorated field pass | 248-267 |
| `anonymization.dry_run.transformation_after_handler` | Indeterminate | always for a decorated type: the values and the transformation results exist after the handler | 149-174, 301-302, 338-343, 364-369 |
| `anonymization.dry_run.response_type_unresolved` | Indeterminate | the request does not implement exactly one `IRequest<TResponse>` | T3 |
| `anonymization.dry_run.technique_registry_invalid` | Indeterminate | two registered techniques share one `Technique` value | constructor, 112 |

**DataResidency, control `data-residency`** (reads `IRegionContextProvider`, `IResidencyPolicyService`, `IRecipientCertificationResolver`, `IAdequacyDecisionProvider`; never `IDataLocationService`; the codes of a `Left` are the `Left`'s own, `encina.unknown` when it has none)

| Code | Outcome | When | Behavior |
|------|---------|------|----------|
| `residency.dry_run.no_residency_attribute` | NotApplicable | neither `[DataResidency]` nor `[NoCrossBorderTransfer]` on the request type | 177-189 |
| `residency.region_not_resolved` (or the provider's own code) | WouldDeny | `GetCurrentRegionAsync` returned `Left` (also without an ambient context, finding 3) | 163-170, 239-255 |
| `residency.policy_not_found`, `residency.service_error`, `residency.store_error` (the `Left`'s own code) | WouldDeny | `IsAllowedAsync` returned `Left` | 300-306, 331-344 |
| `residency.region_not_allowed` | WouldDeny | `IsAllowedAsync` returned `false` | 318-329, 346-363 |
| `residency.dry_run.region_allowed` | WouldAllow | `IsAllowedAsync` returned `true` | 326-327 |
| `residency.cross_border_denied` | WouldDeny | `RequireAdequacyDecision` and `HasAdequacy(region, isCertified)` is false | 365-409 |
| `residency.dry_run.adequacy_confirmed` | WouldAllow | `RequireAdequacyDecision` and `HasAdequacy` is true | 378-382 |
| `residency.dry_run.no_cross_border_not_enforced` | WouldAllow | `[NoCrossBorderTransfer]` present (D4, defect in an issue file) | 208-209, 221-229 |

The data location recording after the handler (lines 274-286, 415-438) never denies (a failure is a logged warning) and the evaluator does not call it: no finding.

### Phase 1: Retention Evaluator (pull request PR-1)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.Compliance.Retention/RetentionRequirement.cs` (`internal static`): `Resolve(Type responseType)` returning the cached decorated fields and the entity id property (the body of `ResolveAttributeInfo` and `ResolveEntityIdProperty`, lines 421-487, with a `ConcurrentDictionary<Type, ...>`), `ResolveEntityId(object response, ...)` and the period selection of `ResolveRetentionPeriodAsync` (362-375); the behavior calls these and keeps its writes and logging.
2. **Create** `src/Encina.Compliance.Retention/RetentionDryRunEvaluator.cs` (`public sealed`, `IComplianceDryRunEvaluator`, `Control` = `"retention"`, parameterless constructor, public `const string` codes of the catalogue): resolves the response type (T3), calls `RetentionRequirement.Resolve`, and returns the findings of the catalogue in the order of the behavior; the method that builds findings is split so each stays at or under cyclomatic complexity 6 (CRAP gate).
3. **Modify** `RetentionValidationPipelineBehavior.cs` (the `CachedAttributeInfo` field and the private scan and entity-id methods delegate to `RetentionRequirement`; no behavior change, the existing contract, guard and leak tests pass unchanged), `ServiceCollectionExtensions.cs` (`services.TryAddEnumerable(ServiceDescriptor.Scoped<IComplianceDryRunEvaluator, RetentionDryRunEvaluator>())` next to the behavior registration), `PublicAPI.Unshipped.txt` and `.github/coverage-manifest/Encina.Compliance.Retention.json` (per-file targets of the table in Research), the last two and the changelog fragment `changelog.d/5235-retention-dry-run-evaluator.added.md` through `mechanical-fixer`.
4. Tests: new `tests/Encina.UnitTests/Compliance/Retention/RetentionDryRunEvaluatorTests.cs` (every code of the catalogue; response types with class-level, property-level, no-period and no-id decorations; unresolved and ambiguous response type), added cases in `tests/Encina.UnitTests/Compliance/Retention/ServiceCollectionExtensionsTests.cs` (provider built with `ValidateOnBuild` and `ValidateScopes`, the evaluator is resolved next to the service of #3112), new `tests/Encina.GuardTests/Compliance/Retention/RetentionDryRunEvaluatorGuardTests.cs` (null request, null context), new `tests/Encina.ContractTests/Compliance/Retention/RetentionDryRunContractTests.cs` (the real behavior and the evaluator agree on every static case; `TrackEntityAsync` and `GetRetentionPeriodAsync` substitutes receive no call from the evaluator).
5. Justification files `tests/Encina.IntegrationTests/Compliance/Retention/DryRunEvaluator.md`, `tests/Encina.LoadTests/Compliance/Retention/DryRunEvaluator.md`, `tests/Encina.BenchmarkTests/Compliance/Retention/DryRunEvaluator.md` (the evaluator reads types only and is operator-invoked; no database feature).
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
2. PublicAPI, coverage manifest and the changelog fragment through mechanical-fixer. Unit, DI, guard and contract tests; three justification .md files.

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

### Phase 2: Anonymization Evaluator (pull request PR-2)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.Compliance.Anonymization/AnonymizationRequirement.cs` (`internal static`): `Resolve(Type responseType)` with the `Type`-keyed cache (the body of `ResolveAttributeInfo`, lines 453-526), `BuildAnonymizationParameters` (424-447) and the per-field static checks as pure members: technique registered and applicable, string-typed pseudonymization and tokenization, key id selection.
2. **Create** `src/Encina.Compliance.Anonymization/AnonymizationDryRunEvaluator.cs` (`public sealed`, `Control` = `"anonymization"`, constructor `(IEnumerable<IAnonymizationTechnique> techniques, IKeyProvider keyProvider)`, public `const string` codes): one finding per decorated field for the static checks, one `transformation_after_handler` `Indeterminate` for the type. The technique map is built inside `EvaluateAsync`, never in the constructor: a duplicate `Technique` registration makes the behavior's constructor throw (line 112), but a throwing evaluator constructor would fail the resolution of `ComplianceDryRunService` and silence every module, so the evaluator reports the code `anonymization.dry_run.technique_registry_invalid` (Indeterminate) instead.
3. **Modify** `AnonymizationPipelineBehavior.cs` (delegates the scan and the static checks; keeps `ApplyAsync`, the pseudonymizer, the tokenizer and the logging), `ServiceCollectionExtensions.cs` (`TryAddEnumerable(ServiceDescriptor.Scoped<IComplianceDryRunEvaluator, AnonymizationDryRunEvaluator>())`), `PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.Anonymization.json`, and the changelog fragment `changelog.d/5235-anonymization-dry-run-evaluator.added.md`, the last three through `mechanical-fixer`.
4. Tests: new `tests/Encina.UnitTests/Compliance/Anonymization/AnonymizationDryRunEvaluatorTests.cs` (every code; registered, missing and inapplicable techniques; non-string pseudonymize and tokenize; explicit key id, active key, no active key), added cases in `tests/Encina.UnitTests/Compliance/Anonymization/ServiceCollectionExtensionsTests.cs`, new `tests/Encina.GuardTests/Compliance/Anonymization/AnonymizationDryRunEvaluatorGuardTests.cs` (null techniques, key provider, request, context), new `tests/Encina.ContractTests/Compliance/Anonymization/AnonymizationDryRunContractTests.cs` (the behavior with a populated field and the evaluator agree on every static case; the pseudonymizer, tokenizer, token mapping store and technique substitutes receive no call from the evaluator).
5. Justification files `tests/Encina.IntegrationTests/Compliance/Anonymization/DryRunEvaluator.md`, `tests/Encina.LoadTests/Compliance/Anonymization/DryRunEvaluator.md`, `tests/Encina.BenchmarkTests/Compliance/Anonymization/DryRunEvaluator.md`.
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
2. PublicAPI, manifest and changelog fragment through mechanical-fixer; unit, DI, guard and contract tests; three justification .md files.

KEY RULES:
- Never call IPseudonymizer, ITokenizer (it writes a token mapping), IAnonymizationTechnique.ApplyAsync or a store; only IKeyProvider.GetActiveKeyIdAsync and CanApply are read.
- Findings carry the property name only: never a field value, a key id or EncinaError.Message.
- WouldDeny applies when the field is populated; the transformation result is Indeterminate (anonymization.dry_run.transformation_after_handler).
- The behavior's observable behavior must not change; existing tests stay green.

REFERENCE FILES:
- src/Encina.Compliance.Anonymization/AnonymizationPipelineBehavior.cs, AnonymizationErrors.cs, ServiceCollectionExtensions.cs, InMemory/InMemoryKeyProvider.cs
```

</details>

---

### Phase 3: DataResidency Evaluator (pull request PR-3)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.Compliance.DataResidency/DataResidencyRequirement.cs` (`internal static`): `Resolve(Type requestType)` with the `Type`-keyed cache for both attributes (lines 458-485), `ResolveDataCategory` (231-237) and the pure decisions: the allowed-or-not mapping of the `IsAllowedAsync` result and the adequacy-with-certification decision (365-409), returning a small decision record with the error to return.
2. **Create** `src/Encina.Compliance.DataResidency/DataResidencyDryRunEvaluator.cs` (`public sealed`, `Control` = `"data-residency"`, constructor `(IRegionContextProvider regionContextProvider, IResidencyPolicyService residencyPolicyService, IAdequacyDecisionProvider adequacyProvider, IRecipientCertificationResolver certificationResolver)`, public `const string` codes): region, policy, adequacy, in the order of the behavior; a `Left` is `WouldDeny` with its own code.
3. **Modify** `DataResidencyPipelineBehavior.cs` (delegates the scan and the decisions; keeps the handler call, the location recording and the logging), `ServiceCollectionExtensions.cs` (`TryAddEnumerable(ServiceDescriptor.Scoped<IComplianceDryRunEvaluator, DataResidencyDryRunEvaluator>())`), `PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.DataResidency.json` and the changelog fragment `changelog.d/5235-data-residency-dry-run-evaluator.added.md`, the last three through `mechanical-fixer`.
4. Tests: new `tests/Encina.UnitTests/Compliance/DataResidency/DataResidencyDryRunEvaluatorTests.cs` (every code; no region, a provider that throws, no policy, region not allowed, adequacy missing and certification gap, `[NoCrossBorderTransfer]` only), added cases in `tests/Encina.UnitTests/Compliance/DataResidency/ServiceCollectionExtensionsTests.cs`, new `tests/Encina.GuardTests/Compliance/DataResidency/DataResidencyDryRunEvaluatorGuardTests.cs` (null constructor arguments, request, context), new `tests/Encina.ContractTests/Compliance/DataResidency/DataResidencyDryRunContractTests.cs` (behavior and evaluator agree for every case; `RegisterLocationAsync` and the handler are never called by the evaluator).
5. Justification files `tests/Encina.IntegrationTests/Compliance/DataResidency/DryRunEvaluator.md`, `tests/Encina.LoadTests/Compliance/DataResidency/DryRunEvaluator.md`, `tests/Encina.BenchmarkTests/Compliance/DataResidency/DryRunEvaluator.md`.
6. Merge order: after #3092 and the contract of #3112. Do not fix #1921 or the `[NoCrossBorderTransfer]` defect here.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT:
Issue #5235, plan docs/plans/dry-run-evaluators-retention-anonymization-residency-implementation-plan-5235.md, phase 3.
Prerequisites merged: the contract of #3112 and #3092 (DataResidency is Block only). Phases 1 and 2 are the pattern.

TASK:
1. Extract DataResidencyRequirement from DataResidencyPipelineBehavior; add DataResidencyDryRunEvaluator with the findings of the catalogue; register it as scoped with TryAddEnumerable.
2. PublicAPI, manifest and changelog fragment through mechanical-fixer; unit, DI, guard and contract tests; three justification .md files.

KEY RULES:
- Never call IDataLocationService.RegisterLocationAsync or the handler; call the same read members as the behavior so a custom service decides the same way.
- A Left from the region provider or the policy service is WouldDeny with its own code; never put EncinaError.Message, a region code of a subject or a tenant id in a finding.
- [NoCrossBorderTransfer] is reported as residency.dry_run.no_cross_border_not_enforced (WouldAllow); do not change the behavior.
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
Issue #5235 plan docs/plans/dry-run-evaluators-retention-anonymization-residency-implementation-plan-5235.md, phase 4. PR-1 to PR-3 and #3112 phase 5 merged.

TASK:
1. Ask docs-writer for the README sections and the guide tables of the finding codes.
2. Report the measured per-file coverage of PR-1 to PR-3 against the plan's targets.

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
| PR-1 | Retention | 2 | 3 (behavior, `ServiceCollectionExtensions.cs`, `PublicAPI.Unshipped.txt`) | 3 | 1 | 1 | 4 (changelog, three justification files) | 14 | ~1,250 |
| PR-2 | Anonymization | 2 | 3 | 3 | 1 | 1 | 4 | 14 | ~1,350 |
| PR-3 | DataResidency | 2 | 3 | 3 | 1 | 1 | 4 | 14 | ~1,300 |
| PR-4 | Documentation | 0 | 0 | 0 | 0 | 0 | 3 | 3 | ~300 |
| **Total** | | **6** | **9** | **9** | **3** | **3** | **15** | **45** | **~4,200** |

Columns sum: 6 + 9 + 9 + 3 + 3 + 15 = 45 = 14 + 14 + 14 + 3. Each module PR keeps a margin of one file and about 150 to 250 lines under the limits; if a recount at briefing time exceeds 1,500 lines, the behavior refactor and the evaluator become two pull requests. Interfaces: `IComplianceDryRunEvaluator` is a prerequisite and these are among its first implementers after `ConsentDryRunEvaluator`; no existing implementer or `new` site changes (T4).

### Pull Request Split

| PR | Files | Lines |
|----|-------|-------|
| PR-0 (this plan) | `docs/plans/dry-run-evaluators-retention-anonymization-residency-implementation-plan-5235.md` | 540 |
| PR-1 | `src/Encina.Compliance.Retention/RetentionRequirement.cs`, `src/Encina.Compliance.Retention/RetentionDryRunEvaluator.cs`, `src/Encina.Compliance.Retention/RetentionValidationPipelineBehavior.cs`, `src/Encina.Compliance.Retention/ServiceCollectionExtensions.cs`, `src/Encina.Compliance.Retention/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.Retention.json`, `tests/Encina.UnitTests/Compliance/Retention/RetentionDryRunEvaluatorTests.cs`, `tests/Encina.UnitTests/Compliance/Retention/ServiceCollectionExtensionsTests.cs`, `tests/Encina.GuardTests/Compliance/Retention/RetentionDryRunEvaluatorGuardTests.cs`, `tests/Encina.ContractTests/Compliance/Retention/RetentionDryRunContractTests.cs`, `tests/Encina.IntegrationTests/Compliance/Retention/DryRunEvaluator.md`, `tests/Encina.LoadTests/Compliance/Retention/DryRunEvaluator.md`, `tests/Encina.BenchmarkTests/Compliance/Retention/DryRunEvaluator.md`, `changelog.d/5235-retention-dry-run-evaluator.added.md` | 1250 |
| PR-2 | `src/Encina.Compliance.Anonymization/AnonymizationRequirement.cs`, `src/Encina.Compliance.Anonymization/AnonymizationDryRunEvaluator.cs`, `src/Encina.Compliance.Anonymization/AnonymizationPipelineBehavior.cs`, `src/Encina.Compliance.Anonymization/ServiceCollectionExtensions.cs`, `src/Encina.Compliance.Anonymization/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.Anonymization.json`, `tests/Encina.UnitTests/Compliance/Anonymization/AnonymizationDryRunEvaluatorTests.cs`, `tests/Encina.UnitTests/Compliance/Anonymization/ServiceCollectionExtensionsTests.cs`, `tests/Encina.GuardTests/Compliance/Anonymization/AnonymizationDryRunEvaluatorGuardTests.cs`, `tests/Encina.ContractTests/Compliance/Anonymization/AnonymizationDryRunContractTests.cs`, `tests/Encina.IntegrationTests/Compliance/Anonymization/DryRunEvaluator.md`, `tests/Encina.LoadTests/Compliance/Anonymization/DryRunEvaluator.md`, `tests/Encina.BenchmarkTests/Compliance/Anonymization/DryRunEvaluator.md`, `changelog.d/5235-anonymization-dry-run-evaluator.added.md` | 1350 |
| PR-3 | `src/Encina.Compliance.DataResidency/DataResidencyRequirement.cs`, `src/Encina.Compliance.DataResidency/DataResidencyDryRunEvaluator.cs`, `src/Encina.Compliance.DataResidency/DataResidencyPipelineBehavior.cs`, `src/Encina.Compliance.DataResidency/ServiceCollectionExtensions.cs`, `src/Encina.Compliance.DataResidency/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.DataResidency.json`, `tests/Encina.UnitTests/Compliance/DataResidency/DataResidencyDryRunEvaluatorTests.cs`, `tests/Encina.UnitTests/Compliance/DataResidency/ServiceCollectionExtensionsTests.cs`, `tests/Encina.GuardTests/Compliance/DataResidency/DataResidencyDryRunEvaluatorGuardTests.cs`, `tests/Encina.ContractTests/Compliance/DataResidency/DataResidencyDryRunContractTests.cs`, `tests/Encina.IntegrationTests/Compliance/DataResidency/DryRunEvaluator.md`, `tests/Encina.LoadTests/Compliance/DataResidency/DryRunEvaluator.md`, `tests/Encina.BenchmarkTests/Compliance/DataResidency/DryRunEvaluator.md`, `changelog.d/5235-data-residency-dry-run-evaluator.added.md` | 1300 |
| PR-4 | `src/Encina.Compliance.Retention/README.md`, `src/Encina.Compliance.DataResidency/README.md`, `docs/features/compliance-dry-run.md` | 300 |

### Coverage Targets

Current targets `Encina.Compliance.Retention`: contract 15, guard 20, property 15, unit 70
Current targets `Encina.Compliance.Anonymization`: contract 15, guard 20, property 15, unit 70
Current targets `Encina.Compliance.DataResidency`: contract 15, guard 20, property 15, unit 70

The package manifests list the behaviors and `ServiceCollectionExtensions.cs` only with `defaultTests` (no per-file targets) and the new files have no entry; each pull request adds entries for the files it creates or touches, never lowering a package target. Flags are the ones the files' `defaultTests` give (unit, guard, contract); property, integration, load and benchmark are justified in the three `.md` files per module (decisions are table-driven; the evaluator reads types and module abstractions, no database or concurrency).

Proposed targets for the three modules (the value of a touched file is raised to the measured baseline when that is higher, measured at briefing with the command of AGENTS.md section 9):

| File (per module) | Unit | Guard | Contract | Justification |
|-------------------|------|-------|----------|---------------|
| `<Module>Requirement.cs` | 90 | 0 | 50 | Extracted decision code, internal; the guard flag has no argument-validated public member, the unit table and the contract test drive every branch |
| `<Module>DryRunEvaluator.cs` | 90 | 70 | 60 | Every outcome and code of the catalogue is unit tested; guard covers the constructor and `EvaluateAsync` arguments; the contract test compares it with the behavior |
| `<Behavior>.cs` (touched) | 80 | 30 | 30 | The delegating members are covered by the existing behavior tests and the new contract test |
| `ServiceCollectionExtensions.cs` (touched) | 70 | 20 | 0 | One registration line proven by the DI test with `ValidateOnBuild` and `ValidateScopes`; guard keeps the existing null check |

Retention's evaluator has no constructor arguments, so its guard target of 70 rests on the `EvaluateAsync` null checks alone; the pull request adds argument cases until it is reached.

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
You are implementing issue #5235 - the compliance dry-run evaluators of Retention, Anonymization and DataResidency - in three
module pull requests (PR-1 to PR-3) and one documentation pull request (PR-4). PR-1 merges after #3098, PR-2 after #3100,
PR-3 after #3092; all wait for the contract of #3112 (IComplianceDryRunEvaluator, DryRunFinding, DryRunOutcome).

PROJECT CONTEXT:
- Encina .NET 10 / C# 14, pre-1.0, no [Obsolete], no compatibility layers. Edit with Edit/Write only; PublicAPI, manifests and
  changelog fragments through mechanical-fixer; READMEs and the guide through docs-writer.
- The dry-run never dispatches the request and never becomes a runtime mode; each module reuses its policy code through an
  internal <Module>Requirement that the behavior and the evaluator both call.

IMPLEMENTATION OVERVIEW:
1. PR-1 Retention: RetentionRequirement, RetentionDryRunEvaluator (no dependency, scoped), contract test.
2. PR-2 Anonymization: AnonymizationRequirement, AnonymizationDryRunEvaluator (techniques, key provider; scoped), contract test.
3. PR-3 DataResidency: DataResidencyRequirement, DataResidencyDryRunEvaluator (region, policy, adequacy, certification; scoped), contract test.
4. PR-4: README sections and the finding tables in the guide of #3112.

KEY PATTERNS:
- Fail closed: an unanswerable check is Indeterminate; a Left the behavior would return is WouldDeny with its own code.
- Findings carry codes, outcomes, categories and property or type names only: never EncinaError.Message, ids or claim values.
- The evaluators call read members only; every contract test asserts zero calls of TrackEntityAsync, ITokenizer, IPseudonymizer,
  technique ApplyAsync and RegisterLocationAsync.
- Guard tests for every public method argument; a DI test with ValidateOnBuild and ValidateScopes; CRAP of changed methods at or below 10.
- Do not fix #1921, the [NoCrossBorderTransfer] defect or the [RetentionPeriod] without period defect in these pull requests.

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
| 10 | Multi-Tenancy | ✅ Phases 1 to 3 (by the service of #3112) | A missing tenant with multi-tenancy on is a `Left` of the service (T6); evaluators add no tenant filter and inherit the residency policy read, which is not tenant-filtered today (finding 7) |
| 11 | Module Isolation | ❌ N/A | Compliance packages, not application modules |
| 12 | Audit Trail | ❌ N/A | The evaluators write no audit entry and read no personal data (types, configuration, key id, region); the CLI run is audited by #3112 (its Design Choice 4) |

No deferred integration (⏭️): there is no issue to open for the matrix. The two defects found are bugs, not deferred integrations (Next Steps).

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
| `[NoCrossBorderTransfer]` unenforced | issue file `artifacts/issues/datares-nocrossborder-unenforced.md` | D4; the finding code is removed in the PR that fixes it |
| `[RetentionPeriod]` without period ignored | issue file `artifacts/issues/retention-period-without-period-ignored.md` | The evaluator reports `retention.dry_run.attribute_without_period` until fixed |
| #1921, #686 | open | Stored policy decides, not the attribute; territorial exemption may later make a control not applicable |

---

## Next Steps

1. Link this plan from #5235 and ask the maintainer to answer Design Choices 1 to 4 when work starts; D1 is answered once on #3112 and applies here.
2. Open the three bug issues from the issue files (`datares-nocrossborder-unenforced.md`, `retention-period-without-period-ignored.md`, `datares-policy-read-ignores-tenant.md`) and reference them in the finding catalogue. Unverified assumptions to settle at briefing: whether the CLI host of #2983 starts hosted services (DataResidency policies are created from attributes by a hosted service, so without it every attributed request reports `residency.policy_not_found`), whether a custom `IRegionContextProvider` reads an ambient request context or tenant (it then returns `Left` in the CLI, and `Indeterminate` may be the accurate outcome instead of `WouldDeny`), and how the DI test satisfies the Marten, cache and read-model dependencies of `AddEncinaDataResidency`. The `[Tokenize]` check also needs the active key the default tokenizer requires (`DefaultTokenizer.cs` line 63): add it to `anonymization.tokenization_failed`, and treat a property typed `object` as `Indeterminate`, since the behavior tests the runtime value. The key phrases of D2 to D4 in the phase prompts are the recommendations, pending the maintainer.
3. Open one sub-issue per module (Retention, Anonymization, DataResidency), each [FEATURE] under the parent #5235 with its pull request of at most 15 files and 1,500 lines, and one for PR-4; each is briefed only after the contract of #3112 and its Warn-removal child are merged.
4. Dilemma D2: tell the maintainer that with `Indeterminate` every decorated Retention or Anonymization request shows a denial in the #3112 report, and that a fifth outcome would be a #3112 contract change (option C); no agent decides it.
5. Dilemma D3 and D4 are answered when PR-3 is briefed.
