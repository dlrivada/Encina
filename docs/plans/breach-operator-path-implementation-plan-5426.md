# Implementation Plan: Operator path for breaches recorded without a tenant (BreachNotification, Art. 33-34)

> **Issue**: [#5426](https://github.com/dlrivada/Encina/issues/5426) (`[FEATURE]`, `p0-mandatory`; the maintainer's condition to close [#5358](https://github.com/dlrivada/Encina/issues/5358))
> **Type**: Feature
> **Complexity**: Medium-High (five pull requests, PR-0 to PR-4, 0 new packages, 43 distinct files by name, 54 file changes across the PRs)
> **Estimated Scope**: ~900 lines of production code + ~2,100 lines of tests + ~300 lines of documentation
> **Prerequisites**: [#5413](https://github.com/dlrivada/Encina/issues/5413) and [#5414](https://github.com/dlrivada/Encina/issues/5414) merged; the strict matching of #5358 PR 2 (otherwise the path has no gate to bypass); the core permission seam (PR-0, its own sub-issue, first; it also unblocks [#3748](https://github.com/dlrivada/Encina/issues/3748)); PR-3 also needs the late naming of #5427 PR-4

## Summary

By the maintainer decision of 2026-12-22 on #5324 D5 (option (a)), a `[BreachMonitored]` request that runs without a tenant records its breach with a null tenant and the caller gets no error. Once #5358 makes `IBreachNotificationService` strict, nobody in a multi-tenant application can read, assess, contain, report, notify or close that breach, yet the 72-hour limit of GDPR Art. 33(1) keeps running and the deadline monitor and health check still see it (#5358 D14). This plan adds an audited operator path that reaches only breaches whose tenant is null: it requires a distinct platform-operator permission and a bounded, non-blank reason, writes one `IOperationAuditStore` entry per call before it acts, and fails closed when any of the three is missing. Scope is Spain and the EU (SPEC-002: GDPR Art. 33 and 34).

**Provider category: none of the database, cache, transport or lock matrices apply.** The module is event sourced: the service takes `IAggregateRepository<BreachAggregate>` and `IReadModelRepository<BreachReadModel>` (Marten on PostgreSQL); AGENTS.md section 3 says event-sourced compliance modules have no InMemory stores and are tested on Marten/PostgreSQL through Testcontainers, and section 5 excludes event sourcing (Marten) from the 10-provider rule. No ADO.NET, Dapper, EF Core or MongoDB code is touched, so there is no SQL, store factory or per-provider test.

**Affected packages**: `Encina.Compliance.BreachNotification` (all code); `Encina.Security.Audit` (consumed, not changed); core `Encina` (the permission seam, PR-0).

### What is in the code today (read on `origin/main` `dd2d15820`)

| Item | Location | State |
|---|---|---|
| Service and contract | `src/Encina.Compliance.BreachNotification/Services/DefaultBreachNotificationService.cs` (internal, `TryAddScoped`), `Abstractions/IBreachNotificationService.cs` | Six commands (each ends in a `...ByUserId`), reads by id, status, tenant and deadline, and `GetBreachHistoryAsync`, which returns `EventHistoryUnavailable`; no tenant check |
| Null tenant | `Aggregates/BreachAggregate.cs` (`TenantId` is `string?`, private setter, set only by the `BreachDetected` apply); every event carries `TenantId` and `ModuleId`; `BreachDetectionPipelineBehavior.cs` records `context.TenantId` (null when empty) | A null-tenant breach exists today |
| Audit and references | `src/Encina.Security.Audit/Abstractions/IOperationAuditStore.cs:50` `RecordAsync` returns `Either` (a caller that records evidence first denies the request when the write fails); the csproj references `Encina`, `Encina.Caching`, `Encina.DomainModeling`, `Encina.Marten` and has `InternalsVisibleTo` for `Encina.GuardTests` | ADR-050 line 80 lists "operation audit" as required for BreachNotification; no reference to `Encina.Security.Audit` yet |
| Permission and identity | no `PlatformOperator`, `platform-operator` or `Encina.Admin` in `src/`; `src/Encina/Identity/RequestIdentity.cs` has `Kind`, `UserId` and a case-insensitive `Permissions` set but no tenant; the ambient tenant is `IRequestContext.TenantId` and the identity is `IRequestContext.Identity` (never null, `RequestIdentity.Anonymous`); `IRequestContextAccessor` exists | The seam is created by PR-0 (decided) |

### The shared seam (decided: #5426 comment 7950468897 and #3748 comment 7950473772, 2026-12-22)

One seam in core `Encina`, evaluated over `IRequestContext.Identity.Permissions`, delivered first in its own sub-issue (PR-0 below, parent #5426, unblocks #3748); users only; it does not apply when the request has an ambient tenant. This plan defines no second permission: `BreachOperatorGate` calls the seam. The seam takes the `IRequestContext` (the identity alone has no tenant), checks identity kind, permission and ambient tenant, and bounds the reason; the reason reaches a consumer as a mandatory argument of a separate method (maintainer decision of #3748 D8, https://github.com/dlrivada/Encina/issues/3748#issuecomment-7950845403, the same shape as this operator path); the seam does not write the audit entry (the consumers do, S3).

### Alignment with the siblings (no overlap)

- **#5358 split**: #5413 removes the cache (S13), #5414 adds the tenant foundation and its log ids, PR 2 the strict matching, PR 3 the background path after #5353. Files overlap (`BreachNotificationErrors.cs`, `BreachNotificationLogMessages.cs`, the manifest, `ServiceCollectionExtensions.cs`): each PR here is briefed after the previous sibling merges and re-reads the open siblings' file lists.
- **#5427** (affected tenants, decided B3 with a list: one linked record per tenant, created by its `BreachLinkedRecordWriter`, deadline from the original detection) and **#5356** (tenant of a forwarded NIS2 breach): #5427 names the tenants at detection and owns the late-naming mechanism (its PR-4); this plan (PR-3) owns the operator-facing methods with the permission, reason and audit (see S24).
- **#5324** (D5 decided): the path serves what the pipeline records; **#2390** (the `Left` of `RecordBreachAsync` is discarded in the pipeline) can lose that breach and stays its own issue. **#813** (8792-8794), **#1964** (8795-8799), **#5353**, **#4007 SC-5** (range moves to 51300-51399): untouched.

## Design Choices

Classes follow the decision register of #5426 (31 choices) as screened. No Dilemma is open: the maintainer decided Q1 and Q2 on 2026-12-22 (S23, S24, section `## Maintainer Decisions`); everything else is Settled or Trivial with an opened citation, open to the maintainer's veto (the medium-confidence ones are in the veto list at the end of this section).

### Settled and Trivial choices

| Id | Choice | Class | Settled by | Verified |
|---|---|---|---|---|
| S1 (D5) | A distinct permission, audited per use, never an `AllTenants` boolean | Settled | Maintainer decision 2972-D22, 2026-11-04: https://github.com/dlrivada/Encina/issues/2972#issuecomment-6633607162 | adversarial-reviewer pending |
| S2 (D6) | The reason is mandatory, non-blank and bounded; a missing, blank or over-bound reason is a field `Validation` error. The number is the reason-bound constant of the core seam (PR-0; precedent `BreakTheGlassOptions.MaxJustificationLength = 2000`, `src/Encina.Security.BreakTheGlass/BreakTheGlassOptions.cs:26`) | Settled | #3748 body, "Settled choices"; maintainer decision #3748 D8 (reason as a mandatory argument of a separate method, https://github.com/dlrivada/Encina/issues/3748#issuecomment-7950845403); ADR-062 R3 ("Field rules are `Validation`") | adversarial-reviewer pending |
| S3 (D8) | Audit entry written ahead and awaited in `IOperationAuditStore`; a failed write fails the call | Settled | ADR-058 D17 (`docs/architecture/adr/058-encina-cli-command-architecture.md:34`); `IOperationAuditStore.cs:42-50`; AGENTS.md section 3 | adversarial-reviewer pending |
| S4 (D9) | Project reference to `Encina.Security.Audit`, store validated at startup | Settled | ADR-050 (`docs/architecture/adr/050-modules-may-require-modules.md:80`) | adversarial-reviewer pending |
| S5 (D11) | No or anonymous identity is `Unauthenticated`; an identity without the permission is `Forbidden`; a failed audit write returns the store's `Left` | Settled | ADR-062 R6 (`docs/architecture/adr/062-error-category-contract.md:75`: "Denials are `Forbidden`; no identity is `Unauthenticated`"); SPEC-002 DEC-006 | adversarial-reviewer pending |
| S5b (D11) | A denied attempt is logged by error code only and writes no audit entry (the audit of refused cross-tenant access is a follow-up, as for the tenant service) | Settled | Sibling convention: #5358 register (comment 7947208570), which lists audit of refused access only as a follow-up; veto list | adversarial-reviewer pending |
| S6 (D13) | Only null-tenant breaches (an empty tenant counts as null, #5358 D5); a tenant-owned breach is never returned or changed | Settled | Acceptance criterion 3 of #5426; #5358 register D5 and D22: https://github.com/dlrivada/Encina/issues/5358#issuecomment-7947208570 | adversarial-reviewer pending |
| S7 (D15) | A caller without a tenant and without the permission changes nothing; the tenant service stays strict | Settled | #5358 register D11 and D22 (same comment); AGENTS.md section 3 | adversarial-reviewer pending |
| S8 (D16) | Single-tenant applications are unchanged | Settled | #5358 register D9 and D11 (same comment); AGENTS.md section 1 | adversarial-reviewer pending |
| S9 (D21) | One audit entry per call of an operator method | Settled | #2972-D22 "audited per use" (comment above); #3748 body, "One audit entry per call" | adversarial-reviewer pending |
| S10 (D22) | The reason lives only in the audit entry (documented as not naming data subjects); logs and errors carry codes or exception types | Settled | AGENTS.md section 3 (`EncinaError.Message`, `ForLogging()`) | adversarial-reviewer pending |
| S11 (D23) | The monitor and health check keep reading null-tenant breaches | Settled | #5358 register D14 and D15 (same comment) | adversarial-reviewer pending |
| S12 (D24) | A tenantless `[BreachMonitored]` request records a null-tenant breach with no error | Settled | Maintainer decision 2026-12-22, #5324 D5 (a): https://github.com/dlrivada/Encina/issues/5324#issuecomment-7948109193 | adversarial-reviewer pending |
| S13 (D25) | No cache on operator reads | Settled | #5358 register D17; #5413 is its PR 0 (prerequisite) | adversarial-reviewer pending |
| S14 (D29) | Unit, guard, contract and integration tests (Marten on PostgreSQL); no property tests; justification files for load and benchmark only | Settled | AGENTS.md section 9 | adversarial-reviewer pending |
| S15 (D30) | Pull requests of at most 15 files and 1500 lines | Settled | AGENTS.md section 11 | adversarial-reviewer pending |
| S17 (D10) | Operation audit only; the read audit of the module is a recorded gap for the issue that adds it (#1639) | Settled | ADR-050 line 80 (requires "operation audit" only); the tenant service has no read audit today | adversarial-reviewer pending |
| S18 (D14) | A tenant-owned id answers `breach.not_found`, as an unknown id | Settled | Comment 2972-D21 ("not found" and "no access" answer identically; same link as S1); #5358 register D1; acceptance criterion 3 of #5426 | adversarial-reviewer pending |
| S20 (D18) | Under the separate service (S16) there is no `...ByUserId` parameter and no caller-supplied reason carrier other than an explicit `reason` argument: the operator id is the authenticated identity the permission check used | Settled | S16 (veto list); AGENTS.md section 3 (a caller-supplied id would let the stream name someone other than the audited operator) | adversarial-reviewer pending |
| S21 (D26) | EventIds from a new slot of the 10000+ zone, 53400-53449 (52350-53399 are claimed by other plans); the orchestrator may re-pick the slot at briefing | Settled | AGENTS.md section 7 ("pack sequentially, never sparse"; gaps below 10000 are not allocatable) | adversarial-reviewer pending |
| T1 (D12) | New codes are `breach.<snake_case>` constants named `...Code` | Trivial | `src/Encina.Compliance.BreachNotification/BreachNotificationErrors.cs` | adversarial-reviewer pending |
| T2 (D27) | One counter and one span in `BreachNotificationDiagnostics`; no tenant, reason or user id on tags | Trivial | AGENTS.md section 6 row 2; the existing counters there | adversarial-reviewer pending |
| T3 (D31) | README, configuration section, XML docs, PublicAPI lines, changelog fragment | Trivial | AGENTS.md sections 8 and 11 | adversarial-reviewer pending |

### Settled choices with their options (S16 shape, S19 operations, S22 registration)

<details>
<summary><strong>S22. Registration of the operator service</strong></summary>
#### Options Considered
| Option | Pros | Cons |
|---|---|---|
| A: its own explicit method, `AddEncinaBreachNotificationOperator()`, registering the gate and service (`TryAddScoped`) and validating `IOperationAuditStore` | A cross-tenant surface exists only when enabled | A public method the issue does not name; an application must call it |
| B: `AddEncinaBreachNotification` registers it, denying without the permission | No forgotten opt-in | An unused cross-tenant public type for every application; not opt-in |
#### Chosen Option: A
#### Rationale
Section 1 of AGENTS.md says "pay-for-what-you-use (every feature opt-in)"; only A fits it, and it holds with the decided seam (S23) and assignment (S24), which add no registration. A DI test with `ValidateOnBuild` and `ValidateScopes` in both orders proves registration completeness (AGENTS.md section 3).
**Class:** Settled (by rule, medium confidence, veto list)
**Settled by:** AGENTS.md section 1
**Verified:** adversarial-reviewer pending
</details>

<details>
<summary><strong>S16. Shape of the path</strong></summary>
#### Options Considered
| Option | Pros | Cons |
|---|---|---|
| A: a separate operator service reaching only null-tenant breaches | The tenant service stays strict; the access is visible at the call site | One more public type |
| B: the existing methods accept a null-tenant breach with permission and reason | One API | A second authorization path per method; widens what #5358 makes strict |
| C: only the administration surface or CLI | No library API | Needs `Encina.Admin` (absent) and #2972/#2983 (unshipped); #5358 cannot close |
#### Chosen Option: A
#### Rationale
Item 3 of the issue's Settled list ("the tenant service stays strict") excludes B; C is excluded because `Encina.Admin` does not exist in `src/`, #2972 and #2983 are unshipped, and #5324 requires the path before #5358 closes.
**Class:** Settled (by rule, medium confidence, veto list)
**Settled by:** issue #5426 Settled item 3; #5358 D11 and D22
**Verified:** adversarial-reviewer pending
</details>

<details>
<summary><strong>S19. Operations the operator reaches</strong></summary>
#### Options Considered
| Option | Pros | Cons |
|---|---|---|
| A: the six of criterion 1 plus phased report, read and list | Meets the 72-hour phasing (Art. 33(4)) | Slightly larger |
| B: the six, read and list only | Smallest | No phased submission |
| C: all nine including history | Mirrors the issue text | History returns `EventHistoryUnavailable` today; a method with no purpose |
#### Chosen Option: A
#### Rationale
Restores what strict matching removes: the issue's "Operations concerned" lists the phased report (Art. 33(4), needed for the 72-hour phasing), acceptance criterion 1 does not list history, and `GetBreachHistoryAsync` returns `EventHistoryUnavailable` today, so history is out of this plan.
**Class:** Settled (by rule, medium confidence, veto list)
**Settled by:** the issue text; GDPR Art. 33(4); #5358 D25
**Verified:** adversarial-reviewer pending
</details>

### Decided by the maintainer (2026-12-22)

<details>
<summary><strong>S23 (Q1). The operator permission seam</strong></summary>
#### Options Considered
| Option | Pros | Cons |
|---|---|---|
| A: seam in core `Encina` over `Identity.Permissions`, in its own sub-issue first | One rule for ABAC, this issue, #3026, #2930 | Public core API |
| B: `Encina.Admin` / C: package-local option / D: ABAC PDP | Respectively: fits the administration design; soonest; policy-driven | Respectively: blocks this issue; one definition per package; changeable policy weakens a fail-closed gate |
#### Chosen Option: A, users only, not applicable with an ambient tenant
#### Rationale
Decision https://github.com/dlrivada/Encina/issues/5426#issuecomment-7950468897 (same text on #3748, https://github.com/dlrivada/Encina/issues/3748#issuecomment-7950473772): "One seam in core `Encina`, evaluated over `IRequestContext.Identity.Permissions`, delivered first in its own sub-issue", "users only", "it does not apply" with an ambient tenant.
**Class:** Settled
**Settled by:** Maintainer decision 2026-12-22: https://github.com/dlrivada/Encina/issues/5426#issuecomment-7950468897
**Verified:** adversarial-reviewer pending
</details>

<details>
<summary><strong>S24 (Q2). Assigning a breach that has no tenant, with three limits</strong></summary>
#### Options Considered
| Option | Pros | Cons |
|---|---|---|
| A: the operator assigns it, as an audited event, with the three limits below | The processor hands the breach to the controller (Art. 33(2)) | New event and projection; PR-3 |
| B: no assignment | Smaller; ownership never rewritten | A null-tenant breach never reaches a tenant |
#### Chosen Option: A
#### Rationale
Decision https://github.com/dlrivada/Encina/issues/5426#issuecomment-7950563814. Limits: (1) once only, from no tenant to a tenant, never from one tenant to another; (2) the deadline is not restarted, it counts from the original detection; (3) a breach that affects several tenants is not assigned to one: each gets its linked record, as #5427 Q1 = B (https://github.com/dlrivada/Encina/issues/5427#issuecomment-7950504863). How the operator names those tenants, agreed with the #5427 plan (S16 there): the mechanism lives in #5427 PR-4 (event `BreachAffectedTenantsAdded`, `BreachAggregate.AddAffectedTenants`, an internal `IBreachDetectionRecorder.AddAffectedTenantsAsync` that reuses the linked-record writer of #5427 PR-3; it reaches only null-tenant breaches and does not assign the breach); the operator-facing methods live here, in PR-3, because only here are the permission, the mandatory reason and the write-ahead audit: `IBreachOperatorService.AssignToTenantAsync(breachId, tenantId, reason, ct)` (one tenant: assigns the owner once, through a new event) and `IBreachOperatorService.AddAffectedTenantsAsync(breachId, tenantIds, reason, ct)` (several tenants: the owner stays without a tenant and each tenant gets its linked record, deadline from the original detection). Limit 3 is enforced by the aggregate, not by the service: `BreachAggregate.AssignToTenant` returns `Left` (`breach.invalid_state_transition`) when the breach already has a tenant or already has affected tenants, whether named at detection (`BreachDetected.AffectedTenantIds`, #5427 PR-1) or later (`BreachAffectedTenantsAdded`, #5427 PR-4); symmetrically `AddAffectedTenants` reaches only a breach without a tenant. Tenant ids are normalized as #5358 D5 and are not checked against a registry (none exists). PR-3 waits for #5427 PR-4 and does not block PR-1, PR-2 or PR-4 (the operator handles these breaches before the assignment exists).

**Class:** Settled
**Settled by:** Maintainer decision 2026-12-22: https://github.com/dlrivada/Encina/issues/5426#issuecomment-7950563814
**Verified:** adversarial-reviewer pending
</details>

### Veto list (Settled by rule, medium confidence)

- S22 (D20): the operator service is registered only by its own explicit method. S16 (D1): the separate service. S17 (D10): operation audit only, a DPO may want the evidential read. S19 (D17): includes `AddPhasedReportAsync`, excludes history. S20 (D18) inherits S16. S5b: an operator probing for null-tenant ids leaves no audit trace.

## Implementation Phases

Order: PR-0 the core permission seam (its own sub-issue, first); PR-1 the gate, errors, log messages, diagnostics and Event ID range; PR-2 the operator service, opt-in registration and the PostgreSQL proof; PR-4 documentation; PR-3 the assignment, last (it needs #5427 PR-4 and does not block PR-1, PR-2 or PR-4).

### Phase 0: The core permission seam (PR-0, own sub-issue)
<details>
<summary>Tasks</summary>

1. `src/Encina/Identity/PlatformOperatorPermission.cs` (new, names are proposals fixed in the sub-issue): the permission-name constant, the reason-bound constant (precedent 2000) and `Check(IRequestContext context, string? reason)` returning `Either<EncinaError, Unit>`. It reads `context.Identity` (kind and `Permissions`) and `context.TenantId`, in this order: no or anonymous identity `Unauthenticated`; a service identity, a missing permission or an ambient tenant `Forbidden` (ADR-062 R6); a blank or over-long reason `Validation` (R3). It writes no audit entry and holds no reason carrier. New errors in `RequestIdentityErrors.cs` and `RequestIdentityErrorCodes.cs`.
2. `src/Encina/PublicAPI.Unshipped.txt`: the lines of `PlatformOperatorPermission` (the type, its two constants and `Check(IRequestContext! context, string? reason)`) and of the new error members; `.github/coverage-manifest/Encina.json`; tests `PlatformOperatorPermissionTests.cs` (a user with the permission and no tenant is `Right`; with a tenant, a service identity, no permission `Forbidden`; anonymous `Unauthenticated`; blank and over-long reason `Validation`; case-insensitive), `PlatformOperatorPermissionGuardTests.cs` (null context), `PlatformOperatorPermissionContractTests.cs`; a changelog fragment and a docs page (`docs-writer`).

</details>
<details>
<summary>Prompt for AI Agents — Phase 0</summary>

```text
CONTEXT: Encina #5426 plan docs/plans/breach-operator-path-implementation-plan-5426.md, Phase 0 (PR-0). Maintainer decision: https://github.com/dlrivada/Encina/issues/5426#issuecomment-7950468897.
TASK: Add the core platform-operator permission check, Check(IRequestContext, reason), over context.Identity.Permissions and context.TenantId.
KEY RULES: users only; not applicable with an ambient tenant (IRequestContext.TenantId; RequestIdentity has no tenant); no identity is Unauthenticated, a denial Forbidden, a blank or over-long reason Validation (ADR-062); no audit write and no reason carrier in the seam; extension style of RequestContextIdentityExtensions.cs; guard tests only in tests/Encina.GuardTests; per-flag targets of the plan.
REFERENCE FILES: src/Encina/Identity/RequestIdentity.cs, src/Encina/Identity/RequestIdentityErrors.cs, src/Encina.Security.BreakTheGlass/Gate/BreakTheGlassAccessGate.cs
```

</details>

### Phase 1: The gate, errors, diagnostics, log messages (PR-1)
<details>
<summary>Tasks</summary>

1. `BreachOperatorGate` (`Services/BreachOperatorGate.cs`, `internal sealed`): `AuthorizeAsync(operation, reason, breachId, ct)` returns the operator id or a `Left`. Order: it calls the PR-0 seam with the context from `IRequestContextAccessor` and the reason, which decides `Unauthenticated` (no or anonymous identity, S5), `Forbidden` (a service identity, no permission or an ambient tenant) and `Validation` (a blank or over-long reason, S2), in that order; then `IOperationAuditStore.RecordAsync` awaited, a `Left` returned and the call stopped. Constructor: `IRequestContextAccessor`, `IOperationAuditStore`, `TimeProvider`, `ILogger`. A missing context denies.
2. `BreachNotificationErrors.cs`: `breach.operator_forbidden` and `breach.operator_reason_invalid` (S18 reuses `NotFoundCode`); the target of 100 stays. `Diagnostics/BreachNotificationLogMessages.cs`: ids from 53400: permission denied, reason invalid, audit write failed, operator action recorded (operation and breach id only, never the reason or `EncinaError.Message`). `Diagnostics/BreachNotificationDiagnostics.cs`: counter `breach.operator.operations.total` (tags `operation`, `outcome`), span `BreachNotification.Operator`.
3. csproj: `ProjectReference` to `Encina.Security.Audit`; `PublicAPI.Unshipped.txt`: the new constants; `EventIdRanges.cs` (`ComplianceBreachNotificationOperator = (53400, 53449)`) with its line in the core `src/Encina/PublicAPI.Unshipped.txt`, the three registry rows (claims, registered ranges with Zone `zone`, Blocks; block 53000-53999 has no Blocks row yet and the AI Act plans in 53050-53149 register it "by whichever lands first", so PR-1 re-reads `main` and coordinates), and the `AssemblyRanges` entry.
4. Tests: `BreachOperatorGateTests.cs` (each deny, a failing store, success, no context, `FakeTimeProvider`), `BreachOperatorGateGuardTests.cs` (null constructor arguments), `BreachNotificationErrorsTests.cs`.

</details>
<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina #5426, plan docs/plans/breach-operator-path-implementation-plan-5426.md, Phase 1 (PR-1). #5413, #5414 and the core permission seam (PR-0) are on main; if the seam is not, stop and report.
TASK: Add BreachOperatorGate, the errors, log messages 53400-53449, the counter and span, the csproj reference, the PublicAPI lines and the Event ID registration.
KEY RULES: fail closed; no EncinaError.Message in any log (code or ForLogging()); the reason only in the audit entry; TimeProvider; audit write awaited before the gate returns; call the PR-0 seam, no new permission type; real gate in tests with a substitute IOperationAuditStore; guard tests only in tests/Encina.GuardTests; CRAP check of AGENTS.md section 9.
REFERENCE FILES: src/Encina.Security.Audit/Abstractions/IOperationAuditStore.cs, src/Encina.Compliance.BreachNotification/BreachNotificationErrors.cs, docs/engineering/eventid-block-registry.md
```

</details>

### Phase 2: The operator service and its PostgreSQL proof (PR-2)
<details>
<summary>Tasks</summary>

1. `IBreachOperatorService` (`Abstractions/`): `GetUnassignedBreachesAsync`, `GetUnassignedBreachAsync`, `AssessBreachAsync`, `ContainBreachAsync`, `ReportToDPAAsync`, `NotifySubjectsAsync`, `AddPhasedReportAsync`, `CloseBreachAsync`, each with `reason`, none with a user id (S20), all `ValueTask<Either<EncinaError, ...>>`; XML docs with examples.
2. `DefaultBreachOperatorService` (`Services/`, `internal sealed`): the gate first, then the load; a breach with a tenant returns `breach.not_found` (S18) and changes nothing; the list queries `TenantId == null`; a repository `Left` is returned, never swallowed. `ServiceCollectionExtensions.cs`: `AddEncinaBreachNotificationOperator()` (S22) with `TryAddScoped` of the service and gate and a startup check for `IOperationAuditStore`.
3. Tests: `DefaultBreachOperatorServiceTests.cs` (only null-tenant breaches; a tenant-owned id returns `breach.not_found` with no append; the audit write precedes the append; a failed audit stops it), `BreachOperatorRegistrationTests.cs` (`ValidateOnBuild` and `ValidateScopes`, both orders; the service is absent without the opt-in method), `BreachOperatorServiceGuardTests.cs`, `BreachOperatorServiceContractTests.cs` (real implementation), `BreachOperatorIntegrationTests.cs` (two tenants plus a null-tenant breach on Marten/PostgreSQL through the shared collection fixture; proves the `TenantId == null` LINQ query on the Marten provider and that tenant callers still cannot see the breach).
4. `PublicAPI.Unshipped.txt` and the manifest (targets below).

</details>
<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Encina #5426, plan docs/plans/breach-operator-path-implementation-plan-5426.md, Phase 2 (PR-2). PR-1 is merged.
TASK: Add IBreachOperatorService and DefaultBreachOperatorService, the opt-in AddEncinaBreachNotificationOperator(), and prove them on PostgreSQL.
KEY RULES: the gate runs before any read or write; a tenant-owned breach is never returned or changed (breach.not_found); the operator id comes from the gate; a Left is returned, never swallowed; no cache; integration tests use the shared Marten/PostgreSQL collection fixture and ClearAllDataAsync; unit tests mock IAggregateRepository and IReadModelRepository; guard tests only in tests/Encina.GuardTests.
REFERENCE FILES: src/Encina.Compliance.BreachNotification/Services/DefaultBreachNotificationService.cs, tests/Encina.IntegrationTests/Compliance/BreachNotification/BreachNotificationAggregateIntegrationTests.cs
```

</details>

### Phase 3: Audited assignment and naming of the tenants (PR-3, last; needs #5427 PR-4)
<details>
<summary>Tasks</summary>

1. `Events/BreachNotificationEvents.cs`: a `BreachAssignedToTenant` event (breach id, tenant id, operator id, `OccurredAtUtc`, module id; the deadline is untouched, S24); `Aggregates/BreachAggregate.cs`: `AssignToTenant` allowed once from a null tenant, never from one tenant to another, and returning `Left` when affected tenants are already linked (S24, limit 3); `ReadModels/BreachProjection.cs`: a handler updating `BreachReadModel.TenantId`.
2. `IBreachOperatorService.AssignToTenantAsync(breachId, tenantId, reason, ct)` (the owner, through the event) and `AddAffectedTenantsAsync(breachId, tenantIds, reason, ct)` (S24), each after the gate; the second calls the internal `IBreachDetectionRecorder.AddAffectedTenantsAsync` of #5427 PR-4 and never assigns the breach; a `Left` is returned, never swallowed. One log message in 53400-53449; the changelog fragment `changelog.d/5426-breach-operator-assignment.added.md`. PR-3 edits no documentation page (it would be a 16th file): the assignment is documented in PR-4's pages, which PR-4 covers only if PR-3 merged before it; otherwise a follow-up edit of those pages is tracked under #5426.
3. Tests: `BreachAggregateTests.cs` (`AssignToTenant_WhenTenantAlreadySet_ReturnsInvalidStateTransition`, `AssignToTenant_WhenAffectedTenantsAlreadyNamed_ReturnsInvalidStateTransition`, `AssignToTenant_KeepsOriginalDeadline`), projection unit tests, both service methods (a second assignment refused, a tenant-owned id `breach.not_found`, several tenants), guard tests (`BreachAggregateGuardTests.cs`: null or blank tenant and operator ids; `BreachOperatorServiceGuardTests.cs`), an integration test (a breach with linked tenants refuses assignment; (assign, the tenant reads it through the strict service; named tenants each read their linked record with the original deadline).

</details>
<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: Encina #5426, plan docs/plans/breach-operator-path-implementation-plan-5426.md, Phase 3 (PR-3). Needs PR-1, PR-2 and #5427 PR-1 (the affected-tenants field) and PR-4 (late naming, which builds on its PR-3 writer) merged; maintainer decision https://github.com/dlrivada/Encina/issues/5426#issuecomment-7950563814.
TASK: Add the assignment event, aggregate method, projection handler, AssignToTenantAsync and AddAffectedTenantsAsync.
KEY RULES: assignment only once and only from no tenant, and refused by the aggregate when affected tenants are already linked; the 72-hour deadline is not restarted; several tenants are never assigned to one, each gets its linked record through the internal recorder method of #5427 PR-4; verify how Marten appends (stream version) before relying on it; tenant ids are non-blank and ordinal-normalized; the audit entry is written ahead.
REFERENCE FILES: src/Encina.Compliance.BreachNotification/Aggregates/BreachAggregate.cs, src/Encina.Compliance.BreachNotification/ReadModels/BreachProjection.cs
```

</details>

### Phase 4: Documentation and finalization (PR-4)
<details>
<summary>Tasks</summary>

1. `src/Encina.Compliance.BreachNotification/README.md` and `docs/features/breach-notification.md` (by `docs-writer`): the operator path, the opt-in method, permission and reason, the audit entry, the 72-hour note, what the path never does, the assignment of PR-3 when merged, the Spain and EU scope; no hand-typed coverage figures.
2. Load and benchmark justification files (AGENTS.md section 9 format): a rare, human-driven path, neither concurrent nor hot. Changelog fragment `changelog.d/5426-breach-operator-path.added.md` (by `mechanical-fixer`). No ADR, no ROADMAP change.
3. Verification: `dotnet build --configuration Release` with 0 warnings, `dotnet test` of the four flags, per-flag measurement and the CRAP table.

</details>
<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: Encina #5426, plan docs/plans/breach-operator-path-implementation-plan-5426.md, Phase 4 (PR-4, after PR-2 merges).
TASK: Document the operator path and add the two justification files.
KEY RULES: follow .claude/skills/encina-docs/SKILL.md; English only; every identifier exists in src/; no hand-typed coverage figures; justification format of AGENTS.md section 9.
REFERENCE FILES: src/Encina.Compliance.BreachNotification/README.md, docs/features/breach-notification.md
```

</details>

## Research

### Relevant Standards & Specifications

| Standard | Relevance |
|---|---|
| GDPR Art. 33(1), 33(2), 33(4), 33(5), Art. 34 | 72 hours from awareness; the processor tells the controller (assignment, S24); phased information; documentation; communication to data subjects |
| SPEC-002 DEC-006, REQ-019 | Compliance gates fail closed |
| ADR-050, ADR-058 D17 and D21, ADR-062, ADR-018 | Required operation audit, write-ahead audit, opt-in administration interfaces, error categories, cross-cutting check |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|---|---|---|
| `IOperationAuditStore`, `OperationAuditEntry` | `src/Encina.Security.Audit/` | One write-ahead entry per call |
| `IRequestContextAccessor`, `IRequestContext.Identity` | `src/Encina/Abstractions/` | The authenticated operator |
| `IAggregateRepository<BreachAggregate>`, `IReadModelRepository<BreachReadModel>` | `Encina.Marten` | Reads and commands |
| `BreachNotificationDiagnostics`, `BreachNotificationLogMessages`, `BreachNotificationErrors` | `src/Encina.Compliance.BreachNotification/` | Counter, span, ids, codes |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Compliance.BreachNotification` (operator path) | 53400-53449 | S21; ids 53400-53405 used. 52350-53399 are claimed by other plans and the registry reserves up to 52349; 8792-8799, 8708 and #5353's ids stay untouched; `git branch -r --list "origin/docs/*"` shows no competing branch |

EventId range: 53400-53449

### Coverage targets

Current targets `Encina.Compliance.BreachNotification`: unit 70, guard 20, contract 15, property 15, integration 67

Manifest precedents: `BreachDetectionPipelineBehavior.cs` (unit 100, guard 17, contract 33, integration 67), `BreachNotificationErrors.cs` (unit 100), `Diagnostics/BreachNotificationLogMessages.cs` (unit 0, no executable lines). No target is lowered; property is 0 for every new file (no complex logic, S14).

| File | unit | guard | contract | integration | Justification |
|---|---:|---:|---:|---:|---|
| `src/Encina/Identity/PlatformOperatorPermission.cs` (PR-0) | 100 | 100 | 90 | 0 | Pure set lookup and bound checks: every branch is unit-driven, the guard tests reach every parameter check, contract tests instantiate the real check; precedents `NoAccessElevationGate.cs` (unit, guard and contract 100) and `RequestIdentityErrors.cs` (unit 95); integration 0: no infrastructure, property 0: no complex logic |
| `Services/BreachOperatorGate.cs` | 95 | 35 | 0 | 40 | Every deny branch and the audit write are unit-driven; guard reaches the constructor checks; contract 0: internal type, covered through the service contract; integration drives the success path |
| `Services/DefaultBreachOperatorService.cs` | 90 | 30 | 30 | 70 | Gate and breach checks are unit-driven; PostgreSQL tests drive reads and commands |
| `Abstractions/IBreachOperatorService.cs`, `Diagnostics/BreachNotificationLogMessages.cs` | 0 | 0 | 0 | 0 | An interface and source-generated delegates have no executable lines |
| `BreachNotificationErrors.cs` | 100 | 0 | 0 | 0 | Unchanged target of 100; the others 0: static factories with no parameters worth guarding |
| `Diagnostics/BreachNotificationDiagnostics.cs` | 75 | 0 | 0 | 0 | The file has default targets only today (package floor unit 70); the new counter and span are unit-driven, the untouched members keep their coverage; static members take no parameters to guard |
| `ServiceCollectionExtensions.cs` | 80 | 30 | 0 | 0 | Default targets only today (package floor unit 70, guard 20); the DI tests build the provider in both orders and guard reaches the null checks, over the untouched registrations of the file; no contract surface |

The numbers for the new files are estimates against the precedents above; PR-1 and PR-2 measure first (per-flag report of AGENTS.md section 9) and set the manifest to the measured value when it is higher, never lower than the package floor.

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Production (gate, interface, service, errors, log messages, diagnostics, extensions, csproj) | 8 | PR-1 and PR-2 |
| Event ID registration (ranges, registry, test map) | 3 | PR-1 |
| `PublicAPI.Unshipped.txt`, manifest, changelog fragment | 3 | PublicAPI and manifest edited in PR-1 to PR-3 |
| Tests (unit, registration, guard, contract, integration) | 8 | PR-1 to PR-3 |
| Documentation and justifications | 4 | PR-4 |

### Pull Request Split

New files: `src/Encina/Identity/PlatformOperatorPermission.cs`, `tests/Encina.UnitTests/Core/Identity/PlatformOperatorPermissionTests.cs`, `tests/Encina.GuardTests/Core/Identity/PlatformOperatorPermissionGuardTests.cs`, `tests/Encina.ContractTests/Core/PlatformOperatorPermissionContractTests.cs`, `changelog.d/5426-platform-operator-permission.added.md`, `docs/features/platform-operator-permission.md`, `changelog.d/5426-breach-operator-assignment.added.md`, `src/Encina.Compliance.BreachNotification/Services/BreachOperatorGate.cs`, `src/Encina.Compliance.BreachNotification/Abstractions/IBreachOperatorService.cs`, `src/Encina.Compliance.BreachNotification/Services/DefaultBreachOperatorService.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachOperatorGateTests.cs`, `tests/Encina.GuardTests/Compliance/BreachNotification/BreachOperatorGateGuardTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/DefaultBreachOperatorServiceTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachOperatorRegistrationTests.cs`, `tests/Encina.GuardTests/Compliance/BreachNotification/BreachOperatorServiceGuardTests.cs`, `tests/Encina.ContractTests/Compliance/BreachNotification/BreachOperatorServiceContractTests.cs`, `tests/Encina.IntegrationTests/Compliance/BreachNotification/BreachOperatorIntegrationTests.cs`, `tests/Encina.LoadTests/Compliance/BreachNotification/BreachOperator.md`, `tests/Encina.BenchmarkTests/Compliance/BreachNotification/BreachOperator.md`, `changelog.d/5426-breach-operator-path.added.md`

New types: `BreachOperatorGate`, `IBreachOperatorService`, `DefaultBreachOperatorService`

| PR | Files | Lines |
|----|-------|-------|
| Plan | `docs/plans/breach-operator-path-implementation-plan-5426.md` | 450 |
| PR-0 (own sub-issue, first) | `src/Encina/Identity/PlatformOperatorPermission.cs`, `src/Encina/Identity/RequestIdentityErrors.cs`, `src/Encina/Identity/RequestIdentityErrorCodes.cs`, `src/Encina/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.json`, `tests/Encina.UnitTests/Core/Identity/PlatformOperatorPermissionTests.cs`, `tests/Encina.GuardTests/Core/Identity/PlatformOperatorPermissionGuardTests.cs`, `tests/Encina.ContractTests/Core/PlatformOperatorPermissionContractTests.cs`, `changelog.d/5426-platform-operator-permission.added.md`, `docs/features/platform-operator-permission.md` | 400 |
| PR-1 | `src/Encina.Compliance.BreachNotification/Services/BreachOperatorGate.cs`, `src/Encina.Compliance.BreachNotification/BreachNotificationErrors.cs`, `src/Encina.Compliance.BreachNotification/Diagnostics/BreachNotificationLogMessages.cs`, `src/Encina.Compliance.BreachNotification/Diagnostics/BreachNotificationDiagnostics.cs`, `src/Encina.Compliance.BreachNotification/Encina.Compliance.BreachNotification.csproj`, `src/Encina.Compliance.BreachNotification/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.BreachNotification.json`, `src/Encina/Diagnostics/EventIdRanges.cs`, `src/Encina/PublicAPI.Unshipped.txt`, `docs/engineering/eventid-block-registry.md`, `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachOperatorGateTests.cs`, `tests/Encina.GuardTests/Compliance/BreachNotification/BreachOperatorGateGuardTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachNotificationErrorsTests.cs` | 900 |
| PR-2 | `src/Encina.Compliance.BreachNotification/Abstractions/IBreachOperatorService.cs`, `src/Encina.Compliance.BreachNotification/Services/DefaultBreachOperatorService.cs`, `src/Encina.Compliance.BreachNotification/ServiceCollectionExtensions.cs`, `src/Encina.Compliance.BreachNotification/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.BreachNotification.json`, `tests/Encina.UnitTests/Compliance/BreachNotification/DefaultBreachOperatorServiceTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachOperatorRegistrationTests.cs`, `tests/Encina.GuardTests/Compliance/BreachNotification/BreachOperatorServiceGuardTests.cs`, `tests/Encina.ContractTests/Compliance/BreachNotification/BreachOperatorServiceContractTests.cs`, `tests/Encina.IntegrationTests/Compliance/BreachNotification/BreachOperatorIntegrationTests.cs` | 1300 |
| PR-3 (last; needs #5427 PR-4; PR-1, PR-2 and PR-4 do not wait for it) | `src/Encina.Compliance.BreachNotification/Events/BreachNotificationEvents.cs`, `src/Encina.Compliance.BreachNotification/Aggregates/BreachAggregate.cs`, `src/Encina.Compliance.BreachNotification/ReadModels/BreachProjection.cs`, `src/Encina.Compliance.BreachNotification/Abstractions/IBreachOperatorService.cs`, `src/Encina.Compliance.BreachNotification/Services/DefaultBreachOperatorService.cs`, `src/Encina.Compliance.BreachNotification/Diagnostics/BreachNotificationLogMessages.cs`, `src/Encina.Compliance.BreachNotification/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.BreachNotification.json`, `changelog.d/5426-breach-operator-assignment.added.md`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachAggregateTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachProjectionTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/DefaultBreachOperatorServiceTests.cs`, `tests/Encina.GuardTests/Compliance/BreachNotification/BreachAggregateGuardTests.cs`, `tests/Encina.GuardTests/Compliance/BreachNotification/BreachOperatorServiceGuardTests.cs`, `tests/Encina.IntegrationTests/Compliance/BreachNotification/BreachOperatorIntegrationTests.cs` | 950 |
| PR-4 | `src/Encina.Compliance.BreachNotification/README.md`, `docs/features/breach-notification.md`, `tests/Encina.LoadTests/Compliance/BreachNotification/BreachOperator.md`, `tests/Encina.BenchmarkTests/Compliance/BreachNotification/BreachOperator.md`, `changelog.d/5426-breach-operator-path.added.md` | 350 |

## Combined AI Agent Prompts

<details>
<summary>Combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina (pre-1.0, .NET 10, C# 14). Issue #5426: an audited operator path for breaches that BreachNotification recorded with a null tenant. Package src/Encina.Compliance.BreachNotification (Marten on PostgreSQL only; no 10-provider matrix).
IMPLEMENTATION OVERVIEW: (1) BreachOperatorGate: identity, the core platform-operator seam of PR-0 (never a second one), bounded non-blank reason, write-ahead IOperationAuditStore entry, all fail closed; (2) IBreachOperatorService reaching only null-tenant breaches (a tenant-owned id returns breach.not_found), registered by the opt-in AddEncinaBreachNotificationOperator(); (3) audited assignment once from no tenant, deadline not restarted, several tenants get linked records from the #5427 writer (PR-3); (4) docs and justification files.
KEY PATTERNS: Either<EncinaError,T>, a Left is returned never swallowed; EncinaError.Message never reaches logs; the reason lives only in the audit entry; TimeProvider; ids 53400-53449; no cache (#5413); the strict tenant service is not changed; maintainer decisions S23 and S24 apply; guard tests only in tests/Encina.GuardTests; per-flag targets of the plan; CRAP check.
REFERENCE FILES: docs/plans/breach-operator-path-implementation-plan-5426.md, src/Encina.Compliance.BreachNotification/Services/DefaultBreachNotificationService.cs, src/Encina.Security.Audit/Abstractions/IOperationAuditStore.cs
```

</details>

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | No cache on operator reads (S13); #5413 removes the service's cache |
| 2 | OpenTelemetry | ✅ | T2: counter and span; no tenant, reason or user id on tags |
| 3 | Structured Logging | ✅ | S21: ids 53400-53449 |
| 4 | Health Checks | ❌ | No new dependency; the existing check still sees null-tenant breaches (S11) |
| 5 | Validation | ✅ | S2: reason non-blank and bounded; field `Validation` (S5) |
| 6 | Resilience | ❌ | No new external system; Marten resilience is the opt-in of #764 |
| 7 | Distributed Locks | ❌ | Concurrent writes rely on the aggregate stream version; Phase 2 verifies how Marten appends (the repository surface shows no version token) |
| 8 | Transactions | ✅ | The audit entry and the stream are two stores: "written before" is ordering, not atomicity; a crash after the audit write leaves an entry without an operation, the safe side |
| 9 | Idempotency | ❌ | Transitions are checked by the aggregate; a repeat returns `breach.invalid_state_transition` |
| 10 | Multi-Tenancy | ✅ | The subject: only null-tenant breaches (S6); the seam does not apply with an ambient tenant (S23); assignment per S24 |
| 11 | Module Isolation | ❌ | The module id is recorded per #5324 D2; the path is scoped by tenant |
| 12 | Audit Trail | ✅ | S3, S9, S17: `IOperationAuditStore`, one entry per call with the reason; read audit is the recorded gap of S17 |

## Prerequisites & Dependencies

| Prerequisite | State | Effect |
|---|---|---|
| #5413, #5414, strict matching of #5358 PR 2 | Open | PR-1 starts after them; same files; the path must merge before #5358 closes |
| PR-0, the core permission seam (own sub-issue) | To open | Blocks PR-1 (no stub, no local fallback); also unblocks #3748 |
| #5427 PR-1 (affected-tenants field) and PR-4 (late naming; builds on its PR-3 writer) | Open plan | Block only PR-3 here |
| #5353, #4007 SC-5 | Open | No file overlap; the old range moves, this one does not |

### Risks

| Risk | Mitigation |
|---|---|
| #2390 can lose the null-tenant breach before it exists; the Marten LINQ provider may mishandle `TenantId == null` | #2390 is its own issue and the integration test seeds the breach directly; the null query is proven in PR-2's integration test, not assumed |
| This path and #3748 diverge | One core seam (PR-0), one reason bound, one answer for holder and ambient tenant (S23) |

## Next Steps

1. Open four sub-issues of #5426 (PR-0 first, then PR-1, PR-2, PR-3); PR-4 (documentation) has no sub-issue and is a pull request of #5426 itself. Link this plan from #5426; #5358 can close once PR-1, PR-2 and PR-4 merge.
2. Brief PR-0 now; brief PR-1 when PR-0, #5413 and #5414 are on `main`; brief PR-3 when #5427 PR-4 is on `main`.

## Maintainer Decisions

1. 2026-12-22, Q1, the platform-operator permission: A. One seam in core `Encina` over `IRequestContext.Identity.Permissions`, delivered first in its own sub-issue; users only (service identities refused); it does not apply when the request has an ambient tenant. One answer for #5426 and #3748 (D3, D13, D6). https://github.com/dlrivada/Encina/issues/5426#issuecomment-7950468897 and https://github.com/dlrivada/Encina/issues/3748#issuecomment-7950473772.
2. 2026-12-22, Q2, assigning a breach that has no tenant: A, with three limits: once only and only from no tenant; the deadline is not restarted; a breach that affects several tenants is not assigned to one, each tenant gets its linked record (#5427 Q1 = B, https://github.com/dlrivada/Encina/issues/5427#issuecomment-7950504863). https://github.com/dlrivada/Encina/issues/5426#issuecomment-7950563814. The plan names how the operator names the tenants in S24 (PR-3).
3. 2026-12-22, #3748 D8, how the reason enters the cross-tenant read: "Option (b): a separate method that requires the reason as an argument. The normal query never carries a reason, and the cross-tenant read cannot be called without one. This is the same shape as the operator path of #5426." https://github.com/dlrivada/Encina/issues/3748#issuecomment-7950845403. This plan already has that shape (S2, S20): each operator method has a mandatory `reason` argument.
