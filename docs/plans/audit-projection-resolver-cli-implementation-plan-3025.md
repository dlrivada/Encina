# Implementation Plan: operator commands for `IAuditProjectionResolver` (CLI)

> **Issue**: [#3025](https://github.com/dlrivada/Encina/issues/3025) (parent [#2770](https://github.com/dlrivada/Encina/issues/2770))
> **Type**: Feature
> **Complexity**: Medium (2 PRs, one package)
> **Estimated Scope**: about 1,700 changed lines, 18 files
> **Blocked by**: [#3049](https://github.com/dlrivada/Encina/issues/3049) (PR 4d, the registered resolver, and PRs 3b and 5), [#2983](https://github.com/dlrivada/Encina/issues/2983) (command host and contract), and, if choice 7 is answered A, the platform-operator permission of [#2972](https://github.com/dlrivada/Encina/issues/2972) D22 (c) (no issue delivers it yet: the orchestrator assigns it to #2983 or to a #2972 implementation issue before PR 1 is briefed)

---

## Summary

An operator runs the operations of `IAuditProjectionResolver` from a terminal. Per ADR-058 (D2 = D + E, D7 = a) and the maintainer decision recorded on #3025 (2026-10-29, confirmed 2026-10-30), the commands are not standalone code in `Encina.Cli`: `Encina.Audit.Marten` contributes them through DI, the application's command host runs them with the application's own container, and the `encina` global tool forwards the call. `Encina.Cli` needs no change in this plan; the forwarding is #2983.

**What it implements**

- A command that records a resolution (dry run through `PreviewAsync`, execution through `RecordAsync`), for every kind: `Unreadable`, `Shredded`, `Expired`, `Excluded`, `Withdrawn`.
- A command that shows the effective resolution of an event field (`GetAsync`) and a command that lists the history of an event (`ListAsync`).
- Registration, tests and the runbook section.

**Names.** The command contract does not exist yet: `IEncinaCommand` and `AddEncinaCommand<T>()` are the illustrative names of ADR-058, fixed by the #2983 plan. `IAuditProjectionResolver`, `AuditResolutionItem`, `AuditResolutionBatch`, `AuditResolutionApplyMode` and `AuditResolutionLimits` are the planned types of the [#3049 plan](audit-projection-resolver-implementation-plan-3049.md) (phases 4a to 4d); they are not on `main` today. The class names of this plan are proposals.

**Shared pieces.** This plan owns the three audit resolution command classes. The remote exposure plan ([#3024](https://github.com/dlrivada/Encina/issues/3024)) reuses them and adds only the remote declaration. Order: #3049 (including 3b and 5), #2983, the #2972 platform-operator permission if choice 7 is answered A, then this plan, then #3024.

**Contradiction with the issue text.** The issue body says that an identical repeated resolution returns the existing result (Cross-Cutting row 9) and that concurrent resolutions are serialised by a deterministic document id (row 7). The maintainer's later decision [#3049](https://github.com/dlrivada/Encina/issues/3049) D14 = D (2026-11-04) says the opposite: a repeated resolution is recorded again and the latest wins. This plan follows D14. Reconciling the issue text is the maintainer's call (see Next Steps).

**Resume.** A hosted daemon retries a paused shard by itself; a standalone daemon never does, so the operator must restart it (`docs/features/audit-marten.md`). [#3341](https://github.com/dlrivada/Encina/issues/3341) keeps its Dilemma D19 open, whose option (a) would add the resume command to #3024 and #3025.

**Provider category**: none of the database matrix; Marten event sourcing only. **Affected packages**: `Encina.Audit.Marten`; tests in the unit, guard, contract and integration projects.

**Milestone note.** #3025 is in v0.14.0 while its blocker #2983 is in v0.18.0; the orchestrator aligns the milestones.

---

## Design Choices

Choices 1, 4, 5 and 6 are Settled, choice 8 is Trivial, choices 2, 3 and 7 are Dilemmas left to the maintainer.

<details>
<summary><strong>1. Where the commands run</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Commands contributed by the module and run in the application's command host** | The application's store, encryption settings and identity apply; no second configuration | Blocked by #2983 |
| B) A standalone `Encina.Cli` command with a PostgreSQL connection string | Works without the application's code | Holds a connection string, rebuilds store and encryption setup, no application identity |

### Chosen Option: **A — module commands in the application host**

### Rationale

- Decided before this plan; the screen of 2026-10-29 settled it by rule and the maintainer confirmed it.

**Class:** Settled
**Settled by:** ADR-058 D2 (D + E), D7 (a) and D14 (d); maintainer confirmation of 2026-10-30 on #3025

</details>

<details>
<summary><strong>2. Package that holds the command classes</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Encina.Audit.Marten` itself (folder `Commands/`), registered by `AddEncinaAuditMarten`** | One package; the commands exist exactly when the resolver does | `Encina.Audit.Marten` references the contract package of #2983, including whatever it carries |
| B) A satellite package (for example `Encina.Audit.Marten.Commands`) with its own `AddEncina*` method | An application that never runs commands takes nothing extra | One more package, README, manifest and PublicAPI files |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- It depends on the open package-shape question D9 of #2983. A wins when the contract package carries no command-line library; B wins when it does (AGENTS.md section 1, pay-for-what-you-use). The phases below are written for A; under B the five command and registration files move to the satellite and the PR is split again at brief time.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Subcommand shape</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One subcommand per kind (`unreadable`, `shredded`, `expired`, `excluded`, `withdrawn`), each accepting one or more `--event` values that form one batch** | The required references of each kind are required arguments; one call can resolve many events of the same cause | Five subcommands to document; a batch of mixed kinds needs several calls |
| B) One `record` subcommand reading a batch file with mixed kinds | One atomic batch of any shape | The file format is a new contract to validate and document |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- The issue proposes one subcommand per kind. B wins when one incident mixes kinds and must be written atomically.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Dry run and execution map to <code>PreviewAsync</code> and <code>RecordAsync</code></strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Without explicit confirmation the record command calls `PreviewAsync` and writes nothing; with confirmation it calls `RecordAsync` with `AuditResolutionApplyMode.AllOrNothing`; `ValidSubsetOnly` needs its own explicit flag** | Uses the resolver's own validation step; no second dry-run implementation | Two calls when the operator previews first |
| B) Execute directly and treat validation failures as the preview | One call | A mutating command that writes by default |

### Chosen Option: **A**

### Rationale

- ADR-058 D10 requires dry run by default. How the flag and the confirmation are expressed belongs to the #2983 contract; the call mapping holds whatever it chooses.
- `AuditResolutionApplyMode.ValidSubsetOnly` is never the default (#3049, D15 = E).

**Class:** Settled
**Settled by:** ADR-058 D10; maintainer decision D15 = E on #3049

</details>

<details>
<summary><strong>5. Identity, permission and audit</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The command reads no identity option: the host establishes the ambient request context from the authenticated login and the resolver denies when there is none or the permission is missing; the resolver writes the resolution audit entries and the host writes the command audit** | One gate and one actor source; the command cannot mint an identity; fail closed | Requires the host to populate `RequestIdentity.Permissions` |
| B) A `--user` option, or `IRequestContextScopeFactory.RunAsServiceAsync` inside the command | Works without a login | Forgeable actor; bypasses the login of ADR-058 D14 |

### Chosen Option: **A**

### Rationale

- A missing or anonymous identity returns `audit.marten.resolution_principal_required`; a missing permission (`audit:resolve`, `MartenOperationAuditOptions.ResolutionPermission`) returns `audit.marten.resolution_forbidden`; both are audited as `Denied` by the resolver.
- The command never calls `RunAsServiceAsync`; unattended automation logs in with its own client credentials at host level.
- The `show` and `list` commands declare that they read personal data, so the host records them in the read audit when it is enabled.
- If the #2983 contract requires permission metadata per command (#2972 D13 and threat T-15), every command declares the configured `ResolutionPermission` (planned in #3049 phase 4c, not on `main`) and the contract tests assert it. If the contract only takes constant permission names, stop and report.

**Class:** Settled
**Settled by:** ADR-058 D14, D15, D17, D19; maintainer decision D13 = C on #3049; AGENTS.md section 3 (fail closed)

</details>

<details>
<summary><strong>6. What the command prints and logs</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Error codes, item index, ids, kinds, fields, sequence and timestamps only; never `EncinaError.Message`, never the reason; no new `[LoggerMessage]`** | Nothing sensitive reaches a terminal log or the application log; the resolver already logs by code | An operator reads the runbook for the meaning of a code |
| B) Print error messages | Friendlier | `EncinaError.Message` can carry personal data |

### Chosen Option: **A**

### Rationale

- A rejected batch (`audit.marten.resolution_batch_rejected`, added by #3049 phase 4b) prints the index-to-code report of the error details.
- The list of the Chosen Option is closed: `ResolvedBy` and the erasure and retention actors are not printed. They stay in the resolution documents and the audit trail.

**Class:** Settled
**Settled by:** AGENTS.md section 3; ADR-058 D23 (code only on the terminal)

</details>

<details>
<summary><strong>7. Tenant scoping</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Platform-scoped: with `Encina.MultiTenancyMarker` registered, the commands require the distinct platform-operator permission of #2972 D22 (c) besides `audit:resolve`, with the mandatory reason; without the marker, `audit:resolve` is enough** | Matches the resolver, whose shard is global across tenants (#3049 choice 11); no change to the resolver API | One permission grants resolutions for every tenant |
| B) Tenant-scoped: `--tenant` is required and every event's tenant must equal it before the resolver is called | Least privilege per tenant | The resolver exposes no tenant of an unresolved event; needs a new resolver operation and a change to the #3049 API |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- Both options fail closed: a missing tenant context or permission denies, and neither has an opt-out. A wins while the operator of the audit pipeline is a platform role; B wins when a tenant's own operator must resolve its events.
- Under A, D22 (c) requires a mandatory reason per platform-wide use, so `show` and `list` take `--reason` too and the host records it.
- The platform-operator permission is not implemented and no issue delivers it yet; if it does not exist when this PR starts, the PR stops and reports (it does not invent one).

**Class:** Dilemma

</details>

<details>
<summary><strong>8. Registration</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The module's own `AddEncina*` method registers the commands with the #2983 registration method (`AddEncinaAuditMarten` under choice 2 option A); they are inert unless the host enables command mode; a DI test builds the provider with `ValidateOnBuild` and `ValidateScopes`** | One call; the commands exist when the module does | Commands are constructed from the container even in a host that never uses them |
| B) A separate opt-in flag on the options | Explicit | A second switch on top of the command-mode opt-in |

### Chosen Option: **A**

### Rationale

- ADR-058 D7 says each module contributes its commands from its own `AddEncina*` method and D8 that only registered modules contribute. Registration uses `TryAddEnumerable` semantics so calling the method twice does not duplicate a command (Microsoft DI keeps every `AddScoped<IContract, T>` registration, so a plain `Add` would).
- Under choice 2 option B the satellite's own `AddEncina*` method plays this role.

**Class:** Trivial
**Settled by:** ADR-058 D7 and D8; AGENTS.md section 3 (registration completeness)

</details>

---

## Implementation Phases

Command surface (proposal; group and verb names follow the naming outcome of #2983):

```text
audit resolution unreadable --trail operation|read --event <guid>... --field <name|all> --reason <text>
audit resolution shredded   ... --erasure-request <id> --erasure-requested-at <utc> --erasure-actor <id>
audit resolution expired    ... --retention-policy <id> --retention-cutoff <utc> --retention-executed-at <utc> --retention-actor <id>
audit resolution excluded   --trail ... --event <guid>... --reason <text>
audit resolution withdrawn  --trail ... --event <guid>... --field ... --reason <text>
audit resolution show       --trail ... --event <guid> --field ...
audit resolution list       --trail ... --event <guid>
```

Under choice 7 option A, `show` and `list` also require `--reason <text>`, as every other command does.

The reference arguments mirror `ErasureReference` and `RetentionReference` (`src/Encina.Audit.Marten/Crypto/`); the exact names are read from those records at brief time. The output states that recording does not restart a paused shard: a hosted daemon retries it by itself, a standalone daemon never does and must be restarted by the operator (spike [#3026](https://github.com/dlrivada/Encina/issues/3026)); a resume command is open in [#3341](https://github.com/dlrivada/Encina/issues/3341).

### Phase 1: Commands, registration and tests (PR 1)

> **Goal**: The commands exist, are registered and proven against real Marten. **Size**: 13 files, about 1,350 lines. `Refs #3025`.

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.Audit.Marten/Commands/AuditResolutionCommandInput.cs` (`internal static`, namespace `Encina.Audit.Marten.Commands`): pure parsing of arguments into `AuditResolutionItem` values and an `AuditResolutionBatch`; invalid trail, field, guid or date gives an `Either` `Left` with a code (the resolver validates the rest).
2. `Commands/AuditResolutionRecordCommand.cs` (`internal sealed`, implements the #2983 contract): depends on `IAuditProjectionResolver`; mutating; dry run calls `PreviewAsync`, confirmed run calls `RecordAsync`.
3. `Commands/AuditResolutionReadCommands.cs`: the `show` and `list` commands (`GetAsync`, `ListAsync`); read-only; both declare personal-data reads.
4. `ServiceCollectionExtensions.cs`: register the commands (choice 8).
5. `Encina.Audit.Marten.csproj`: reference to the contract package of #2983.
6. `.github/coverage-manifest/Encina.Audit.Marten.json` (per-file targets below).
7. Tests: `tests/Encina.UnitTests/AuditMarten/AuditResolutionCommandInputTests.cs`, `AuditResolutionCommandTests.cs` (dry run writes nothing, confirmed run records, every `Left` code, rejected batch report, output holds no message and no reason); `tests/Encina.UnitTests/AuditMarten/ServiceCollectionExtensionsTests.cs` (extended: `ValidateOnBuild`, `ValidateScopes`, no duplicate on double call); `tests/Encina.GuardTests/AuditMarten/AuditResolutionCommandGuardTests.cs`; `tests/Encina.ContractTests/AuditMarten/AuditResolutionCommandContractTests.cs` (instantiates the commands and checks the contract metadata: mutating flag, personal-data flag, no remote declaration yet); `tests/Encina.IntegrationTests/Infrastructure/Marten/Audit/AuditResolutionCommandIntegrationTests.cs` (the commands resolved from the host container, real Marten through `[Collection(MartenCollection.Name)]`: pause on a poison event, record, restart, read model shows the label; anonymous run is denied and audited). Under choice 7 option A the unit and integration tests also cover the refusal of `record`, `show` and `list` without the platform-operator permission or without a reason.
8. `changelog.d/3025-audit-resolution-commands.added.md` (`mechanical-fixer`).

The commands are `internal`, so there is no `PublicAPI` line.

Per-file targets, set in this PR with the tests above:

| File | unit | guard | contract | property | integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `Commands/AuditResolutionCommandInput.cs` | 95 | 20 | 0 | 0 | 30 | Unit tests reach all branches; guard tests reach only the argument checks and early returns of the parser, a small part of the file (raise to what they reach); contract tests do not call the parser; integration only the valid paths it runs. |
| `Commands/AuditResolutionRecordCommand.cs` | 90 | 25 | 10 | 0 | 70 | Unit tests cover dry run, execute and every `Left`; guard tests the constructor and null inputs; contract tests construct the command and read its metadata; integration runs the record path. |
| `Commands/AuditResolutionReadCommands.cs` | 90 | 25 | 10 | 0 | 60 | Same split; integration reads back the recorded resolutions. |
| `ServiceCollectionExtensions.cs` | 85 | 4 | 0 | 0 | 75 | The current manifest numbers; the added registration lines are covered by the DI and integration tests; contract tests do not exercise registration. |

Property is 0 everywhere: there is no complex logic in the command layer.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Issue #3025, plan docs/plans/audit-projection-resolver-cli-implementation-plan-3025.md. Requires #3049 phases 3b, 4a-4d and 5 merged (projections apply resolutions, IAuditProjectionResolver registered, resolver telemetry), #2983 merged (command contract and host) and, if choice 7 is answered A, the #2972 platform-operator permission. Verify on main before editing; if any is missing, stop and report.
TASK: Add the audit resolution commands in src/Encina.Audit.Marten/Commands/ (record with dry run through PreviewAsync and execution through RecordAsync AllOrNothing; show; list), register them in AddEncinaAuditMarten, and add unit, guard, contract, DI and integration tests plus the coverage manifest entries of the plan.
KEY RULES: apply the maintainer's answers to the plan's Dilemmas (package, subcommand shape, tenant scoping); the actor comes only from the ambient context set by the host; output and logs carry codes and ids only, never EncinaError.Message or the reason; dry run by default (ADR-058 D10); Either everywhere; CancellationToken; CRAP <= 10; max 15 files and 1500 lines; do not invent contract types, use those of #2983.
REFERENCE FILES: docs/plans/audit-projection-resolver-implementation-plan-3049.md, src/Encina.Audit.Marten/ServiceCollectionExtensions.cs, src/Encina.Audit.Marten/MartenAuditErrors.cs, docs/architecture/adr/058-encina-cli-command-architecture.md, tests/Encina.IntegrationTests/Infrastructure/Marten/Audit/AuditProjectionUnreadableEventIntegrationTests.cs
```

</details>

### Phase 2: Documentation and justifications (PR 2)

> **Goal**: The runbook and the justification files. **Size**: 5 files, about 350 lines. `Fixes #3025`.

<details>
<summary><strong>Tasks</strong></summary>

1. `docs/features/audit-marten.md` (`docs-writer`): a how-to "Resolve an unreadable audit event from the command line" under the section "Recover from an unreadable audit event": login, dry run, record, check, restart behaviour; the permissions; cite coverage only through `cov:` markers.
2. `src/Encina.Audit.Marten/README.md`: mention the commands and the opt-in of the command host.
3. `tests/Encina.LoadTests/AuditMarten/AuditResolutionCommands.md` and `tests/Encina.BenchmarkTests/AuditMarten/AuditResolutionCommands.md`: justification files with the headings of AGENTS.md section 9 (operator command, not concurrent, not a hot path).
4. `docs/INVENTORY.md` if it lists the package files. `ROADMAP.md` is not affected.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: Issue #3025, plan Phase 2; the commands of Phase 1 are merged.
TASK: Document the commands in docs/features/audit-marten.md and the package README and add the Load and Benchmark justification files.
KEY RULES: every identifier and command name must exist in src/; one Diataxis quadrant per section; no hand-typed coverage figures; delegate pages to docs-writer.
REFERENCE FILES: docs/features/audit-marten.md, src/Encina.Audit.Marten/README.md, .claude/skills/encina-docs/SKILL.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard | Section | Requirement used here |
|----------|---------|-----------------------|
| ADR-058 | D2, D7, D10, D13-D19, D23 | Module commands in the application host; dry run; fail closed; audit; codes only |
| GDPR | Art. 5(1)(c), 5(2) | Data minimisation of output; accountability of each resolution |
| ADR-020 / ADR-006 | temporal crypto-shredding / ROP | Resolutions apply to unreadable events; `Either` results |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `AddEncinaAuditMarten` | `src/Encina.Audit.Marten/ServiceCollectionExtensions.cs` | Registers the commands |
| `MartenAuditErrors` codes | `src/Encina.Audit.Marten/MartenAuditErrors.cs` | `resolution_principal_required`, `resolution_forbidden`, `invalid_resolution_reason`, `resolution_event_not_found`, `invalid_resolution_field` |
| `RequestIdentity.Permissions`, `IRequestContextAccessor` | `src/Encina/Identity/`, `src/Encina/Abstractions/` | Established by the host, read by the resolver |
| `MultiTenancyMarker` | `src/Encina/Abstractions/MultiTenancyMarker.cs` | Choice 7 |
| `ErasureReference`, `RetentionReference` | `src/Encina.Audit.Marten/Crypto/` | Arguments of the `shredded` and `expired` subcommands |
| Marten integration fixture | `tests/Encina.IntegrationTests/Infrastructure/Marten/Fixtures/MartenFixture.cs` | Integration tests |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Audit.Marten` | none | No new log message: the resolver and the command host log. No range is claimed |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Production | 5 | Three command files, registration, csproj |
| Tests | 6 | Four new test files, one new integration test, one extended DI test |
| Manifest and changelog | 2 | Coverage manifest and fragment |
| Docs and justifications | 5 | Runbook, README, two `.md`, INVENTORY |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10, C# 14, pre-1.0. Issue #3025: operator commands for IAuditProjectionResolver, plan docs/plans/audit-projection-resolver-cli-implementation-plan-3025.md. Prerequisites: #3049 (PR 4d) and #2983.
Also required: #3049 phases 3b and 5, and the #2972 platform-operator permission if choice 7 is answered A.
IMPLEMENTATION OVERVIEW: PR 1 adds the record, show and list commands to Encina.Audit.Marten, registers them and tests them (unit, guard, contract, integration); PR 2 adds runbook and justification files. Encina.Cli is not modified.
KEY PATTERNS: dry run by default; actor from the ambient context; codes only; Either; TryAddEnumerable-style registration; per-flag manifest targets; CRAP <= 10; max 15 files and 1500 lines per PR.
REFERENCE FILES: docs/plans/audit-projection-resolver-implementation-plan-3049.md, docs/architecture/adr/058-encina-cli-command-architecture.md, src/Encina.Audit.Marten/ServiceCollectionExtensions.cs, src/Encina.Audit.Marten/MartenAuditErrors.cs
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Resolutions are read only on the failure path; caching would break determinism. |
| 2 | OpenTelemetry | ✅ | The resolver's counters and activity (#3049 phase 5) and the host's instrumentation (#2983); no new instrument. |
| 3 | Structured Logging | ✅ | Resolver and host log by code; the commands add none. |
| 4 | Health Checks | ⏭️ | The paused-shard check is #3027. |
| 5 | Validation | ✅ | Argument parsing returns `Left`; the resolver validates the batch (PreviewAsync is the dry run). |
| 6 | Resilience | ❌ | One call to the application's own Marten store. |
| 7 | Distributed Locks | ❌ | Resolutions are append-only; no lock needed (#3049, D14 = D). |
| 8 | Transactions | ✅ | `RecordAsync` writes documents and audit entries in one commit; the command adds nothing. |
| 9 | Idempotency | ❌ | Deliberately none: a repeated decision is recorded again and the latest wins (#3049). |
| 10 | Multi-Tenancy | ✅ | Choice 7. |
| 11 | Module Isolation | ❌ | Audit entries and events carry no `ModuleId`. |
| 12 | Audit Trail | ✅ | Resolution entries from the resolver, command audit and read audit from the host (choice 5). |

---

## Prerequisites & Dependencies

| Item | Status | Effect |
|------|--------|--------|
| #3049 phases 3a to 4d | Phases 1, 2 and 2b merged (#3169, #3227, #3282) | The resolver is registered only in phase 4d |
| #3049 phases 3b and 5 | Open | 3b makes the projections apply resolutions (the restart test); 5 brings the resolver counters and logs (matrix rows 2 and 3). The 4a to 4d chain implies neither |
| #2983 command host and contract | Open, no plan on `main` | The contract names, naming rules and confirmation come from it; output and exit codes are its pending Dilemma D25 |
| #4735 / PR #4744 (error categories for Audit.Marten) | Merged | The existing resolution codes have categories; `resolution_batch_rejected` and `resolution_write_failed` do not exist yet, and #3049 names no category for them: phases 4b and 4c must declare them (`Validation`, ADR-062 R3; `Internal`, ADR-062 R4) |
| #2972 platform-operator permission | Decided (D22 = b + c), not implemented, no issue delivers it | Needed under choice 7 option A |

**Risks**: if the #2983 contract cannot declare a command mutating, personal-data reading, or require the platform-operator permission, stop and report instead of adding these concepts here.

---

## Next Steps

1. Review the plan; the orchestrator links it from #3025.
2. The maintainer answers choices 2, 3 and 7 when work starts, and decides how the issue body is reconciled with #3049 D14 (Cross-Cutting rows 7 and 9); the orchestrator edits the issue.
3. If choice 7 is answered A, the orchestrator assigns the platform-operator permission to an issue.
4. Start PR 1 after #3049 phases 3b, 4d and 5, #2983 and that permission merge, then PR 2, then #3024.
