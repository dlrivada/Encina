# Implementation Plan: Compliance Dry-Run Evaluators for BreachNotification, NIS2 and Security.ABAC (Evaluators Over Policy Code Shared With the Pipeline Behaviors)

> **Issue**: [#5272](https://github.com/dlrivada/Encina/issues/5272)
> **Type**: Feature (compliance, tooling), batch 4 of 5 of the evaluators of the modules other than Consent
> **Related**: #3112 (the dry-run contract, service, helper and CLI command; plan `docs/plans/compliance-dry-run-implementation-plan-3112.md`, nothing of it is on `main` yet), #3089 (EPIC: compliance controls are never optional) and its children #3091 (BreachNotification), #3094 (NIS2), #3106 and #3107 (Security.ABAC), #3090, #2389 (the default NIS2 MFA enforcer always passes), #1892 and #1705 (identity of the ABAC caller), #686 (applicability resolver), siblings #5234 and #5235 (merged plans in `docs/plans/`), ADR-018, ADR-054, ADR-062, SPEC-002 DEC-006
> **Complexity**: Medium-high (three read-only evaluators over extracted decision code; the care is in what each behavior writes before, after or instead of the handler, in the side effects of ABAC obligation handlers and of the elevation gate, and in not changing what the behaviors decide)
> **Estimated Scope**: about 1,450 lines of production code and about 4,500 lines of tests, manifests, justification files and documentation (insertions plus deletions, as the pr-size gate counts them, about 6,650 in total), in eight pull requests (an extraction and an evaluator per module, the ABAC evaluator in two pull requests split by outcome, and one for documentation), each at most 13 files and 1,150 lines

---

## Summary

### What exists today (read on 2026-12-16, main `7fbddb273`)

- **None of the #3112 contract exists on `main`.** `IComplianceDryRunEvaluator`, `DryRunFinding`, `DryRunOutcome`, `ComplianceDryRunReport`, `ComplianceDryRunService`, `DryRunErrorCodes`, `AddEncinaComplianceDryRun()`, `ConsentRequirement` and `ConsentDryRunEvaluator` are created by #3112 (its phases 1 and 3). This plan uses their names and shapes as written there and never redefines them. The sibling plans #5234 and #5235 are merged and are the template.
- The three behaviors are present. All are `IPipelineBehavior<TRequest, TResponse>` registered as transient open generics with `TryAddEnumerable` in each module's `ServiceCollectionExtensions.cs` (BreachNotification line 103, NIS2 line 137, ABAC line 184), and all cache their attribute scan in a `static readonly` field of the closed generic type (`BreachDetectionPipelineBehavior.cs` line 69, `NIS2CompliancePipelineBehavior.cs` line 66, `ABACPipelineBehavior.cs` line 96). A dry-run has only a request object, so each scan must also be callable by `Type`.
- **BreachNotification** (`BreachDetectionPipelineBehavior.cs`) **does not gate the request**: it detects after the handler. Order: step 1 `Disabled` returns the handler result (117-122); step 2 a request type without `[BreachMonitored]` returns the handler result (127-130); step 3 **the handler runs** (133); step 4 `SecurityEventFactory.Create` builds a `SecurityEvent` from the request properties `UserId`, `IpAddress`, `EntityType`/`AffectedEntityType`, `EntityId`/`AffectedEntityId`/`Id` and `context.UserId` (136, `Detection/SecurityEventFactory.cs` 44-103); step 5 `IBreachDetector.DetectAsync` (157), whose default implementation runs every `IBreachDetectionRule.EvaluateAsync` and logs, writing nothing (`DefaultBreachDetector.cs` 63-114). A detector `Left` is returned unchanged in Block (225-237); breaches are **recorded** with `IBreachNotificationService.RecordBreachAsync` (208-223, a write to the event-sourced store, its `Either` result is ignored) and then Block returns `breach.detected` (198-201); an exception during detection returns `breach.detection_failed` (243-256). `Warn` (default today, `BreachNotificationOptions.cs` line 56) returns the response and is what #3091 removes. In Block a denial therefore replaces the response **after the handler already ran**: the handler's effects are not undone. The behavior needs no tenant, principal or HTTP context (a missing `context.UserId` falls back to the request's `UserId` property or null). The four built-in rules return a breach for every event of exactly one `SecurityEventType` and read no threshold (`Detection/Rules/*.cs`), so the outcome for the built-in rules depends only on the attribute's `EventType`.
- **NIS2** (`NIS2CompliancePipelineBehavior.cs`) works **before** the handler and has no check on the response. Order: `Disabled` (108-112); no `[RequireMFA]`, `[NIS2SupplyChainCheck]` or `[NIS2Critical]` (115-119); MFA, when the type requires it and `EnforceMFA` is on (217): `IMFAEnforcer.RequireMFAAsync` (226), a `Left` is Block and returns `nis2.mfa_required`, not the enforcer's own error (237-243); then the suppliers in attribute order, stopping at the first failure (254-263): `ISupplyChainSecurityValidator.ValidateSupplierForOperationAsync` (276), a validator `Left` is returned unchanged (281-285), `false` is `nis2.supply_chain_blocked` (293-295); `[NIS2Critical]` only logs and tags (325-336); an exception from a check, except cancellation, returns `nis2.check_failed` (139-146, 355-371); then the handler (149). It **writes**: counters (`MFAChecksTotal`, `SupplyChainChecksTotal`, pipeline metrics, 223, 272, 399-411), an activity (122) and a fire-and-forget `IOperationAuditStore.RecordAsync` entry with the context's `UserId` and `TenantId` (347, 367, 392, 452-484). The default collaborators write nothing: `DefaultSupplyChainSecurityValidator.cs` lines 144-160 read the options (no cache) and `DefaultMFAEnforcer.cs` lines 33-37 always return `Right` (open issue #2389). It reads no tenant, principal or HTTP context itself.
- **Security.ABAC** (`ABACPipelineBehavior.cs`) is the policy enforcement point and also works **before** the handler: decide (never calls the handler), record (write-ahead), then enforce (166-216). Order: `Disabled` (173-176, removed by #3106); no `[RequirePolicy]`/`[RequireCondition]` (179-182); the caller must be authenticated or the request is denied with `encina.authorization.unauthenticated` before any attribute is read (237-241, 486-503); attributes from `IAttributeProvider` (subject, resource, environment, 507-535, application code, scoped); the required policies one by one through `IPolicyDecisionPoint.EvaluatePolicyAsync` and the conditions through `EELCompiler` (`Enforcement/ABACRequirementEvaluator.cs` 113-298, already internal and shared); on **Permit** the mandatory obligations run through `ObligationExecutor` and a failed or missing handler denies (312-352, `ObligationExecutor.cs` 91-147), then advice, best effort (343-349); on **Deny** the obligations and the advice run too but a failure is only logged (356-414), then the **elevation gate** `IAccessElevationGate.TryElevateAsync` is offered an overridable denial (382, 418-438; the default `NoAccessElevationGate` keeps every denial, `ServiceCollectionExtensions.cs` line 146) and a grant lets the request proceed as `DeniedElevated`; an Indeterminate verdict or an exception denies in every mode (446-478); `Warn` (removed by #3107) lets a definite denial through (374, 551). Then the **decision record** is written through `IABACDecisionRecorder.RecordAsync` before the handler runs (645-741); with `FailureMode = FailClosed` (the default, `DecisionAudit/ABACDecisionAuditOptions.cs` line 47) a Permit whose record cannot be written is denied with `abac.decision_audit_failed`, and a denial stays denied (743-761). #3106 makes the audit always on. It also writes counters and spans (`ABACDiagnostics`) and the health state. The decision does not read a tenant (see "What the evaluators see outside a request"); `IAttributeProvider` implementations may. A missing `IOperationAuditStore` makes the default recorder return `abac.decision_audit_store_unavailable` (`AuditStoreABACDecisionRecorder.cs` 100-107), and the recorder writes in a scope with an ambient transaction suppressed (line 101).
- The children of #3089 (#3091, #3094, #3106, #3107) delete the enum, the property and the `Warn` and `Disabled` branches and keep Block (their Expected Behavior sections; #3094 also removes `EnforceMFA` and `EnforceEncryption`; #3106 also removes `DecisionAudit.Enabled`; #3107 is blocked by #3106). This plan is written for the Block-only behaviors: it mirrors the Block branch, and each module's pull requests merge after its children.

### What this plan delivers

- Per module, in the module's own package and no new project: an `internal static` requirement class holding the decision code extracted from the behavior (the attribute scan by `Type`, the static decisions, the shared helpers) that the behavior and the evaluator both call, and a `public sealed` evaluator implementing `IComplianceDryRunEvaluator`, registered scoped with `TryAddEnumerable`. Controls: `breach-notification`, `nis2-compliance`, `abac`.
- A contract test per module proving the relation of T9 between the behavior and the evaluator for the same inputs (identical on every denial, on an unauthenticated caller and on `NotApplicable`; never more permissive on a Permit) and that the evaluator writes nothing: the substitutes of `RecordBreachAsync`, `IOperationAuditStore.RecordAsync`, `IABACDecisionRecorder.RecordAsync`, `IAccessElevationGate.TryElevateAsync` and `IObligationHandler.HandleAsync` receive no call.
- A finding catalogue per module (below). Every finding code is listed there. A finding carries an outcome, a code, a category and a constant detail (a count, an attribute or type name, a supplier identifier from the attribute), never `EncinaError.Message`, a subject id, a user id, a tenant id or a claim value.
- Not delivered: the contract, service, helper and CLI command (#3112), the removal of any `Warn` or `Disabled` mode (#3091, #3094, #3106, #3107), the evaluators of the other modules (batches 1, 2, 3 and 5), and the fix of the defects found below (#5280, #5281, #5283, #1603, #3414, #2389).
- Affected packages: `Encina.Compliance.BreachNotification`, `Encina.Compliance.NIS2`, `Encina.Security.ABAC`. Provider category: none (the evaluators read through each module's own abstractions and add no provider-specific code, so the 10-provider database rule of AGENTS.md section 5 does not apply).

### What the evaluators see outside a request

- **Principal.** The evaluators read the `IRequestContext` that #3112 passes in, as the behaviors do. BreachNotification and NIS2 need none (the factory falls back to the request's `UserId` property). ABAC requires an authenticated `context.Identity`: an anonymous context is a `WouldDeny` with `encina.authorization.unauthenticated`, so a dry-run under an anonymous context denies every ABAC-decorated request, exactly as production does. Which identity a dry-run runs under is Design Choice 3 of #3112 (a Dilemma there, inherited here without a choice of its own: this plan changes nothing under either answer). The mechanism to establish an ambient identity or tenant is `IRequestContextScopeFactory`, never the accessor setter. An `IAttributeProvider` (or a custom `IMFAEnforcer`) that reads the ambient user, as the ABAC README sample does through `IHttpContextAccessor`, reads the claims of that user and not those of `context`; the ABAC evaluator therefore compares the ambient identity and tenant with `context` and reports `abac.dry_run.ambient_context_mismatch` (`Indeterminate`) on a difference, or when there is no ambient context at all while `context` is authenticated (Dilemma D8, the same as D2 of the #5260 plan).
- **Tenant.** None of the three behaviors reads a tenant to decide. ABAC policies are global: the policy entities and the cache keys of `CachingPolicyStoreDecorator` carry no tenant (`CachingPolicyStoreDecorator.cs` 62-65), the policy reads of the persistent PAP (`ReadAsync`, `PersistentPolicyAdministrationPoint.cs` 166-178 and 286-326) never touch the ambient accessor, and the accessor is read only to name the actor of a policy change (`TryResolveActor`, 639-652); tenant filtering of ABAC is the open issue #798. The ABAC decision record carries the context's `TenantId` (`ABACDecisionAuditEntryMapper.cs` line 57) and the NIS2 audit entry does too (`NIS2CompliancePipelineBehavior.cs` line 426), but those are the writes the evaluators skip. BreachNotification: the behavior calls `RecordBreachAsync` without `tenantId`, `detectedByUserId` or `moduleId` (`BreachDetectionPipelineBehavior.cs` 215-221, while the service accepts all three and `BreachAggregate` stores the tenant), so a breach recorded by the pipeline carries no tenant, user or module; this is the open issue #5302, and the evaluator never records. The `tenant_required` rule is enforced once by the service of #3112.
- **HTTP context and region.** None is read by the evaluators. A custom `IMFAEnforcer`, `IAttributeProvider` or `IBreachDetectionRule` may read ambient state (an HTTP header, a claim), and outside a request it finds none. What then happens depends on the module and is not always a denial: for ABAC an absent attribute makes a rule or target `NotApplicable` unless the designator sets `MustBePresent` (`Builders/ConditionBuilder.cs` 59-64, `Evaluation/TargetEvaluator.cs` 138-143), so a policy that would deny on an HTTP attribute can be `NotApplicable` or permit in a dry-run where production, with the attribute present, denies. The evaluator cannot see which attributes are absent; it reports what the policies decide for the attributes the provider returned here, states that in the finding detail (`subject_attributes=<n>`, `resource_attributes=<n>`, `environment_attributes=<n>` on `abac.dry_run.policy_permit`) and in the README text of PR-4, which says that HTTP attributes are absent outside a request. A custom collaborator that throws or returns a `Left` ends as its own finding (D2, T6).

### Where a module does not fit the #3112 contract (findings)

1. **BreachNotification denies after the handler.** The check exists only as a replacement of the response after the handler ran, and it writes a breach record first. A dry-run that never calls the handler can answer "what would the detector say for this request's security event" completely (that is all the behavior decides) but cannot say what the handler did. The evaluator reports `WouldDeny` with the code `breach.detected` and the constant detail `after_handler=true`, and never writes the record. Trivial finding T8, with no choice.
2. **Rules and enforcers are application code.** The detector runs every registered `IBreachDetectionRule`; the four built-in rules are pure, a custom rule may have effects the evaluator cannot see. A custom `IMFAEnforcer` can also act (for example by sending a challenge from `RequireMFAAsync`). Dilemma D6.
3. **ABAC obligation handlers and advice have side effects.** A Permit depends on the success of mandatory obligation handlers, which the evaluator must not run. Dilemma D4.
4. **ABAC decision record precedes a Permit.** With `FailClosed` a Permit depends on a write the evaluator must not make. Dilemma D5. The elevation gate is a write and is never consulted (Settled S7): the evaluator can therefore be stricter than the behavior under a non-default gate.
5. **ABAC reads policies through a cache.** `PolicyCaching` (`ABACOptions.cs` line 174) wraps the policy store in `CachingPolicyStoreDecorator` (`ServiceCollectionExtensions.cs` 309-326). The issue's caching row says "A dry-run must read current state". Dilemma D3.
6. **Generic collaborators and an `object` request.** `EvaluateAsync` receives `object`; `SecurityEventFactory.Create<TRequest>`, `IMFAEnforcer.RequireMFAAsync<TRequest>` and `IAttributeProvider.GetResourceAttributesAsync<TResource>` are generic, and `Create<object>` would name the entity type `Object` instead of the request type. The evaluator calls them with the runtime request type through a delegate cached per type (Trivial T3).
7. **NIS2 `ToDictionary` on a duplicated supplier id.** `NIS2AttributeInfo.FromType` (`NIS2AttributeInfo.cs` lines 52-55) throws for two `[NIS2SupplyChainCheck]` with the same supplier id although `AllowMultiple = true`; the evaluator catches it and reports `nis2.dry_run.attribute_resolution_failed` as `Indeterminate`.
8. **Defects found while reading** (verified; the plan fixes none of them): #5280, `DefaultBreachDetector` reports a failed rule (a `Left` or an exception) as "no breach" (`DefaultBreachDetector.cs` 79-105); #5281, the `MinimumRiskLevel` of `[NIS2SupplyChainCheck]` is stored and never enforced and a repeated supplier id throws (the duplicated-supplier failure of finding 7); #5283, the three threshold options of `BreachNotificationOptions` were read by no rule and were removed (every submitted event is a signal to evaluate, and filtering belongs to the system that sees all the events and decides which to submit; the built-in rules keep deciding on the event type alone); #1603, the system clock in the NIS2 behavior (`NIS2CompliancePipelineBehavior.cs` line 420); #3414, the system clock in the breach rules; #5302, the breach record the pipeline writes carries no tenant, user or module. Two smaller observations: the result of `RecordBreachAsync` is ignored (#2390, `BreachDetectionPipelineBehavior.cs` 215-221) and `SecurityEventFactory.Create` runs outside the `try` (line 136), so an exception from a request property getter escapes `Handle`. The default MFA enforcer that always passes is the open issue #2389. The evaluator does not report that as an allow, which would contradict S2: when the registered `IMFAEnforcer` is the package's own `DefaultMFAEnforcer` (an `internal sealed` class of the same assembly as the evaluator, recognised by `mfaEnforcer.GetType() == typeof(DefaultMFAEnforcer)`; a decorator around it is not recognised and the guide says so) an MFA check is `nis2.dry_run.mfa_not_verified` (`Indeterminate`) until #2389 is fixed. In the same way, the `MinimumRiskLevel` of `[NIS2SupplyChainCheck]` is declared on every supplier attribute (default `Medium`, `NIS2SupplyChainCheckAttribute.cs` line 65), stored (`NIS2AttributeInfo.cs` lines 52-64) and read by nothing; the validator accepts any supplier below `Critical` (`DefaultSupplyChainSecurityValidator.cs` line 157), so a `High` supplier passes a `Medium` threshold. Until #5281 is fixed a supplier that the validator accepts is `nis2.dry_run.supplier_threshold_not_enforced` (`Indeterminate`) for every `[NIS2SupplyChainCheck]` (every such attribute carries a threshold the behavior does not enforce, so "accepted" cannot be told from "meets the declared threshold"). Each code is removed by the pull request that follows the merge of its issue (a one-condition removal and its test); if #2389 or #5281 merges before PR-2b, PR-2b never adds the code. Both are named contract-test exceptions (T9: the behavior allows, the evaluator is `Indeterminate`). #5281 also makes the `nis2.dry_run.attribute_resolution_failed` finding for a repeated supplier id obsolete when it is fixed.
9. **While #5280 is open the evaluator cannot tell "no breach" from "a rule failed".** `DefaultBreachDetector.DetectAsync` returns `Right` with an empty list when a rule returns `Left` or throws (and swallows a cancellation), so the same answer stands for "all rules ran and found nothing" and "a rule failed". The behavior is wrong in the same way (it lets the response through), but an evaluator that reports `WouldAllow` for that answer reports an unanswerable check as an allow, which the shared rule of the sibling plans forbids (S2) even when it equals what the behavior decides today. Two compliant answers exist (running the rules directly is not one: a rule registered at run time with `RegisterDetectionRule` lives inside the detector and is not visible in the container, so an evaluator that ran the registered rules itself could miss it and be more permissive than the behavior). The fix of #5280 is itself an open Dilemma in that issue: `DetectAsync` returns a `Left` after evaluating every rule, or a result that also names the rules that failed. Dilemma D7. Related: #2390 (the result of `RecordBreachAsync` is discarded).
10. **Which ABAC requests can pass `ShouldBeAllowed`.** #3112 counts `Indeterminate` as a denial. Reading R1 (after the register, the reading D4 option B and D5 option C adopt) decides what is answerable: a check is answerable when a point-in-time read of the real state answers it as the behavior would on that state (a policy, an MFA status, a supplier verdict, a handler registration, a store registration); it is not answerable when the only way to answer is to perform the write or run the handler that the evaluator must not run. The same standard is applied to D4 and D5, and the recommended pair follows from it: an obligation outcome and a decision-record outcome can be read only through a new read-only member (D4 option B, D5 option C), so those are recommended, and the `Indeterminate` of option A is what each of them falls back to when no such read exists. With the recommended pair and the default options after #3106 (decision audit always on, `Outcomes` = `All`, `FailureMode` = `FailClosed`), an ABAC Permit can be reported allowed; with the interim answers (D4 = A and D5 = A) the ABAC control is informational: no Permit is reported allowed under the default options. The consequence of each answer is in this table; the first row is the recommended one.

| Answer | Requests that pass `ShouldBeAllowed` | Requests that never pass |
|--------|--------------------------------------|---------------------------|
| D4 = B and D5 = C (recommended) | Requests with no ABAC attribute (`NotApplicable`); Permits with no obligation and a recorder probe that says the store is usable; Permits whose obligations all have a handler that adopted the precheck and answered yes | A Permit with a handler that did not adopt the precheck or answered no (`Indeterminate` or `WouldDeny`); a Permit with an unhandled obligation (`WouldDeny`); every Deny; an anonymous caller |
| D4 = A and D5 = C | `NotApplicable` requests and every Permit with no obligation | Every Permit that carries an obligation (`Indeterminate`, or `WouldDeny` when unhandled); every Deny |
| D4 = A and D5 = A (the interim, no new public member) | `NotApplicable` requests; Permits with no obligation and an audit write that is not needed (`Outcomes` without `Granted`, or `FailureMode` = `BestEffort`) | Every other Permit (an `Indeterminate` finding), every Deny, an anonymous caller |
| D4 = C and D5 = D (a fifth outcome in #3112) | Same as D4 = A and D5 = A: the new outcome labels the cause and must still count as a denial for `WouldDeny`, `ShouldBeAllowed` and the CLI exit code (a not-counted outcome would pass a Permit that production denies when a handler or the write fails, against S2) | The same requests |

A Permit with an obligation that no handler can handle is `WouldDeny` under every answer (the behavior denies it). The probe and the precheck are point-in-time reads: a later failure of a handler or of the write is a runtime fault of the real request, as a later failure of the policy store would be. A Deny is exact under every answer except with a non-default elevation gate (T10), where the evaluator is stricter than the behavior; neither an obligation nor the decision record can turn a Deny into an allow. Every ABAC allow, under every answer, is also conditional on the attributes the provider returned in the dry-run (an absent attribute can make a deny rule `NotApplicable`, see "HTTP context and region") and on the ambient comparison of D8: with no ambient context, or a different one, the Permit is `Indeterminate`, never `WouldAllow`.

11. **Which NIS2 requests can pass `ShouldBeAllowed` until #2389 and #5281 are fixed.** Requests with no NIS2 attribute (`NotApplicable`), requests with only `[NIS2Critical]` (`nis2.dry_run.critical_operation_noted`), and requests with `[RequireMFA]` and a custom enforcer that answers `Right` (`nis2.dry_run.mfa_satisfied`). A request with `[RequireMFA]` and the default enforcer is `Indeterminate` (`nis2.dry_run.mfa_not_verified`) and never passes; a request with any `[NIS2SupplyChainCheck]` whose supplier the validator accepts is `Indeterminate` (`nis2.dry_run.supplier_threshold_not_enforced`) and never passes; every denial is exact. After #2389 is fixed the first code disappears, after #5281 the second.

Dilemma D1: How dry-run evaluators reuse policy code (inherited from Design Choice 1 of #3112, still pending the maintainer; this plan does not decide it).
Dilemma D2: What an evaluator does with a `Left` returned by a module service (answered once for #5234, #5235, #5260 and #5272).
Dilemma D3: Whether the ABAC evaluator reads policies through the policy cache, as the behavior does, or must bypass it.
Dilemma D4: What the ABAC evaluator does with obligations and advice on a decision, whose handlers have side effects.
Dilemma D5: What the ABAC evaluator reports for the decision record that precedes a Permit.
Dilemma D6: Whether the BreachNotification evaluator runs the registered detection rules, and the NIS2 evaluator a custom MFA enforcer, which are application code that may act.
Dilemma D7: What the BreachNotification evaluator reports when no rule found a breach while a failed rule is indistinguishable from a rule that found nothing (#5280).
Dilemma D8: Which identity and tenant the ABAC evaluator evaluates under: the `context` argument, the ambient one, or both compared (the same Dilemma as D2 of the #5260 plan).

---

## Design Choices

<details>
<summary><strong>1. How the dry-run reuses the policy code (D1, inherited from #3112, Design Choice 1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One evaluator per module over `<Module>` requirement code both the behavior and the evaluator call; the #3112 service runs the evaluators and never the pipeline** | No runtime dry-run branch in any behavior (the principle of #3089); a contract test can assert equal decisions; the decide step is separated from the effect steps (records, obligations, gate) that the evaluator must skip | A small extraction per module; ABAC is the largest (the decide sequence of `ABACPipelineBehavior.cs` 222-478 is interleaved with obligation, gate and log calls) |
| **B) Run the real behaviors in a recording mode switched by a dry-run flag in the request context** | No extraction | Re-creates a runtime mode in every behavior, which #3089 removes; for these modules it cannot work: BreachNotification denies after the handler and writes a record, NIS2 writes an audit entry, ABAC writes the decision record and may call the elevation gate and the obligation handlers, so each write would need a second recording branch, and the first denial stops the chain |
| **C) Static reading of the attributes** | No evaluation code | Reports which controls apply, never what the detector, the MFA enforcer, the supplier validator or the policies would decide |

### Chosen Option: **A - Evaluators over shared policy code** (recommended, pending the maintainer)

### Rationale

- Same reasoning as #3112: A wins when no runtime dry-run branch may exist. Under A this plan is as written. Under B the six pull requests change: no evaluator and no requirement class; each behavior gains a recording branch around every write (`RecordBreachAsync`, the NIS2 audit entry, the ABAC record, the gate and the obligation handlers) and a way to stop before the handler, the contract tests are replaced by a test of the flag, and the `Indeterminate` findings of D4 and D5 disappear only if the recording mode runs the handlers and the write, which a dry-run must not. Under C each pull request shrinks to an attribute inventory with no collaborator call.
- The three pull-request chains wait for the maintainer's answer on #3112 before they are briefed.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. What an evaluator does with a Left returned by a module service (D2)</strong></summary>

Answered once for #5234, #5235, #5260 and #5272 (the sibling plans carry the same Dilemma as their D6). Collaborators here: `IBreachDetector.DetectAsync`, `IMFAEnforcer.RequireMFAAsync`, `ISupplyChainSecurityValidator.ValidateSupplierForOperationAsync`, `IPolicyDecisionPoint.EvaluatePolicyAsync` (a PDP `Left` is already folded into an Indeterminate verdict by the shared `ABACRequirementEvaluator`, lines 154-158, so ABAC has no open `Left` of this kind).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A finding: `WouldDeny` with the `Left`'s own code (`encina.unknown` when it has none) where the behavior returns that error (the BreachNotification detector `Left`, the NIS2 supplier-validator `Left`); with the code the behavior returns where it replaces the error (NIS2 MFA returns `nis2.mfa_required`)** | The report keeps the findings of every other control and module; the code names the failure; mirrors the behavior | The evaluator turns a module error into a finding, which #3112 does not require; a store outage reads as a denial |
| **B) Return the `Left` from `EvaluateAsync` unchanged** | What register row C1 of the #3112 plan states for an evaluator `Left` ("returned unchanged"); no new outcome | The whole run becomes a `Left` and no report is produced, so one store outage hides every other finding |
| **C) `Indeterminate` with the `Left`'s own code** | Fail closed and keeps the report; says the answer is unknown, not denied | Diverges from the behavior, which denies with that error; the label is weaker than the behavior's |

### Chosen Option: **A - `WouldDeny` with the `Left`'s own code** (recommended, pending the maintainer)

### Rationale

- A mirrors the behavior and keeps the report complete. B wins if the maintainer reads C1 of #3112 as the rule for every module `Left` and prefers one failure signal for a broken store. C wins for operators who want to tell a policy denial from a store failure in the label (the code already does). Both A and C count as a denial in the #3112 report.
- What changes here: under B the two evaluators that call a collaborator returning `Left` (BreachNotification, NIS2) return it and the rows `breach.detection_failed`, the supplier-validator row and `nis2.mfa_required` of the catalogue disappear; under C the same rows keep the same codes with outcome `Indeterminate`. An exception thrown by a collaborator is independent of D2 (Trivial T6).

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Reading policies through the cache, against "a dry-run must read current state" (D3)</strong></summary>

The issue's cross-cutting row 1 (Caching, not applicable) says: "A dry-run must read current state." With `PolicyCaching.Enabled` and an `ICacheProvider`, the persistent policy store the PDP reads is wrapped in `CachingPolicyStoreDecorator` (cache-aside), so the behavior decides on a cached policy for up to the cache lifetime.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Call the same PDP the behavior calls, cache included; the issue's sentence is read as "the evaluator adds no cache of its own"; no cache claim is made in any finding** | The dry-run answers what the behavior would answer now, including a cached policy; no change to any public interface; the contract test holds with any policy store | A dry-run can read a policy older than the cache lifetime, which is not "current state" read literally; the maintainer must confirm the reading |
| **B) Add an uncached read to the PDP or the policy store interface for the evaluator** | Reports the stored truth | A public interface change with every custom implementer (`IPolicyStore`, `IPolicyDecisionPoint`); the dry-run can disagree with the behavior for the cache lifetime, so the contract test needs a cache reset step; a third file `CachingPolicyStoreDecorator.cs` changes |

### Chosen Option: **A - The behavior's own PDP** (recommended, pending the maintainer)

### Rationale

- A wins when the report is meant to predict the next real request; B wins when an operator has just changed a policy and needs the stored truth, or when the issue's sentence is read literally. BreachNotification and NIS2 read no cache with their default collaborators, so only the ABAC pull request is affected.
- What changes here: under B the ABAC evaluator pull request adds an interface member, its PublicAPI lines, guard and contract tests and the decorator change (about 150 lines and one more file); under A the issue's "writes nothing to the module's stores" is true for the stores and false only for a cache entry the decorator fills on a miss, which the contract test names.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. What the ABAC evaluator does with obligations and advice (D4)</strong></summary>

On a Permit the behavior runs every mandatory obligation through `IObligationHandler.HandleAsync` and denies when a handler is missing or fails (`ObligationExecutor.cs` 91-147); on a Deny the obligations run and a failure is only logged; advice runs on both and never changes the decision (`ObligationExecutor.cs` 164-215). A handler is application code: it may notify, mask data or write. The evaluator must not run it.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The evaluator calls only `IObligationHandler.CanHandle(obligationId)` (a read by its contract; an exception from it is caught around that call alone and is a failed obligation exactly as in the behavior, `ObligationExecutor.cs` 226-249: `WouldDeny` `abac_obligation_failed` on a Permit, no finding on a Deny) and never `HandleAsync`. Permit with an obligation no handler can handle: `WouldDeny` with `encina.authorization.abac_obligation_failed` (the behavior's own result). Permit with every obligation handled: an `Indeterminate` finding `abac.dry_run.obligation_handler_not_executed` next to the access finding. Deny: no obligation finding (a failure cannot change the outcome), the detail counts the obligations and the advice not run. Advice: never run, counted only** | Fail closed; exact where the behavior's answer is static (no handler); no side effect; no new public API | Every Permit that carries an obligation counts as a denial in the #3112 report; the operator reads the code to tell it from a real denial |
| **B) A new optional read-only member on the handler contract, `IObligationHandler.PrecheckAsync(Obligation, PolicyEvaluationContext, CancellationToken)` returning `Either<EncinaError, Option<bool>>` with a C# default interface body that returns `None` ("not checkable"); the evaluator calls it on the first handler whose `CanHandle` is true, as the behavior does; `Some(true)` is "would fulfil", `Some(false)` and a `Left` are "would not" (`WouldDeny` `abac_obligation_failed`), `None` and a throw keep option A's answer for that obligation** | A Permit whose handlers adopted the precheck becomes `WouldAllow`/`WouldDeny` exactly (a point-in-time read, S2); a handler that did not adopt it behaves as in A, so B never loses A's guarantee | A public API change (one member, PublicAPI lines, the contract of every handler gains a documented side-effect-free rule); a precheck that lies is application code (a handler author's responsibility, stated in its XML docs) |
| **C) A fifth `DryRunOutcome` in #3112 (for example "deferred to the handler") that labels the cause but still counts as a denial in `WouldDeny`, `ShouldBeAllowed` and the exit code (counting it as not a denial would pass a Permit that production denies when a handler fails, which S2 forbids)** | The report names why it denies, so an operator reads the cause without a code table | Changes the contract of #3112, which this plan must not redefine |

`WouldAllow` for a Permit with handled obligations is not an option: it would be more permissive than the behavior, which denies when a handler fails (fails open).

### Chosen Option: **B - an optional read-only `PrecheckAsync`, with option A as the answer for a handler that has none** (recommended, pending the maintainer)

### Rationale

- By reading R1 (after the register) the outcome of `HandleAsync` cannot be read without running it, and running it is a write; a read-only member that the handler offers is the point-in-time read. The evaluator calls `PrecheckAsync` on the first handler whose `CanHandle` is true, as the behavior does (`ObligationExecutor.FindHandler`, lines 252-262), never on another handler. B follows from that reading and keeps A's `Indeterminate` for every handler that does not adopt it, so it only adds exact answers. A is the answer when the maintainer will not change `IObligationHandler` (the control then stays informational for any Permit with an obligation, see Summary item 10). C names the cause only: it must count as a denial, so it does not make a Permit reportable as allowed.
- What changes here: under B the member lands in PR-3b2 (`IObligationHandler.cs`, `PublicAPI.Unshipped.txt`, the evaluator, guard and contract cases, about 120 lines); under A PR-3b2 has no public API change; under C only the outcome of two codes changes.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. What the ABAC evaluator reports for the decision record that precedes a Permit (D5)</strong></summary>

After #3106 the decision audit is always on. A Permit whose outcome is selected (`IsSelected`, `ABACPipelineBehavior.cs` 692-693: `ABACDecisionAuditOutcomes` default `All`) is enforced only after `IABACDecisionRecorder.RecordAsync` succeeded; with `FailClosed` (default) a failed write denies it with `abac.decision_audit_failed` (753-757); a denial stays denied (745-751). The evaluator must not write the record.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A second, separate finding `abac.dry_run.decision_audit_write_not_exercised` (`Indeterminate`) next to the access finding, for a Permit whose outcome is selected and `FailureMode` is `FailClosed`; no finding when the outcome is not selected or the mode is `BestEffort`** | Fail closed; the access decision stays exact and visible; no new API | By default every Permit counts as a denial in the #3112 report |
| **B) Read `ABACDecisionAuditHealthState.LastFailureAtUtc` (public, read-only) and report `Indeterminate` only when a failure is unresolved, otherwise `WouldAllow`** | Most Permits become `WouldAllow` | A heuristic: "no recent failure" does not mean the next write succeeds, so it is more permissive than the behavior |
| **C) A side-effect-free probe member on `IABACDecisionRecorder`, `CanRecordAsync(ABACDecisionRecord record, CancellationToken)` with a C# default interface body that reports "not checkable". The evaluator builds the record the behavior would write with `ABACDecisionRecordFactory.Create` (a static function of its inputs, calling only the request's own resource-id getter) and the default recorder's probe runs `ABACDecisionAuditEntryMapper.ToOperationAuditEntry(record)` (a pure static mapping, `AuditStoreABACDecisionRecorder.cs` line 97) before it resolves the store (lines 100-107). A record that cannot be built or mapped is "cannot record" (the behavior treats it as an audit failure, `ABACPipelineBehavior.cs` 710-719), and a probe that cannot run the mapping or the factory without effects reports "not checkable" (`Indeterminate`)** | A Permit becomes reportable as allowed when the record can be built and mapped and the store resolves, a point-in-time read under R1 (a later write that fails or times out is a runtime fault of the real request, `AuditStoreABACDecisionRecorder.cs` 114-143) | One public interface member and its PublicAPI lines; a custom recorder that does not implement it keeps A's `Indeterminate`; the probe answers "can be built, mapped and the store is registered", not "the write will succeed", and its XML docs and the README caveat say so |
| **D) A fifth outcome in #3112 that labels the cause and still counts as a denial (see D4, option C)** | The report names why it denies | Changes the contract of #3112; it does not make a Permit reportable as allowed |

### Chosen Option: **C - a read-only probe on the recorder, with option A as the answer for a recorder that has none** (recommended, pending the maintainer)

### Rationale

- By reading R1 (after the register, applied the same way to D4) the outcome of a write cannot be read without making it, but whether the write can be made now is a point-in-time read: the default recorder builds the entry with a pure mapping (line 97) and returns `abac.decision_audit_store_unavailable` deterministically when no `IOperationAuditStore` is registered (lines 100-107), and the probe asks the same two questions without writing, so a record the mapping would reject cannot turn a Permit into an allow that the behavior denies. C follows from that reading; a later failure or timeout of the real write (lines 114-143) is a runtime fault of the real request, as a later failure of the policy store would be, and is not an unanswerable check. The interface change is one member on `IABACDecisionRecorder` with a C# default body that reports "not checkable" (option A's `Indeterminate`), so a custom recorder that adds nothing keeps A's answer. A is the answer when the maintainer will not change `IABACDecisionRecorder`: the ABAC control is then informational under the default options (Summary item 10). B is more permissive than the behavior; D labels the cause and must still count as a denial.
- What changes here, and where: under C the member, its implementation in `AuditStoreABACDecisionRecorder`, its `PublicAPI.Unshipped.txt` lines, unit, guard and contract cases land in PR-3b2 (about 260 lines of the 900 estimated there, including the record build and the mapping probe); under A PR-3b2 has no public API change and about 260 fewer lines; under B the evaluator takes `ABACDecisionAuditHealthState` as a constructor dependency.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Whether the BreachNotification evaluator runs the registered detection rules, and the NIS2 evaluator a custom MFA enforcer (D6)</strong></summary>

The decision of the module is the detector's: `IBreachDetector.DetectAsync` runs every `IBreachDetectionRule` registered in the container (`DefaultBreachDetector.cs` 63-114). The four built-in rules are pure; a custom rule (`options.AddDetectionRule<TRule>()`) is application code that may keep counters or write. The NIS2 evaluator has the same question for a custom `IMFAEnforcer`: `RequireMFAAsync` is application code that can act, for example by sending a second-factor challenge to the user (`IMFAEnforcer.cs` lines 25-59); the package default does nothing. The answer is one reading for both: option A calls the registered collaborator as the behavior does; option B calls neither a custom rule nor a custom enforcer and reports `Indeterminate` (`breach.dry_run.custom_rule_not_run`, `nis2.dry_run.mfa_enforcer_not_run`, the latter for any registered enforcer other than the package default).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Call `IBreachDetector.DetectAsync` exactly as the behavior does, with the same `SecurityEvent`; the finding is the detector's answer; the documentation of the evaluator states that custom rules run** | Behavior and evaluator go through the same member, including a custom detector; the contract test holds with any rules | A rule with effects runs during a dry-run, and a custom MFA enforcer may send a challenge; the evaluator cannot see them; the XML docs and the READMEs say so |
| **B) Call the detector only when every registered rule is a built-in one: compare the names of `IBreachDetector.GetRegisteredRulesAsync` with the four built-in rule names and, when another name is registered, do not call the detector and report `Indeterminate` (`breach.dry_run.custom_rule_not_run`)** | No application code runs; implementable with the existing members | The evaluator diverges from the behavior for every application with a custom rule (they get `Indeterminate` for every request of a monitored type); the four names are a second list to keep equal to the rules |
| **C) Report the static facts only (the event type and the names of the registered rules) without evaluating** | Nothing runs | Answers none of the questions the report exists for |

### Chosen Option: **A - Call the detector** (recommended, pending the maintainer)

### Rationale

- This choice differs from D4, where obligation handlers are not run. The difference rests on the maintainer's reading of two contracts: `IObligationHandler.HandleAsync` is documented to fulfil an obligation (it acts), while `IBreachDetectionRule.EvaluateAsync` is documented to evaluate a `SecurityEvent` and give no side-effect-free guarantee (`IBreachDetectionRule.cs`); A reads a rule as an evaluation, B reads it as application code that may act. That reading is what the maintainer decides here.
- A wins on equality of decisions with any registered detector and on size; a rule is an evaluation of a `SecurityEvent` by contract, the same contract the behavior relies on. B wins for a deployment whose custom rules are known to have effects; C wins for a purely documentary inventory. Under B the evaluator and the PublicAPI do not change but the catalogue gains one code and the contract test an exception; under C it loses the detector dependency.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. What the BreachNotification evaluator reports for "no breach" while #5280 is open (D7)</strong></summary>

`DefaultBreachDetector.DetectAsync` logs a failed rule and returns the breaches of the other rules (`DefaultBreachDetector.cs` 79-114); #5280 (open) asks that a failure become visible to the caller, and its own fix is a Dilemma there (a `Left`, or a result that also names the failed rules). Until then an empty result may mean "no rule found a breach" or "a rule failed".

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Indeterminate` (`breach.dry_run.rule_failures_not_observable`) for an empty result until #5280 merges; PR-1b may merge before #5280; a one-line follow-up in the #5280 pull request (or right after it) turns the empty result into `WouldAllow` and adds the failed-rule finding** | Fail closed now; the evaluator ships on the schedule of its #3091 child; no dependency on the answer to #5280 | Until #5280 merges every `[BreachMonitored]` request with no breach counts as a denial in the #3112 report, which makes the BreachNotification finding useless as a gate in that window; one extra change to the evaluator after #5280 |
| **B) #5280 is a prerequisite of PR-1b: the evaluator is written against the fixed detector and reports a failed rule exactly as the fixed behavior denies it (D2), and `WouldAllow` only for an answer that now excludes a failure** | One finding set, exact from the first release; no temporary code | PR-1b waits for #5280 and for the maintainer's answer to the Dilemma of that issue; the shape of the detector result is not known yet, so the evaluator task list is stated for both shapes (a `Left`, or a result naming the failed rules) |

Reporting `WouldAllow` for an empty result with a constant detail naming the gap is not an option: an answer that cannot be told from a failure would be reported as an allow (S2), and a reader of the outcome alone sees a pass. Running the registered rules from the evaluator, to see a failure directly, is not an option: a rule added at run time with `RegisterDetectionRule` is held by the detector only (`IBreachDetector.GetRegisteredRulesAsync` returns names, `DefaultBreachDetector.cs` 116-133), so the evaluator could miss a rule and be more permissive than the behavior.

### Chosen Option: **B - #5280 is a prerequisite of PR-1b** (recommended, pending the maintainer)

### Rationale

- B wins because the other compliant answer (A) makes the BreachNotification finding useless for as long as #5280 is open and then needs an extra change; A wins when the maintainer wants PR-1b before #5280 and accepts that every non-breach request shows `Indeterminate` in that window. PR-1a (the extraction) does not depend on #5280 and proceeds with #3091.
- What changes here: under A the catalogue keeps `breach.dry_run.rule_failures_not_observable` and PR-1b has no #5280 prerequisite; under B that code does not exist and PR-1b adds #5280 to its prerequisites.

**Class:** Dilemma

</details>

<details>
<summary><strong>8. Which identity and tenant the ABAC evaluator evaluates under (D8)</strong></summary>

The same Dilemma as D2 of the #5260 plan (`dry-run-evaluators-crossborder-processoragreements-dpia-implementation-plan-5260.md`), with the same options and recommendation. `EvaluateAsync` receives an `IRequestContext`, but an `IAttributeProvider` (or a custom `IMFAEnforcer`) may read the ambient user through `IRequestContextAccessor` or `IHttpContextAccessor`, as the ABAC README sample does: it then reads the claims of that user, not those of `context`. In production the two are the same object (the dispatcher seeds the accessor, `IRequestContextAccessor.cs` lines 16-21); in a dry-run they can differ. The only supported way to set the ambient context is `IRequestContextScopeFactory`; the accessor setter is host infrastructure and refuses an identity or origin change.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The evaluator takes `IRequestContextAccessor`, compares `context.Identity.UserId` and `context.TenantId` with the ambient ones (the tenants normalized so `null` and `""` are the same; the user ids compared ordinally) after the authenticated-caller check and before any attribute is read, and returns `Indeterminate` `abac.dry_run.ambient_context_mismatch` when they differ or when there is no ambient context at all while `context` is authenticated (an ambient context that carries no tenant is the same as `null`); it never sets the ambient context** | No change to the #3112 contract; no identity or tenant is minted here; fail closed (it never ends as `WouldAllow` without an ambient match); a host or helper that already runs inside the right ambient context needs nothing | A caller that builds a standalone context (the #3112 helper uses `TestRequestContext.For`) must also establish the ambient one through `IRequestContextScopeFactory`, or every ABAC answer for an authenticated caller is `Indeterminate`, including for applications whose provider does not read the ambient user; that is a #3112 amendment for the helper and the CLI |
| **B) #3112's `ComplianceDryRunService` establishes the ambient context for the duration of each evaluator** | One place; every module that reads the ambient identity or tenant works | Changes #3112's contract and security design; `IRequestContextScopeFactory` only runs as a declared service, a principal, an inbound request or a restored identity, and refuses a user identity already in the chain, so it cannot adopt an arbitrary `IRequestContext` |
| **C) The evaluator ignores `context` and evaluates under the ambient identity and tenant** | Simplest; equals the real behavior | The report says it evaluated for a caller that nobody named; with no ambient context every answer is the unauthenticated denial |

### Chosen Option: **A - Compare and fail closed on a mismatch** (recommended, pending the maintainer)

### Rationale

- A wins now because it adds no minting path and is fail closed; B wins if several modules need the ambient context, which makes it a #3112 amendment decided once for every batch; C wins only for a single-user host, where it equals A. The comparison does not use the claim values of the user in any finding: the detail is the constant `ambient=mismatch` or `ambient=absent`.
- What changes here: under A the evaluator takes `IRequestContextAccessor` (registered by `AddEncinaABAC`, which calls `AddEncinaRequestIdentity`, `ServiceCollectionExtensions.cs` line 132) as a sixth constructor argument and has one more finding code (PR-3b1); under B the dependency and the code disappear and PR-3b1 shrinks by about 60 lines; under C only the code disappears and the evaluator reads the identity from the accessor instead of `context`.

**Class:** Dilemma

</details>

### Register of settled and trivial choices

| Id | Choice | Class | Settled by | Verified |
|----|--------|-------|------------|----------|
| S1 | Package placement: the requirement class and the evaluator live in each module's own package and namespace; no new project and no csproj edit (the three packages already grant `InternalsVisibleTo` to `Encina.UnitTests`, `Encina.GuardTests` and `Encina.ContractTests`, read in the three `.csproj` files) | Settled | Issue #5272 "Proposed Solution" (evaluator in the module's package, registered in its `ServiceCollectionExtensions`) | **Verified:** adversarial-reviewer 2026-12-17 |
| S2 | Fail closed: a check that cannot be answered is `Indeterminate`, never `WouldAllow`, and an evaluator is never more permissive than its behavior; `WouldDeny` only where the behavior denies for every possible value; an evaluator that throws is turned into `Indeterminate` by the service of #3112 | Settled | `AGENTS.md` section 3 ("Compliance and security gates fail closed") | |
| S3 | A finding carries the outcome, a code, a category and a constant detail (counts, an attribute or type name, a supplier identifier declared in the attribute, the id of a required policy named in a `[RequirePolicy]` attribute or the index of a condition: configuration, never request data and never the expression text); never `EncinaError.Message`, a subject id, a user id, a tenant id or a claim value | Settled | `AGENTS.md` section 3 (`EncinaError.Message` never reaches logs, tags or storage); ADR-054 settled point 2 as cited by row C4 of #3112 | **Verified:** adversarial-reviewer 2026-12-17 |
| S4 | Evaluators write nothing to the module's stores: never `IBreachNotificationService.RecordBreachAsync`, `IOperationAuditStore.RecordAsync`, `IABACDecisionRecorder.RecordAsync`, `IAccessElevationGate.TryElevateAsync`, `IObligationHandler.HandleAsync`, `IEncina.Send` or the handler; the contract tests build the evaluator through a DI provider in which the real recorder, gate, notification service, audit store, obligation handlers, policy store and cache provider are registered as hand-written fakes that throw on every member outside the read list (an evaluator is not constructed with the writers, so a bare substitute that is never injected would prove nothing) | Settled | Issue #5272 "Proposed Solution" ("the evaluator writes nothing to the module's stores"); `AGENTS.md` section 9 (tests execute real code) | **Verified:** adversarial-reviewer 2026-12-17 |
| T11 | Evaluators do not increment the module counters or start an activity (`NIS2Diagnostics`, `ABACDiagnostics`): the meters then count only real requests | Trivial | Cross-cutting rows 2 and 3 of the matrix below (the result is returned data; no new meter or span); `AGENTS.md` section 6 | **Verified:** adversarial-reviewer 2026-12-17 |
| S5 | The evaluators mirror the Block-only behavior; each module's pull requests merge after its Warn-removal children (#3091; #3094; #3106 then #3107) because both change the same behavior file | Settled | Issue #5272 "Alternatives Considered" 3 and the child list of #3089 | **Verified:** adversarial-reviewer 2026-12-17 |
| S6 | Evaluators are registered scoped with `TryAddEnumerable(ServiceDescriptor.Scoped<IComplianceDryRunEvaluator, X>())` and a DI test builds the provider with `ValidateOnBuild` and `ValidateScopes`; scoped is required for ABAC (`IAttributeProvider` and `ObligationExecutor` are scoped, `ServiceCollectionExtensions.cs` lines 178 and 181) and is used for all three for one rule | Settled | `AGENTS.md` section 3 ("Registration completeness"); `ServiceCollectionExtensions.cs` of ABAC lines 172-187; `ComplianceDryRunService` is scoped in the #3112 plan phase 1 | **Verified:** adversarial-reviewer 2026-12-17 |
| S7 | The ABAC evaluator never calls `IAccessElevationGate.TryElevateAsync`: a grant creates an elevation (an id recorded as `DeniedElevated`), a write | Settled | Issue #5272 "Proposed Solution" (the evaluator writes nothing to the module's stores); `ABACPipelineBehavior.cs` lines 418-438 | **Verified:** adversarial-reviewer 2026-12-17 |
| T10 | The label of an overridable ABAC denial: `WouldDeny` with the denial's own code and the constant detail `elevation=not_consulted`. It is exact with the gate that `AddEncinaABAC` registers (`NoAccessElevationGate` keeps every denial, `ServiceCollectionExtensions.cs` line 146); with a non-default gate the behavior may proceed where the evaluator denies, which is stricter and never more permissive, and the contract test names that case (T9) | Trivial | S2 (never more permissive than the behavior); T9 | |
| T1 | Control ids `breach-notification`, `nis2-compliance` and `abac`: the suffix of the module health check names without the `encina-` prefix (`BreachNotificationHealthCheck.cs` line 43, `NIS2ComplianceHealthCheck.cs` line 39, `ABACHealthCheck.cs` line 54), as `consent` for Consent in #3112 | Trivial | The three existing health check `DefaultName` constants; the issue's own snippet `Control => "breach-notification"` | **Verified:** adversarial-reviewer 2026-12-17 |
| T2 | Finding codes: the module's existing error code constant when the behavior returns that error (`BreachNotificationErrors.BreachDetectedCode`, `NIS2Errors.SupplyChainBlockedCode`, `ABACErrors.AccessDeniedCode` and siblings); new codes only for findings with no behavior error, spelled `<prefix>.dry_run.<name>` with the module's own prefix (`breach.`, `nis2.`, `abac.`); the `Category` of a finding is the `ErrorCategory` of the matching error (read with `GetCategory`) and `Internal` for a `*.dry_run.*` code, as C6 of #5234 | Trivial | `BreachNotificationErrors.cs` lines 29-77, `NIS2Errors.cs` lines 28-79, `ABACErrors.cs` lines 26-148 | **Verified:** adversarial-reviewer 2026-12-17 |
| T3 | The evaluator calls generic collaborators with the runtime request type, never `<object>`: a delegate per request type built once with `MakeGenericMethod` and cached in a `ConcurrentDictionary<Type, ...>`; the shared requirement code takes the generic call as a delegate argument so the behavior passes its own `TRequest` closure | Trivial | Same convention as C4 and C14 of the merged plan #5234 (`GDPRCompliancePipelineBehavior.cs` caches in a `ConcurrentDictionary<Type, ...>`); `SecurityEventFactory.cs` line 31 already caches per type | **Verified:** adversarial-reviewer 2026-12-17 |
| T4 | The requirement classes are `internal static` and hold the `Type`-keyed scan cache and the decision helpers; the behaviors keep their constructors and public surface, so no `new <Behavior><` site changes (grep on `origin/main`: BreachDetection 13, NIS2 8, ABAC 20 sites, all in tests) | Trivial | Reference evaluator `ConsentRequirement` of #3112 phase D3; `git grep "new <Behavior><" origin/main -- src tests` | **Verified:** adversarial-reviewer 2026-12-17 |
| T5 | One extraction pull request (no behavior change, no public API) and one evaluator pull request per module (the ABAC evaluator in two, split by outcome: PR-3b1 the access decision, PR-3b2 obligations and the decision record), plus one documentation pull request; tests, manifest entry, PublicAPI lines, changelog fragment and the four justification files land in the pull request that adds the code. This departs from the issue, whose "Alternatives Considered" 2 says one pull request per module (three): extraction plus evaluator of one module is about 1,550 lines for BreachNotification and about 1,600 for NIS2 counted as insertions plus deletions, over the limit | Settled | `AGENTS.md` section 11 (at most 15 files and 1,500 lines per pull request, insertions plus deletions) and section 9 (tests land with the code); the issue itself ("must be decomposed per module before any worker is briefed") | **Verified:** adversarial-reviewer 2026-12-17 |
| T6 | A collaborator that throws becomes an `Indeterminate` finding with code `<module>.dry_run.collaborator_threw` and the exception type name as the detail, returned in `Right`; the behaviors deny with their own code for the same exception (`breach.detection_failed`, `nis2.check_failed`, `abac.evaluation_failed`) and both outcomes count as a denial. Cancellation follows each behavior: the NIS2 evaluator rethrows every `OperationCanceledException` (`NIS2CompliancePipelineBehavior.cs` line 139); the ABAC evaluator rethrows only when the caller's token is cancelled (`when (cancellationToken.IsCancellationRequested)`, `ABACPipelineBehavior.cs` 260-263) and any other `OperationCanceledException` (a provider timeout) is `abac.dry_run.collaborator_threw`, as the behavior returns `abac.evaluation_failed`; `DefaultBreachDetector` swallows every exception including a cancellation (#5280), so the BreachNotification evaluator cannot see one from a rule and rethrows only a cancellation raised by the detector call or the factory when the token is cancelled; the ABAC unit and contract tests add the provider-timeout case | Trivial | Merged plans #5234 (C5) and #5235; #3112 plan Summary "Fail closed"; `AGENTS.md` section 3 (cancellation is not an error) | **Verified:** adversarial-reviewer 2026-12-17 |
| T7 | The ABAC evaluator passes a null logger to the shared `ABACRequirementEvaluator` (`NullLogger.Instance`): the evaluator code adds no log line and no EventId (the shared requirement code logs nothing through it; collaborators it calls, such as `DefaultBreachDetector` and `XACMLPolicyDecisionPoint`, keep their own existing log lines, which are not suppressed) | Trivial | `AGENTS.md` section 7 (a range is claimed only for `[LoggerMessage]` code); #3112 row C8 (no logging) | |
| T8 | BreachNotification: a detected breach is reported `WouldDeny` with `breach.detected` and the constant detail `after_handler=true`; the breach record is never written, the number of breaches is the detail count. Why this is a `WouldDeny` and not an `Indeterminate` as in D2 of the #5235 plan (a check answerable only after the handler): there the decision depends on a value of the response (an entity id, a transformation result) that a dry-run never has; here the decision depends on the request and the context alone (the security event is built from them before detection), so the behavior's answer is fully computable and it is a denial in Block. When the handler itself throws, the behavior returns no denial at all (the exception propagates before detection, line 133); the dry-run never calls the handler, so it reports the denial the behavior returns when the handler completes | Trivial | `BreachDetectionPipelineBehavior.cs` lines 133-201 (the handler runs, the record is written, then Block returns `breach.detected`); S2 | **Verified:** adversarial-reviewer 2026-12-17 |
| T9 | The relation the contract tests prove between behavior and evaluator for the same inputs: identical on every denial (same code), on an unauthenticated caller and on `NotApplicable`; on a Permit the evaluator is never more permissive (`WouldAllow` only when the behavior proceeds and no `Indeterminate` finding applies). Where the evaluator is stricter, the test names the case: an elevating gate (T10), an ABAC Permit with handled obligations or with the decision record under `FailClosed` (D4, D5), an empty detector result while a failed rule is invisible (D7, option A), an NIS2 MFA check with the package's default enforcer (`nis2.dry_run.mfa_not_verified`, #2389: the behavior allows, the evaluator is `Indeterminate`), an NIS2 accepted supplier (`nis2.dry_run.supplier_threshold_not_enforced`, #5281: the behavior allows, the evaluator is `Indeterminate`), and an ABAC request whose ambient context is absent or differs from `context` (D8) | Settled | S2 (an evaluator is never more permissive than its behavior) and issue #5272 "Proposed Solution" ("a contract test proves that the behavior and the evaluator decide equally for the same inputs"), which this narrows to a one-way relation on a Permit because a literal equality cannot hold where the behavior performs a write or runs a handler that the evaluator must not; the deviation from the acceptance text is flagged to the maintainer in Next Steps | |

**Reading R1 of what is answerable (not a register row; it is the reading that D4 option B and D5 option C adopt, pending the maintainer).** A check is answerable when a point-in-time read of the real state answers it as the behavior would on that state (a policy, an MFA status, a supplier verdict, a handler or store registration, a detector result, a pure mapping of a record); a later transient failure of a collaborator is a runtime fault of the real request and does not make today's answer unanswerable. A check is unanswerable when the only way to answer it is to perform a write or to run a handler or rule whose effects the evaluator must not cause, or when the state cannot be read through any member (the failed rule of #5280). The stricter reading (every unperformed write is unanswerable) is equally compliant with S2 and is what D4 option A and D5 option A apply; the maintainer chooses between the readings by answering D4 and D5, and R1 is applied the same way to every collaborator until then. S2 itself is only the fail-closed rule above.

---

## Implementation Phases

### Delivery order and size

The pr-size gate counts insertions plus deletions and excludes nothing, and an extraction deletes lines from the behavior (about 120 in BreachNotification, 140 in NIS2 and 300 in ABAC). Each module is therefore two pull requests: an extraction (no behavior change, no public API, so the existing behavior tests stay green and are the proof) and the evaluator. Eight pull requests, each building and passing alone. PR-1a merges after #3091 and PR-1b after PR-1a, the contract of #3112 and (D7 option B) #5280; PR-2a and PR-2b after #3094 (and after #1603, which edits the same NIS2 behavior file, or the later one rebases); PR-3a and PR-3b1 after #3106 and #3107 (same behavior files); the module chains are independent of each other and each "b" follows its "a". The "b" pull requests also need the contract of #3112 (its phase D1, merged). PR-4 follows #3112 D5 (the guide it extends). The ABAC evaluator is the one that does not fit a single pull request: evaluator, unit, guard and contract tests, registration and the four justification files come to about 1,970 lines. It is split by outcome, each part with its own unit, guard and contract tests and no target at 0 for a reason of scheduling: PR-3b1 carries the access-decision findings (`no_abac_attribute`, `unauthenticated`, `policy_not_found`, `access_denied`, `condition_not_met`, `indeterminate`, `policy_permit`, `collaborator_threw`) and, for a Permit, the interim finding `abac.dry_run.permit_checks_not_evaluated` (`Indeterminate`), so that after PR-3b1 alone a Permit that has obligations or needs the decision record is never `WouldAllow` overall (the same rule S2 applies to the whole plan); PR-3b2 replaces that interim finding by the obligation and decision-record findings (and, under the recommended answers to D4 and D5, adds the `PrecheckAsync` and `CanRecordAsync` members) and raises the targets, never lowering one. The line estimates were recounted after reading the files (insertions plus deletions per file, see Estimated File Count) and are not measured: the largest are PR-2b and PR-3b1 at about 1,190 lines each, with a margin of about 300.

| PR | Phase | Content | Files |
|----|-------|---------|-------|
| PR-1a | 1 | BreachNotification requirement extraction | 5 |
| PR-1b | 1 | BreachNotification evaluator | 13 |
| PR-2a | 2 | NIS2 requirement extraction | 4 |
| PR-2b | 2 | NIS2 evaluator | 13 |
| PR-3a | 3 | ABAC requirement extraction | 4 |
| PR-3b1 | 3 | ABAC evaluator, access-decision findings | 13 |
| PR-3b2 | 3 | ABAC evaluator, obligation and decision-record findings | 11 |
| PR-4 | 4 | Documentation | 4 |

### Finding catalogue (every code of the three evaluators)

Outcomes are `DryRunOutcome` of #3112. "Behavior" is the file position the finding mirrors. A code without the `dry_run` segment already exists as a constant. Every rule that decides an outcome is here, in the phase tasks and in the phase prompts.

**BreachNotification, control `breach-notification`** (reads `IBreachDetector`; never `IBreachNotificationService`, `IBreachNotifier` or the handler)

| Code | Outcome | When | Behavior |
|------|---------|------|----------|
| `breach.dry_run.no_breach_monitored_attribute` | NotApplicable | the request type has no `[BreachMonitored]` | 127-130 |
| `breach.detection_failed` (or the `Left`'s own code) | WouldDeny | `DetectAsync` returned `Left` (D2) | 161-164, 225-237 |
| `breach.detected` | WouldDeny | at least one rule reported a breach; detail `breaches=<n>`, `after_handler=true` (T8) | 171-201 |
| `breach.dry_run.rule_failures_not_observable` | Indeterminate | no rule reported a breach and the detector cannot report a failed rule (the shape of `DefaultBreachDetector` today, #5280); this is the only no-breach finding under D7 option A, and it does not exist under option B | 171-174 |
| `breach.dry_run.no_breach_detected` | WouldAllow | no rule reported a breach and the detector reports failed rules (after #5280); under D7 option B this is the only no-breach finding | 171-174 |
| the code the fixed behavior returns for a failed rule (after #5280; its shape is the open Dilemma of that issue) | WouldDeny | the fixed detector returned a `Left`, or a result naming the failed rules (D2: the evaluator mirrors the fixed behavior) | `HandleDetectionFailure` 225-241 |
| `breach.dry_run.custom_rule_not_run` | Indeterminate | D6 option B only: a registered rule name other than the four built-in ones, so the detector is not called | not in the behavior |
| `breach.dry_run.collaborator_threw` | Indeterminate | the detector or the event factory threw (T6); the behavior would return `breach.detection_failed` for a detector exception and let a factory exception escape | 243-256, 136 |

The breach record (`RecordBreachesAsync`, 208-223) is never written and has no finding: its returned `Either` is ignored by the behavior (#2390), and an exception it throws is caught at line 145 and becomes `breach.detection_failed`, which is already a denial, so the evaluator's `WouldDeny` for a detected breach is unaffected.

**NIS2, control `nis2-compliance`** (reads `IMFAEnforcer` and `ISupplyChainSecurityValidator`; never `IOperationAuditStore`, `NIS2Diagnostics` or the handler)

| Code | Outcome | When | Behavior |
|------|---------|------|----------|
| `nis2.dry_run.no_nis2_attribute` | NotApplicable | none of `[RequireMFA]`, `[NIS2SupplyChainCheck]`, `[NIS2Critical]` | 115-119 |
| `nis2.dry_run.attribute_resolution_failed` | Indeterminate | `NIS2AttributeInfo.FromType` threw (duplicated supplier id); detail is the exception type name | `NIS2AttributeInfo.cs` 52-55 |
| `nis2.mfa_required` | WouldDeny | `RequireMFAAsync` returned `Left` (the behavior returns this code, not the enforcer's, D2) | 226-243 |
| `nis2.dry_run.mfa_not_verified` | Indeterminate | `[RequireMFA]` present and the registered enforcer is the package's `DefaultMFAEnforcer` (`GetType() == typeof(DefaultMFAEnforcer)`), whose `RequireMFAAsync` always returns `Right` (`DefaultMFAEnforcer.cs` 33-37, #2389): the check verifies nothing, so it is not reported as satisfied. Removed by the pull request that follows the fix of #2389 (or never added if #2389 merges before PR-2b); a named contract-test exception (T9: the behavior allows) | 229-231 |
| `nis2.dry_run.mfa_enforcer_not_run` | Indeterminate | D6 option B only: `[RequireMFA]` present and a registered enforcer other than the package default, which is not called because it may act (for example by sending a challenge) | 226 |
| `nis2.dry_run.mfa_satisfied` | WouldAllow | `[RequireMFA]` present, the enforcer is not the package default and `RequireMFAAsync` returned `Right` | 229-231 |
| the validator's own code (`nis2.supplier_not_found` and siblings) | WouldDeny | `ValidateSupplierForOperationAsync` returned `Left` (D2); first failing supplier only | 281-285 |
| `nis2.supply_chain_blocked` | WouldDeny | the validator returned `false`; detail the supplier id of the attribute | 293-295 |
| `nis2.dry_run.supplier_threshold_not_enforced` | Indeterminate | the validator returned `true` for a supplier of a `[NIS2SupplyChainCheck]`: the attribute always carries a `MinimumRiskLevel` (default `Medium`) that the behavior never reads (`NIS2AttributeInfo.cs` 52-64, #5281) and the default validator accepts any supplier below `Critical`, so a `High` supplier passes a `Medium` threshold; one finding per accepted supplier. Removed by the pull request that follows the fix of #5281 (or never added if #5281 merges before PR-2b); a named contract-test exception (T9: the behavior allows) | 288-291 |
| `nis2.dry_run.supplier_accepted` | WouldAllow | the validator returned `true` for a supplier and the threshold is enforced (after #5281); one finding per supplier checked | 288-291 |
| `nis2.dry_run.critical_operation_noted` | WouldAllow | `[NIS2Critical]` present: the behavior only logs and tags | 325-336 |
| `nis2.dry_run.collaborator_threw` | Indeterminate | a collaborator threw (T6); the behavior returns `nis2.check_failed` | 139-146, 355-371 |

The checks stop at the first denying one, in the behavior's order (MFA, suppliers in attribute order, Critical): the evaluator makes the same calls in the same order, so it calls no collaborator in a state the pipeline never reaches. The audit entry, the counters and the activity are never produced.

**Security.ABAC, control `abac`** (reads `IAttributeProvider`, `IPolicyDecisionPoint`, `EELCompiler`, the registered `IObligationHandler` list through `CanHandle` and `IOptions<ABACOptions>`; never `IABACDecisionRecorder`, `IAccessElevationGate`, `HandleAsync` or `ABACDiagnostics`)

| Code | Outcome | When | Behavior |
|------|---------|------|----------|
| `abac.dry_run.no_abac_attribute` | NotApplicable | neither `[RequirePolicy]` nor `[RequireCondition]` | 179-182 |
| `encina.authorization.unauthenticated` | WouldDeny | `context.Identity` is not authenticated: nothing else is evaluated | 237-241, 486-503 |
| `abac.dry_run.ambient_context_mismatch` | Indeterminate | D8 option A: the context is authenticated and the ambient identity or tenant of `IRequestContextAccessor` differs from `context` (tenants normalized, `null` equals `""`), or there is no ambient context at all; detail `ambient=mismatch` or `ambient=absent`; checked after the authenticated-caller check and before any attribute is read; not in the behavior | not in the behavior |
| `encina.authorization.abac_policy_not_found` | WouldDeny | a required policy is missing or its name is blank | `ABACRequirementEvaluator.cs` 144-147, 386-405 |
| `encina.authorization.abac_access_denied` | WouldDeny | a required policy denied (or is not applicable); detail the deciding policy id and, for an overridable denial, `elevation=not_consulted` (T10) | 356-384 |
| `encina.authorization.abac_condition_not_met` | WouldDeny | the first failing `[RequireCondition]`; detail its index, never the expression | `ABACRequirementEvaluator.cs` 388-390 |
| `abac.indeterminate` | WouldDeny | a PDP `Left`, a condition that does not compile or throws: the behavior denies in every mode | 446-461 |
| `abac.dry_run.policy_permit` | WouldAllow | every requirement permits for the attributes the provider returned here; detail `obligations=<n>`, `advice=<n>`, `subject_attributes=<n>`, `resource_attributes=<n>`, `environment_attributes=<n>` (an absent HTTP attribute can make a deny rule `NotApplicable`, so this is a prediction for the attributes present) (PR-3b1) | 312-352 |
| `abac.dry_run.permit_checks_not_evaluated` | Indeterminate | interim finding of PR-3b1 only, for every Permit: the obligation and decision-record steps are not evaluated yet; PR-3b2 removes it | 312-352, 645-690 |
| `encina.authorization.abac_obligation_failed` | WouldDeny | Permit and an obligation that no registered handler `CanHandle`, or whose `CanHandle` throws (a throw is caught around that call alone, as `ObligationExecutor.cs` 226-249 does), or (D4 option B) the first handler whose `CanHandle` is true has a `PrecheckAsync` that answers "would not" (PR-3b2) | 320-341, `ObligationExecutor.cs` 98-112 |
| `abac.dry_run.obligation_handler_not_executed` | Indeterminate | Permit with obligations that all have a handler and no handler precheck that answers (`HandleAsync` is never run, D4 option A or an unadopted precheck) (PR-3b2) | 320-341 |
| `abac.dry_run.decision_audit_write_not_exercised` | Indeterminate | a Permit that survived the obligation check (no unhandled obligation: otherwise the behavior has already denied it, 336-340), whose outcome is selected by `ABACDecisionAuditOutcomes`, `FailureMode` is `FailClosed` and the recorder has no probe that answers (D5 option A or a recorder without `CanRecordAsync`) (PR-3b2) | 336-340, 692-693, 745-757 |
| `abac.decision_audit_failed` | WouldDeny | D5 option C: the record cannot be built (`ABACDecisionRecordFactory.Create` throws) or mapped (`ABACDecisionAuditEntryMapper.ToOperationAuditEntry` throws), or the probe says the store is not usable, under `FailClosed`, for a Permit that survived the obligation check (the behavior denies it with this code when the record cannot be built or the write fails, `ABACErrors.DecisionAuditFailedCode`, `ABACPipelineBehavior.cs` 710-719). If the factory or the mapping cannot be run without effects (confirmed at briefing), the probe reports "not checkable" and the Indeterminate finding above applies (PR-3b2) | 745-757, `AuditStoreABACDecisionRecorder.cs` 100-107 |
| `abac.dry_run.collaborator_threw` | Indeterminate | the attribute provider or the PDP threw (T6): the behavior returns `abac.evaluation_failed` (264-267, 468-478). A throw from `CanHandle` is not this finding: the executor catches it and the obligation fails, so it is `abac_obligation_failed`; a throw from an expression is caught by `ABACRequirementEvaluator.cs` 273-277 and is the `abac.indeterminate` row | 264-267, 468-478 |

On a Deny the obligations and advice cannot change the outcome (396-405), so there is no obligation finding; on every decision the advice is only counted. The permit finding and the `Indeterminate` Permit findings are separate so that the access decision stays visible.

### Phase 1: BreachNotification Evaluator (pull requests PR-1a and PR-1b)

<details>
<summary><strong>Tasks</strong></summary>

Split: PR-1a carries tasks 1 and 3 (without the registration), its unit tests and the manifest entry; PR-1b carries the rest. The same split applies to Phases 2 and 3.

1. **Create** `src/Encina.Compliance.BreachNotification/BreachDetectionRequirement.cs` (`internal static`): `Resolve(Type requestType)` returning the cached `[BreachMonitored]` info (the body of `ResolveAttributeInfo`, lines 266-278, with a `ConcurrentDictionary<Type, ...>`), and the pure mapping of a `DetectAsync` result to a small decision record (`Detected(breaches)`, `NoBreach`, `DetectionFailed(error)`), the part of `DetectAndEnforceAsync` (151-178) that does not log or record. **Modify** `src/Encina.Compliance.BreachNotification/Detection/SecurityEventFactory.cs`: add a `Type`-keyed overload `Create(object request, Type requestType, SecurityEventType eventType, string source, IRequestContext context, TimeProvider timeProvider)` that the generic method calls, so the entity type default is the request type's name, not `Object` (T3).
2. **Create** `src/Encina.Compliance.BreachNotification/BreachNotificationDryRunEvaluator.cs` (`public sealed`, `IComplianceDryRunEvaluator`, `Control` = `"breach-notification"`, constructor `(IBreachDetector detector, TimeProvider timeProvider)` with `ArgumentNullException.ThrowIfNull`, public `const string` codes): resolves the attribute by the request's runtime type, builds the event with the `Type`-keyed factory under the context's `UserId`, calls `DetectAsync`, maps the result with the requirement class and returns the findings of the catalogue. It catches an exception from the factory or detector into `breach.dry_run.collaborator_threw` and lets `OperationCanceledException` propagate. Methods stay at or under cyclomatic complexity 6 (CRAP gate). The XML docs of the evaluator carry the notice "Not an authorization decision; never gate a request on it or return it to end users; the host authorizes callers." and a remarks note that custom detection rules run and may act (D6); the README section of PR-4 repeats both.
3. **Modify** `BreachDetectionPipelineBehavior.cs` (the `CachedAttributeInfo` field and `DetectAndEnforceAsync` delegate to `BreachDetectionRequirement`; the handler call, the recording and the logging stay; no behavior change, the existing unit, guard and contract tests pass unchanged), `ServiceCollectionExtensions.cs` (`services.TryAddEnumerable(ServiceDescriptor.Scoped<IComplianceDryRunEvaluator, BreachNotificationDryRunEvaluator>())` next to the behavior registration, PR-1b), `PublicAPI.Unshipped.txt` and `.github/coverage-manifest/Encina.Compliance.BreachNotification.json` (per-file targets of the table in Research), the last two and the changelog fragment `changelog.d/5272-breach-notification-dry-run-evaluator.added.md` through `mechanical-fixer`.
4. Tests: new `tests/Encina.UnitTests/Compliance/BreachNotification/BreachDetectionRequirementTests.cs` (PR-1a); new `tests/Encina.UnitTests/Compliance/BreachNotification/BreachNotificationDryRunEvaluatorTests.cs` (every code of the catalogue; each of the four built-in rules by event type; a custom rule; a detector `Left`; a throwing detector; a request without the attribute; a request whose property getter throws), added cases in `tests/Encina.UnitTests/Compliance/BreachNotification/ServiceCollectionExtensionsTests.cs` (provider built with `ValidateOnBuild` and `ValidateScopes`, the evaluator is resolved next to the service of #3112), new `tests/Encina.GuardTests/Compliance/BreachNotification/BreachNotificationDryRunEvaluatorGuardTests.cs` (null detector, null time provider, null request, null context), new `tests/Encina.ContractTests/Compliance/BreachNotification/BreachNotificationDryRunContractTests.cs` (the real behavior and the evaluator agree for every case; `RecordBreachAsync`, the notifier and the handler receive no call from the evaluator).
5. Justification files `tests/Encina.IntegrationTests/Compliance/BreachNotification/DryRunEvaluator.md`, `tests/Encina.LoadTests/Compliance/BreachNotification/DryRunEvaluator.md`, `tests/Encina.BenchmarkTests/Compliance/BreachNotification/DryRunEvaluator.md` and `tests/Encina.PropertyTests/Compliance/BreachNotification/DryRunEvaluator.md` (the evaluator reads a detector and types, is operator-invoked, its decisions are table-driven; not a database feature).
6. Merge order: PR-1a after #3091; PR-1b after PR-1a, the contract of #3112 and, under the recommended answer to D7, #5280 (the fixed detector; if the maintainer answers D7 with option A, PR-1b does not wait for #5280 and reports `breach.dry_run.rule_failures_not_observable` until it merges). The tasks for the detector result are written for both shapes of the fix of #5280 (a `Left`, or a result naming the failed rules): the evaluator maps whichever shape exists to the failed-rule `WouldDeny` finding of the catalogue. Do not fix the defects listed in the Summary here.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT:
Encina (.NET 10, C# 14, pre-1.0). Issue #5272, plan docs/plans/dry-run-evaluators-breachnotification-nis2-abac-implementation-plan-5272.md, phase 1.
Prerequisites merged: the contract of #3112 (IComplianceDryRunEvaluator, DryRunFinding, DryRunOutcome) and #3091 (BreachNotification is Block only). Deliver PR-1a (extraction, no behavior change) then PR-1b (evaluator).

TASK:
1. Extract BreachDetectionRequirement from BreachDetectionPipelineBehavior and a Type-keyed overload of SecurityEventFactory.Create; add BreachNotificationDryRunEvaluator with the findings of the catalogue; register it as scoped with TryAddEnumerable.
2. PublicAPI, coverage manifest and the changelog fragment through mechanical-fixer. Unit, DI, guard and contract tests; four justification .md files (integration, load, benchmark, property). XML docs on every new public member, with a remarks note that custom detection rules run.

KEY RULES:
- The behavior's observable behavior must not change; existing tests stay green; behavior and evaluator call the same requirement members.
- The evaluator never calls IBreachNotificationService.RecordBreachAsync, IBreachNotifier or the handler; a finding never carries EncinaError.Message, a user id, an entity id or an IP address.
- A detected breach is WouldDeny breach.detected with detail breaches=<n> and after_handler=true; a detector Left is WouldDeny with its own code (D2, pending the maintainer); an exception from the factory or detector is Indeterminate breach.dry_run.collaborator_threw; cancellation propagates.
- An empty detector result is never WouldAllow while the detector cannot report a failed rule (#5280): under D7 option B the evaluator waits for the fixed detector and maps its failed-rule answer to WouldDeny; under option A it reports Indeterminate breach.dry_run.rule_failures_not_observable until #5280 merges. Never run the registered rules from the evaluator.
- Generic collaborators are called with the runtime request type, never <object>.
- Guard tests for every public constructor and method argument; CRAP of changed methods at or below 10.
- Implement every code of the BreachNotification finding catalogue of the plan, including the NotApplicable and WouldAllow rows (breach.dry_run.no_breach_monitored_attribute, breach.dry_run.no_breach_detected); the contract tests prove the relation of T9, not literal equality.
- The XML docs of the evaluator carry: "Not an authorization decision; never gate a request on it or return it to end users; the host authorizes callers." and a remarks note that custom detection rules run and may act (D6).

REFERENCE FILES:
- src/Encina.Compliance.BreachNotification/BreachDetectionPipelineBehavior.cs, Detection/SecurityEventFactory.cs, Detection/DefaultBreachDetector.cs, BreachNotificationErrors.cs, ServiceCollectionExtensions.cs
- docs/plans/compliance-dry-run-implementation-plan-3112.md (phase 3, the pattern), docs/plans/dry-run-evaluators-retention-anonymization-residency-implementation-plan-5235.md
```

</details>

---

### Phase 2: NIS2 Evaluator (pull requests PR-2a and PR-2b)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.Compliance.NIS2/NIS2Requirement.cs` (`internal static`): `Resolve(Type requestType)` with a `Type`-keyed `ConcurrentDictionary` over `NIS2AttributeInfo.FromType`, and the pure decisions of `RunMfaCheckAsync` and `CheckSupplierAsync` (212-296) that do not log, count or audit: the mapping of an MFA result to `nis2.mfa_required`, of a supplier result to the validator's own error, `nis2.supply_chain_blocked` or pass.
2. **Create** `src/Encina.Compliance.NIS2/NIS2DryRunEvaluator.cs` (`public sealed`, `Control` = `"nis2-compliance"`, constructor `(IMFAEnforcer mfaEnforcer, ISupplyChainSecurityValidator supplyChainValidator)`, public `const string` codes): the checks in the behavior's order, stopping at the first denial, `RequireMFAAsync` called with the runtime request type through a cached delegate (T3), an `ArgumentException` from the attribute scan caught into `nis2.dry_run.attribute_resolution_failed`. When the registered enforcer is the package's `DefaultMFAEnforcer` (`mfaEnforcer.GetType() == typeof(DefaultMFAEnforcer)`, an internal sealed class of the same assembly; a decorator is not recognised) the MFA finding is `nis2.dry_run.mfa_not_verified` (`Indeterminate`) and the enforcer is not called, because its answer is always `Right` (#2389); an accepted supplier is `nis2.dry_run.supplier_threshold_not_enforced` (`Indeterminate`, #5281). Both codes are removed by the pull request that follows the fix of their issue, with their contract-test exceptions (T9). The XML docs carry: "Not an authorization decision; never gate a request on it or return it to end users; the host authorizes callers." and a remarks note that a custom MFA enforcer is called and may act, for example by sending a challenge (D6).
3. **Modify** `NIS2CompliancePipelineBehavior.cs` (delegates the scan and the decisions; keeps the handler call, diagnostics, logging and the audit entry; no behavior change), `ServiceCollectionExtensions.cs` (`TryAddEnumerable(ServiceDescriptor.Scoped<IComplianceDryRunEvaluator, NIS2DryRunEvaluator>())`), `PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.NIS2.json` and the changelog fragment `changelog.d/5272-nis2-dry-run-evaluator.added.md`, the last three through `mechanical-fixer`.
4. Tests: new `tests/Encina.UnitTests/Compliance/NIS2/NIS2RequirementTests.cs` (PR-2a); new `tests/Encina.UnitTests/Compliance/NIS2/NIS2DryRunEvaluatorTests.cs` (every code; MFA `Left` and `Right` with a custom enforcer, the package default enforcer (`mfa_not_verified`, enforcer not called), an accepted supplier (`supplier_threshold_not_enforced`); one and several suppliers, the first failing one stops the chain; a validator `Left`; `false`; a throwing collaborator; a duplicated supplier id; Critical only; no attribute), added cases in `tests/Encina.UnitTests/Compliance/NIS2/ServiceCollectionExtensionsTests.cs`, new `tests/Encina.GuardTests/Compliance/NIS2/NIS2DryRunEvaluatorGuardTests.cs` (null constructor arguments, request, context), new `tests/Encina.ContractTests/Compliance/NIS2/NIS2DryRunContractTests.cs` (behavior and evaluator in the relation of T9 for every case, with the two named exceptions `mfa_not_verified` and `supplier_threshold_not_enforced` where the behavior allows and the evaluator is `Indeterminate`; the audit store, the counters and the handler are never touched by the evaluator).
5. Justification files `tests/Encina.IntegrationTests/Compliance/NIS2/DryRunEvaluator.md`, `tests/Encina.LoadTests/Compliance/NIS2/DryRunEvaluator.md`, `tests/Encina.BenchmarkTests/Compliance/NIS2/DryRunEvaluator.md` and `tests/Encina.PropertyTests/Compliance/NIS2/DryRunEvaluator.md`.
6. Merge order: PR-2a after #3094 and #1603 (or the later one rebases); PR-2b after PR-2a and the contract of #3112. #2389 (the MFA default) and #5281 (the supplier threshold) are not blocking: until they are fixed the two `Indeterminate` codes above stand, and if one merges before PR-2b, PR-2b does not add that code.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT:
Issue #5272, plan docs/plans/dry-run-evaluators-breachnotification-nis2-abac-implementation-plan-5272.md, phase 2.
Prerequisites merged: the contract of #3112 and #3094 (NIS2 is Block only, EnforceMFA removed). Phase 1 is the pattern. Deliver PR-2a then PR-2b.

TASK:
1. Extract NIS2Requirement from NIS2CompliancePipelineBehavior; add NIS2DryRunEvaluator with the findings of the catalogue; register it as scoped with TryAddEnumerable.
2. PublicAPI, manifest and changelog fragment through mechanical-fixer; unit, DI, guard and contract tests; four justification .md files.

KEY RULES:
- The evaluator calls only IMFAEnforcer.RequireMFAAsync and ISupplyChainSecurityValidator.ValidateSupplierForOperationAsync, in the behavior's order, stopping at the first denial; it never writes the audit entry, increments a counter or starts an activity.
- An MFA Left is WouldDeny nis2.mfa_required (the behavior's own code); a supplier-validator Left is WouldDeny with the Left's code; false is nis2.supply_chain_blocked (D2, pending the maintainer); a thrown exception is Indeterminate nis2.dry_run.collaborator_threw.
- A duplicated supplier id must not escape: report nis2.dry_run.attribute_resolution_failed (Indeterminate).
- No finding carries EncinaError.Message, a user id, a tenant id or a claim value.
- The behavior's observable behavior must not change; guard tests for every public argument; CRAP at or below 10.
- Implement every code of the NIS2 finding catalogue of the plan, including nis2.dry_run.no_nis2_attribute, nis2.dry_run.mfa_satisfied, nis2.dry_run.mfa_not_verified, nis2.dry_run.supplier_accepted, nis2.dry_run.supplier_threshold_not_enforced and nis2.dry_run.critical_operation_noted; the contract tests prove the relation of T9, not literal equality and name the two exceptions (the behavior allows, the evaluator is Indeterminate).
- The default MFA enforcer is never reported as a satisfied check (#2389) and an accepted supplier is never reported as meeting its MinimumRiskLevel (#5281); the XML docs carry: "Not an authorization decision; never gate a request on it or return it to end users; the host authorizes callers."

REFERENCE FILES:
- src/Encina.Compliance.NIS2/NIS2CompliancePipelineBehavior.cs, NIS2AttributeInfo.cs, NIS2Errors.cs, DefaultMFAEnforcer.cs, DefaultSupplyChainSecurityValidator.cs, ServiceCollectionExtensions.cs
```

</details>

---

### Phase 3: Security.ABAC Evaluator (pull requests PR-3a, PR-3b1 and PR-3b2)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.Security.ABAC/ABACRequirement.cs` (`internal static`): the decide sequence of the behavior without any effect: `ResolveCaller(IRequestContext)` (486-487), `CollectAttributesAsync` taking the resource-attribute call as a delegate argument so the behavior passes its `TRequest` closure and the evaluator a cached runtime-type delegate (T3), the call to `ABACRequirementEvaluator.EvaluateAsync` and the classification of the verdict into a small internal decision record (`Unauthenticated`, `Permit(obligations, advice)`, `Deny(error, overridable)`, `Indeterminate(reason)`); the obligation execution, the elevation gate, the record write and every log and counter stay in the behavior, which acts on the record (the decide step of `DecideAsync` 222-287 and `ProcessDecisionAsync` 291-308 minus the effect calls). The attribute scan by `Type` reuses the public generic `ABACAttributeInfo.Resolve<TRequest>()` (`ABACAttributeInfo.cs` line 54) through a `MakeGenericMethod` delegate cached per type (T3), so no `Type` overload is added and no PublicAPI line changes in PR-3a.
2. **PR-3b1 creates** `src/Encina.Security.ABAC/ABACDryRunEvaluator.cs` (`public sealed`, `Control` = `"abac"`, constructor `(IPolicyDecisionPoint pdp, IAttributeProvider attributeProvider, IEnumerable<IObligationHandler> obligationHandlers, EELCompiler eelCompiler, IOptions<ABACOptions> options, IRequestContextAccessor requestContextAccessor)`, public `const string` codes) with the access-decision findings of the catalogue: it builds its own `ABACRequirementEvaluator` with a null logger (T7), runs the shared decide sequence, an unauthenticated caller denies first, then (D8 option A) the ambient identity and tenant of the accessor are compared with `context` (tenants normalized, `null` equals `""`, user ids ordinal; no ambient context at all or a difference is `abac.dry_run.ambient_context_mismatch`, `Indeterminate`, and nothing else is evaluated), the elevation gate is never consulted (S7, T10), and for a Permit it returns `abac.dry_run.policy_permit` together with the interim `abac.dry_run.permit_checks_not_evaluated` (`Indeterminate`). A throw from the attribute provider or the PDP is `abac.dry_run.collaborator_threw`; cancellation follows `when (cancellationToken.IsCancellationRequested)` as the behavior does (T6), so a provider timeout that is not the caller's cancellation is the finding. The XML docs carry: "Not an authorization decision; never gate a request on it or return it to end users; the host authorizes callers." and remarks that the policies are evaluated for the attributes the provider returns outside a request (HTTP attributes are absent) and that an ambient mismatch is `Indeterminate`.
3. **PR-3b2 modifies** the evaluator: it removes the interim finding and adds the obligation findings (`CanHandle` caught around that call alone, a throw is a failed obligation; D4) and the decision-record finding read from `options.Value.DecisionAudit` (`Outcomes`, `FailureMode`; D5). Under the recommended answers it also adds two members with C# default interface bodies that report "not checkable", `IObligationHandler.PrecheckAsync(Obligation, PolicyEvaluationContext, CancellationToken)` and `IABACDecisionRecorder.CanRecordAsync(ABACDecisionRecord, CancellationToken)`. The evaluator calls `PrecheckAsync` on the first handler whose `CanHandle` is true, as the behavior does (`ObligationExecutor.FindHandler`, 252-262). The evaluator builds the record with `ABACDecisionRecordFactory.Create` from the inputs of the shared decide sequence; the default recorder's probe runs `ABACDecisionAuditEntryMapper.ToOperationAuditEntry(record)` (line 97, a pure mapping) and then resolves the store from a fresh scope exactly as `RecordAsync` does (lines 100-107), and writes nothing; a failure of the factory or the mapping is "cannot record" (`WouldDeny` `abac.decision_audit_failed`), and if either cannot be run without effects (confirmed at briefing) the probe reports "not checkable". PR-3b2 adds their `PublicAPI.Unshipped.txt` lines; under D4 = A and D5 = A none of that is added.
4. **Modify** `ABACPipelineBehavior.cs` (PR-3a: delegates the decide sequence; keeps obligations, gate, record, diagnostics and logging; no behavior change), `ServiceCollectionExtensions.cs` (PR-3b1: `TryAddEnumerable(ServiceDescriptor.Scoped<IComplianceDryRunEvaluator, ABACDryRunEvaluator>())` next to the behavior registration), `PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Security.ABAC.json` and the changelog fragments `changelog.d/5272-abac-dry-run-evaluator.added.md` (PR-3b1) and `changelog.d/5272-abac-dry-run-obligations-and-decision-record.added.md` (PR-3b2), the PublicAPI, manifest and changelog files through `mechanical-fixer`.
5. Tests: new `tests/Encina.UnitTests/Security/ABAC/ABACRequirementTests.cs` (PR-3a); in PR-3b1 new `tests/Encina.UnitTests/Security/ABAC/ABACDryRunEvaluatorTests.cs` (the access-decision codes; anonymous, user and service identity; permit, deny, not applicable, missing policy, condition not met, a condition that does not compile; a throwing attribute provider; a provider timeout that is not the caller's cancellation; the interim Permit finding; an ambient identity or tenant that differs from `context`, no ambient context at all, and a tenant of `null` against `""`, each `Indeterminate`; an absent attribute that leaves a deny rule `NotApplicable`), in PR-3b2 added cases in the same file (obligations with and without handlers on Permit and Deny, a throwing `CanHandle`, advice, a precheck that answers yes, no and `None`, two handlers that can handle the same obligation (only the first is prechecked, as in the behavior), a record that the factory cannot build and one that the mapping rejects (`WouldDeny` `abac.decision_audit_failed`), both audit modes and the `Outcomes` filter, a recorder probe that answers and one that does not) and a new `tests/Encina.UnitTests/Security/ABAC/AuditStoreABACDecisionRecorderProbeTests.cs`; added cases in the existing `tests/Encina.UnitTests/Security/ABAC/ABACRegistrationTests.cs` (it already builds the provider with `ValidateOnBuild` and `ValidateScopes` and shows that the registration needs `IRequestContextAccessor`; the evaluator is resolved next to the service of #3112), new `tests/Encina.GuardTests/Security/ABAC/ABACDryRunEvaluatorGuardTests.cs` (null constructor arguments, request, context; PR-3b2 adds the null arguments of the two new members), and new `tests/Encina.ContractTests/Security/ABAC/ABACDryRunContractTests.cs` in PR-3b1 (the real behavior with the default `NoAccessElevationGate` and the evaluator in the relation of T9 for the access-decision cases; a Permit is never `WouldAllow` overall; `IABACDecisionRecorder.RecordAsync`, `IAccessElevationGate.TryElevateAsync` and `IObligationHandler.HandleAsync` receive no call from the evaluator, built through the DI provider of S4; with an elevating gate the evaluator denies where the behavior proceeds, stated in the test name), extended in PR-3b2 with the obligation and decision-record cases.
6. Justification files `tests/Encina.IntegrationTests/Security/ABAC/DryRunEvaluator.md`, `tests/Encina.LoadTests/Security/ABAC/DryRunEvaluator.md`, `tests/Encina.BenchmarkTests/Security/ABAC/DryRunEvaluator.md` and `tests/Encina.PropertyTests/Security/ABAC/DryRunEvaluator.md`.
7. Merge order: PR-3a after #3106 and #3107, PR-3b1 after PR-3a and the contract of #3112, PR-3b2 after PR-3b1 (and after the maintainer's answers to D4 and D5). The split by outcome is described in Delivery order and size; if PR-3b1 measures above 1,300 lines, its unit tests split further; nothing is added to a pull request already at 13 files.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT:
Issue #5272, plan docs/plans/dry-run-evaluators-breachnotification-nis2-abac-implementation-plan-5272.md, phase 3.
Prerequisites merged: the contract of #3112, #3106 (ABAC cannot be disabled, decision audit always on) and #3107 (Warn removed). Phases 1 and 2 are the pattern. Deliver PR-3a (extraction), PR-3b1 (the evaluator with the access-decision findings and its unit, guard and contract tests) then PR-3b2 (the obligation and decision-record findings with their tests).

TASK:
1. Extract ABACRequirement (the effect-free decide sequence) from ABACPipelineBehavior; add ABACDryRunEvaluator with the findings of the catalogue; register it as scoped with TryAddEnumerable.
2. PublicAPI, manifest and changelog fragment through mechanical-fixer; unit, DI, guard and contract tests; four justification .md files.

KEY RULES:
- Never call IObligationHandler.HandleAsync, IAccessElevationGate.TryElevateAsync, IABACDecisionRecorder.RecordAsync or ABACDiagnostics; only IObligationHandler.CanHandle (and, under D4 option B, PrecheckAsync), IABACDecisionRecorder.CanRecordAsync (under D5 option C: the evaluator builds the record with ABACDecisionRecordFactory.Create, the probe runs ABACDecisionAuditEntryMapper.ToOperationAuditEntry before it resolves the store, and a record that cannot be built or mapped is WouldDeny abac.decision_audit_failed; PrecheckAsync is called on the first handler whose CanHandle is true), the PDP, the attribute provider, the EEL compiler and the options are read.
- An anonymous context is WouldDeny encina.authorization.unauthenticated and nothing else is evaluated. After PR-3b1 alone a Permit carries the Indeterminate finding abac.dry_run.permit_checks_not_evaluated and is never WouldAllow overall. PR-3b2 replaces it: a Permit with an unhandled obligation, or one whose CanHandle throws, is WouldDeny abac_obligation_failed; a Permit with handled obligations that no precheck answers adds the Indeterminate finding abac.dry_run.obligation_handler_not_executed; a Permit whose audit outcome is selected under FailClosed adds abac.dry_run.decision_audit_write_not_exercised unless the recorder probe answers (D4 and D5, pending the maintainer). A denial is never more permissive than the behavior; the elevation gate is not consulted (detail elevation=not_consulted). Cancellation is rethrown only when the caller's token is cancelled.
- Pass a null logger to the shared ABACRequirementEvaluator; findings carry codes, a policy id, a condition index and counts only: never EncinaError.Message, a subject id, an attribute value or an expression.
- The behavior's observable behavior must not change; existing tests stay green; guard tests for every public argument; CRAP at or below 10.
- The evaluator takes IRequestContextAccessor and compares the ambient identity and tenant with context after the authenticated check and before any attribute is read (D8 option A, pending the maintainer): a difference, or no ambient context at all, is Indeterminate abac.dry_run.ambient_context_mismatch with the constant detail ambient=mismatch or ambient=absent, never WouldAllow; the evaluator never sets the ambient context (IRequestContextScopeFactory is the only way) and never puts a user id or claim in a finding. The XML docs carry: "Not an authorization decision; never gate a request on it or return it to end users; the host authorizes callers."
- Implement every code of the ABAC finding catalogue of the plan, including abac.dry_run.ambient_context_mismatch, abac.dry_run.no_abac_attribute, abac.dry_run.policy_permit, encina.authorization.abac_policy_not_found, encina.authorization.abac_access_denied, encina.authorization.abac_condition_not_met and abac.indeterminate; the audit finding applies only to a Permit that survived the obligation check; the contract tests prove the relation of T9, not literal equality. The attribute scan by Type goes through a cached MakeGenericMethod delegate over ABACAttributeInfo.Resolve<TRequest>().

REFERENCE FILES:
- src/Encina.Security.ABAC/ABACPipelineBehavior.cs, Enforcement/ABACRequirementEvaluator.cs, ObligationExecutor.cs, ABACErrors.cs, DecisionAudit/ABACDecisionAuditOptions.cs, ServiceCollectionExtensions.cs, src/Encina/Authorization/IAccessElevationGate.cs
```

</details>

---

### Phase 4: Documentation and Finalization (pull request PR-4)

<details>
<summary><strong>Tasks</strong></summary>

1. Through `docs-writer`: a section "Dry-run evaluator" in `src/Encina.Compliance.BreachNotification/README.md`, `src/Encina.Compliance.NIS2/README.md` and `src/Encina.Security.ABAC/README.md` (control id, what it reads, what it never does, the notice "Not an authorization decision; never gate a request on it or return it to end users; the host authorizes callers."; the caveats: custom detection rules and a custom MFA enforcer are called and may act (D6); with the package's default MFA enforcer the NIS2 MFA finding is `Indeterminate` until #2389 is fixed and an accepted supplier is `Indeterminate` until #5281 is fixed; HTTP attributes are absent outside a request, so ABAC policies are evaluated for the attributes the provider returns and an absent attribute can make a deny rule `NotApplicable`; an ambient identity or tenant that differs from the context, or no ambient context, is `Indeterminate` (D8); ABAC obligations and the decision record end as `Indeterminate` unless the handler precheck and the recorder probe answer; the elevation gate is not consulted; the finding codes by pointer to the guide), and the three finding tables in `docs/features/compliance-dry-run.md` (created by #3112 phase 5). Documentation never types coverage figures by hand.
2. Build with zero warnings; every flag of each pull request reaches its target. `docs/INVENTORY.md` and `ROADMAP.md` are not touched (three classes per package, no new package or module).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT:
Issue #5272 plan docs/plans/dry-run-evaluators-breachnotification-nis2-abac-implementation-plan-5272.md, phase 4. PR-1a to PR-3b2 and #3112 phase 5 merged.

TASK:
1. Ask docs-writer for the README sections and the guide tables of the finding codes.
2. Report the measured per-file coverage of PR-1a to PR-3b2 against the plan's targets.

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
| GDPR Articles 33 and 34 | Notification of a personal data breach within 72 hours | BreachNotification: what the detector decides for a request's security event |
| NIS2 Directive Article 21(2)(d) and (j) | Supply chain security; multi-factor authentication | NIS2: the supplier and MFA checks the behavior makes |
| XACML 3.0 section 7.18 | Obligations are mandatory, advice is best effort | ABAC: why a Permit depends on obligation handlers and a Deny does not |
| GDPR Articles 5(2) and 32 | Accountability; security of processing | ABAC: the decision record that precedes a Permit |
| #3089 and SPEC-002 DEC-006 | A compliance control is never optional | Why the dry-run replaces `Warn` and stays out of the request path |
| #3112 plan (not merged) | Contract, service, register rows C1 to C10 | The contract the evaluators implement; not redefined here |
| ADR-018 | Cross-cutting integration check | The 12-function matrix below |
| ADR-054, ADR-062 | No message in outputs; `ErrorCategory` | Content and category of a finding |
| `AGENTS.md` sections 3 and 9 | Fail closed; tests execute real code | `Indeterminate` semantics; contract tests |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `BreachDetectionPipelineBehavior`, `SecurityEventFactory`, `IBreachDetector` | `src/Encina.Compliance.BreachNotification/` | Source of `BreachDetectionRequirement`; read members of the evaluator |
| `NIS2CompliancePipelineBehavior`, `NIS2AttributeInfo`, `IMFAEnforcer`, `ISupplyChainSecurityValidator` | `src/Encina.Compliance.NIS2/` | Source of `NIS2Requirement`; read members of the evaluator |
| `ABACPipelineBehavior`, `ABACRequirementEvaluator`, `ObligationExecutor`, `IObligationHandler`, `IAttributeProvider`, `IPolicyDecisionPoint` | `src/Encina.Security.ABAC/` | Source of `ABACRequirement`; read members of the evaluator |
| `IAccessElevationGate`, `NoAccessElevationGate` | `src/Encina/Authorization/` | Never called by the evaluator (S7) |
| `BreachNotificationErrors`, `NIS2Errors`, `ABACErrors` | the three packages | Codes of the findings that mirror a behavior error |
| `IRequestContextScopeFactory` | `src/Encina/` | The mechanism to establish an ambient identity or tenant for a dry-run host (never the accessor setter) |
| `ComplianceDryRunService`, `IComplianceDryRunEvaluator`, `ConsentRequirement`, `ConsentDryRunEvaluator` | created by #3112, not on `main` | The pattern and the runner |

New types: `BreachDetectionRequirement`, `BreachNotificationDryRunEvaluator`, `NIS2Requirement`, `NIS2DryRunEvaluator`, `ABACRequirement`, `ABACDryRunEvaluator`
New types: `IComplianceDryRunEvaluator`, `ComplianceDryRunService`, `ConsentDryRunEvaluator` (these three are created by #3112, not by this plan; they are prerequisites)

New files: `src/Encina.Compliance.BreachNotification/BreachDetectionRequirement.cs`, `src/Encina.Compliance.BreachNotification/BreachNotificationDryRunEvaluator.cs`, `src/Encina.Compliance.NIS2/NIS2Requirement.cs`, `src/Encina.Compliance.NIS2/NIS2DryRunEvaluator.cs`, `src/Encina.Security.ABAC/ABACRequirement.cs`, `src/Encina.Security.ABAC/ABACDryRunEvaluator.cs`

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Compliance.BreachNotification`, `Encina.Compliance.NIS2`, `Encina.Security.ABAC` | none | No new `[LoggerMessage]` code: the result is returned data (AGENTS.md section 7 claims a range only for logging code); no block of `docs/engineering/eventid-block-registry.md` is claimed; the ABAC evaluator passes a null logger (T7) |

### Estimated File Count

| PR | Content | New src | Changed src | New tests | Edited tests | Manifest | Other | File count | Lines (est.) |
|----|---------|---------|-------------|-----------|--------------|----------|-------|------------|--------------|
| PR-1a | BreachNotification extraction | 1 | 2 (behavior, `SecurityEventFactory.cs`) | 1 | 0 | 1 | 0 | 5 | ~500 |
| PR-1b | BreachNotification evaluator | 1 | 2 (`ServiceCollectionExtensions.cs`, `PublicAPI.Unshipped.txt`) | 3 | 1 | 1 | 5 (changelog, four justification files) | 13 | ~1,050 |
| PR-2a | NIS2 extraction | 1 | 1 | 1 | 0 | 1 | 0 | 4 | ~450 |
| PR-2b | NIS2 evaluator | 1 | 2 | 3 | 1 | 1 | 5 | 13 | ~1,190 |
| PR-3a | ABAC extraction | 1 | 1 | 1 | 0 | 1 | 0 | 4 | ~1,020 |
| PR-3b1 | ABAC evaluator, access-decision findings | 1 | 2 | 3 | 1 | 1 | 5 | 13 | ~1,190 |
| PR-3b2 | ABAC evaluator, obligation and decision-record findings | 0 | 5 (evaluator, `IObligationHandler.cs`, `IABACDecisionRecorder.cs`, `AuditStoreABACDecisionRecorder.cs`, `PublicAPI.Unshipped.txt`) | 1 | 3 | 1 | 1 | 11 | ~900 |
| PR-4 | Documentation | 0 | 0 | 0 | 0 | 0 | 4 | 4 | ~350 |
| **Total** | | **6** | **15** | **13** | **6** | **7** | **20** | **67** | **~6,650** |

Columns sum: 6 + 15 + 13 + 6 + 7 + 20 = 67 = 5 + 13 + 4 + 13 + 4 + 13 + 11 + 4. Lines count insertions plus deletions and were recounted after reading the files, per file: PR-1a is the requirement (about 120), the behavior (about 50 deleted and 15 added), the factory overload (about 50), the manifest (about 30) and a unit test (about 220); PR-1b is the evaluator (about 200), the registration, PublicAPI and manifest lines (about 60), four test files (about 670), four justification files (about 100) and the fragment; PR-2a is the requirement (about 110), the behavior (about 70 deleted and 25 added), the manifest and a unit test (about 200); PR-2b is the evaluator (about 290, with the default-enforcer check and the threshold finding), registration lines (about 65), four test files (about 780) and the justification files; PR-3a deletes about 280 lines of a 789-line behavior and adds about 70 back, adds the requirement (about 330), the manifest (about 40) and a unit test (about 300); PR-3b1 is the evaluator without obligations and decision record (about 300, with the ambient comparison), registration and PublicAPI lines (about 80), the unit tests (about 360), guard tests (about 100), a contract test (about 200), the justification files (about 100) and the manifest entry; PR-3b2 adds about 190 lines to the evaluator (including the record build for the probe), the two members and their implementation (about 85, under the recommended answers D4 = B and D5 = C; about 0 under A and A), unit cases and a recorder probe test (about 370), guard and contract cases (about 210) and the manifest entry. PR-3b2 edits files instead of creating them except for the probe test, so its new files are one and its edited files three. The largest pull requests are PR-2b, PR-3a and PR-3b1 at 1,000 to 1,150 lines, with a margin of about 350 lines. PR-3b1 edits the existing `tests/Encina.UnitTests/Security/ABAC/ABACRegistrationTests.cs` for its registration cases (so its test files are three new and one edited). Interfaces: `IComplianceDryRunEvaluator` is a prerequisite; no existing implementer or `new` site changes (T4). Estimates are not measured.

### Pull Request Split

| PR | Files | Lines |
|----|-------|-------|
| PR-0 (this plan) | `docs/plans/dry-run-evaluators-breachnotification-nis2-abac-implementation-plan-5272.md` | 737 |
| PR-1a | `src/Encina.Compliance.BreachNotification/BreachDetectionRequirement.cs`, `src/Encina.Compliance.BreachNotification/BreachDetectionPipelineBehavior.cs`, `src/Encina.Compliance.BreachNotification/Detection/SecurityEventFactory.cs`, `.github/coverage-manifest/Encina.Compliance.BreachNotification.json`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachDetectionRequirementTests.cs` | 500 |
| PR-1b | `src/Encina.Compliance.BreachNotification/BreachNotificationDryRunEvaluator.cs`, `src/Encina.Compliance.BreachNotification/ServiceCollectionExtensions.cs`, `src/Encina.Compliance.BreachNotification/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.BreachNotification.json`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachNotificationDryRunEvaluatorTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/ServiceCollectionExtensionsTests.cs`, `tests/Encina.GuardTests/Compliance/BreachNotification/BreachNotificationDryRunEvaluatorGuardTests.cs`, `tests/Encina.ContractTests/Compliance/BreachNotification/BreachNotificationDryRunContractTests.cs`, `tests/Encina.IntegrationTests/Compliance/BreachNotification/DryRunEvaluator.md`, `tests/Encina.LoadTests/Compliance/BreachNotification/DryRunEvaluator.md`, `tests/Encina.BenchmarkTests/Compliance/BreachNotification/DryRunEvaluator.md`, `tests/Encina.PropertyTests/Compliance/BreachNotification/DryRunEvaluator.md`, `changelog.d/5272-breach-notification-dry-run-evaluator.added.md` | 1050 |
| PR-2a | `src/Encina.Compliance.NIS2/NIS2Requirement.cs`, `src/Encina.Compliance.NIS2/NIS2CompliancePipelineBehavior.cs`, `.github/coverage-manifest/Encina.Compliance.NIS2.json`, `tests/Encina.UnitTests/Compliance/NIS2/NIS2RequirementTests.cs` | 450 |
| PR-2b | `src/Encina.Compliance.NIS2/NIS2DryRunEvaluator.cs`, `src/Encina.Compliance.NIS2/ServiceCollectionExtensions.cs`, `src/Encina.Compliance.NIS2/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.NIS2.json`, `tests/Encina.UnitTests/Compliance/NIS2/NIS2DryRunEvaluatorTests.cs`, `tests/Encina.UnitTests/Compliance/NIS2/ServiceCollectionExtensionsTests.cs`, `tests/Encina.GuardTests/Compliance/NIS2/NIS2DryRunEvaluatorGuardTests.cs`, `tests/Encina.ContractTests/Compliance/NIS2/NIS2DryRunContractTests.cs`, `tests/Encina.IntegrationTests/Compliance/NIS2/DryRunEvaluator.md`, `tests/Encina.LoadTests/Compliance/NIS2/DryRunEvaluator.md`, `tests/Encina.BenchmarkTests/Compliance/NIS2/DryRunEvaluator.md`, `tests/Encina.PropertyTests/Compliance/NIS2/DryRunEvaluator.md`, `changelog.d/5272-nis2-dry-run-evaluator.added.md` | 1190 |
| PR-3a | `src/Encina.Security.ABAC/ABACRequirement.cs`, `src/Encina.Security.ABAC/ABACPipelineBehavior.cs`, `.github/coverage-manifest/Encina.Security.ABAC.json`, `tests/Encina.UnitTests/Security/ABAC/ABACRequirementTests.cs` | 1020 |
| PR-3b1 | `src/Encina.Security.ABAC/ABACDryRunEvaluator.cs`, `src/Encina.Security.ABAC/ServiceCollectionExtensions.cs`, `src/Encina.Security.ABAC/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Security.ABAC.json`, `tests/Encina.UnitTests/Security/ABAC/ABACDryRunEvaluatorTests.cs`, `tests/Encina.UnitTests/Security/ABAC/ABACRegistrationTests.cs`, `tests/Encina.GuardTests/Security/ABAC/ABACDryRunEvaluatorGuardTests.cs`, `tests/Encina.ContractTests/Security/ABAC/ABACDryRunContractTests.cs`, `tests/Encina.IntegrationTests/Security/ABAC/DryRunEvaluator.md`, `tests/Encina.LoadTests/Security/ABAC/DryRunEvaluator.md`, `tests/Encina.BenchmarkTests/Security/ABAC/DryRunEvaluator.md`, `tests/Encina.PropertyTests/Security/ABAC/DryRunEvaluator.md`, `changelog.d/5272-abac-dry-run-evaluator.added.md` | 1190 |
| PR-3b2 | `src/Encina.Security.ABAC/ABACDryRunEvaluator.cs`, `src/Encina.Security.ABAC/Abstractions/IObligationHandler.cs`, `src/Encina.Security.ABAC/DecisionAudit/IABACDecisionRecorder.cs`, `src/Encina.Security.ABAC/DecisionAudit/AuditStoreABACDecisionRecorder.cs`, `src/Encina.Security.ABAC/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Security.ABAC.json`, `tests/Encina.UnitTests/Security/ABAC/ABACDryRunEvaluatorTests.cs`, `tests/Encina.UnitTests/Security/ABAC/AuditStoreABACDecisionRecorderProbeTests.cs`, `tests/Encina.GuardTests/Security/ABAC/ABACDryRunEvaluatorGuardTests.cs`, `tests/Encina.ContractTests/Security/ABAC/ABACDryRunContractTests.cs`, `changelog.d/5272-abac-dry-run-obligations-and-decision-record.added.md` | 900 |
| PR-4 | `src/Encina.Compliance.BreachNotification/README.md`, `src/Encina.Compliance.NIS2/README.md`, `src/Encina.Security.ABAC/README.md`, `docs/features/compliance-dry-run.md` | 350 |

### Coverage Targets

Current targets `Encina.Compliance.BreachNotification`: contract 15, guard 20, property 15, unit 70
Current targets `Encina.Compliance.NIS2`: contract 15, guard 20, property 15, unit 70
Current targets `Encina.Security.ABAC`: contract 15, guard 20, integration 65, property 15, unit 70
Current targets `cov:Encina.Compliance.NIS2/NIS2CompliancePipelineBehavior.cs`: contract 46, guard 5, unit 99
Current targets `cov:Encina.Security.ABAC/ABACPipelineBehavior.cs`: contract 85, guard 85, property 70, unit 95
Current targets `cov:Encina.Security.ABAC/DecisionAudit/AuditStoreABACDecisionRecorder.cs`: contract 55, guard 48, integration 50, property 80, unit 95

`IObligationHandler.cs` and `IABACDecisionRecorder.cs` have no per-file targets today (their manifest entries list `defaultTests` as empty: "Interfaces have no implementation to test").

The BreachNotification behavior and the three `ServiceCollectionExtensions.cs` files (BreachNotification and NIS2 with `defaultTests` only; ABAC with unit 75 and guard 60) and the shared `ABACRequirementEvaluator.cs` (unit 95) keep their entries; the new files have none. Each pull request adds entries for the files it creates or touches and never lowers an existing target. Flags are the ones the files' `defaultTests` give (unit, guard, contract); property, integration, load and benchmark are justified in four `.md` files per module (decisions are table-driven; the evaluators read module abstractions, no database or concurrency).

Proposed targets for the three modules (a touched file is raised to the measured baseline when that is higher, measured at briefing with the command of AGENTS.md section 9; the guard values are the share of coverable lines argument validation reaches, set to the measured value, never padded):

| File | Unit | Guard | Contract | Justification |
|------|------|-------|----------|---------------|
| `BreachDetectionRequirement.cs`, `NIS2Requirement.cs`, `ABACRequirement.cs` | 90 (set in the "a" PR) | 0 (set in the "a" PR) | measured at briefing of the "a" PR (floor = measured) | Extracted decision code, internal; the guard flag has no argument-validated public member; the existing contract tests of each behavior (`tests/Encina.ContractTests/.../*PipelineBehavior*`) already execute the extracted code through the behavior in the "a" PR, so a contract target is measured and set there, not deferred |
| `BreachNotificationDryRunEvaluator.cs` | 90 | measured at briefing (floor = measured) | 60 | Every code of the catalogue is unit tested; the guard flag reaches only the constructor and `EvaluateAsync` argument checks, a small share of the file (the existing NIS2 behavior entry is guard 5 for the same reason); the contract test compares it with the behavior |
| `NIS2DryRunEvaluator.cs` | 90 | measured at briefing (floor = measured) | 60 | Every code is unit tested; guard reaches the constructor and `EvaluateAsync` checks only; the contract test compares it with the behavior |
| `ABACDryRunEvaluator.cs` | 90 (PR-3b1: the access-decision codes; PR-3b2 raises it for the rest) | measured at briefing (floor = measured) | 60 (PR-3b1 sets it for the access-decision cases and PR-3b2 keeps or raises it) | Every code is unit tested in the PR that adds it; guard reaches five constructor checks and two `EvaluateAsync` checks, a small share of a longer file; each PR carries its own contract cases, so no target is 0 for a reason of scheduling |
| `BreachDetectionPipelineBehavior.cs`, `NIS2CompliancePipelineBehavior.cs`, `ABACPipelineBehavior.cs` (touched) | existing target kept (NIS2 99, ABAC 95); BreachNotification 80 | existing target kept (NIS2 5, ABAC 85); BreachNotification measured at briefing (it has no per-file entry to start from; floor = measured) | existing target kept (NIS2 46, ABAC 85); BreachNotification 30 | The delegating members are covered by the existing behavior tests and the new contract tests; no quoted target is lowered |
| `Detection/SecurityEventFactory.cs` (touched) | 90 | 30 | 0 | The `Type`-keyed overload is driven by the requirement and evaluator tests; guard keeps the argument checks; no contract flag in its `defaultTests` |
| `Abstractions/IObligationHandler.cs` and `DecisionAudit/IABACDecisionRecorder.cs` (touched in PR-3b2 under D4 = B and D5 = C) | 90 | 0 | 0 | The only executable lines are the new default interface bodies that report "not checkable", reached by the evaluator unit tests with a handler and a recorder that do not override them; a default body has no argument check, so guard is 0; the files have no contract flag today (entry "Interfaces have no implementation to test") and the contract cases of PR-3b2 exercise the members through the evaluator and the default recorder |
| `DecisionAudit/AuditStoreABACDecisionRecorder.cs` (touched in PR-3b2 under D5 = C) | 95 (kept) | 48 (kept, measured again at briefing; floor = measured) | 55 (kept) | The probe and its mapping call are covered by the new `AuditStoreABACDecisionRecorderProbeTests.cs`, the guard cases of the new member and the contract cases; the property 80 and integration 50 values are kept as they are |
| `ServiceCollectionExtensions.cs` (touched) | 70 | 20 | 0 | One registration line proven by the DI test with `ValidateOnBuild` and `ValidateScopes`; guard keeps the existing null check (ABAC keeps its unit 75 and guard 60) |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
You are implementing issue #5272 - the compliance dry-run evaluators of BreachNotification, NIS2 and Security.ABAC - in six
module pull requests (an extraction PR-1a, PR-2a, PR-3a with no behavior change, then the evaluator PR-1b, PR-2b, PR-3b1), the
second ABAC evaluator pull request PR-3b2 (obligations and the decision record) and one documentation pull request (PR-4). PR-1x
merges after #3091 (PR-1b also after #5280 under the recommended answer to D7), PR-2x after #3094 (and #1603), PR-3x after #3106 and
#3107; the evaluator pull requests wait for the contract of #3112 (IComplianceDryRunEvaluator, DryRunFinding, DryRunOutcome).

PROJECT CONTEXT:
- Encina .NET 10 / C# 14, pre-1.0, no [Obsolete], no compatibility layers. Edit with Edit/Write only; PublicAPI, manifests and
  changelog fragments through mechanical-fixer; READMEs and the guide through docs-writer.
- The dry-run never dispatches the request and never becomes a runtime mode; each module reuses its policy code through an
  internal requirement class that the behavior and the evaluator both call.

IMPLEMENTATION OVERVIEW:
1. PR-1a then PR-1b BreachNotification: BreachDetectionRequirement and a Type-keyed SecurityEventFactory overload; BreachNotificationDryRunEvaluator (detector, time provider; scoped); contract test.
2. PR-2a then PR-2b NIS2: NIS2Requirement; NIS2DryRunEvaluator (MFA enforcer, supplier validator; scoped); contract test.
3. PR-3a, PR-3b1 then PR-3b2 ABAC: ABACRequirement (the effect-free decide sequence); ABACDryRunEvaluator (PDP, attribute provider, obligation handlers by CanHandle, EEL compiler, options; scoped), access-decision findings first, then obligations and the decision record; unit, guard and contract tests in each.
4. PR-4: README sections and the finding tables in the guide of #3112.

KEY PATTERNS:
- Fail closed: an unanswerable check is Indeterminate and the evaluator is never more permissive than its behavior; a collaborator Left is WouldDeny with its own code (D2); a thrown exception is Indeterminate <module>.dry_run.collaborator_threw; cancellation propagates.
- Findings carry codes, outcomes, categories and constant details only: never EncinaError.Message, ids or claim values.
- The evaluators call read members only; every contract test asserts zero calls of RecordBreachAsync, the NIS2 audit store, IABACDecisionRecorder.RecordAsync, IAccessElevationGate.TryElevateAsync and IObligationHandler.HandleAsync.
- Generic collaborators are called with the runtime request type; guard tests for every public argument; a DI test with ValidateOnBuild and ValidateScopes; CRAP of changed methods at or below 10; XML docs on every new public member.
- The XML docs of the three evaluators carry: "Not an authorization decision; never gate a request on it or return it to end users; the host authorizes callers." The NIS2 evaluator never reports the default MFA enforcer (#2389) or an accepted supplier (#5281) as satisfied; the ABAC evaluator compares the ambient identity and tenant with the context and is Indeterminate on a mismatch or no ambient context (D8).
- Do not fix the defects listed in the plan Summary in these pull requests.

REFERENCE FILES:
- src/Encina.Compliance.BreachNotification/BreachDetectionPipelineBehavior.cs
- src/Encina.Compliance.NIS2/NIS2CompliancePipelineBehavior.cs
- src/Encina.Security.ABAC/ABACPipelineBehavior.cs
- docs/plans/compliance-dry-run-implementation-plan-3112.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | A dry-run must read current state and adds no cache; the one cache it can read through is the ABAC policy cache of the behavior (Dilemma D3); BreachNotification and NIS2 default collaborators read no cache |
| 2 | OpenTelemetry | ❌ N/A | The result is returned data; the evaluators start no activity and increment no counter, so the module meters (`NIS2Diagnostics`, `ABACDiagnostics`) count only real requests |
| 3 | Structured Logging | ❌ N/A | The report is the output; no `[LoggerMessage]` and no EventId (Research, Event ID Allocation); the ABAC evaluator passes a null logger (T7) |
| 4 | Health Checks | ❌ N/A | An evaluation is not a checkable dependency; the module health checks are unchanged |
| 5 | Validation | ✅ Phases 1 to 3 | Argument checks on the request and context, constructor guards, attribute-resolution failures turned into `Indeterminate`; guard tests |
| 6 | Resilience | ❌ N/A | No new external call: the evaluators make the calls the behaviors already make through their own abstractions (an attribute provider, an MFA enforcer or a rule may call external systems, with the behaviors' own absence of resilience) |
| 7 | Distributed Locks | ❌ N/A | Read-only; no shared state is written |
| 8 | Transactions | ❌ N/A | Read-only; no unit of work is opened |
| 9 | Idempotency | ❌ N/A | Repeating a dry-run changes nothing in a store (a cache entry the ABAC policy cache fills on a miss is the one exception, D3) |
| 10 | Multi-Tenancy | ❌ N/A | The issue marks this row ✅ ("evaluators run in the context tenant and fail closed without one"); this plan departs from it because that rule is enforced once by the service of #3112 (its row C2: a missing tenant with multi-tenancy on is a `Left`) and none of the three behaviors reads a tenant, so these evaluators implement nothing for it and take no tenant. Notes, not deferred parts of this feature: ABAC policies are global (no tenant on policy entities or cache keys; the read path never uses the ambient tenant), tracked by the open issue #798, and the evaluator reads them as the behavior does; the breach record that the BreachNotification pipeline writes without a tenant, user or module is the open issue #5302 |
| 11 | Module Isolation | ❌ N/A | Compliance and security packages, not application modules |
| 12 | Audit Trail | ❌ N/A | The evaluators write no audit entry: the NIS2 audit entry and the ABAC decision record are the writes they skip (D5 for ABAC); the evaluators do read personal data: the ABAC subject attributes returned by the provider, the BreachNotification security event (user id and IP address from the request and the context) and the identity the context passes to a custom MFA enforcer. The audit of that read belongs to #3112 (its Design Choice 4): the CLI run is audited and, when `IReadAuditStore` is enabled and an evaluator reads personal data, the read audit of #3112 applies; the evaluators themselves write no audit entry |

No integration is deferred: the findings in the Summary are bugs of the behaviors and have their own issues (#5280, #5281, #5283, #1603, #3414, #2389, #5302).

---

## Prerequisites & Dependencies

### Required Prerequisites

| Prerequisite | Status | Notes |
|-------------|--------|-------|
| #3112 D1 (contract, service, registration) | Open, plan merged or pending | All three evaluators implement its `IComplianceDryRunEvaluator`; none of its types is on `main` |
| #3091 (BreachNotification), #3094 (NIS2), #3106 then #3107 (ABAC) (Warn removal) | Open | Each module's pull requests merge after their children (same behavior files, S5) |
| #5280 (the detector hides a failed rule) | Open, its own fix is a Dilemma | Prerequisite of PR-1b under the recommended answer to D7 (option B); not a prerequisite of PR-1a |
| #1603 (system clock in the NIS2 behavior) | Open | It edits `NIS2CompliancePipelineBehavior.cs`, the file PR-2a rewrites: merge it before PR-2a or the later pull request rebases |
| Maintainer answer to Design Choice 1 of #3112 (D1 here) | Pending | The three chains are briefed only after it |

### Recommended (Not Blocking)

| Dependency | Issue | Notes |
|-----------|-------|-------|
| #3112 D3 (`ConsentDryRunEvaluator`) | #3112 | The pattern these three follow |
| #3112 D5 (guide) | #3112 | PR-4 extends it |
| NIS2 default MFA enforcer always passes | #2389 | The evaluator reports `nis2.dry_run.mfa_not_verified` (`Indeterminate`) for the package's default enforcer until it is fixed, and the code is removed by the pull request that follows the fix; the NIS2 README section of PR-4 says so |
| `DefaultBreachDetector` reports a failed rule as "no breach" | #5280 | Prerequisite of PR-1b under D7 option B; under option A the evaluator reports `Indeterminate` until it merges (item 9 of the Summary findings) |
| The result of `RecordBreachAsync` is discarded | #2390 | The evaluator never calls it; nothing to mirror |
| ABAC and Security.Audit tenant filtering (policy reads are global) | #798 | The evaluator reads policies as the behavior does; multi-tenancy row 10 |
| NIS2 `MinimumRiskLevel` never enforced, repeated supplier id throws | #5281 | The evaluator reports `nis2.dry_run.attribute_resolution_failed` for the repeated id and `nis2.dry_run.supplier_threshold_not_enforced` (`Indeterminate`) for an accepted supplier until it is fixed; when #5281 is fixed both findings are obsolete and are removed in the pull request that follows it |
| Breach thresholds read by no rule | #5283 | The thresholds were removed (#5283): every submitted event is a signal to evaluate, and filtering belongs to the system that sees all the events and decides which to submit. The built-in rules decide on the event type alone, so the evaluator does too |
| The breach record the pipeline writes carries no tenant, user or module | #5302 | The evaluator never records |
| System clock in the NIS2 behavior and the breach rules | #1603, #3414 | Not touched here |
| Which identity a dry-run runs under | #3112 Design Choice 3 | A Dilemma there; for ABAC it decides whose permissions the report shows |
| #686 | open | A territorial exemption may later make a control not applicable |

---

## Next Steps

1. Link this plan from #5272 and ask the maintainer to answer Design Choices 1 to 8 when work starts (D8 is the same question as D2 of the #5260 plan and is answered once for both); D1 is answered once on #3112 and applies here, D2 once for #5234, #5235, #5260 and #5272.
2. Dilemma D2: the same three options and recommendation as in the sibling plans: answered once for #5234, #5235, #5260 and #5272, so the answer is asked once and recorded in each plan.
3. Dilemma D3: confirm the reading of the issue's caching row ("a dry-run must read current state") before PR-3b1 is briefed; option B is an interface change.
4. Dilemmas D4 and D5: tell the maintainer that the recommended pair (an optional `PrecheckAsync` on `IObligationHandler`, a `CanRecordAsync` probe on `IABACDecisionRecorder`) is what lets an ABAC Permit be reported allowed, that it adds two public members in PR-3b2, and that with the interim answers (A and A) the ABAC control is informational under the default options: no Permit is reported allowed (the table in Summary item 10). A fifth outcome in #3112 would only name the cause and must still count as a denial (no agent decides it).
5. Deviation to flag: the contract tests prove the one-way relation of T9 instead of the literal "decide equally" of the issue, because the evaluator cannot perform a write or run a handler; the maintainer is told this when D4 and D5 are answered.
6. Dilemmas D6 and D7: answered when PR-1b is briefed; the four built-in rules are pure, so D6 concerns only applications with custom rules. D7 is tied to the answer of the Dilemma inside #5280 (a `Left` or a result naming the failed rules); the maintainer answers both together so PR-1b is briefed once.
7. Open one sub-issue per extraction and evaluator pull request of each module (PR-1a to PR-3b2) and one for PR-4, each under the parent #5272 with at most 15 files and 1,500 lines (insertions plus deletions); each "b" is briefed only after the contract of #3112 and its Warn-removal children are merged.
8. The defects listed in the Summary are tracked as #5280, #5281, #5283, #1603, #3414, #2389 and #5302; this plan fixes none of them. When this plan merges, the sibling plans #5234 and #5235 say their D6 was "answered once for #5234 and #5235"; their wording is updated to name #5260 and #5272 so the "asked once" claim is traceable. Unverified assumptions to settle at briefing: that the persistent PAP read path reads no ambient accessor (so the dry-run evaluates ABAC under the context passed in only), how the DI test satisfies the Marten dependency of `AddEncinaBreachNotification` (`DefaultBreachNotificationService` needs an aggregate repository) and the `IOperationAuditStore` of ABAC, and the measured line counts of the eight pull requests.
