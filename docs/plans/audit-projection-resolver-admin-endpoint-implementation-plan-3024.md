# Implementation Plan: remote administration of unreadable audit events (`IAuditProjectionResolver`)

> **Issue**: [#3024](https://github.com/dlrivada/Encina/issues/3024) (parent [#2770](https://github.com/dlrivada/Encina/issues/2770))
> **Type**: Feature
> **Complexity**: Low-Medium (2 PRs, one package)
> **Estimated Scope**: about 1,050 changed lines, 13 files
> **Blocked by**: [#3025](https://github.com/dlrivada/Encina/issues/3025), [#3049](https://github.com/dlrivada/Encina/issues/3049) (phase 4d, and phases 3b and 5), [#2983](https://github.com/dlrivada/Encina/issues/2983), the administration surface of [#2972](https://github.com/dlrivada/Encina/issues/2972)

---

## Summary

The issue was opened as "an admin endpoint". The maintainer decided on 2026-10-30 (option (c)) that there is **no bespoke endpoint**: the resolver is exposed as commands of the authenticated remote administration surface of #2972, which reads the same command catalogue as the console host (ADR-058 D2-E and D7). This plan therefore does not create `MapAuditResolutionEndpoints`, adds nothing to `Encina.AspNetCore` and creates no `Encina.Audit.Marten.AspNetCore` package.

**What it implements**

- The remote declaration (remotely invocable, category, per-command permission, mutating flag) on the three audit resolution command classes owned by the [#3025 plan](https://github.com/dlrivada/Encina/issues/3025) (`audit-projection-resolver-cli-implementation-plan-3025.md`).
- Integration tests that call them through the HTTP surface against real Marten, including the refusals.
- The runbook section for remote operation.

**Names.** `Encina.Admin` and `Encina.Admin.Http` are the packages decided in #2972 (D3 = b); no code and no implementation issue exists yet for them. `IEncinaCommand` is the illustrative name of ADR-058. The declaration attributes or members are fixed by the plans of the surface and of #2983; this plan names no type of theirs.

**Reads.** The resolver offers `GetAsync` (one event and field) and `ListAsync` (the history of one event of a trail). It has no trail-wide list, so the issue's "read routes for the resolutions of a trail" is read as `ListAsync`. A trail-wide list would be a new resolver operation and a new issue; this plan opens none, because no consumer of it is known.

**Resume.** Resuming a paused shard is not part of this plan. [#3341](https://github.com/dlrivada/Encina/issues/3341) keeps its Dilemma D19 open, whose option (a) would extend #3024 and #3025 with the resume command; if it is chosen, this plan is amended.

**Contradiction with the issue text.** The issue body says that an identical repeated resolution returns the existing result (Cross-Cutting row 9) and that concurrent resolutions are serialised by a deterministic document id (row 7). The maintainer's later decision [#3049](https://github.com/dlrivada/Encina/issues/3049) D14 = D (2026-11-04) says the opposite: a repeated resolution is recorded again and the latest wins. This plan follows D14. Reconciling the issue text is the maintainer's call; Phase 2 edits it.

**Provider category**: none of the database matrix; Marten only.

---

## Design Choices

Choices 1, 2, 4, 6 and 7 are Settled, choices 3 and 5 are Dilemmas left to the maintainer.

<details>
<summary><strong>1. Exposure mechanism: commands of the remote administration surface</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| A) A new package `Encina.Audit.Marten.AspNetCore` with its own route group | Small dependency graph | A second authorization, audit and tenant implementation |
| B) Route group inside `Encina.AspNetCore` | One ASP.NET Core package | Every consumer takes the Marten audit dependency |
| **C) Commands of the authenticated remote administration surface** | One authentication, authorization, audit, rate limit and tenant model | Blocked by the surface and by #2983 |

### Chosen Option: **C**

### Rationale

- Decided by the maintainer on 2026-10-30; the comments of #3024 record it.

**Class:** Settled
**Settled by:** maintainer decision of 2026-10-30 on #3024 (option (c)); ADR-058 D2-E

</details>

<details>
<summary><strong>2. Which commands are remotely invocable</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) All resolution commands: record (every kind, with its dry run), show and list** | Satisfies the acceptance criterion "every resolution kind and every read route is reachable" | `Excluded` can be requested remotely (reversible by a later resolution) |
| B) Read commands only | Smaller attack surface | Fails the acceptance criterion; the operator needs a shell to resolve |

### Chosen Option: **A**

### Rationale

- The surface exposes a command only when it declares itself remotely invocable (#2972 D7 = b, default no), so the declaration is explicit per command. Only GDPR erase is console-only in 1.0 (#2972 D7 (d)); resolutions are append-only and reversible by a later one (#3049, D14 and D17), so none of them is irreversible.
- #2972 D32 (a+) exposes only commands whose concurrency guard exists. Recording a resolution appends a new document in a total order (`Sequence`, then id; #3049 choice 5) and updates no row that a processor competes for, so there is no lost update to guard. If the surface plan reads D32 as requiring an explicit guard for every mutating command, stop and report.

**Class:** Settled
**Settled by:** acceptance criteria of #3024; maintainer decision D7 on #2972 (comment of 2026-11-04); decisions D14 = D and D17 = D on #3049

</details>

<details>
<summary><strong>3. Remote category of the read commands</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) All three commands in the compliance category** | Enabling the read-only category never exposes audit resolution data | An application cannot read resolutions remotely without also making the record command remotely reachable |
| B) Show and list in the read-only category, record in compliance | An application can expose the reads remotely while the record command stays unreachable remotely (console only) | Enabling read-only for dashboards also exposes audit resolution data (events, kinds, times); it separates no grant, because every resolver method requires `audit:resolve` |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- The categories are read-only, messaging operations and compliance (#2972 D7 (c)). The category only decides which commands are reachable remotely. There is no read-only grant: the resolver requires `audit:resolve` for `GetAsync` and `ListAsync` too (#3049, D13 = C), so a caller who may read may also record wherever the record command is reachable. A wins when audit data is treated as sensitive; B wins when an application wants remote reads but wants resolutions recorded only from the console.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Authorization, step-up and audit</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The command's declared permission is the configured `MartenOperationAuditOptions.ResolutionPermission` (planned in #3049 phase 4c, default `audit:resolve`); the surface adds its admin audience claim, step-up check for the mutating command and ABAC rules; the resolver checks the permission again** | Two independent gates; no new permission vocabulary | The surface must read the configured permission name |
| B) A separate surface permission per verb | Finer grant | The resolver still requires `audit:resolve` for reads too, so a read-only grant could not work |

### Chosen Option: **A**

### Rationale

- The surface fails closed (#2972 D9, the settled part): without authentication and authorization it refuses to start or denies. The mutating command requires the MFA/step-up claim of #2972 D15 (d). Denied attempts and dry runs of mutating commands are audited by the surface (#2972 D18), and the resolver audits each resolution and each denial.
- The permission is a configured value, not a compile-time constant. If the surface contract only takes constant permission names, stop and report.

**Class:** Settled
**Settled by:** maintainer decisions D13, D15, D18 on #2972 (2026-11-04); maintainer decision D13 = C on #3049; AGENTS.md section 3 (fail closed)

</details>

<details>
<summary><strong>5. Synchronous call or 202 operation for a batch</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Synchronous: the batch is one atomic transaction bounded by `AuditResolutionLimits.MaxBatchSize` (proposal 1,000) and the surface's time limit** | Matches the resolver's all-or-nothing contract; no operation store, no idempotency key | A large batch holds a request; a client timeout leaves the result to be read with `list` |
| B) 202 Accepted with an operation id and `Idempotency-Key` (the #2972 D31 shape for bulk retry and purge) | Safe retries for large batches | Needs the key store, which is decided in the #2609/#2610 plans; contradicts nothing in the resolver but adds state |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A repeated resolution is recorded again and the latest wins (#3049, D14), so a retry is harmless. A wins while batches stay small; B wins if `MaxBatchSize` proves slow.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Errors, statuses and what travels back</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The surface maps each error's `ErrorCategory` to the HTTP status and returns code, generic title and trace id; the report of a rejected batch is item index to code; never `EncinaError.Message`** | One protocol table; no message leaves the process | Every Audit.Marten resolution code must declare a category |
| B) A per-command status table in this package | No dependency on categories on the codes | A second mapping that drifts from ADR-062 |

### Chosen Option: **A**

### Rationale

- The existing codes already declare categories on `main` (#4735, PR #4744, merged): principal required `Unauthenticated`, forbidden `Forbidden`, event not found `NotFound`, invalid reason or field `Validation`.
- `resolution_batch_rejected` (#3049 phase 4b) and `resolution_write_failed` (phase 4c) do not exist yet, so #4735 could not assign them and the #3049 plan names no category. The PRs of those phases must declare them: `Validation` for the rejected batch (ADR-062 R3), `Internal` for the write failure (ADR-062 R4, store failures). This plan only tests the mapping; if the codes land without these categories, stop and report.
- The surface contract must be able to carry the index-to-code report of a rejected batch next to code, title and trace id. If it cannot, stop and report.

**Class:** Settled
**Settled by:** ADR-062 (R3, R4); AGENTS.md section 3; issue #4735

</details>

<details>
<summary><strong>7. Who owns routes and body limits</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) No route is mapped here: the surface derives routes from the catalogue and applies its request-body ceiling, rate limiter and TLS rule** | One implementation of #2972 D26, D27, D36 | The URL shape is not chosen by this package |
| B) Hand-written routes for audit resolution | Custom shape | Duplicates the surface |

### Chosen Option: **A**

### Rationale

- This row settles only that the surface owns the routes. Whether the resolution commands are platform-scoped or tenant-scoped is choice 7 of the #3025 plan, still a Dilemma; the remote call applies the same answer.
- If it is platform-scoped: #2972 D21 and D22 do not say which route a platform-wide command takes, so the surface's own plan fixes it. A tenant route segment would scope nothing there, so `record`, `show` and `list` all require the distinct platform-operator permission and a mandatory reason per use (D22 (c)).
- If it is tenant-scoped: the tenant travels as the route segment of D21 (opaque ids), is compared with the identity's tenant access and with the event's tenant, and a missing or inaccessible tenant answers as not found (#2972 T-26).

**Class:** Settled
**Settled by:** maintainer decisions D3, D26, D27, D36 on #2972 (2026-11-04)

</details>

---

## Implementation Phases

### Phase 1: Remote declaration and HTTP tests (PR 1)

> **Goal**: The commands are reachable through the surface and refused without the right identity. **Size**: 9 files (8 if the production csproj needs no change), about 750 lines. `Refs #3024`.

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.Audit.Marten/Commands/AuditResolutionRecordCommand.cs` and `AuditResolutionReadCommands.cs` (created by #3025): add the remote declaration (choices 2 to 4) with the mechanism of the surface contract.
2. `Encina.Audit.Marten.csproj` only if the declaration lives in a package not already referenced; if the surface packages must be referenced by `Encina.Audit.Marten`, stop and report (it would break pay-for-what-you-use).
3. Tests: `tests/Encina.UnitTests/AuditMarten/AuditResolutionCommandTests.cs` (extended: declaration values), `tests/Encina.ContractTests/AuditMarten/AuditResolutionCommandContractTests.cs` (extended: every command declares remote metadata, a mutating command declares step-up), `tests/Encina.IntegrationTests/Infrastructure/Marten/Audit/AuditResolutionAdminSurfaceIntegrationTests.cs` (host with `Encina.Admin.Http`, real Marten through `[Collection(MartenCollection.Name)]`: unauthenticated refused, missing `audit:resolve` refused and audited, missing admin audience refused, category not enabled refused, record with a missing or stale step-up claim refused, dry run writes nothing and is audited by the surface, `show` and `list` appear in the read audit, record applies after restart, a rejected batch and a `ValidSubsetOnly` run over HTTP, error responses carry codes only; tenant case per the answer to choice 7 of #3025: either an inaccessible or missing tenant answers exactly as not found, or a caller without the platform-operator permission or the reason is refused for record, show and list), `tests/Encina.IntegrationTests/Encina.IntegrationTests.csproj` (reference the surface packages).
4. `.github/coverage-manifest/Encina.Audit.Marten.json`: targets below.
5. `changelog.d/3024-audit-resolution-remote.added.md`.

| File | unit | guard | contract | property | integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `Commands/AuditResolutionRecordCommand.cs` | 90 | 25 | 10 | 0 | 85 | Unit, guard and contract as set by #3025; the HTTP record, rejected batch and subset cases raise integration. Property 0: no complex logic. |
| `Commands/AuditResolutionReadCommands.cs` | 90 | 25 | 10 | 0 | 80 | Same reason; both reads run over HTTP. |

The paths and the manifest follow option A of choice 2 of the #3025 plan (pending). Under option B the command files, the manifest and the csproj are those of the satellite package.

No new public method is expected; if one appears, its guard tests go in `tests/Encina.GuardTests/AuditMarten/AuditResolutionCommandGuardTests.cs` and it gets a PublicAPI line.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Issue #3024, plan docs/plans/audit-projection-resolver-admin-endpoint-implementation-plan-3024.md. Requires on main: #3025 phase 1 (the command classes), the administration surface packages of #2972 (Encina.Admin, Encina.Admin.Http), #3049 phases 3b, 4d and 5, and categories on resolution_batch_rejected and resolution_write_failed. If any is missing, stop and report.
TASK: Declare the audit resolution commands remotely invocable (category per the maintainer's answer to choice 3, permission = configured ResolutionPermission, record is mutating) and add the unit, contract and HTTP integration tests of the plan, with the coverage manifest entries and changelog fragment.
KEY RULES: map no route of your own; no ASP.NET Core reference in Encina.Audit.Marten; fail closed; responses and logs carry codes only; tenant ids opaque; CRAP <= 10; max 15 files and 1500 lines.
REFERENCE FILES: docs/plans/audit-projection-resolver-cli-implementation-plan-3025.md, docs/engineering/admin-surface-spike-2972.md, docs/architecture/adr/062-error-category-contract.md, tests/Encina.IntegrationTests/Infrastructure/Marten/Audit/AuditProjectionUnreadableEventIntegrationTests.cs
```

</details>

### Phase 2: Documentation and justifications (PR 2)

> **Goal**: The runbook says how to enable and use it. **Size**: 4 files, about 300 lines. `Fixes #3024`.

<details>
<summary><strong>Tasks</strong></summary>

1. `docs/features/audit-marten.md` (`docs-writer`): "Resolve an unreadable audit event remotely": enable the compliance category, the permissions and claims, dry run, record, read back; no hand-typed coverage figures.
2. `src/Encina.Audit.Marten/README.md`: one paragraph on remote operation.
3. `tests/Encina.LoadTests/AuditMarten/AuditResolutionRemote.md` and `tests/Encina.BenchmarkTests/AuditMarten/AuditResolutionRemote.md` with the headings of AGENTS.md section 9 (administrative path).
4. Propose the edit of the issue's stale text when closing (not a file of the PR): the new package alternatives, the route method, and Cross-Cutting rows 7 and 9, which #3049 D14 contradicts.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: Issue #3024, plan Phase 2; Phase 1 is merged.
TASK: Document remote resolution in docs/features/audit-marten.md and the README and add the two justification files.
KEY RULES: every option, category and permission named must exist in src/; docs through docs-writer; coverage only via cov markers.
REFERENCE FILES: docs/features/audit-marten.md, src/Encina.Audit.Marten/README.md, .claude/skills/encina-docs/SKILL.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard | Section | Requirement used here |
|----------|---------|-----------------------|
| ADR-058 | D2-E, D7, D14, D17 | Same catalogue and identity model; audit written ahead |
| ADR-062 | category to HTTP status | Choice 6 |
| SPEC-002 | REQ-019 | Fail closed by construction |
| GDPR | Art. 5(1)(c), 32 | Minimised responses; access control |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| Resolution commands | `src/Encina.Audit.Marten/Commands/` (created by #3025) | Remote declaration |
| `MartenAuditErrors` | `src/Encina.Audit.Marten/MartenAuditErrors.cs` | Codes returned remotely |
| Admin surface decisions | `docs/engineering/admin-surface-spike-2972.md` and the #2972 decision comments | Authorization, tenant, wire rules |
| Marten fixture | `tests/Encina.IntegrationTests/Infrastructure/Marten/Fixtures/MartenFixture.cs` | Integration tests |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Audit.Marten` | none | No new log message; the surface and the resolver log |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Production | 2-3 | Two command files, csproj only if needed |
| Tests | 4 | Unit, contract, integration, integration csproj |
| Manifest and changelog | 2 | |
| Docs and justifications | 4 | Runbook, README, two `.md` |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10, pre-1.0. Issue #3024: expose the audit resolution commands through the remote administration surface; no bespoke endpoint. Plan docs/plans/audit-projection-resolver-admin-endpoint-implementation-plan-3024.md.
IMPLEMENTATION OVERVIEW: PR 1 adds the remote declaration on the #3025 commands and HTTP integration tests; PR 2 adds the runbook and justifications. Order: #3049, #2983, the platform-operator permission of #2972 D22 (c) if choice 7 of #3025 is answered platform-scoped, #3025, the surface, this.
KEY PATTERNS: fail closed; surface owns routes, auth, tenant, rate limit and audit; codes only; per-flag manifest targets; CRAP <= 10.
REFERENCE FILES: docs/plans/audit-projection-resolver-cli-implementation-plan-3025.md, docs/plans/audit-projection-resolver-implementation-plan-3049.md, docs/engineering/admin-surface-spike-2972.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Resolutions must be current. |
| 2 | OpenTelemetry | ✅ | Resolver and surface instrumentation; none added. |
| 3 | Structured Logging | ✅ | Surface and resolver log by code; none added. |
| 4 | Health Checks | ⏭️ | Paused-shard check is #3027. |
| 5 | Validation | ✅ | Surface argument validation, resolver batch validation. |
| 6 | Resilience | ✅ | The surface's rate limiter and per-command time limit (#2972 D27). |
| 7 | Distributed Locks | ❌ | Append-only resolutions need none. |
| 8 | Transactions | ✅ | One atomic `RecordAsync` per call. |
| 9 | Idempotency | ❌ | A repeated resolution is recorded again and the latest wins (#3049); see choice 5. |
| 10 | Multi-Tenancy | ✅ | Scope per choice 7 of #3025 (pending); this plan fixes no route shape. |
| 11 | Module Isolation | ❌ | Audit entries carry no `ModuleId`. |
| 12 | Audit Trail | ✅ | Surface audit (dry runs, denials), resolver entries, read audit of show and list. |

---

## Prerequisites & Dependencies

| Item | Status | Effect |
|------|--------|--------|
| #3025 phase 1 | Planned | Owns the command classes |
| #3049 phase 4d | Open | The resolver |
| #3049 phases 3b and 5 | Open | 3b applies resolutions in the projections (the restart test); 5 brings the telemetry of matrix rows 2 and 3. Neither is implied by the 4a to 4d chain |
| #2983 | Open | The contract |
| #2972 surface implementation | Decisions taken; ADR and implementation issues not opened | `Encina.Admin` and `Encina.Admin.Http` must exist first |
| #4735 / PR #4744 | Merged | The existing resolution codes have categories; the two codes of phases 4b and 4c do not exist yet (choice 6) |
| Milestones | #3024 is v0.14.0, #2983 is v0.18.0 | The orchestrator aligns them |

---

## Next Steps

1. Review; the orchestrator links the plan from #3024 and opens the surface implementation issues after the #2972 ADR.
2. The maintainer answers choices 3 and 5 when work starts.
3. PR 1 after every prerequisite, then PR 2.
