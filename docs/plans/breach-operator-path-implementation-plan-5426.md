# Implementation Plan: Operator path for breaches recorded without a tenant (BreachNotification, Art. 33-34)

> **Issue**: [#5426](https://github.com/dlrivada/Encina/issues/5426) (`[FEATURE]`, `needs-decision`, `p0-mandatory`; the maintainer's condition to close [#5358](https://github.com/dlrivada/Encina/issues/5358))
> **Type**: Feature
> **Complexity**: Medium-High (4 pull requests under the recommended choices, 0 new packages, ~38 files)
> **Estimated Scope**: ~900 lines of production code + ~2,100 lines of tests + ~300 lines of documentation
> **Prerequisites**: [#5413](https://github.com/dlrivada/Encina/issues/5413) and [#5414](https://github.com/dlrivada/Encina/issues/5414) merged; the strict matching of #5358 PR 2 (otherwise the path has no gate to bypass); the permission seam of [#3748](https://github.com/dlrivada/Encina/issues/3748) D3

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

### The shared seam (#3748 D3 and D13, still open)

This plan creates no permission seam of its own. `BreachOperatorGate` has one private method, `HasOperatorPermission`, the only code that changes with the answer of #3748 D3:

| Answer of #3748 D3 | What this plan does |
|---|---|
| (a) seam in core `Encina` over `IRequestContext.Identity.Permissions` | PR-1 consumes it and starts after the seam is on `main` (delivered by #3748 or a shared sub-issue first) |
| (b) delivered by a future `Encina.Admin` package | Blocked until it exists; PR-1 references it (the reversed dependency the maintainer accepts by choosing (b)); no local fallback |
| (c) a package-local option with the permission name | PR-1 adds `BreachOperatorOptions` (an empty name fails startup validation), one file more |
| (d) evaluated by the ABAC PDP | `HasOperatorPermission` asks the PDP; BreachNotification then references ABAC; a PDP failure or missing context denies |
| Undecided when briefed | PR-1 is not briefed (no stub, no local fallback); D3 and D4 are asked first |
The answers for D4 (#3748 D13) and D19 (#3748 D6) are taken from #3748 so the two paths cannot diverge. Under D26 A the three Event ID files leave PR-1.

### Alignment with the siblings (no overlap)

- **#5358 split**: #5413 removes the cache (S13), #5414 adds the tenant foundation and its log ids, PR 2 the strict matching, PR 3 the background path after #5353. Files overlap (`BreachNotificationErrors.cs`, `BreachNotificationLogMessages.cs`, the manifest, `ServiceCollectionExtensions.cs`): each PR here is briefed after the previous sibling merges and re-reads the open siblings' file lists.
- **#5427** (affected tenant) and **#5356** (tenant of a forwarded NIS2 breach): untouched; an assignment (D28) changes the stream's `TenantId` and never writes #5427's affected-tenant field.
- **#5324** (D5 decided): the path serves what the pipeline records; **#2390** (the `Left` of `RecordBreachAsync` is discarded in the pipeline) can lose that breach and stays its own issue. **#813** (8792-8794), **#1964** (8795-8799), **#5353**, **#4007 SC-5** (range moves to 51300-51399): untouched.

## Design Choices

Classes follow the decision register of #5426 (31 choices). No Dilemma is decided here: each keeps its options and a recommendation "pending the maintainer", answered when work starts. Every Settled choice holds under every option of every Dilemma (checked row by row; none cites a Dilemma, and the Dilemmas change only where a check happens, never whether it happens).

### Settled and Trivial choices

| Id | Choice | Class | Settled by | Verified |
|---|---|---|---|---|
| S1 (D5) | A distinct permission, audited per use, never an `AllTenants` boolean | Settled | Maintainer decision 2972-D22, 2026-11-04: https://github.com/dlrivada/Encina/issues/2972#issuecomment-6633607162 | adversarial-reviewer pending |
| S2 (D6) | The reason is mandatory, non-blank and bounded (the number is D7) | Settled | #3748 body, "Settled choices"; AGENTS.md section 3 | adversarial-reviewer pending |
| S3 (D8) | Audit entry written ahead and awaited in `IOperationAuditStore`; a failed write fails the call | Settled | ADR-058 D17 (`docs/architecture/adr/058-encina-cli-command-architecture.md:34`); `IOperationAuditStore.cs:42-50`; AGENTS.md section 3 | adversarial-reviewer pending |
| S4 (D9) | Project reference to `Encina.Security.Audit`, store validated at startup | Settled | ADR-050 (`docs/architecture/adr/050-modules-may-require-modules.md:80`) | adversarial-reviewer pending |
| S5 (D11) | Missing permission is `Forbidden`; missing or blank reason is a field `Validation`; a failed audit write returns the store's `Left` | Settled | ADR-062 R3 and R6 (`docs/architecture/adr/062-error-category-contract.md:72,75`); SPEC-002 DEC-006 | adversarial-reviewer pending |
| S6 (D13) | Only null-tenant breaches; a tenant-owned breach is never returned or changed | Settled | Acceptance criterion 3 of #5426; #5358 register D22: https://github.com/dlrivada/Encina/issues/5358#issuecomment-7947208570 | adversarial-reviewer pending |
| S7 (D15) | A caller without a tenant and without the permission changes nothing; the tenant service stays strict | Settled | #5358 register D11 and D22 (same comment); AGENTS.md section 3 | adversarial-reviewer pending |
| S8 (D16) | Single-tenant applications are unchanged | Settled | #5358 register D9 and D11 (same comment); AGENTS.md section 1 | adversarial-reviewer pending |
| S9 (D21) | One audit entry per call of an operator method | Settled | #2972-D22 "audited per use" (comment above); #3748 body, "One audit entry per call" | adversarial-reviewer pending |
| S10 (D22) | The reason lives only in the audit entry; logs and errors carry codes or exception types | Settled | AGENTS.md section 3 (`EncinaError.Message`, `ForLogging()`) | adversarial-reviewer pending |
| S11 (D23) | The monitor and health check keep reading null-tenant breaches; an operator report or close silences the warning | Settled | #5358 register D14 and D15 (same comment) | adversarial-reviewer pending |
| S12 (D24) | A tenantless `[BreachMonitored]` request records a null-tenant breach with no error | Settled | Maintainer decision 2026-12-22, #5324 D5 (a): https://github.com/dlrivada/Encina/issues/5324#issuecomment-7948109193 | adversarial-reviewer pending |
| S13 (D25) | No cache on operator reads | Settled | #5358 register D17; #5413 is its PR 0 (prerequisite) | adversarial-reviewer pending |
| S14 (D29) | Unit, guard, contract and integration tests (Marten on PostgreSQL); no property tests; justification files for load and benchmark only | Settled | AGENTS.md section 9 | adversarial-reviewer pending |
| S15 (D30) | Pull requests of at most 15 files and 1500 lines | Settled | AGENTS.md section 11 | adversarial-reviewer pending |
| T1 (D12) | New codes are `breach.<snake_case>` constants named `...Code` | Trivial | `src/Encina.Compliance.BreachNotification/BreachNotificationErrors.cs` | adversarial-reviewer pending |
| T2 (D27) | One counter and one span in `BreachNotificationDiagnostics`; no tenant, reason or user id on tags | Trivial | AGENTS.md section 6 row 2; the existing counters there | adversarial-reviewer pending |
| T3 (D31) | README, configuration section, XML docs, PublicAPI lines, changelog fragment | Trivial | AGENTS.md sections 8 and 11 | adversarial-reviewer pending |

### Dilemmas

Each has two or more valid options, each better in a named scenario; the phases assume the recommended ones.
<details>
<summary><strong>D1. Shape of the path</strong></summary>
#### Options Considered
| Option | Pros | Cons |
|---|---|---|
| A: a separate operator service reaching only null-tenant breaches | The tenant service stays strict; the access is visible at the call site | One more public type |
| B: the existing methods accept a null-tenant breach with permission and reason | One API | A second authorization path per method and a `reason` on every call site |
| C: only the administration surface or CLI (#2972, #2983) | No library API | Neither shipped; #5358 cannot close |
| D: an internal decorator exposing an operator subset | Minimal surface | A hidden second implementation of each command |
#### Chosen Option: A (recommended, pending the maintainer)
#### Rationale
Wins when reviewers must see the cross-tenant access and a bug there must not weaken the tenant path. Class: Dilemma.
</details>

<details>
<summary><strong>D2. Assigning a null-tenant breach to a tenant</strong></summary>
#### Options Considered
| Option | Pros | Cons |
|---|---|---|
| A: the operator assigns it, as an audited event | The processor hands the breach to the controller (Art. 33(2)) | New event and projection, D28, PR-3, interplay with #5427 and #5356 |
| B: no assignment | Smaller; ownership never rewritten | A null-tenant breach never reaches a tenant |
| C: assign only, no other operator action | The platform need not notify | Removes the operator operations of acceptance criterion 1 |
#### Chosen Option: A (recommended, pending the maintainer)
#### Rationale
Needs D28 answered; under B or C there is no PR-3 (C also drops the commands of PR-2). Class: Dilemma.
</details>

<details>
<summary><strong>D3. Where the platform-operator permission lives (shared with #3748 D3)</strong></summary>
#### Options Considered
| Option | Pros | Cons |
|---|---|---|
| A: seam in core `Encina` over `Identity.Permissions` | One rule for ABAC, this issue, #3026, #2930 | Public core API; name fixed early |
| B: delivered by `Encina.Admin` | Fits the administration design | Blocks this issue; reverses the dependency |
| C: package-local option | Delivers soonest | One definition per package, can drift |
| D: evaluated by the ABAC PDP | Policy-driven | Depends on ABAC; changeable policy weakens a fail-closed gate |
#### Chosen Option: A (recommended, pending the maintainer)
#### Rationale
The answer of #3748 is reused, never duplicated (see "The shared seam"). Class: Dilemma.
</details>

<details>
<summary><strong>D4. Who may hold the permission (shared with #3748 D13)</strong></summary>
#### Options Considered
| Option | Pros | Cons |
|---|---|---|
| A: `IdentityKind.User` only | The accountable "who" is a person (as `BreakTheGlassAccessGate`, `src/Encina.Security.BreakTheGlass/Gate/BreakTheGlassAccessGate.cs:138`) | No unattended triage job |
| B: users and service identities | Allows an automated close or report | Weaker accountability |
#### Chosen Option: A (recommended, pending the maintainer)
#### Rationale
Same answer as #3748 D13. Class: Dilemma.
</details>

<details>
<summary><strong>D7. Numeric bound of the reason</strong></summary>
#### Options Considered
| Option | Pros | Cons |
|---|---|---|
| A: 128 characters | Fits a ticket reference | Short for a justification |
| B: 256 | Middle | Arbitrary |
| C: 1000 or more | An auditor can read it | Larger audit rows |
#### Chosen Option: the constant of the type #3748 creates, 128 if it has none (recommended, pending the maintainer)
#### Rationale
The two operator paths cannot diverge. Class: Dilemma.
</details>

<details>
<summary><strong>D10. Read audit for operator reads</strong></summary>
#### Options Considered
| Option | Pros | Cons |
|---|---|---|
| A: operation audit only | The issue's scope (function 12) | Reads of personal data have no read-audit evidence |
| B: operation audit plus `IReadAuditStore` (ADR-036) | Evidential access accounting (ADR-058 row 12) | Second write, second failure mode |
| C: read audit instead for reads | The reason becomes the read purpose | #1639 is open; S3 would not cover every call |
#### Chosen Option: A (recommended, pending the maintainer)
#### Rationale
The gap is recorded; the issue that adds read audit for the module adds it here. Class: Dilemma.
</details>

<details>
<summary><strong>D14. Answer for a tenant-owned breach on the operator path</strong></summary>
#### Options Considered
| Option | Pros | Cons |
|---|---|---|
| A: `breach.not_found`, as for an unknown id | No existence oracle across tenants | A mistyping operator is not told |
| B: a distinct `Forbidden` (ADR-062 R6) | Points to the tenant path | Confirms the id exists and is owned |
| C: B for a permission holder, A otherwise | Trusted callers get the hint | Two branches |
#### Chosen Option: A (recommended, pending the maintainer)
#### Rationale
Acceptance criterion 3: the path never returns a tenant-owned breach. Class: Dilemma.
</details>

<details>
<summary><strong>D17. Which operations the operator reaches</strong></summary>
#### Options Considered
| Option | Pros | Cons |
|---|---|---|
| A: all nine of the issue text, history included (`GetBreachHistoryAsync` returns `EventHistoryUnavailable` today) | Mirrors the issue text | Exposes an operation that always fails |
| B: the six of criterion 1 plus read and list | Smallest | No phased submission for the 72-hour phasing |
| C: B plus `AddPhasedReportAsync` (Art. 33(4)) | Meets the phasing | History waits until it exists for tenants |
| D: A with history implemented | Complete | A separate feature; largest |
#### Chosen Option: C (recommended, pending the maintainer)
#### Rationale
Wins when the operator must submit phased reports. Class: Dilemma.
</details>

<details>
<summary><strong>D18. User id of the commands</strong></summary>
#### Options Considered
| Option | Pros | Cons |
|---|---|---|
| A: no `...ByUserId`; the id is the authenticated identity the permission check used | Stream, audit entry and permission name one person; no spoofing | Signature differs from the tenant service |
| B: keep it, require equality with the identity | Parity | A redundant argument that can only fail |
| C: keep it unchecked | Parity | The stream can name someone other than the audited operator |
#### Chosen Option: A (recommended, pending the maintainer)
#### Rationale
Integrity of the evidence. Class: Dilemma.
</details>

<details>
<summary><strong>D19. Permission with an ambient tenant (shared with #3748 D6)</strong></summary>
#### Options Considered
| Option | Pros | Cons |
|---|---|---|
| A: only without an ambient tenant | Least privilege; as the administration surface (2972-D21) | An operator inside a tenant must switch context |
| B: regardless | Works inside a tenant; small blast radius (null-tenant data only) | A tenant-scoped token reaches host data |
| C: with a tenant only when no tenant data is named | Middle | Two rules to test |
#### Chosen Option: the answer of #3748 D6 when it exists, else A (recommended, pending the maintainer)
#### Rationale
Consistency with #3748. Class: Dilemma.
</details>

<details>
<summary><strong>D20. Registration of the operator service</strong></summary>
#### Options Considered
| Option | Pros | Cons |
|---|---|---|
| A: `AddEncinaBreachNotification` registers it (`TryAddScoped`), denying without the permission | Registration completeness; the audit store is already required | An unused public type in single-tenant applications |
| B: opt-in method or option | Pay-for-what-you-use | A forgotten opt-in leaves the gap open |
| C: only when tenancy is registered | No type for single-tenant users | Conditional registration and a `Encina.Tenancy` reference |
#### Chosen Option: A (recommended, pending the maintainer)
#### Rationale
A DI test with `ValidateOnBuild` and `ValidateScopes` is mandatory under every option. Class: Dilemma.
</details>

<details>
<summary><strong>D26. EventIds of the operator path</strong></summary>
#### Options Considered
| Option | Pros | Cons |
|---|---|---|
| A: fill gaps of 8700-8799 (8752-8759 is widest) | No new range | Sparse (AGENTS.md section 7); 8792-8799, 8708 and #5353's ids are claimed |
| B: a new slot in the 10000+ zone, 53400-53449 | Sequential; free (52350-53399 are claimed by other plans) | A second range for the package |
#### Chosen Option: B (recommended, pending the maintainer)
#### Rationale
PR-1 registers the range, the registry row and the `AssemblyRanges` entry. Class: Dilemma.
</details>

<details>
<summary><strong>D28. How an assignment works (only if D2 is A or C)</strong></summary>
#### Options Considered
| Option | Pros | Cons |
|---|---|---|
| A: a new event, once, from a null tenant; later events carry the new tenant | Consistent with S6; auditable | No typo correction |
| B: reassignment allowed | Corrects mistakes | Rewrites ownership; contradicts S6 |
| C: assignment also notifies the target tenant (Art. 33(2)) | The controller is told at once | Couples to #5358 D16 |
| D: the tenant id is checked against a registry | Prevents a breach hidden under a non-existent tenant | The package has no registry |
#### Chosen Option: A, non-blank ordinal-normalized id as in #5358 D5, no registry, notification left to #5358 D16 (recommended, pending the maintainer)
#### Rationale
Smallest change that keeps S6. Class: Dilemma.
</details>

## Implementation Phases

Working assumption: D1 A, D2 A, D17 C, D18 A, D20 A, D26 B; another answer changes the named files only. PR-1 is the gate, errors, log messages, diagnostics and Event ID range; PR-2 the operator service, DI and the PostgreSQL proof; PR-3 the assignment (only if D2 is A or C); PR-4 documentation.

### Phase 1: The gate, errors, diagnostics, log messages (PR-1)
<details>
<summary>Tasks</summary>

1. `BreachOperatorGate` (`Services/BreachOperatorGate.cs`, `internal sealed`): `AuthorizeAsync(operation, reason, breachId, ct)` returns the operator id or a `Left`. Order: an identity (D4: a user), else `Forbidden`; `HasOperatorPermission`, else `Forbidden`; the reason non-blank and within D7, else `Validation`; then `IOperationAuditStore.RecordAsync` awaited, a `Left` returned and the call stopped. Constructor: `IRequestContextAccessor`, `IOperationAuditStore`, `TimeProvider`, `ILogger`. A missing context denies.
2. `BreachNotificationErrors.cs`: `breach.operator_forbidden` and `breach.operator_reason_invalid` (D14 A reuses `NotFoundCode`); the target of 100 stays. `Diagnostics/BreachNotificationLogMessages.cs`: ids from 53400: permission denied, reason invalid, audit write failed, operator action recorded (operation and breach id only, never the reason or `EncinaError.Message`). `Diagnostics/BreachNotificationDiagnostics.cs`: counter `breach.operator.operations.total` (tags `operation`, `outcome`), span `BreachNotification.Operator`.
3. csproj: `ProjectReference` to `Encina.Security.Audit`; `PublicAPI.Unshipped.txt`: the new constants; `EventIdRanges.cs` (`ComplianceBreachNotificationOperator = (53400, 53449)`), the registry row and the `AssemblyRanges` entry.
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

1. `IBreachOperatorService` (`Abstractions/`): `GetUnassignedBreachesAsync`, `GetUnassignedBreachAsync`, `AssessBreachAsync`, `ContainBreachAsync`, `ReportToDPAAsync`, `NotifySubjectsAsync`, `AddPhasedReportAsync`, `CloseBreachAsync`, each with `reason`, none with a user id (D18 A), all `ValueTask<Either<EncinaError, ...>>`; XML docs with examples.
2. `DefaultBreachOperatorService` (`Services/`, `internal sealed`): the gate first, then the load; a breach with a tenant returns `breach.not_found` (D14 A) and changes nothing; the list queries `TenantId == null`; a repository `Left` is returned, never swallowed. `ServiceCollectionExtensions.cs`: `TryAddScoped` of the service and gate beside `IBreachNotificationService` (D20 A).
3. Tests: `DefaultBreachOperatorServiceTests.cs` (only null-tenant breaches; a tenant-owned id returns `breach.not_found` with no append; the audit write precedes the append; a failed audit stops it), `BreachOperatorRegistrationTests.cs` (`ValidateOnBuild` and `ValidateScopes`, both orders), `BreachOperatorServiceGuardTests.cs`, `BreachOperatorServiceContractTests.cs` (real implementation), `BreachOperatorIntegrationTests.cs` (two tenants plus a null-tenant breach on Marten/PostgreSQL through the shared collection fixture; proves the `TenantId == null` LINQ query on the Marten provider and that tenant callers still cannot see the breach).
4. `PublicAPI.Unshipped.txt` and the manifest (targets below).

</details>
<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Encina #5426, plan docs/plans/breach-operator-path-implementation-plan-5426.md, Phase 2 (PR-2). PR-1 is merged.
TASK: Add IBreachOperatorService and DefaultBreachOperatorService, register them, prove them on PostgreSQL.
KEY RULES: the gate runs before any read or write; a tenant-owned breach is never returned or changed (breach.not_found); the operator id comes from the gate; a Left is returned, never swallowed; no cache; integration tests use the shared Marten/PostgreSQL collection fixture and ClearAllDataAsync; unit tests mock IAggregateRepository and IReadModelRepository; guard tests only in tests/Encina.GuardTests.
REFERENCE FILES: src/Encina.Compliance.BreachNotification/Services/DefaultBreachNotificationService.cs, tests/Encina.IntegrationTests/Compliance/BreachNotification/BreachNotificationAggregateIntegrationTests.cs
```

</details>

### Phase 3: Audited assignment (PR-3, only if D2 is A or C)
<details>
<summary>Tasks</summary>

1. `Events/BreachNotificationEvents.cs`: a `BreachAssignedToTenant` event (breach id, tenant id, operator id, `OccurredAtUtc`, module id); `Aggregates/BreachAggregate.cs`: `AssignToTenant` allowed once from a null tenant (D28 A); `ReadModels/BreachProjection.cs`: a handler updating `BreachReadModel.TenantId`. `AssignToTenantAsync(breachId, tenantId, reason, ct)` on the interface and implementation; one log message in 53400-53449.
2. Tests: aggregate and projection unit tests, guard tests, an integration test (assign, the tenant reads it through the strict service, a second assignment is refused).

</details>
<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: Encina #5426, plan docs/plans/breach-operator-path-implementation-plan-5426.md, Phase 3 (PR-3). Run only if the maintainer answered D2 with A or C; apply the answer of D28.
TASK: Add the assignment event, aggregate method, projection handler and operator method.
KEY RULES: a tenant-owned breach is never reassigned; earlier events keep their tenant; verify how Marten appends (stream version) before relying on it; the tenant id is non-blank and ordinal-normalized; the audit entry is written ahead.
REFERENCE FILES: src/Encina.Compliance.BreachNotification/Aggregates/BreachAggregate.cs, src/Encina.Compliance.BreachNotification/ReadModels/BreachProjection.cs
```

</details>

### Phase 4: Documentation and finalization (PR-4)
<details>
<summary>Tasks</summary>

1. `src/Encina.Compliance.BreachNotification/README.md` and `docs/features/breach-notification.md` (by `docs-writer`): the operator path, permission and reason, the audit entry, the 72-hour note, what the path never does, the Spain and EU scope; no hand-typed coverage figures.
2. Load and benchmark justification files (AGENTS.md section 9 format): a rare, human-driven path, neither concurrent nor hot. Changelog fragment `changelog.d/5426-breach-operator-path.added.md` (by `mechanical-fixer`). No ADR, no ROADMAP change.
3. Verification: `dotnet build --configuration Release` with 0 warnings, `dotnet test` of the four flags, per-flag measurement and the CRAP table.

</details>
<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: Encina #5426, plan docs/plans/breach-operator-path-implementation-plan-5426.md, Phase 4 (PR-4, after the others merge).
TASK: Document the operator path and add the two justification files.
KEY RULES: follow .claude/skills/encina-docs/SKILL.md; English only; every identifier exists in src/; no hand-typed coverage figures; justification format of AGENTS.md section 9.
REFERENCE FILES: src/Encina.Compliance.BreachNotification/README.md, docs/features/breach-notification.md
```

</details>

## Research

### Relevant Standards & Specifications

| Standard | Relevance |
|---|---|
| GDPR Art. 33(1), 33(2), 33(4), 33(5), Art. 34 | 72 hours from awareness; the processor tells the controller (assignment, D2); phased information; documentation; communication to data subjects |
| SPEC-002 DEC-006, REQ-019 | Compliance gates fail closed |
| ADR-050, ADR-058 D17, ADR-062, ADR-018 | Required operation audit, write-ahead audit, error categories, cross-cutting check |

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
| `Encina.Compliance.BreachNotification` (operator path) | 53400-53449 | Recommended D26 B; ids 53400-53405 used. 52350-53399 are claimed by other plans and the registry reserves up to 52349; 8792-8799, 8708 and #5353's ids stay untouched; `git branch -r --list "origin/docs/*"` shows no competing branch |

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
| `Diagnostics/BreachNotificationDiagnostics.cs` | 80 | 0 | 0 | 0 | Counter and span creation are unit-driven; static members take no parameters to guard |
| `ServiceCollectionExtensions.cs` | 85 | 40 | 0 | 0 | DI tests build the provider in both orders; guard reaches the null checks; no contract surface |

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Production (gate, interface, service, errors, log messages, diagnostics, extensions, csproj) | 8 | PR-1 and PR-2 |
| Event ID registration (ranges, registry, test map) | 3 | PR-1 |
| `PublicAPI.Unshipped.txt`, manifest, changelog fragment | 3 | PublicAPI and manifest edited in PR-1 to PR-3 |
| Tests (unit, registration, guard, contract, integration) | 8 | PR-1 to PR-3 |
| Documentation and justifications | 4 | PR-4 |

### Pull Request Split

New files: `src/Encina.Compliance.BreachNotification/Services/BreachOperatorGate.cs`, `src/Encina.Compliance.BreachNotification/Abstractions/IBreachOperatorService.cs`, `src/Encina.Compliance.BreachNotification/Services/DefaultBreachOperatorService.cs`, `src/Encina.Compliance.BreachNotification/BreachOperatorOptions.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachOperatorGateTests.cs`, `tests/Encina.GuardTests/Compliance/BreachNotification/BreachOperatorGateGuardTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/DefaultBreachOperatorServiceTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachOperatorRegistrationTests.cs`, `tests/Encina.GuardTests/Compliance/BreachNotification/BreachOperatorServiceGuardTests.cs`, `tests/Encina.ContractTests/Compliance/BreachNotification/BreachOperatorServiceContractTests.cs`, `tests/Encina.IntegrationTests/Compliance/BreachNotification/BreachOperatorIntegrationTests.cs`, `tests/Encina.LoadTests/Compliance/BreachNotification/BreachOperator.md`, `tests/Encina.BenchmarkTests/Compliance/BreachNotification/BreachOperator.md`, `changelog.d/5426-breach-operator-path.added.md`

New types: `BreachOperatorGate`, `IBreachOperatorService`, `DefaultBreachOperatorService`, `BreachOperatorOptions`

| PR | Files | Lines |
|----|-------|-------|
| Plan | `docs/plans/breach-operator-path-implementation-plan-5426.md` | 450 |
| PR-1 | `src/Encina.Compliance.BreachNotification/Services/BreachOperatorGate.cs`, `src/Encina.Compliance.BreachNotification/BreachNotificationErrors.cs`, `src/Encina.Compliance.BreachNotification/Diagnostics/BreachNotificationLogMessages.cs`, `src/Encina.Compliance.BreachNotification/Diagnostics/BreachNotificationDiagnostics.cs`, `src/Encina.Compliance.BreachNotification/Encina.Compliance.BreachNotification.csproj`, `src/Encina.Compliance.BreachNotification/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.BreachNotification.json`, `src/Encina/Diagnostics/EventIdRanges.cs`, `docs/engineering/eventid-block-registry.md`, `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachOperatorGateTests.cs`, `tests/Encina.GuardTests/Compliance/BreachNotification/BreachOperatorGateGuardTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachNotificationErrorsTests.cs` | 900 |
| PR-2 | `src/Encina.Compliance.BreachNotification/Abstractions/IBreachOperatorService.cs`, `src/Encina.Compliance.BreachNotification/Services/DefaultBreachOperatorService.cs`, `src/Encina.Compliance.BreachNotification/ServiceCollectionExtensions.cs`, `src/Encina.Compliance.BreachNotification/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.BreachNotification.json`, `tests/Encina.UnitTests/Compliance/BreachNotification/DefaultBreachOperatorServiceTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachOperatorRegistrationTests.cs`, `tests/Encina.GuardTests/Compliance/BreachNotification/BreachOperatorServiceGuardTests.cs`, `tests/Encina.ContractTests/Compliance/BreachNotification/BreachOperatorServiceContractTests.cs`, `tests/Encina.IntegrationTests/Compliance/BreachNotification/BreachOperatorIntegrationTests.cs` | 1300 |
| PR-3 (if D2 is A or C) | `src/Encina.Compliance.BreachNotification/Events/BreachNotificationEvents.cs`, `src/Encina.Compliance.BreachNotification/Aggregates/BreachAggregate.cs`, `src/Encina.Compliance.BreachNotification/ReadModels/BreachProjection.cs`, `src/Encina.Compliance.BreachNotification/Abstractions/IBreachOperatorService.cs`, `src/Encina.Compliance.BreachNotification/Services/DefaultBreachOperatorService.cs`, `src/Encina.Compliance.BreachNotification/Diagnostics/BreachNotificationLogMessages.cs`, `src/Encina.Compliance.BreachNotification/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.BreachNotification.json`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachAggregateTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachProjectionTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/DefaultBreachOperatorServiceTests.cs`, `tests/Encina.GuardTests/Compliance/BreachNotification/BreachOperatorServiceGuardTests.cs`, `tests/Encina.IntegrationTests/Compliance/BreachNotification/BreachOperatorIntegrationTests.cs` | 900 |
| PR-4 | `src/Encina.Compliance.BreachNotification/README.md`, `docs/features/breach-notification.md`, `tests/Encina.LoadTests/Compliance/BreachNotification/BreachOperator.md`, `tests/Encina.BenchmarkTests/Compliance/BreachNotification/BreachOperator.md`, `changelog.d/5426-breach-operator-path.added.md` | 350 |

## Combined AI Agent Prompts

<details>
<summary>Combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina (pre-1.0, .NET 10, C# 14). Issue #5426: an audited operator path for breaches that BreachNotification recorded with a null tenant. Package src/Encina.Compliance.BreachNotification (Marten on PostgreSQL only; no 10-provider matrix).
IMPLEMENTATION OVERVIEW: (1) BreachOperatorGate: identity, the single HasOperatorPermission (the seam of #3748 D3, never a second one), bounded non-blank reason, write-ahead IOperationAuditStore entry, all fail closed; (2) IBreachOperatorService reaching only null-tenant breaches (a tenant-owned id returns breach.not_found), registered with IBreachNotificationService; (3) optional audited assignment if the maintainer chose it; (4) docs and justification files.
KEY PATTERNS: Either<EncinaError,T>, a Left is returned never swallowed; EncinaError.Message never reaches logs; the reason lives only in the audit entry; TimeProvider; ids 53400-53449; no cache (#5413); the strict tenant service is not changed; recommended options of the Dilemmas apply only until the maintainer answers; guard tests only in tests/Encina.GuardTests; per-flag targets of the plan; CRAP check.
REFERENCE FILES: docs/plans/breach-operator-path-implementation-plan-5426.md, src/Encina.Compliance.BreachNotification/Services/DefaultBreachNotificationService.cs, src/Encina.Security.Audit/Abstractions/IOperationAuditStore.cs
```

</details>

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | No cache on operator reads (S13); #5413 removes the service's cache |
| 2 | OpenTelemetry | ✅ | T2: counter and span; no tenant, reason or user id on tags |
| 3 | Structured Logging | ✅ | D26: ids 53400-53449 |
| 4 | Health Checks | ❌ | No new dependency; the existing check still sees null-tenant breaches (S11) |
| 5 | Validation | ✅ | S2, D7: reason non-blank and bounded; field `Validation` (S5) |
| 6 | Resilience | ❌ | No new external system; Marten resilience is the opt-in of #764 |
| 7 | Distributed Locks | ❌ | Concurrent writes rely on the aggregate stream version; Phase 2 verifies how Marten appends (the repository surface shows no version token) |
| 8 | Transactions | ✅ | The audit entry and the stream are two stores: "written before" is ordering, not atomicity; a crash after the audit write leaves an entry without an operation, the safe side |
| 9 | Idempotency | ❌ | Transitions are checked by the aggregate; a repeat returns `breach.invalid_state_transition` |
| 10 | Multi-Tenancy | ✅ | The subject: only null-tenant breaches; D19 for an ambient tenant; assignment per D28 |
| 11 | Module Isolation | ❌ | The module id is recorded per #5324 D2; the path is scoped by tenant |
| 12 | Audit Trail | ✅ | S3, S9, D10: `IOperationAuditStore`, one entry per call with the reason; read audit is the recorded gap of D10 |

## Prerequisites & Dependencies

| Prerequisite | State | Effect |
|---|---|---|
| #5413, #5414, strict matching of #5358 PR 2 | Open | PR-1 starts after them; same files; the path must merge before #5358 closes |
| #3748 D3 and D13 | Open, `needs-decision` | Blocks PR-1 (no stub, no local fallback) |
| #5353, #4007 SC-5 | Open | No file overlap; the old range moves, this one does not |

### Risks

| Risk | Mitigation |
|---|---|
| #2390 can lose the null-tenant breach before it exists; the Marten LINQ provider may mishandle `TenantId == null` | #2390 is its own issue and the integration test seeds the breach directly; the null query is proven in PR-2's integration test, not assumed |
| This path and #3748 diverge | One seam, one reason bound (D7), one answer for D4 and D19 |

## Next Steps

1. Commit this plan, open its pull request and link it from #5426; #5358 stays open until PR-2 (and PR-3 if chosen) merge.
2. When work starts, ask the maintainer the Dilemmas, D3 and D4 first (shared with #3748), then D1, D2, D17, D18, D19, D20, D26; record each answer in `## Maintainer Decisions`. Brief PR-1 only when the seam of #3748 D3 is on `main`.
