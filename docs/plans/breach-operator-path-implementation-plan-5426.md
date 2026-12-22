# Implementation Plan: Operator path for breaches recorded without a tenant (BreachNotification, Art. 33-34)

> **Issue**: [#5426](https://github.com/dlrivada/Encina/issues/5426) (`[FEATURE]`, `needs-decision`, `p0-mandatory`; the maintainer's condition to close [#5358](https://github.com/dlrivada/Encina/issues/5358))
> **Type**: Feature
> **Complexity**: Medium-High (4 pull requests under the recommended choices, 0 new packages, ~38 files)
> **Estimated Scope**: ~900 lines of production code + ~2,100 lines of tests + ~300 lines of documentation
> **Prerequisites**: [#5413](https://github.com/dlrivada/Encina/issues/5413) and [#5414](https://github.com/dlrivada/Encina/issues/5414) merged; the strict matching of #5358 PR 2 (otherwise the path has no gate to bypass); the permission seam of [#3748](https://github.com/dlrivada/Encina/issues/3748) D3 (question Q1)

## Summary

By the maintainer decision of 2026-12-22 on #5324 D5 (option (a)), a `[BreachMonitored]` request that runs without a tenant records its breach with a null tenant and the caller gets no error. Once #5358 makes `IBreachNotificationService` strict, nobody in a multi-tenant application can read, assess, contain, report, notify or close that breach, yet the 72-hour limit of GDPR Art. 33(1) keeps running and the deadline monitor and health check still see it (#5358 D14). This plan adds an audited operator path that reaches only breaches whose tenant is null: it requires a distinct platform-operator permission and a bounded, non-blank reason, writes one `IOperationAuditStore` entry per call before it acts, and fails closed when any of the three is missing. Scope is Spain and the EU (SPEC-002: GDPR Art. 33 and 34).

**Provider category: none of the database, cache, transport or lock matrices apply.** The module is event sourced: the service takes `IAggregateRepository<BreachAggregate>` and `IReadModelRepository<BreachReadModel>` (Marten on PostgreSQL); AGENTS.md section 3 says event-sourced compliance modules have no InMemory stores and are tested on Marten/PostgreSQL through Testcontainers, and section 5 excludes event sourcing (Marten) from the 10-provider rule. No ADO.NET, Dapper, EF Core or MongoDB code is touched, so there is no SQL, store factory or per-provider test.

**Affected packages**: `Encina.Compliance.BreachNotification` (all code); `Encina.Security.Audit` (consumed, not changed); the package that hosts the permission (owned by #3748 D3).

### What is in the code today (read on `origin/main` `dd2d15820`)

| Item | Location | State |
|---|---|---|
| Service and contract | `src/Encina.Compliance.BreachNotification/Services/DefaultBreachNotificationService.cs` (internal, `TryAddScoped`), `Abstractions/IBreachNotificationService.cs` | Six commands (each ends in a `...ByUserId`), reads by id, status, tenant and deadline, and `GetBreachHistoryAsync`, which returns `EventHistoryUnavailable`; no tenant check |
| Null tenant | `Aggregates/BreachAggregate.cs` (`TenantId` is `string?`, private setter, set only by the `BreachDetected` apply); every event carries `TenantId` and `ModuleId`; `BreachDetectionPipelineBehavior.cs` records `context.TenantId` (null when empty) | A null-tenant breach exists today |
| Audit and references | `src/Encina.Security.Audit/Abstractions/IOperationAuditStore.cs:50` `RecordAsync` returns `Either` (a caller that records evidence first denies the request when the write fails); the csproj references `Encina`, `Encina.Caching`, `Encina.DomainModeling`, `Encina.Marten` and has `InternalsVisibleTo` for `Encina.GuardTests` | ADR-050 line 80 lists "operation audit" as required for BreachNotification; no reference to `Encina.Security.Audit` yet |
| Permission and identity | no `PlatformOperator`, `platform-operator` or `Encina.Admin` in `src/`; `IRequestContext.Identity` is never null (`RequestIdentity.Anonymous`); `IRequestContextAccessor` exists in `src/Encina/Abstractions/` | The permission is created by #3748 D3 or here, whichever is done first (issue text) |

### The shared seam (Q1: #3748 D3, D13, D6 and D8, still open)

This plan creates no permission seam of its own. `BreachOperatorGate` has one private method, `HasOperatorPermission`, the only code that changes with the answer of Q1:

| Answer of #3748 D3 | What this plan does |
|---|---|
| (a) seam in core `Encina` over `IRequestContext.Identity.Permissions` | PR-1 consumes it and starts after the seam is on `main` (delivered by #3748 or a shared sub-issue first) |
| (b) delivered by a future `Encina.Admin` package | Blocked until it exists; PR-1 references it (the reversed dependency the maintainer accepts by choosing (b)); no local fallback |
| (c) a package-local option with the permission name | An options type, its startup validator (an empty name fails) and their unit test (3 files) would make PR-1 17 files (14 in the table plus 3), over the limit, so under (c) they go into a PR-1a before PR-1, together with the manifest and `src/Encina.Compliance.BreachNotification/PublicAPI.Unshipped.txt` (5 files); PR-1 stays as in the table |
| (d) evaluated by the ABAC PDP | `HasOperatorPermission` asks the PDP; BreachNotification then references ABAC; a PDP failure or missing context denies |
| Undecided when briefed | PR-1 is not briefed (no stub, no local fallback); Q1 is asked first |

### Alignment with the siblings (no overlap)

- **#5358 split**: #5413 removes the cache (S13), #5414 adds the tenant foundation and its log ids, PR 2 the strict matching, PR 3 the background path after #5353. Files overlap (`BreachNotificationErrors.cs`, `BreachNotificationLogMessages.cs`, the manifest, `ServiceCollectionExtensions.cs`): each PR here is briefed after the previous sibling merges and re-reads the open siblings' file lists.
- **#5427** (affected tenant) and **#5356** (tenant of a forwarded NIS2 breach): untouched; an assignment (Q2) changes the stream's `TenantId` and never writes #5427's affected-tenant field; Q2 is asked together with #5427 D8, D9 and D19.
- **#5324** (D5 decided): the path serves what the pipeline records; **#2390** (the `Left` of `RecordBreachAsync` is discarded in the pipeline) can lose that breach and stays its own issue. **#813** (8792-8794), **#1964** (8795-8799), **#5353**, **#4007 SC-5** (range moves to 51300-51399): untouched.

## Design Choices

Classes follow the decision register of #5426 (31 choices) as screened: 2 Dilemmas remain (Q1 and Q2); everything else is Settled or Trivial with an opened citation, open to the maintainer's veto (the medium-confidence ones are in the veto list at the end of this section). No Dilemma is decided here: each keeps its options and a recommendation "pending the maintainer". Every Settled choice holds under every option of Q1 and Q2: Q1 changes only the body of `HasOperatorPermission` (and, under C, adds an options type), Q2 only PR-3; none changes whether a check happens.

### Settled and Trivial choices

| Id | Choice | Class | Settled by | Verified |
|---|---|---|---|---|
| S1 (D5) | A distinct permission, audited per use, never an `AllTenants` boolean | Settled | Maintainer decision 2972-D22, 2026-11-04: https://github.com/dlrivada/Encina/issues/2972#issuecomment-6633607162 | adversarial-reviewer pending |
| S2 (D6) | The reason is mandatory, non-blank and bounded; a missing, blank or over-bound reason is a field `Validation` error. The number is not decided here: it is the shared constant that comes with the answer of Q1 (precedent `BreakTheGlassOptions.MaxJustificationLength = 2000`, `src/Encina.Security.BreakTheGlass/BreakTheGlassOptions.cs:26`) | Settled | #3748 body, "Settled choices"; AGENTS.md section 3; ADR-062 R3 ("Field rules are `Validation`") | adversarial-reviewer pending |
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
| A: its own explicit method, `AddEncinaBreachNotificationOperator()` or the equivalent switch of Q1 B's administration surface, registering the gate and service (`TryAddScoped`) and validating `IOperationAuditStore` | A cross-tenant surface exists only when enabled | A public method the issue does not name; an application must call it |
| B: `AddEncinaBreachNotification` registers it, denying without the permission | No forgotten opt-in | An unused cross-tenant public type for every application; not opt-in |
#### Chosen Option: A
#### Rationale
Section 1 of AGENTS.md says "pay-for-what-you-use (every feature opt-in)"; only A fits it, under every option of Q1 (the explicit switch is a method, or the administration surface of Q1 B) and Q2. A DI test with `ValidateOnBuild` and `ValidateScopes` in both orders proves registration completeness (AGENTS.md section 3); under Q1 C the options type is registered by the same method. Class: Settled (by rule, medium confidence, veto list). Settled by: AGENTS.md section 1. Verified: adversarial-reviewer pending.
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
Item 3 of the issue's Settled list ("the tenant service stays strict") excludes B; C is excluded because `Encina.Admin` does not exist in `src/`, #2972 and #2983 are unshipped, and #5324 requires the path before #5358 closes. Class: Settled (by rule, medium confidence, veto list). Settled by: issue #5426 Settled item 3; #5358 D11 and D22. Verified: adversarial-reviewer pending.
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
Restores what strict matching removes: the issue's "Operations concerned" lists the phased report (Art. 33(4), needed for the 72-hour phasing), acceptance criterion 1 does not list history, and `GetBreachHistoryAsync` returns `EventHistoryUnavailable` today, so history is out of this plan. Class: Settled (by rule, medium confidence, veto list). Settled by: the issue text; GDPR Art. 33(4); #5358 D25. Verified: adversarial-reviewer pending.
</details>

### Dilemmas

<details>
<summary><strong>Q1. The operator permission seam (one answer for #5426 and #3748; decides D3, D4, D19, D7)</strong></summary>
Asked once for both issues. #3748 (body read; no comments; no plan on `main`) asks the same four questions (D3 location, D13 holders, D6 ambient tenant, D8 reason carrier) and nothing in it changes the options. Two differences do not change the answer: in #3748 the permission lifts an existing rule (ADR-047 line 26, an ambient tenant is always forced) while here it reaches only null-tenant data, so the blast radius is smaller; and the reason carrier is an explicit parameter here (S2), which #3748 D8 may choose otherwise without affecting this plan. "Whichever issue is done first creates the seam" is part of the question.

#### Options Considered
| Option | Pros | Cons |
|---|---|---|
| A: seam in core `Encina` over `Identity.Permissions`, delivered in its own sub-issue first | One rule for ABAC, this issue, #3026, #2930; wins when several consumers need one rule | Public core API; name fixed before the administration package |
| B: delivered by `Encina.Admin` | Fits the administration design | Blocks this issue; reverses the dependency of a compliance module |
| C: package-local option holding the name | Delivers soonest; wins for a single consumer | One definition per package, can drift |
| D: evaluated by the ABAC PDP | Policy-driven | Depends on ABAC; changeable policy weakens a fail-closed gate |

Sub-questions answered with it: holders (#3748 D13): users only (wins when the "who" and the reason must be a person, as `BreakTheGlassAccessGate`, `src/Encina.Security.BreakTheGlass/Gate/BreakTheGlassAccessGate.cs:138`) or users and service identities (wins for unattended triage, ADR-058 D14); ambient tenant (#3748 D6): permission works only without one (least privilege, as 2972-D21) or regardless (wins when an operator signs in inside a tenant).
#### Chosen Option: A, users only, only without an ambient tenant (recommended, pending the maintainer)
#### Rationale
Matches the recommendation recorded for #3748; this plan reuses whatever is answered and never defines a second seam. Class: Dilemma.
</details>

<details>
<summary><strong>Q2. Assigning a null-tenant breach to a tenant (deferrable; ask together with #5427 D8, D9 and D19)</strong></summary>
Waits: only PR-3 (the assignment event, aggregate method, projection handler and `AssignToTenantAsync`). Built without it: PR-1, PR-2 and PR-4, which deliver every operation of acceptance criterion 1 (read, assess, contain, report to the authority, notify subjects, close) plus the phased report, so #5426 (p0, the condition to close #5358) can close without Q2. If Q2 is answered A later, PR-3 is briefed then; it cannot block #5358.

#### Options Considered
| Option | Pros | Cons |
|---|---|---|
| A: the operator assigns it, as an audited event: once, from a null tenant, never a reassignment; tenant id non-blank and normalized as #5358 D5; later events carry the new tenant; no registry check; notification stays #5358 D16 | The platform, as processor, hands the breach to the controller (Art. 33(2)) | New event and projection, PR-3, interplay with #5427 and #5356 |
| B: no assignment | Smaller; ownership never rewritten; wins when the operator is the party that notifies | A null-tenant breach never reaches a tenant |
#### Chosen Option: A (recommended, pending the maintainer)
#### Rationale
Otherwise the breach has no way back to a tenant. "Assign only" is excluded by acceptance criterion 1. Class: Dilemma.
</details>

### Veto list (Settled by rule, medium confidence)

- S22 (D20): the operator service is registered only by its own explicit method. S16 (D1): the separate service. S17 (D10): operation audit only, a DPO may want the evidential read. S19 (D17): includes `AddPhasedReportAsync`, excludes history. S20 (D18) inherits S16. S5b: an operator probing for null-tenant ids leaves no audit trace.

## Implementation Phases

Working assumption: the recommended options of Q1 and Q2. PR-1 is the gate, errors, log messages, diagnostics and Event ID range; PR-2 the operator service, opt-in registration and the PostgreSQL proof; PR-3 the assignment (only if Q2 is A); PR-4 documentation. PR-1, PR-2 and PR-4 do not wait for Q2.

### Phase 1: The gate, errors, diagnostics, log messages (PR-1)
<details>
<summary>Tasks</summary>

1. `BreachOperatorGate` (`Services/BreachOperatorGate.cs`, `internal sealed`): `AuthorizeAsync(operation, reason, breachId, ct)` returns the operator id or a `Left`. Order: no or anonymous identity, else `Unauthenticated` (S5); an identity of a kind Q1 excludes, or without `HasOperatorPermission`, else `Forbidden`; the reason non-blank and within the bound of S2, else `Validation`; then `IOperationAuditStore.RecordAsync` awaited, a `Left` returned and the call stopped. Constructor: `IRequestContextAccessor`, `IOperationAuditStore`, `TimeProvider`, `ILogger`. A missing context denies.
2. `BreachNotificationErrors.cs`: `breach.operator_forbidden` and `breach.operator_reason_invalid` (S18 reuses `NotFoundCode`); the target of 100 stays. `Diagnostics/BreachNotificationLogMessages.cs`: ids from 53400: permission denied, reason invalid, audit write failed, operator action recorded (operation and breach id only, never the reason or `EncinaError.Message`). `Diagnostics/BreachNotificationDiagnostics.cs`: counter `breach.operator.operations.total` (tags `operation`, `outcome`), span `BreachNotification.Operator`.
3. csproj: `ProjectReference` to `Encina.Security.Audit`; `PublicAPI.Unshipped.txt`: the new constants; `EventIdRanges.cs` (`ComplianceBreachNotificationOperator = (53400, 53449)`) with its line in the core `src/Encina/PublicAPI.Unshipped.txt`, the three registry rows (claims, registered ranges with Zone `zone`, Blocks; block 53000-53999 has no Blocks row yet and the AI Act plans in 53050-53149 register it "by whichever lands first", so PR-1 re-reads `main` and coordinates), and the `AssemblyRanges` entry.
4. Tests: `BreachOperatorGateTests.cs` (each deny, a failing store, success, no context, `FakeTimeProvider`), `BreachOperatorGateGuardTests.cs` (null constructor arguments), `BreachNotificationErrorsTests.cs`.

</details>
<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina #5426, plan docs/plans/breach-operator-path-implementation-plan-5426.md, Phase 1 (PR-1). #5413, #5414 and the permission seam of #3748 D3 are on main; if the seam is not, stop and report.
TASK: Add BreachOperatorGate, the errors, log messages 53400-53449, the counter and span, the csproj reference, the PublicAPI lines and the Event ID registration.
KEY RULES: fail closed; no EncinaError.Message in any log (code or ForLogging()); the reason only in the audit entry; TimeProvider; audit write awaited before the gate returns; one private HasOperatorPermission, no new permission type; real gate in tests with a substitute IOperationAuditStore; guard tests only in tests/Encina.GuardTests; CRAP check of AGENTS.md section 9.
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

### Phase 3: Audited assignment (PR-3, only if Q2 is A)
<details>
<summary>Tasks</summary>

1. `Events/BreachNotificationEvents.cs`: a `BreachAssignedToTenant` event (breach id, tenant id, operator id, `OccurredAtUtc`, module id); `Aggregates/BreachAggregate.cs`: `AssignToTenant` allowed once from a null tenant; `ReadModels/BreachProjection.cs`: a handler updating `BreachReadModel.TenantId`. `AssignToTenantAsync(breachId, tenantId, reason, ct)` on the interface and implementation; one log message in 53400-53449; a short README section.
2. Tests: aggregate and projection unit tests, guard tests, an integration test (assign, the tenant reads it through the strict service, a second assignment is refused).

</details>
<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: Encina #5426, plan docs/plans/breach-operator-path-implementation-plan-5426.md, Phase 3 (PR-3). Run only if the maintainer answered Q2 with A (together with #5427 D8, D9, D19).
TASK: Add the assignment event, aggregate method, projection handler and operator method.
KEY RULES: a tenant-owned breach is never reassigned; earlier events keep their tenant; verify how Marten appends (stream version) before relying on it; the tenant id is non-blank and ordinal-normalized; the audit entry is written ahead.
REFERENCE FILES: src/Encina.Compliance.BreachNotification/Aggregates/BreachAggregate.cs, src/Encina.Compliance.BreachNotification/ReadModels/BreachProjection.cs
```

</details>

### Phase 4: Documentation and finalization (PR-4)
<details>
<summary>Tasks</summary>

1. `src/Encina.Compliance.BreachNotification/README.md` and `docs/features/breach-notification.md` (by `docs-writer`): the operator path, the opt-in method, permission and reason, the audit entry, the 72-hour note, what the path never does, the Spain and EU scope; no hand-typed coverage figures.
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
| GDPR Art. 33(1), 33(2), 33(4), 33(5), Art. 34 | 72 hours from awareness; the processor tells the controller (assignment, Q2); phased information; documentation; communication to data subjects |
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

New files: `src/Encina.Compliance.BreachNotification/Services/BreachOperatorGate.cs`, `src/Encina.Compliance.BreachNotification/Abstractions/IBreachOperatorService.cs`, `src/Encina.Compliance.BreachNotification/Services/DefaultBreachOperatorService.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachOperatorGateTests.cs`, `tests/Encina.GuardTests/Compliance/BreachNotification/BreachOperatorGateGuardTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/DefaultBreachOperatorServiceTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachOperatorRegistrationTests.cs`, `tests/Encina.GuardTests/Compliance/BreachNotification/BreachOperatorServiceGuardTests.cs`, `tests/Encina.ContractTests/Compliance/BreachNotification/BreachOperatorServiceContractTests.cs`, `tests/Encina.IntegrationTests/Compliance/BreachNotification/BreachOperatorIntegrationTests.cs`, `tests/Encina.LoadTests/Compliance/BreachNotification/BreachOperator.md`, `tests/Encina.BenchmarkTests/Compliance/BreachNotification/BreachOperator.md`, `changelog.d/5426-breach-operator-path.added.md`

New types: `BreachOperatorGate`, `IBreachOperatorService`, `DefaultBreachOperatorService`

| PR | Files | Lines |
|----|-------|-------|
| Plan | `docs/plans/breach-operator-path-implementation-plan-5426.md` | 450 |
| PR-1 | `src/Encina.Compliance.BreachNotification/Services/BreachOperatorGate.cs`, `src/Encina.Compliance.BreachNotification/BreachNotificationErrors.cs`, `src/Encina.Compliance.BreachNotification/Diagnostics/BreachNotificationLogMessages.cs`, `src/Encina.Compliance.BreachNotification/Diagnostics/BreachNotificationDiagnostics.cs`, `src/Encina.Compliance.BreachNotification/Encina.Compliance.BreachNotification.csproj`, `src/Encina.Compliance.BreachNotification/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.BreachNotification.json`, `src/Encina/Diagnostics/EventIdRanges.cs`, `src/Encina/PublicAPI.Unshipped.txt`, `docs/engineering/eventid-block-registry.md`, `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachOperatorGateTests.cs`, `tests/Encina.GuardTests/Compliance/BreachNotification/BreachOperatorGateGuardTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachNotificationErrorsTests.cs` | 900 |
| PR-2 | `src/Encina.Compliance.BreachNotification/Abstractions/IBreachOperatorService.cs`, `src/Encina.Compliance.BreachNotification/Services/DefaultBreachOperatorService.cs`, `src/Encina.Compliance.BreachNotification/ServiceCollectionExtensions.cs`, `src/Encina.Compliance.BreachNotification/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.BreachNotification.json`, `tests/Encina.UnitTests/Compliance/BreachNotification/DefaultBreachOperatorServiceTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachOperatorRegistrationTests.cs`, `tests/Encina.GuardTests/Compliance/BreachNotification/BreachOperatorServiceGuardTests.cs`, `tests/Encina.ContractTests/Compliance/BreachNotification/BreachOperatorServiceContractTests.cs`, `tests/Encina.IntegrationTests/Compliance/BreachNotification/BreachOperatorIntegrationTests.cs` | 1300 |
| PR-3 (only if Q2 is A; independent of PR-4) | `src/Encina.Compliance.BreachNotification/Events/BreachNotificationEvents.cs`, `src/Encina.Compliance.BreachNotification/Aggregates/BreachAggregate.cs`, `src/Encina.Compliance.BreachNotification/ReadModels/BreachProjection.cs`, `src/Encina.Compliance.BreachNotification/Abstractions/IBreachOperatorService.cs`, `src/Encina.Compliance.BreachNotification/Services/DefaultBreachOperatorService.cs`, `src/Encina.Compliance.BreachNotification/Diagnostics/BreachNotificationLogMessages.cs`, `src/Encina.Compliance.BreachNotification/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.BreachNotification.json`, `src/Encina.Compliance.BreachNotification/README.md`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachAggregateTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachProjectionTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/DefaultBreachOperatorServiceTests.cs`, `tests/Encina.GuardTests/Compliance/BreachNotification/BreachOperatorServiceGuardTests.cs`, `tests/Encina.IntegrationTests/Compliance/BreachNotification/BreachOperatorIntegrationTests.cs` | 900 |
| PR-4 | `src/Encina.Compliance.BreachNotification/README.md`, `docs/features/breach-notification.md`, `tests/Encina.LoadTests/Compliance/BreachNotification/BreachOperator.md`, `tests/Encina.BenchmarkTests/Compliance/BreachNotification/BreachOperator.md`, `changelog.d/5426-breach-operator-path.added.md` | 350 |

## Combined AI Agent Prompts

<details>
<summary>Combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina (pre-1.0, .NET 10, C# 14). Issue #5426: an audited operator path for breaches that BreachNotification recorded with a null tenant. Package src/Encina.Compliance.BreachNotification (Marten on PostgreSQL only; no 10-provider matrix).
IMPLEMENTATION OVERVIEW: (1) BreachOperatorGate: identity, the single HasOperatorPermission (the seam of #3748 D3, never a second one), bounded non-blank reason, write-ahead IOperationAuditStore entry, all fail closed; (2) IBreachOperatorService reaching only null-tenant breaches (a tenant-owned id returns breach.not_found), registered by the opt-in AddEncinaBreachNotificationOperator(); (3) optional audited assignment if the maintainer chose it (Q2); (4) docs and justification files.
KEY PATTERNS: Either<EncinaError,T>, a Left is returned never swallowed; EncinaError.Message never reaches logs; the reason lives only in the audit entry; TimeProvider; ids 53400-53449; no cache (#5413); the strict tenant service is not changed; recommended options of Q1 and Q2 apply only until the maintainer answers; guard tests only in tests/Encina.GuardTests; per-flag targets of the plan; CRAP check.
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
| 10 | Multi-Tenancy | ✅ | The subject: only null-tenant breaches (S6); Q1 for an ambient tenant; assignment per Q2 |
| 11 | Module Isolation | ❌ | The module id is recorded per #5324 D2; the path is scoped by tenant |
| 12 | Audit Trail | ✅ | S3, S9, S17: `IOperationAuditStore`, one entry per call with the reason; read audit is the recorded gap of S17 |

## Prerequisites & Dependencies

| Prerequisite | State | Effect |
|---|---|---|
| #5413, #5414, strict matching of #5358 PR 2 | Open | PR-1 starts after them; same files; the path must merge before #5358 closes |
| #3748 D3 and D13 (Q1) | Open, `needs-decision` | Blocks PR-1 (no stub, no local fallback) |
| #5427 D8, D9, D19 (Q2) | Open | Blocks only PR-3 |
| #5353, #4007 SC-5 | Open | No file overlap; the old range moves, this one does not |

### Risks

| Risk | Mitigation |
|---|---|
| #2390 can lose the null-tenant breach before it exists; the Marten LINQ provider may mishandle `TenantId == null` | #2390 is its own issue and the integration test seeds the breach directly; the null query is proven in PR-2's integration test, not assumed |
| This path and #3748 diverge | One seam, one reason bound, one answer for holder and ambient tenant (Q1) |

## Next Steps

1. Commit this plan, open its pull request and link it from #5426; #5358 can close once PR-1, PR-2 and PR-4 merge.
2. When work starts, ask the maintainer Q1 (once, with #3748) and, later and with #5427, Q2; record each answer in `## Maintainer Decisions`. Brief PR-1 only when the seam is on `main`.
