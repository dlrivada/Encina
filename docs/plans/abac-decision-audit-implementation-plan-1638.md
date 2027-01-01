# Implementation Plan: Audit of ABAC obligation outcomes and of direct `IPolicyDecisionPoint` callers

> **Issue**: [#1638](https://github.com/dlrivada/Encina/issues/1638)
> **Type**: Feature (labels: `enhancement`, `area-audit`, `area-authorization`, `p1-recommended`)
> **Milestone**: v0.14.0 — Hardening
> **Depends on**: none open. [#751](https://github.com/dlrivada/Encina/issues/751) (decision audit, `docs/plans/abac-decision-audit-implementation-plan-751.md`) and #1633 (operation audit store registration) are merged.
> **Complexity**: Medium (7 phases, 7 pull requests, no new store, no provider code)

**Premise corrections against today's code**: the issue's matrix names `IAuditStore`; the interface is `IOperationAuditStore` (ADR-036). The issue says module isolation depends on a `ModuleId` issue; decision records already carry `ModuleId` in metadata (`ABACDecisionAuditSchema.MetadataModuleId`).

---

## Summary

Today one `ABACDecisionRecord` is written per decision that `ABACPipelineBehavior` enforces. Two things leave no trace: decisions requested by code that calls `IPolicyDecisionPoint` directly (UI permission checks, background jobs), and the individual obligation and advice executions that `ObligationExecutor` performs (only the obligation ids and the final outcome are stored).

This plan adds:

1. a per-obligation outcome capture in `ObligationExecutor`;
2. one operation audit entry per obligation outcome, linked to its decision by `DecisionId`, written by the existing `IABACDecisionRecorder`;
3. a public helper, `IABACDecisionAuditor`, that turns a `PolicyDecision` of a direct caller into a decision record with the same options as the PEP;
4. a reader method for the obligation entries of a decision.

**Scope**: about 700 lines of production code and 1400 lines of tests. **Affected packages**: `Encina.Security.ABAC` (plus one comment in `Encina`'s `EventIdRanges.cs`). **Provider category**: Database (10) by reuse of `IOperationAuditStore` (plus the Marten store); no provider package changes.

---

## Design Choices

<details>
<summary><strong>1. How a direct caller's decision is audited: public helper over the recorder</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Public helper `IABACDecisionAuditor` over `IABACDecisionRecorder`** | Reads `IRequestContext`; same write path and options as the PEP; explicit | Callers must call it |
| **B) Decorator around `IPolicyDecisionPoint`** | Catches every caller | Records `Success` for a Permit the PEP later overrides; the PDP is a singleton and sees no `IRequestContext` |
| **C) Notification published by the PDP** | Extensible | `Publish` with zero handlers returns `Right`: a silent fail-open |

### Chosen Option: **A**

### Rationale

The audit must describe what the caller did with the decision, and only the caller knows it.

Class: Settled
Settled by: #1638 comment of 2026-10-17 ("Settled by elimination"); SPEC-002 DEC-006

</details>

<details>
<summary><strong>2. How obligation outcomes are captured: collector parameter, the <code>Either</code> return stays</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) New overloads of `ExecuteObligationsAsync` / `ExecuteAdviceAsync` that fill an `ABACObligationReport`** | Keeps `Either<EncinaError, Unit>`; outcomes are available when the result is `Left`, which is the case that matters | One more parameter |
| **B) Return a result object that wraps the `Either`** | Explicit | Operations stop returning `Either`, against ADR-001 |
| **C) Read the outcomes from the `abac.obligation.*` metrics or logs** | No API change | Not available to the caller |

### Chosen Option: **A**

### Rationale

ROP stays the contract of the executor. The executor records `NotAttempted` for the obligations after the first failed one, so the report lists every obligation of the decision.

Class: Settled
Settled by: ADR-001; ADR-006

</details>

<details>
<summary><strong>3. Write order and failure semantics: obligation entries first, decision entry last, one health outcome per decision</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Obligation entries first, then the decision entry** | Under `FailClosed` a stored `Granted` decision always has its obligation evidence, and a failed child write leaves no `Granted` row | A failed batch can leave child entries without a decision; under `BestEffort` a `Granted` row can lack them |
| **B) Decision entry first** | Children always have a parent | A child failure denies after a `Granted` row was committed: the trail states something that did not happen |
| **C) One atomic batch** | No partial state | `IOperationAuditStore` has no batch or transaction; a new method on every store |

### Chosen Option: **A**

### Rationale

The record must describe what was enforced (#751, design 1). Orphan child entries are identifiable by their decision id and are harmless. The whole batch runs under one `ABACDecisionAuditOptions.WriteTimeout` budget. Under `FailClosed` a failed batch denies a request that would proceed, with `abac.decision_audit_failed`, and the decision entry is not attempted; under `BestEffort` it is logged and the decision entry is still written. A request that is denied anyway stays denied and its decision entry is still written. `ABACDecisionAuditHealthState` receives **one** outcome per decision, failed if the batch or the decision write failed: reporting each write would let a successful decision write clear the failure of the batch just before it.

Class: Settled
Settled by: AGENTS.md section 3 (compliance gates fail closed, errors never swallowed); #751

</details>

<details>
<summary><strong>4. Where the obligation write lives</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `RecordObligationsAsync(ABACDecisionRecord, IReadOnlyList<ABACObligationOutcome>, CancellationToken)` on `IABACDecisionRecorder`** | A custom recorder (SIEM, evidence service) is forced to receive decisions and outcomes alike | Breaks every implementer, including custom ones that do not care about obligations |
| **B) Separate `IABACObligationRecorder`** | Smaller interfaces; a custom decision recorder needs no change, and an application can send the high-volume obligation entries to a cheaper store | An application that replaces only the decision recorder keeps the default for outcomes and its trail is in two places |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

The #1638 comment settles a helper over `IABACDecisionRecorder` and entries linked by `DecisionId`; it does not settle which interface writes them. A splits no trail by accident. The phases below assume A; B moves the new method to a new interface and removes the test implementer changes of PR 3.

Class: Dilemma

</details>

<details>
<summary><strong>5. Context of a direct decision: caller and tenant from <code>IRequestContext</code>, missing context fails closed</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Read `IRequestContextAccessor.RequestContext` once; no context is a failed audit (`FailureMode` applies)** | Records who probed, not which subject the attribute bags describe; fail closed | A job without a request scope must open one (`IRequestContextScopeFactory`) |
| **B) Take the subject from the `PolicyEvaluationContext` bags** | No ambient dependency | The bags describe the subject being evaluated, which for a "can user X" check is not the caller |
| **C) Write an anonymous record when there is no context** | Never blocks | A record with no correlation and no tenant that looks like an anonymous caller |

### Chosen Option: **A**

### Rationale

The issue's motivation is "who probed which permissions". An anonymous `IRequestContext` (a real, unauthenticated request) is recorded with a `null` user and the outcome of choice 12; an absent context is not the same thing.

Class: Settled
Settled by: AGENTS.md section 3 (when context is missing the gate denies); #751

</details>

<details>
<summary><strong>6. Same options as the PEP: disabled audit is a no-op, <code>Outcomes</code> filters, errors and anonymous callers always recorded</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Reuse `ABACOptions.DecisionAudit` unchanged** | One configuration, one behavior; pay for what you use | A direct caller cannot be audited while the PEP is not |
| **B) Separate options for direct calls** | Independent switches | Two places to forget; contradicts the acceptance criterion |

### Chosen Option: **A**

### Rationale

`Enabled = false` returns a "not recorded" result (choice 13) without reading the clock or resolving a store, as the PEP does. `Outcomes` filters; `abac.indeterminate` and unauthenticated callers are always recorded.

Class: Settled
Settled by: #1638 acceptance criterion "audited with the same fail-closed options"; #751

</details>

<details>
<summary><strong>7. Store and stage: <code>IOperationAuditStore</code>, <code>abac.stage = direct</code>, schema version 3</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Same store; new stage value and a new action `ABACObligation`; schema `encina.abac.decision/3`** | No store, table or script on any of the 10 providers; direct rows are distinguishable from enforced ones | Readers must know the new action |
| **B) New table** | Queryable obligation columns | A new store on all 10 providers |
| **C) Reuse `abac.stage = pep`** | No schema change | A direct probe looks like an enforced decision |

### Chosen Option: **A**

### Rationale

ADR-036 already names the ABAC decision audit as a writer of the operation store, distinguished by `Action` and metadata.

Class: Settled
Settled by: ADR-036; #751

</details>

<details>
<summary><strong>8. Enforced outcome of a direct decision: derived or stated by the caller</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Derived from the effect, the obligation report and the caller** | The call in the issue, `RecordAsync(decision, context, ct)`, compiles through the overload without a report; a caller cannot record `Granted` for a Deny | A caller that treats a Deny as advisory (a screen that only greys a button) is recorded as `Denied` |
| **B) The caller states the `ABACEnforcedOutcome`, with a required argument, within the floor of choice 12** | Records what an unusual caller really did (an administrator console that shows the item despite a Deny: `DeniedNotEnforced`) | The three-argument call of the issue does not compile; every caller must decide; a wrong non-`Granted` value is not detected |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

Under A the trail is derived from facts the helper can check. Reason codes come from `ABACErrors` constants and `EncinaErrorCodes`: Permit `abac.permit`; Deny and NotApplicable `encina.authorization.abac_access_denied` (the stored `Effect` keeps the difference); Indeterminate `abac.indeterminate`; the floor cases use the codes of choice 12.

Class: Dilemma

</details>

<details>
<summary><strong>9. Column mapping of an obligation entry: resource columns or the decision id</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Same columns as the decision (`EntityType` request type, `EntityId` resource); link in metadata `abac.decision_id`, found through the correlation id** | An operator who asks "what happened to patient record X" gets the decision and its side effects in one query | Finding one decision's entries means a correlation-id query plus a filter on metadata |
| **B) `EntityId` holds the decision id** | One indexed filter returns one decision's entries on every store | A resource query returns decisions but not their side effects |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

A request has few decisions, so the correlation filter is small, and `OperationAuditQuery.CorrelationId` exists on every store.

Class: Dilemma

</details>

<details>
<summary><strong>10. Advice outcomes: recorded like obligations or not</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Record advice too (`Kind = Advice`)** | Advice handlers run side effects (a notification, a log to a third party); an auditor sees all of them | More rows; under `FailClosed` a failed advice record can deny a request for a non-mandatory action |
| **B) Obligations only** | Matches the issue wording; fewer rows | An advice handler that discloses data leaves no evidence |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

The issue's concern is side effects that are not individually audited, and advice has them.

Class: Dilemma

</details>

<details>
<summary><strong>11. Are obligation entries on by default when the decision audit is on</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Always, no new option** | One switch gives the complete evidence (the reference application, health data) | Each protected request writes 1 + N entries |
| **B) New `ABACDecisionAuditOptions.RecordObligationOutcomes`, default `false`** | A high-throughput application with many logging obligations keeps one row per request | A deployment that enabled the audit expecting full evidence silently lacks the side effects |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

The decision audit is already opt-in. If B wins, PR 4 also edits `ABACDecisionAuditOptions.cs` and its tests.

Class: Dilemma

</details>

<details>
<summary><strong>12. Floor of a direct decision's outcome: never <code>Granted</code> where the PEP would not grant</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) An anonymous caller is always `Denied` with `encina.authorization.unauthenticated`; `Granted` requires a `Permit` and a `Fulfilled` outcome for every id in `decision.Obligations`, otherwise `Denied` with `encina.authorization.abac_obligation_failed`** | The trail never states a grant the PEP would refuse | A UI probe of a `Permit` that carries obligations, which it does not execute, is recorded as `Denied` |
| **B) Derive from the effect alone** | A probe is recorded as the PDP answered | Records `Granted` for anonymous callers, whom the PEP denies before evaluating, and for unfulfilled mandatory obligations |
| **C) Check the report only when the caller passes one** | Probes stay `Granted` | Omitting the report turns an unfulfilled obligation into a grant |

### Chosen Option: **A**

### Rationale

The PEP denies an unauthenticated caller in every enforcement mode and always records it (`ABACPipelineBehavior.DecideUnauthenticated`), and XACML 3.0 section 7.18 requires every obligation of a permit to be fulfilled. The floor applies whether choice 8 is derived or stated.

Class: Settled
Settled by: AGENTS.md section 3 (compliance gates fail closed); #751

</details>

<details>
<summary><strong>13. What the helper returns when the write fails under <code>BestEffort</code></strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Right` of an `ABACDecisionAuditReceipt` with `Status` (`Written`, `NotRecorded`, `FailedBestEffort`) and a `DecisionId` only when written** | The caller proceeds, as the PEP does under `BestEffort`, and can still tell a failed write from a disabled or filtered one | A new public type; a caller that ignores `Status` does not notice the failure (it is logged and the health state records it) |
| **B) `Left(abac.decision_audit_failed)` in both failure modes** | The failure cannot be ignored | A caller using `BestEffort` must inspect the options or the code to proceed, which moves the failure mode into every call site |

Returning `Right(Some(id))` would claim a write that did not happen, and `Right(None)` would be indistinguishable from disabled or filtered; both report success for a failure and are not options.

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

Under `FailClosed` the result is `Left` in both options.

Class: Dilemma

</details>

---

## Implementation Phases

Seven pull requests, each building alone, each with the tests of the code it adds. Every PR stays within 15 files and 1500 changed lines.

### Phase 1: Obligation outcome capture (PR 1, 7 files)

<details>
<summary>Tasks</summary>

1. New `src/Encina.Security.ABAC/DecisionAudit/ABACObligationOutcome.cs`: `enum ABACObligationKind { Obligation, Advice }`; `enum ABACObligationResult { Fulfilled, NoHandler, Failed, HandlerThrew, NotAttempted }`; `sealed record ABACObligationOutcome(string ObligationId, ABACObligationKind Kind, ABACObligationResult Result, string? ErrorCode, TimeSpan Duration)`; `sealed class ABACObligationReport` with `IReadOnlyList<ABACObligationOutcome> Outcomes` (adds are internal).
2. `ObligationExecutor.cs`: overloads `ExecuteObligationsAsync(IReadOnlyList<Obligation>, PolicyEvaluationContext, ABACObligationReport, CancellationToken)` and `ExecuteAdviceAsync(IReadOnlyList<AdviceExpression>, PolicyEvaluationContext, ABACObligationReport, CancellationToken)`. The existing three-parameter methods call them with a throwaway report. `ErrorCode` is `GetCode()` only, never a message. Split helpers so every method is CRAP <= 10.
3. `PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Security.ABAC.json`, changelog fragment `changelog.d/1638-obligation-outcomes.added.md`.
4. Tests: `tests/Encina.UnitTests/Security/ABAC/ObligationExecutorOutcomeTests.cs` (every `ABACObligationResult`, `NotAttempted` after a failure, cancellation propagates), `tests/Encina.GuardTests/Security/ABAC/ObligationExecutorGuardTests.cs` (null report, obligations, context).

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: src/Encina.Security.ABAC. ObligationExecutor returns Either<EncinaError, Unit> and stops at the first failed obligation; nothing records the individual outcomes.
TASK: Add ABACObligationOutcome/ABACObligationReport and the report-filling overloads of ObligationExecutor.
KEY RULES: C# 14, nullable, XML docs, ROP, no EncinaError.Message anywhere, exceptions through ForLogging(), CRAP <= 10, PublicAPI and manifest lines via mechanical-fixer.
REFERENCE FILES: ObligationExecutor.cs; tests/Encina.UnitTests/Security/ABAC/ObligationExecutorTests.cs.
```

</details>

---

### Phase 2: Entry shape: stage, schema version and obligation mapping (PR 2, 15 files)

<details>
<summary>Tasks</summary>

1. `ABACDecisionRecord.cs`: new `enum ABACDecisionStage { Pep, Direct }` in the same file and property `Stage` (`Pep` default); `ABACDecisionAuditRecord.cs`: the same property on the read-back.
2. `ABACDecisionAuditSchema.cs`: `StageDirect = "direct"`, `SchemaVersion = "encina.abac.decision/3"`, action `ABACObligation` and the keys `abac.decision_id`, `abac.obligation_id`, `abac.obligation_kind`, `abac.obligation_result`.
3. `ABACDecisionAuditEntryMapper.cs`: write and read `abac.stage`; public `ToObligationAuditEntry(ABACDecisionRecord, ABACObligationOutcome, Guid)`: `Outcome` `Success` for `Fulfilled` else `Error`, `ErrorMessage` the code only, columns per design choice 9, the existing column-limit rule.
4. `PublicAPI.Unshipped.txt`, manifest, changelog fragment.
5. Tests: `ABACDecisionAuditEntryMapperTests.cs`, the schema version assertions in `ABACDecisionAuditModelTests.cs` and `ABACPipelineDecisionAuditTests.cs`, `ABACDecisionAuditStoreGuardTests.cs` (new mapper method), `ABACDecisionAuditEntryMapperProperties.cs` (over-limit obligation values), `ABACDecisionAuditRoundTripProperties.cs` (stage), `AuditStoreABACDecisionRecorderContractTests.cs` (mapping contract), `ABACDecisionAuditRoundTripTestsBase.cs` (a mapped obligation entry stored and read on every real store).

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Phase 1 is merged. Decision audit entries always say abac.stage=pep and there is no obligation entry shape.
TASK: Add the Stage member, schema version 3 and ToObligationAuditEntry.
KEY RULES: codes only; the column-limit rule; the mapper's integration target holds because the round-trip base stores the new entry.
REFERENCE FILES: DecisionAudit/ABACDecisionAuditEntryMapper.cs; ABACDecisionAuditSchema.cs; tests/Encina.IntegrationTests/Security/ABAC/DecisionAudit/ABACDecisionAuditRoundTripTestsBase.cs.
```

</details>

---

### Phase 3: Recorder method (PR 3, 15 files)

<details>
<summary>Tasks</summary>

1. `IABACDecisionRecorder.cs`: add `ValueTask<Either<EncinaError, Unit>> RecordObligationsAsync(ABACDecisionRecord decision, IReadOnlyList<ABACObligationOutcome> outcomes, CancellationToken cancellationToken = default)`.
2. `AuditStoreABACDecisionRecorder.cs`: one isolated scope, `TransactionScope` suppressed, one `TimeBoundedCall` for the whole batch; the same ambiguous-failure check by entry id as `RecordAsync`.
3. Every test implementer of the interface gets the member, so the PR builds: `ABACDecisionAuditContractTests.cs` (`CapturingRecorder`), `ABACDecisionAuditProperties.cs` (`Recorder`), `ABACDecisionAuditObservabilityTests.cs`, `ABACDecisionAuditServiceGraphTests.cs` (`FailingRecorder`), `ABACPipelineDecisionAuditTests.cs` (`RecordingRecorder`).
4. Tests of the new method: `AuditStoreABACDecisionRecorderTests.cs` (batch, timeout, re-check, store `Left`, no store), `AuditStoreABACDecisionRecorderContractTests.cs`, `ABACDecisionAuditStoreGuardTests.cs` (null arguments and a written batch), `ABACDecisionAuditEntryMapperProperties.cs` (a store error message never leaves the batch path), `ABACDecisionAuditRoundTripTestsBase.cs` (batch through the recorder on every real store).
5. `PublicAPI.Unshipped.txt`, manifest, changelog fragment.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: Phases 1-2 merged. IABACDecisionRecorder writes only the decision entry.
TASK: Add RecordObligationsAsync to the interface and the default recorder, update every test implementer, and test the batch path on every flag.
KEY RULES: one WriteTimeout budget per batch; the client token is never linked to the write (#751, A3); codes only; NSubstitute recorders that reach the PEP must configure the new member (an unconfigured Either is Bottom).
REFERENCE FILES: DecisionAudit/AuditStoreABACDecisionRecorder.cs; tests/Encina.UnitTests/Security/ABAC/DecisionAudit/AuditStoreABACDecisionRecorderTests.cs.
```

</details>

---

### Phase 4: The PEP writes the obligation entries (PR 4, 9 files)

<details>
<summary>Tasks</summary>

1. `ABACPipelineBehavior.cs`: `Handle` creates one `ABACObligationReport` when the audit is enabled and passes it to the decide step (`DecidePermitAsync`, `RunDenyObligationsAndAdviceAsync`) and to the record step; the batch is written before the decision (design choice 3), only for outcomes the `Outcomes` filter selected, and the health state receives one combined outcome.
2. `ABACLogMessages.cs`: 9042 (Warning, obligation records not written: code or exception type), 9043 (Debug, obligation records written: count). `src/Encina/Diagnostics/EventIdRanges.cs`: remove 9042-9043 from the free list in the `SecurityABAC` comment.
3. Changelog fragment.
4. Tests: `ABACPipelineDecisionAuditTests.cs`, `ABACDecisionAuditContractTests.cs` (write order), `ABACDecisionAuditGuardTests.cs`, `ABACDecisionAuditProperties.cs`, `ABACDecisionAuditHealthEndToEndTests.cs` (a failed batch followed by a successful decision write leaves the check not healthy).

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: Phases 1-3 merged. ABACPipelineBehavior runs obligations before the decision write and records nothing about them.
TASK: Wire the report and the batch write into the PEP with FailClosed denying a request that would proceed and BestEffort logging.
KEY RULES: write order and single health outcome of design choice 3; EventIds 9042-9043 packed; CRAP <= 10.
REFERENCE FILES: ABACPipelineBehavior.cs (RecordAsync, OnWriteFailed); Diagnostics/ABACLogMessages.cs.
```

</details>

---

### Phase 5: Public helper for direct callers (PR 5, 15 files)

<details>
<summary>Tasks</summary>

1. New `DecisionAudit/ABACDecisionWriter.cs` (internal): the build-write-health-metrics sequence of the PEP (`BuildAndWriteAsync`, `WriteAsync`, the single health outcome, `ABACDiagnostics.RecordDecisionAudit`), obligation batch first; `ABACPipelineBehavior.cs` uses it (it shrinks).
2. New `DecisionAudit/IABACDecisionAuditor.cs`: `RecordAsync(PolicyDecision decision, PolicyEvaluationContext context, CancellationToken cancellationToken = default)` and `RecordAsync(PolicyDecision decision, PolicyEvaluationContext context, ABACObligationReport obligations, CancellationToken cancellationToken)`, returning `Either<EncinaError, ABACDecisionAuditReceipt>` (choice 13; the receipt type lives in this file). Under `FailClosed` a failed write is `Left(abac.decision_audit_failed)` (category `Internal`).
3. New `DecisionAudit/ABACDecisionAuditor.cs` (internal, singleton): reads `IRequestContextAccessor` once; maps per choices 5, 8 and 12; `RequestType = context.RequestType.Name`; resource id from the `ResourceIdAttributeName` bag; attribute names from the bags excluding `subject-id` and `identity-kind`; values only from `RecordedAttributeValues`; `StartedAtUtc = now - decision.EvaluationDuration`; `Stage = Direct`.
4. `ABACDecisionRecordFactory.cs`: `CreateDirect(...)`.
5. `ServiceCollectionExtensions.cs`: `TryAddSingleton<IABACDecisionAuditor, ABACDecisionAuditor>()` next to the recorder; no `IOperationAuditStore` is resolved at construction, so `ValidateOnBuild` and `ValidateScopes` pass without one, and an application's own auditor or recorder registered earlier or later wins.
6. `ABACLogMessages.cs`: 9044 (Debug, direct decision recorded), 9045 (Warning, direct decision audit failed: code); `EventIdRanges.cs`: the comment's free list.
7. `PublicAPI.Unshipped.txt`, manifest, changelog fragment, unit test `ABACDecisionAuditorTests.cs` (anonymous and unfulfilled obligations are never `Granted`; each receipt status), guard test `ABACDecisionAuditorGuardTests.cs`, DI test in `ABACDecisionAuditRegistrationTests.cs`, contract test `ABACDecisionAuditContractTests.cs`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: Phases 1-4 merged. Direct callers of IPolicyDecisionPoint leave no trace.
TASK: Extract ABACDecisionWriter from the PEP and add IABACDecisionAuditor / ABACDecisionAuditor with the same options, fail-closed semantics, health state and metrics.
KEY RULES: no second read of Identity; a missing request context is a failed audit; Enabled=false does nothing; never Granted for an anonymous caller or an unfulfilled obligation; codes only; EventIds 9044-9045; DI test with ValidateOnBuild and ValidateScopes and no IOperationAuditStore.
REFERENCE FILES: ABACPipelineBehavior.cs; DecisionAudit/ABACDecisionRecordFactory.cs; ServiceCollectionExtensions.cs; DecisionAudit/ABACDecisionAuditReader.cs (accessor use).
```

</details>

---

### Phase 6: Reading obligation entries, all stores (PR 6, 13 files)

<details>
<summary>Tasks</summary>

1. New `DecisionAudit/ABACObligationAuditRecord.cs`: the read-back projection (ids, kind, result, code, timestamps), `ToString` prints no user or tenant.
2. `IABACDecisionAuditReader.cs` and `ABACDecisionAuditReader.cs`: `QueryObligationOutcomesAsync(Guid decisionId, string correlationId, CancellationToken)`, query `Action = "ABACObligation"` plus `CorrelationId`, same tenant gate as `QueryAsync`; filter by `abac.decision_id` (or by `EntityId` if choice 9 goes to B); page through `OperationAuditQuery.MaxPageSize`.
3. `ABACDecisionAuditEntryMapper.cs` read-back; `ABACDecisionAuditJsonContext.cs` if the record is serialized.
4. `ABACDecisionAuditRoundTripTestsBase.cs`: write a decision with two outcomes and a direct decision, read both back. The existing classes run it on ADO.NET ×3, Dapper ×3, EF Core ×3 and MongoDB through the shared `[Collection]` fixtures (`ADO-SqlServer`, `Dapper-MySQL`, `EFCore-PostgreSQL`, ...), plus Marten.
5. `PublicAPI.Unshipped.txt`, manifest, changelog fragment, unit test `ABACDecisionAuditReaderTests.cs`, guard test `ABACDecisionAuditStoreGuardTests.cs`, contract test `AuditStoreABACDecisionRecorderContractTests.cs`, property test `ABACDecisionAuditRoundTripProperties.cs` (a mapped obligation entry reads back with its decision id, kind, result and code, for generated outcomes).

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT: Phases 1-5 merged. Obligation entries are written; IABACDecisionAuditReader reads only decisions (Action "ABACDecision").
TASK: Add the obligation read-back and extend the round-trip integration base so all 10 database providers plus Marten prove it.
KEY RULES: tenant gate fails closed exactly as for decisions; no new fixture, no IClassFixture; Marten reads lag behind writes (asynchronous projection), follow the existing base's waiting pattern.
REFERENCE FILES: DecisionAudit/ABACDecisionAuditReader.cs; tests/Encina.IntegrationTests/Security/ABAC/DecisionAudit/*.cs.
```

</details>

---

### Phase 7: Testing targets, documentation and finalization (PR 7, 6 files)

<details>
<summary>Tasks</summary>

1. Via `docs-writer`: `docs/features/abac/reference/decision-audit.md`, `docs/features/abac/audit-decisions.md`, `docs/features/abac/reference/observability.md`, `docs/features/abac/reference/errors.md`, `src/Encina.Security.ABAC/README.md`, and an addendum to `docs/architecture/adr/047-abac-decision-audit.md`.
2. State the limits: obligation side effects already performed stay when a later write fails closed; cancellation records nothing; under `BestEffort` a `Granted` row can lack its obligation entries; the JSON Lines export contains decisions only (open an issue for obligation export).
3. Build `dotnet build Encina.slnx -c Release` with 0 warnings; run `coverage-report.cs`.

**Per-file, per-flag targets** (current manifest values in brackets; each is reached by the tests of its own PR):

| File | Targets after this plan | Justification |
|------|-------------------------|---------------|
| `ObligationExecutor.cs` [no per-file targets; package unit 70, guard 20] | unit 95, guard 70 | PR 1: unit covers every result value; guard tests call both overloads with null and valid arguments |
| `DecisionAudit/ABACObligationOutcome.cs` (new) | unit 100, guard 0 | Records and a list holder with no parameters to validate |
| `DecisionAudit/ABACDecisionRecord.cs` [unit 95, guard 0] | unit 95, guard 0 | PR 2 model tests read the new member |
| `DecisionAudit/ABACDecisionAuditRecord.cs` [unit 95, contract 85, property 85, integration 85] | unit 95, contract 85, property 85, integration 85 | PR 2 mapper, contract, property and round-trip tests read it |
| `DecisionAudit/ABACDecisionAuditEntryMapper.cs` [unit 95, guard 45, contract 80, property 85, integration 90] | unit 95, guard 45, contract 80, property 85, integration 90 | PR 2 has a unit, guard, contract, property and round-trip test of the new method; PR 6 covers the obligation read-back with unit, guard, contract and round-trip tests and the obligation read-back property in `ABACDecisionAuditRoundTripProperties.cs` |
| `DecisionAudit/AuditStoreABACDecisionRecorder.cs` [unit 95, guard 48, contract 55, property 80, integration 50] | unit 95, guard 48, contract 55, property 80, integration 50 | PR 3 tests the batch method in each of the five flags |
| `ABACPipelineBehavior.cs` [unit 95, guard 85, contract 85, property 70] | unit 95, guard 85, contract 85, property 70 | PR 4 tests the new paths in the four flags; PR 5 moves code to the writer |
| `DecisionAudit/ABACDecisionRecordFactory.cs` [unit 95, guard 70] | unit 95, guard 70 | `CreateDirect` is covered by the auditor tests |
| `DecisionAudit/ABACDecisionWriter.cs` (new) | unit 95, guard 60, contract 60 | Reached through the PEP and auditor suites of PR 5 |
| `DecisionAudit/ABACDecisionAuditor.cs` (new) | unit 95, guard 75, contract 60 | Guard tests: null arguments, disabled audit, written and failed paths |
| `ServiceCollectionExtensions.cs` [unit 75, guard 60] | unit 75, guard 60 | One more registration line, executed by the existing guard calls |
| `DecisionAudit/ABACDecisionAuditReader.cs` [unit 95, guard 75, contract 55, integration 75] | unit 95, guard 75, contract 55, integration 75 | PR 6 has the guard, unit, contract and round-trip tests of the new query |
| `DecisionAudit/ABACObligationAuditRecord.cs` (new) | unit 95, integration 85 | Read-back tests read every member |
| `DecisionAudit/ABACDecisionAuditJsonContext.cs` [unit 0] | unit 0 | Source-generated metadata |
| `DecisionAudit/IABACDecisionAuditor.cs` (new; holds the receipt type of choice 13) | unit 100, guard 0 | PR 5 auditor tests build and read the receipt in every status; it checks no parameter, so the guard suite has nothing to exercise. If choice 13 goes to B there is no receipt type and the target is unit 0 |
| `IABACDecisionRecorder.cs`, `IABACDecisionAuditReader.cs`, `ABACDecisionAuditSchema.cs`, `Diagnostics/ABACLogMessages.cs` | unit 0 | No executable lines |
| `Encina/Diagnostics/EventIdRanges.cs` [unit 95] | unit 95 | Comment-only change; the allocation tests read every range |

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT: Phases 1-6 merged.
TASK: Document obligation entries, the direct-call helper, EventIds 9042-9045 and the limits; add the ADR-047 addendum.
KEY RULES: delegate pages to docs-writer; no hand-typed coverage figures; one Diataxis quadrant per page.
REFERENCE FILES: docs/features/abac/reference/decision-audit.md; docs/architecture/adr/047-abac-decision-audit.md.
```

</details>

---

## Research

### Standards and specifications

| Standard | Relevance |
|----------|-----------|
| XACML 3.0 section 7.18 | Obligations are mandatory; advice is best effort |
| SPEC-002 REQ-007, REQ-051 | Audit trail of access decisions; break-the-glass |
| SPEC-002 DEC-006 | Gates fail closed; opt-out explicit |

### Existing Encina infrastructure to leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `IABACDecisionRecorder`, `AuditStoreABACDecisionRecorder` | `src/Encina.Security.ABAC/DecisionAudit/` | Write path, timeout, idempotent re-check |
| `ABACDecisionAuditEntryMapper`, `ABACDecisionAuditSchema` | same | Column limits and metadata |
| `ABACDecisionAuditHealthState`, `ABACHealthCheck` | same, `Health/` | One outcome per decision |
| `IOperationAuditStore`, `OperationAuditQuery` | `src/Encina.Security.Audit/` | Store and query (`Action`, `CorrelationId` exist) |
| `IRequestContextAccessor` | `src/Encina/` | Caller, tenant, correlation for direct calls |
| Round-trip integration base | `tests/Encina.IntegrationTests/Security/ABAC/DecisionAudit/` | Proves all stores |

### Event ID Allocation

| Package | Range | Ids | Notes |
|---------|-------|-----|-------|
| `Encina.Security.ABAC` | `EventIdRanges.SecurityABAC` (9000-9099) | 9042-9045 | Free in `src`; 9041 is claimed by the merged #1986 plan. The range comment lists 9041-9049 as unused. The block moves to 51550-51649 in #4007 SC-3: if that lands first, use the translated ids. Re-check open PRs before coding. |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| New production files | 5 | outcome types, writer, auditor interface and class, obligation read record |
| Modified production files | 13 | executor, PEP, factory, recorder, mapper, schema, records, reader, logs, registration, ranges comment |
| Tests | ~15 | unit, guard, contract, property, integration |
| Docs, PublicAPI, manifest, changelog | ~12 | across the 7 PRs |

---

## Combined AI Agent Prompts

<details>
<summary>Full combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina, .NET 10 / C# 14. Package Encina.Security.ABAC has a write-ahead, fail-closed decision audit over IOperationAuditStore (#751).

IMPLEMENTATION OVERVIEW: (1) obligation outcome capture; (2) entry shape: stage, schema 3, obligation mapping; (3) IABACDecisionRecorder.RecordObligationsAsync; (4) the PEP writes the batch before the decision; (5) IABACDecisionAuditor for direct PDP callers through a shared ABACDecisionWriter; (6) obligation read-back on all database providers; (7) docs. Seven PRs of at most 15 files.

KEY PATTERNS: Either<EncinaError,T> (ADR-001); fail closed, FailureMode as the logged opt-out; never Granted where the PEP would not grant; one health outcome per decision; never an EncinaError.Message or exception message in entries or logs; TimeProvider for time; EventIds 9042-9045; per-file per-flag targets from Phase 7; the Dilemmas (choices 4, 8-11, 13) must be answered by the maintainer before the phases that depend on them.

REFERENCE FILES: src/Encina.Security.ABAC/ABACPipelineBehavior.cs; ObligationExecutor.cs; DecisionAudit/*.cs; ServiceCollectionExtensions.cs; docs/plans/abac-decision-audit-implementation-plan-751.md.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Audit writes and reads are never cached |
| 2 | OpenTelemetry | ✅ | The writer reuses the decision audit span and instruments for both stages |
| 3 | Structured Logging | ✅ | EventIds 9042-9045, codes and exception types only |
| 4 | Health Checks | ✅ | One combined outcome per decision updates `ABACDecisionAuditHealthState` |
| 5 | Validation | ✅ | Argument checks on the new public members |
| 6 | Resilience | ✅ | `WriteTimeout` bounds each write; no retries on the request path |
| 7 | Distributed Locks | ❌ | Append-only writes, no shared state |
| 8 | Transactions | ✅ | Isolated scope with suppressed ambient transaction, as #751 |
| 9 | Idempotency | ✅ | Entry ids fixed before the write; the ambiguous-failure check by id |
| 10 | Multi-Tenancy | ✅ | `TenantId` on every entry; the reader's tenant gate applies to obligation queries |
| 11 | Module Isolation | ✅ | `ModuleId` in metadata, as decision entries |
| 12 | Audit Trail | ✅ | This feature |

---

## Prerequisites & Dependencies

- #751 and #1633 are merged. No open prerequisite.
- #2184 (pipeline order) is unrelated to the new paths.
- #4007 SC-3 may move the EventId block (see Research).
- Risk: an obligation handler's side effect is already done when the write fails closed; a cancelled request records nothing. Both are documented limits.

## Next Steps

1. Adversarial review of this plan, then the maintainer answers choices 4, 8, 9, 10, 11 and 13 when work starts.
2. Brief PR 1; choices 9 and 10 must be answered before PR 2 and choice 4 before PR 3.
3. Open the follow-up issue for obligation entries in the JSON Lines export.
