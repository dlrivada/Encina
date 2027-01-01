# Implementation Plan: `test-obligations-assessor` agent: per-file, per-line, per-flag obligations verdicts

> **Issue**: [#2911](https://github.com/dlrivada/Encina/issues/2911)
> **Type**: Feature (AI development tooling; no library package)
> **Complexity**: Medium-High (6 phases, five pull requests plus per-package seeding, no `src/` code)
> **Estimated Scope**: ~1,900 lines of agent text, PowerShell and C# script, plus ~700 lines of hook and script tests, plus ~400 lines of documentation
> **Related**: #2890 (the deterministic tripwire that consumes the verdicts), #2840 and #2841 (the debts the verdicts make visible), EPIC #2845 (parent, measurement integrity), #1762 (justified per-flag targets), #1763 (rule (b) of the test auditor)
> **Not applicable sections of the plan prompt**: provider category, EventIds, per-file coverage targets for `src/` files and the CRAP gate. This feature adds no file under `src/`; each section says so with its reason.

---

## Summary

Create the agent `test-obligations-assessor` (Sonnet, high effort) that decides, for one file at a time, which test obligations apply per flag (unit, guard, contract, property, integration), whether a 0 is legitimate, and which demanding-and-realistic target and one-sentence justification each flag gets, including arguments about specific line ranges. It records its verdict inside the file's entry of `.github/coverage-manifest/{Package}.json`. The maintainer decided on 2026-10-26 (option D of #2890) that judgment goes to this agent and the deterministic part to a tripwire, so that "nobody can skip the agent and no verdict can silently go stale" ([decision comment on #2890](https://github.com/dlrivada/Encina/issues/2890)).

### What exists today (read on `origin/main` `e6d03e23d`, 2026-12-01)

| Item | Location | State |
|---|---|---|
| The assessor, its lessons file, a verdict schema | none | `Select-String` for `verdictDate`, `obligations verdict`, `obligations-assessor` over `.github/scripts`, `docs/testing`, `.claude/skills`, `.claude/agents` and `.claude/hooks` finds nothing |
| Per-file obligations model | `.github/scripts/coverage-report.cs:2638` (`record ManifestFileEntry`: `defaultTests`, `override`, `targets`, `justifications`) | Done (#1762); no verdict, no date, no assessor |
| Structural check of targets and justifications | `coverage-report.cs:449` (`FindJustificationProblems`), run by `--check-justifications` and by `--self-test` (`:1051`) in the CI step at `ci.yml:625-629` | Done; accepts any non-blank sentence |
| Deterministic zero classification, part (1) of the #2890 decision | `coverage-report.cs` `ZeroClassifier`, `--check-zeros` (`:728`), `--classify-zero` (`:670`) | Done and report-only unless `--enforce`; the header says wiring into CI is not done |
| Part (2) of the #2890 decision: a `src/` file with no verdict or a stale one fails CI | none | **Open**; it needs the verdict this plan defines |
| Agents, delegation table, hooks table | `.claude/agents/README.md` (agent table, "Delegation (mandatory)", "Hooks"), 15 agent files in `.claude/agents/`, lessons in `.claude/agents/lessons/` (8 files, `test-auditor.md` among them) | Done; the assessor is in none of them |
| The test stage that owns rule (b) | `.claude/agents/test-auditor.md` (Sonnet, medium; reads `.github/coverage-manifest/{Package}.json`; "analysis only"), `.claude/skills/issue-audit/SKILL.md:470` (rule (b)) | Done; rule (b) judges targets with no verdict to compare against |
| The spawn gates | `.claude/hooks/check-target-issue-template.ps1` (template and size gates, wired at `.claude/settings.json:85`), `block-worker-spawn.ps1:53-55` (allowlists: the `issue-worker` list does not hold the assessor), `enforce-path-ownership.ps1` (`manifest` category in `_repo-paths.ps1:143`), tests in `.claude/hooks/tests/Test-Hooks.ps1` (6,428 lines) | Done; none knows the assessor |
| Scale | 3,053 `.cs` files under `src/` (measured by a recursive listing without `obj` and `bin`), 3,053 manifest file entries, 951 with per-file targets, 223 per-file targets of 0 | Measured with `ConvertFrom-Json` over the 108 manifests |

### What this plan delivers

1. **PR-1**: the agent definition, its lessons file, the README rows, and the two hook rules that make the agent real (path ownership: it writes only the manifest and its report; spawn: the orchestrator may spawn it, no worker may).
2. **PR-2**: the verdict schema in `coverage-report.cs` (a `verdict` block per file entry), its structural validation inside `--check-justifications`, a report-only `--check-verdicts` (missing and stale verdicts, `--enforce` exits 1, `--files-from` limits it to the files of a pull request) and self-test fixtures.
3. **PR-3**: a brief gate: an `issue-worker` is not spawned on a brief that touches `src/` unless the brief records the assessor step.
4. **PR-4**: the skills (`worker-brief`, `issue-audit`, `pr-cycle`) and the `test-auditor` baseline.
5. **PR-5**: documentation (methodology page, ADR, `AI-DEVELOPMENT-MODEL.md`) and the changelog fragment.
6. **Seeding** (not a PR of this plan, one pull request per package, run by the assessor under the new brief rule): verdicts for the 223 zero targets first, as the issue asks.

Wiring `--check-verdicts --enforce` into the CI workflow is a `.github/workflows/*` change, which stays with the orchestrator, and turning it on is #2890's remainder (no Dilemma of this plan covers it). **Acceptance criterion 5 of the issue ("the tripwire of #2890 consumes the verdicts: a missing or stale verdict fails CI") is not met by this plan's pull requests**: they deliver the reader (`--check-verdicts`) and the schema check; the failing CI step is the workflow change plus #2890, deferred to them. Because criterion 5 stays open, the implementation pull requests of this plan say `Refs #2911`, never `Fixes #2911`; the issue closes with the pull request that wires the failing step.

- **Affected packages**: none of the library. Touched: `.claude/agents/`, `.claude/hooks/`, `.claude/skills/`, `.github/scripts/coverage-report.cs`, `.github/coverage-manifest/` (verdict blocks during seeding), `docs/testing/`, `docs/architecture/adr/`.
- **Provider category**: none (not applicable: no provider-dependent code; the 10-provider, caching, transport, lock and validation matrices do not apply).

---

## Design Choices

<details>
<summary><strong>1. Judgment by an agent plus a deterministic tripwire</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The agent judges, the tripwire (#2890) fails CI on a missing or stale verdict and on a zero that gained executable code** | Context-sensitive judgment (is this 0 legitimate, is 60 % demanding for this branching) with a syntax gate that never drifts | Two mechanisms to keep consistent |
| **B) A deterministic gate only (the closed construct list of `ZeroClassifier`)** | Reproducible, no agent cost | Cannot judge a target's height, only a zero's legitimacy |
| **C) An agent only** | One mechanism | Acts only when invoked and is not reproducible; nothing stops a skipped invocation |

### Chosen Option: **A, an agent plus a tripwire**

### Rationale

The maintainer chose it on 2026-10-26 (option D of #2890) after weighing exactly B and C.

**Class:** Settled
**Settled by:** the maintainer's decision comment of 2026-10-26 on #2890 (option D), #2911 body (Alternatives Considered item 1)

</details>

<details>
<summary><strong>2. Where a verdict is stored</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Inside the file's entry of `.github/coverage-manifest/{Package}.json`** | The manifest is already the source of per-file targets and justifications (`AGENTS.md` section 9); the tripwire and the `target-ratchet` job read one place; versioned in git (audit trail) | Manifests grow by one block per assessed file |
| **B) A separate verdict file per package or per file** | Manifests stay small | Two sources of truth for one target; the ratchet and `--check-justifications` would have to join them |

### Chosen Option: **A, in the manifest**

### Rationale

The decision text says "Its verdicts are recorded in the coverage manifest, where this issue's tripwire checks them", and `AGENTS.md` section 9 names the manifest as the place of targets and justifications.

**Class:** Settled
**Settled by:** the #2890 decision comment of 2026-10-26; `AGENTS.md` section 9 (obligations are justified in the package manifest)

</details>

<details>
<summary><strong>3. The assessor is never the author's party, and how that is enforced</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Only the orchestrator spawns the assessor: it is absent from the `issue-worker` allowlist of `block-worker-spawn.ps1` (line 55), and the assessor's own allowlist is empty, so no worker can start it. Residual, stated: a worker can still ask `mechanical-fixer` (in its allowlist, and the owner of manifest edits per `enforce-path-ownership.ps1:446-448`) to write a `verdict` block, and `FindVerdictProblems` can check only the `test-obligations-assessor/` prefix of `assessor`, so the property is self-attested like the `Obligations:` line; the checks that catch a forged block are the `adversarial-reviewer` and the PR reviewer comparing the run id with the usage ledger (`artifacts/agent-usage/ledger.csv`, git-ignored, so not a CI check)** | No worker can start the assessor; no new hook logic; the forgery path is named and reviewable | A forged block is detectable by review only |
| **B) The worker may spawn it and the hook compares agent identities** | The worker owns the sequence | The hook cannot tell an honest spawn from a worker that writes its own verdict text; more logic than A |

### Chosen Option: **A, orchestrator-only spawn with the residual stated**

### Rationale

The decision says the agent "always runs as a party distinct from the code's author". A makes the honest path the only path a worker can take and names the dishonest one; B wins if the maintainer wants a machine-checkable run id (then the verdict gains a signature written by the SubagentStop hook, a larger change). The `issue-worker` allowlist is `ci-diagnoser, mechanical-fixer, Explore, adversarial-reviewer, docs-writer, docs-reviewer, local-ai-standin` (`block-worker-spawn.ps1:55`) and a test in PR-1 asserts the assessor is not in it.

**Class:** Decided
**Decided by:** the maintainer on 2026-12-16 (see Maintainer Decisions)

</details>

<details>
<summary><strong>4. Shape of the verdict inside the manifest entry</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One `verdict` block per file entry (`assessor`, `verdictDate`, `sourceBlob`, `targetsFingerprint`, per-flag `notes` and `lines`); the numbers stay in the existing `targets` and `justifications` dictionaries** | The ratchet (`target-ratchet`) and `FindJustificationProblems` keep reading `targets` unchanged; one date per assessment, which is what the tripwire compares | A flag assessed on another day than the rest has no own date (the file is re-assessed whole) |
| **B) A verdict record per flag, repeating target, justification and date** | Per-flag dates and per-flag assessors | Target stored twice; the ratchet and the check would need to reconcile them; larger manifests |

### Chosen Option: **A, one block per file, numbers stay in `targets`**

### Rationale

A wins because the existing gates (`target-ratchet` in `ci-result`, `--check-justifications`) read `targets` and `justifications` and must not learn a second place. B wins if flags are assessed by different runs on different days and the tripwire must judge each flag alone. The block carries: `assessor` (`test-obligations-assessor/<run id>`), `verdictDate` (yyyy-MM-dd, informative), `sourceBlob` (see choice 5), `targetsFingerprint` (SHA-256 of the canonical JSON of the entry's `targets` and `justifications` when it was assessed, so a verdict is bound to the numbers it judged and not only to the source), `flags` (per flag, a closed `construct` when a 0 relies on the exempt list, and `lines`: a list of `{ "range": "120-168", "direction": "raise" | "lower", "target": 90, "reason": "..." }` for line-level arguments) and no free-form target number.

**Class:** Settled
**Settled by:** the orchestrator, by elimination (B stores each target twice, and the ratchet reads `targets`); open to the maintainer's veto (see Maintainer Decisions)

</details>

<details>
<summary><strong>5. What makes a verdict stale</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Date comparison: `verdictDate` is older than the file's last git change (`git log -1 --format=%cs -- <file>`), the wording of the #2890 decision** | Matches the decision text literally; the date is human readable | Needs full history in the job that runs the check (the CI jobs that need it already use `fetch-depth: 0`, `ci.yml:495` and `:546`, but a default shallow checkout would mark every file stale); a date has day granularity, so a change after the verdict on the same day is invisible |
| **B) Content comparison: the verdict records `sourceBlob`, the git blob id of the file when assessed (`git hash-object`), and is stale when the current blob id differs** | No history needed; exact; also catches same-day edits and a verdict copied to another file | A comment-only or whitespace edit also invalidates the verdict, so it costs more re-assessments (under A as well: the last change date of a file moves with a comment edit too) |
| **C) Both: stale when the blob differs, and `verdictDate` kept as the human-readable record** | Exact and readable | Two fields to keep in step (the validator checks both are present) |

### Chosen Option: **C, `sourceBlob` decides, `verdictDate` records**

### Rationale

C wins in CI jobs with a shallow checkout and for same-day edits; A wins only if the maintainer prefers a date a person can read at a glance and accepts its limits (the jobs that run the check use `fetch-depth: 0`, and a change on the verdict's own day is invisible). A does not spare comment edits a re-assessment: the date of a file's last git change (`git log -1 --format=%cs`) moves with a comment or whitespace edit exactly as the blob id does, so such an edit makes the verdict stale under A too unless it is made on the same day as the verdict, which is the invisible-change defect of A, not a benefit. The cost of B and C is bounded: a re-assessment of an unchanged-in-substance file is the idempotent case (a verdict whose source blob and targets fingerprint both match is never re-assessed, row 9 of the matrix), and the assessor may answer "unchanged in substance" by writing the new `sourceBlob` with its date after one read. The cost that does apply to every file a pull request changes: the verdict recorded before the code describes the old blob, and the worker's own edit makes it stale (under A the date, equally). So each touched file is assessed twice: before the code (the targets the worker aims at) and after the worker's last commit to the file (a re-stamp, Phase 4 task 1), which the `pr-cycle` order runs before `--check-verdicts`. choice 4 follows this choice (its block holds `sourceBlob` and `targetsFingerprint`): staleness is the blob or the fingerprint of the targets and justifications differing, so a changed target over an unchanged source is stale too.

**Class:** Settled
**Settled by:** the orchestrator, by elimination (the date alone misses same-day edits and fails in shallow checkouts, and it does not spare comment edits); open to the maintainer's veto (see Maintainer Decisions)

</details>

<details>
<summary><strong>6. Which files the tripwire requires a verdict for</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Files a pull request touches under `src/` (`--files-from`, as `--check-targets` does), and a nightly report-only list of the rest** | Matches `AGENTS.md` section 9 ("every new file, and every file a PR touches, under `src/` has per-flag targets ... with justifications"); enforceable on day one; the backlog shrinks as files are touched or seeded | The 3,053-file closed world is reached only gradually |
| **B) Every file under `src/` at once** | A true closed-world guarantee immediately | CI fails every pull request until 3,053 verdicts exist (about 951 files have targets today and 223 targets are 0); seeding at that scale is weeks of assessor runs |

### Chosen Option: **A, touched files enforced, the rest reported**

### Rationale

A wins while seeding runs; B wins once the seeding is complete and the maintainer wants the stronger statement: `--check-verdicts --require-all` then flips the same code path to every file (no new code). The report-only list is the seeding queue ordered by the zero review of EPIC #2845 first.

**Class:** Settled
**Settled by:** `AGENTS.md` section 9 (every file a PR touches under `src/` has justified targets; B would fail every pull request until about 3,055 verdicts exist); open to the maintainer's veto (see Maintainer Decisions)

</details>

<details>
<summary><strong>7. How the audit pipeline uses the assessor</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The orchestrator runs the assessor next to the tests stage in report mode; it writes `artifacts/obligations/<run id>.md` in the audit worktree and the `test-auditor` reads it as the baseline for rule (b); `tools/ai/audit/pipeline.json` and `pipeline-delta.json` do not change** | No change to the fragile pipeline (`audit-stage.ps1`, `audit-commit-stage.ps1`, the `.authors.json` sidecar, `audit-done.ps1`); the six stages stay closed | The verifier does not re-check the assessor's claims as a stage |
| **B) A new pipeline stage `obligations` with its own stage artifact, owner and verifier check** | The audit verifier re-checks the assessor; one more single-owner stage | Edits `pipeline.json`, `pipeline-delta.json`, `audit-stage-guard.ps1`, `enforce-path-ownership.ps1` stage rules and their tests; every open audit changes shape |

### Chosen Option: **A, next to the tests stage, pipeline unchanged** (recommended, pending the maintainer)

### Rationale

A wins for the first audits (the baseline arrives without touching the pipeline); B wins if the maintainer wants `audit-verifier` to treat the assessor's report as a stage artifact with a verdict of its own. Under both, an audit never writes a manifest: see choice 8.

**Class:** Dilemma

</details>

<details>
<summary><strong>8. Record mode and report mode</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Two modes named in the spawn prompt: `record` (a worker lane's worktree: it writes the verdict block into the manifest) and `report` (an audit worktree: it writes only `artifacts/obligations/<run id>.md`)** | An audit keeps its contract (the stage agents write only their stage artifacts, `.claude/agents/README.md` agent table and the `enforce-path-ownership.ps1` header); a worker lane gets verdicts committed in its PR | Two modes to document and test |
| **B) Always `record` mode, also in an audit worktree** | One mode | An audit worktree is never merged, so the verdict is lost, and the audit would write outside its stage artifact |

### Chosen Option: **A, two modes**

### Rationale

Only A keeps an audit read-only; the path-ownership rule of PR-1 allows `.github/coverage-manifest/**` for the assessor only when the worktree is not an open audit worktree (`wia-<n>`, resolved with `_open-audits.ps1`).

**Class:** Settled
**Settled by:** `.claude/agents/README.md` (the SPEC-003 audit-stage agents write only their stage artifact); `.claude/agents/test-auditor.md` ("analysis only"); SPEC-003 AUD rules on audit worktrees

</details>

<details>
<summary><strong>9. How the brief gate recognises a `src/` brief and checks the step</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A new hook `check-brief-obligations.ps1` on the `Agent` matcher: when the brief names a `src/` path (a token starting `src/` or `src\`), it requires exactly one line `Obligations: assessed <yyyy-MM-dd> run <id>`; the `none` form does not exist for a brief that names a `src/` path (a brief with no `src/` token needs no line), because the hook cannot judge a free reason; it does not read the manifest. A brief that creates a new `src/` file has a truthful pre-creation path that never touches the manifest schema: for a file that does not exist yet the orchestrator spawns the assessor in `report` mode on the intended path and the brief's description (it cannot read or hash a file that is not there); the planned targets and justifications are written to `artifacts/obligations/<run id>.md` and the line reads `Obligations: assessed <yyyy-MM-dd> run <id>`, naming that run; no manifest entry and no verdict block exist for the path yet (a manifest entry for a missing file would fail `--check-stale-manifest`). Once the worker creates the file, the manifest entry is generated with `generate-coverage-manifest.cs` (through `mechanical-fixer`, as for any manifest row) and the re-stamp (Phase 4 task 1) assesses the real file in `record` mode, writing the verdict with its `sourceBlob` and `targetsFingerprint`; until then `--check-verdicts` reports the file as `missing`, so the PR cannot merge without it. The validator has no blob-less verdict: a verdict without `sourceBlob` is a problem (a fixture asserts it)** | Cheap; the same shape as the `Size:` line the template gate already requires; no second implementation of staleness (the C# check is the single one) | The line is self-attested; the CI tripwire and the reviewer verify the content |
| **B) The hook also reads the manifest and compares `sourceBlob` for each named file** | Verifies content at spawn time | A second implementation of the staleness rule in PowerShell next to the C# one, which can drift; the brief often names a folder, not files |
| **C) Add the third gate inside `check-target-issue-template.ps1`** | One hook file for all brief gates | That hook fails closed on `gh` and is already 14.7 KB; a separate file keeps each gate testable alone |

### Chosen Option: **A, a separate hook that checks the declaration**

### Rationale

The issue asks that "a hook denies spawning an `issue-worker` on a brief that touches `src/` unless the brief records the assessor step (or a verdict newer than the files' last change exists)". A covers "records the assessor step" with no drift risk; B also covers the parenthesis and wins if the maintainer wants a brief without the line to pass when the manifests already hold current verdicts (the check then shells out to the same C# check, `--check-verdicts --files-from`, at the cost of a few seconds per spawn). C wins if the maintainer prefers one brief hook.

**Class:** Settled
**Settled by:** the orchestrator, by elimination (B duplicates the staleness rule in PowerShell, C overloads a hook that fails closed on `gh`); open to the maintainer's veto (see Maintainer Decisions)

</details>

<details>
<summary><strong>10. Model and tools</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Sonnet, `effort: high`, tools PowerShell, Read, Grep, Glob, Edit, Write; read-only on `src/` and `tests/`** | Reasoning is the job; the same level as `issue-auditor`; no shell write on source | Costs more than the medium effort of `test-auditor` |
| **B) Sonnet, medium effort** | Cheaper | Under-weighs the line-level argument that is the point of the agent |

### Chosen Option: **A, Sonnet high**

### Rationale

`.claude/agents/README.md` routes Sonnet with high effort "only where reasoning is the job, as for `issue-auditor`"; the issue states the same.

**Class:** Trivial
**Settled by:** `.claude/agents/README.md` (routing rule #2482, `issue-auditor` row); #2911 body (Proposed Solution, model line)

</details>

---

## Implementation Phases

Five pull requests plus seeding, in this order: **PR-1** Phase 1, **PR-2** Phase 2, **PR-3** Phase 3, **PR-4** Phase 4, **PR-5** Phase 6 (documentation). Phase 5 (cross-cutting and observability) is spread over them. Each pull request is at most 15 files and 1,500 lines (table in Research). Hooks are read from the main checkout, so a hook change is active only after its PR merges; the hook tests run from the worktree.

### Phase 1: The agent, its path rules and its spawn rule (PR-1)

<details>
<summary>Tasks</summary>

1. `.claude/agents/test-obligations-assessor.md` (new): front matter `model: sonnet`, `effort: high`, `tools: PowerShell, Read, Grep, Glob, Edit, Write`, hooks as in `test-auditor.md` with `-Agent test-obligations-assessor` on `enforce-path-ownership`, `no-background-specialists` and `block-worker-spawn`. Body: reads its lessons file first; inputs (the scope list or the brief's file list, the manifest, `AGENTS.md` section 9, the methodology page, `ZeroClassifier` output through `dotnet run .github/scripts/coverage-report.cs -- --classify-zero <file> <flag>`); method (read the file, list public methods, branches and constructs per flag, argue per line range, decide a target that is demanding and realistic, write one sentence tied to the code); two modes (choice 8); output (a `verdict` block per file in `record` mode, `artifacts/obligations/<run id>.md` in `report` mode); for a file that does not exist yet (a brief that creates one) it works in `report` mode on the intended path and writes the planned targets there, never a manifest entry (choice 9), and after the file exists the re-stamp writes the verdict in `record` mode; it obtains `targetsFingerprint` by running `dotnet run .github/scripts/coverage-report.cs -- --verdict-fingerprint <manifest> <file key>`, never by computing it itself; never changes `src/` or `tests/`, never pushes, never opens issues or PRs.
2. `.claude/agents/lessons/test-obligations-assessor.md` (new): the three first lessons from this plan: a target describes the file, not the commit (#2840 `PIIMasker.cs`); a guard zero is legitimate only when no non-private member takes a reference-type parameter; a unit zero on a store with logic is never legitimate because a mocked driver still executes the code.
3. `.claude/agents/README.md` (modified): one row in the agent table, one row in "Delegation (mandatory)" ("Obligations verdict for every file a `src/` brief touches: `test-obligations-assessor`, spawned by the orchestrator only"), one sentence in the hooks table rows of `block-worker-spawn.ps1` and `enforce-path-ownership.ps1`.
4. `.claude/hooks/block-worker-spawn.ps1` (modified, `:53-70`): add `test-obligations-assessor` to the `orchestrator` allowlist and `'test-obligations-assessor' = @()`; the `issue-worker` list is not changed.
5. `.claude/hooks/enforce-path-ownership.ps1` and `_repo-paths.ps1` (modified): for `-Agent test-obligations-assessor` allow `.github/coverage-manifest/**` (not inside an open audit worktree) and `artifacts/obligations/**`; deny everything else (`src/`, `tests/`, `docs/`, `.claude/`).
6. `.claude/hooks/tests/Test-Hooks.ps1` (modified): cases for the allowlist (orchestrator may spawn, `issue-worker` may not, the assessor itself may spawn nothing) and for the path rules (manifest allowed in a worker worktree, denied in an audit worktree, `src/Foo.cs` denied, `artifacts/obligations/x.md` allowed).

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina issue #2911, plan docs/plans/test-obligations-assessor-implementation-plan-2911.md, Phase 1. No file under src/ is touched. The assessor judges test obligations per file and flag and writes its verdict in the coverage manifest; it must never be spawnable by a worker.
TASK: Create the agent definition and lessons file, add the README rows, extend block-worker-spawn.ps1 and enforce-path-ownership.ps1 as in the Tasks, and add the hook cases to Test-Hooks.ps1.
KEY RULES: model Sonnet, effort high; hooks wired in the frontmatter like test-auditor.md; the issue-worker allowlist stays unchanged; edit repo files only with the Edit/Write tools (never Set-Content or -replace); hooks load from the main checkout, so run Test-Hooks.ps1 with Set-Location on the worktree as its own call and verify the case count from its output; no hook is bypassed or rephrased; English only.
REFERENCE FILES: .claude/agents/test-auditor.md, .claude/agents/README.md, .claude/hooks/block-worker-spawn.ps1, .claude/hooks/enforce-path-ownership.ps1, .claude/hooks/_repo-paths.ps1, .claude/hooks/tests/Test-Hooks.ps1
```

</details>

### Phase 2: The verdict schema, its check and the staleness report (PR-2)

<details>
<summary>Tasks</summary>

1. `.github/scripts/coverage-report.cs` (modified): add `[JsonPropertyName("verdict")] ManifestVerdict? Verdict` to `ManifestFileEntry` (`:2638`) and `record ManifestVerdict(string? Assessor, string? VerdictDate, string? SourceBlob, string? TargetsFingerprint, Dictionary<string, VerdictFlagNote>? Flags)`. The fingerprint has one definition, `VerdictFingerprint.Compute(ManifestFileEntry)` in the same file, used by the check and printed by `--verdict-fingerprint <manifest> <file key>` for the assessor, so the two cannot disagree: the flag set is the union of the keys of `targets` and `justifications`, lower-cased and sorted ordinal; each flag gives the triple `[flag, target, justification]` with the target written as a whole number (the manifest rule already requires one, so a fractional target is a validation problem reported before any fingerprint is taken and is never rounded) and a value missing from one dictionary written as `null`; strings are escaped by `System.Text.Json` with its default encoder (no relaxed escaping), which is part of the definition; the triples form one JSON array in compact form (no whitespace), encoded as UTF-8 without a byte-order mark; the SHA-256 of those bytes is written as 64 lowercase hex characters; the `verdict` block itself, `defaultTests` and `override` are not part of it. With `VerdictFlagNote(string? Construct, List<VerdictLine>? Lines)` and `VerdictLine(string Range, string Direction, double? Target, string Reason)`.
2. Same file: `FindVerdictProblems` (called from `FindJustificationProblems` so `--check-justifications` validates the structure on every pull request): a verdict needs a non-blank `assessor` that starts `test-obligations-assessor/`, a `verdictDate` that parses as yyyy-MM-dd and is not in the future, a non-blank `sourceBlob` of 40 hex characters, a `targetsFingerprint` of 64 lowercase hex characters (a verdict without `sourceBlob` or without the fingerprint is a problem; there is no blob-less verdict), flag names among the five, a `construct` only on a flag whose target is 0 and only a value of the closed list printed by `ZeroClassifier`, line ranges `a-b` with `a <= b`, a `direction` of `raise` or `lower`, a `target` 0-100 for a line argument, and a non-blank `reason`; a verdict on a file with no `targets` is a problem.
3. Same file: `--check-verdicts [--files-from <list>] [--enforce] [--require-all] [--output <dir>]`, modelled on `--check-zeros` (`RunCheckZeros`, `:728`): for each `src/` file in scope, `git hash-object <file>` is compared with `sourceBlob` and the fingerprint of the entry's current `targets` and `justifications` with `targetsFingerprint`; findings are `missing` (no verdict) and `stale` (the blob or the fingerprint differs: a changed target or justification over an unchanged source is stale, and the assessor re-assesses it instead of finding the blob match and stopping); writes `<output>/check-verdicts.json`; report-only unless `--enforce` (exit 1); with `--files-from` only those files are judged (choice 6A); `--require-all` judges every file. The scope is the existing `.cs` files under `src/` in the list (as `--check-targets` does with `--files-from`, `coverage-report.cs:598`): a `.cs` file that exists and has no manifest entry (a new file the manifest was not updated for) is `missing`, never skipped, so the new-file path cannot be evaded by leaving the entry out; a deleted or renamed file, and a non-`.cs` file of the list (`PublicAPI`, README, csproj), are ignored; a file in scope that cannot be read is its own finding, never a silent pass (fail closed).
4. Same file: self-test (`RunSelfTest`, `:1051`) fixtures: one valid verdict, and one rejected case for each rule of task 2 (a verdict without `sourceBlob` among them), for `missing`, for `stale`, for "a target changed with the blob unchanged is stale", for "a justification changed with the blob unchanged is stale" and the negative (neither changed is current), for the fingerprint itself (key order and flag-name case do not change it, a value missing from one dictionary does, the verdict block does not), for a file renamed after assessment, for an existing `.cs` file in the list with no manifest entry (`missing`), for a deleted file and a non-`.cs` path in the list (ignored) and for the unreadable in-scope path.
5. `.github/coverage-manifest/Encina.json` is not touched: no seeding in this PR.
6. The CI wiring (`ci.yml` step that runs `--check-verdicts --files-from <pr files> --enforce`) is written in the PR description for the orchestrator; it is a `.github/workflows/*` change.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Encina issue #2911, plan docs/plans/test-obligations-assessor-implementation-plan-2911.md, Phase 2. coverage-report.cs already has per-file targets and justifications (#1762) and the report-only zero check (#2890, ZeroClassifier, RunCheckZeros). A verdict block is added to the manifest entry; the numbers stay in targets and justifications; the verdict holds the source blob and the fingerprint of the targets and justifications it judged, one definition in the script.
TASK: Add ManifestVerdict and its records, FindVerdictProblems inside FindJustificationProblems, the --check-verdicts mode and the self-test fixtures of the Tasks.
KEY RULES: one VerdictFingerprint.Compute definition (sorted lower-cased flags, [flag, target, justification] triples, null for a missing value, compact JSON, UTF-8 without BOM, SHA-256 as lowercase hex) used by the check and by --verdict-fingerprint; fail closed (a missing blob, a missing fingerprint, an unreadable file or a malformed block is a finding, never a pass); report-only unless --enforce; use git hash-object, never a clock; no DateTime.UtcNow comparison except the "not in the future" check, which reads TimeProvider.System once at the top of the run and is injected in the self-test; the existing --check-justifications and --self-test commands (ci.yml:625-628) must keep passing on the real manifests; edit with Edit/Write only; the methodology page text goes to docs-writer in PR-5.
REFERENCE FILES: .github/scripts/coverage-report.cs (ManifestFileEntry, FindJustificationProblems, RunCheckZeros, RunSelfTest), docs/testing/coverage-measurement-methodology.md (Per-file targets and justifications)
```

</details>

### Phase 3: The brief gate (PR-3)

<details>
<summary>Tasks</summary>

1. `.claude/hooks/check-brief-obligations.ps1` (new, PreToolUse `Agent`, `Task`): applies to `subagent_type` `issue-worker` only (every other type passes, including an `issue-worker` spawning its own `docs-writer`); reads the prompt; when it holds a token that starts `src/` or `src\` (case-insensitive) it requires exactly one line matching `^Obligations: assessed \d{4}-\d{2}-\d{2} run \S+$` (no `none` form), and denies otherwise with the worker-brief section named; fails closed on an unreadable prompt for an `issue-worker` (a payload that is not JSON allows, as the template gate does).
2. `.claude/settings.json` (modified): wire the hook on the `Agent` matcher next to `check-target-issue-template.ps1` (`:85`).
3. `.claude/hooks/tests/Test-Hooks.ps1` (modified): cases for no `src/` token (pass), a `src/` brief without the line (deny), `Obligations: none, <reason>` with a `src/` token (deny), with the assessed line (pass; also for a brief that creates a new file and names the planned run), two lines (deny), a docs-writer (pass), an `Explore` (pass), and the wiring check as at `Test-Hooks.ps1:5886`.
4. `.claude/agents/README.md` (modified): the hook's row.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: Encina issue #2911, plan docs/plans/test-obligations-assessor-implementation-plan-2911.md, Phase 3 (choice 9A). The template and size gates already deny a brief without exactly one Size line (check-target-issue-template.ps1); the new gate asks for one Obligations line when the brief touches src/.
TASK: Write check-brief-obligations.ps1, wire it in settings.json and add the hook cases and the README row.
KEY RULES: the hook never reads the manifest (the C# check is the only staleness implementation); fail closed for an issue-worker spawn it cannot read; exit code 2 blocks with the reason on stderr; never rephrase a command around a hook; the hook is read from the main checkout, so it is active only after merge; Test-Hooks.ps1 is run from the worktree with Set-Location as its own call.
REFERENCE FILES: .claude/hooks/check-target-issue-template.ps1, .claude/hooks/_read-payload.ps1, .claude/hooks/tests/Test-Hooks.ps1, .claude/settings.json
```

</details>

### Phase 4: Skills and the test-auditor baseline (PR-4)

<details>
<summary>Tasks</summary>

1. `.claude/skills/worker-brief/SKILL.md` (modified): section 1 gains the step "assessor verdict before code" (the orchestrator spawns the assessor in `record` mode on the files the brief lists, reads the verdict, and puts the `Obligations:` line in the brief; for a brief that creates a new `src/` file the step is the `report`-mode pre-creation assessment of choice 9, the line names that run, and the re-stamp writes the verdict once the file exists; a docs-only brief that cites a `src/` path as a reference now needs the assessed line too, or must not carry a `src/` token); the fixed part gains the rule that the worker reads the verdict block, reports measured per-flag coverage against it and never edits it, and that its pull request says `Refs #2911` and never `Fixes #2911` while criterion 5 is open. Re-stamp (choice 5): after the worker's last commit to a `src/` file, and again after any later commit to a file that has a verdict (autofix, review-fix and merge-from-main commits stale it again; the PR-4 brief states this), the orchestrator spawns the assessor again in `record` mode on the touched files; "unchanged in substance" writes the new `sourceBlob` and date, a substantive change re-assesses; the orchestrator hands the manifest change to the worker's worktree as one more commit (the manifest is written by the assessor, committed by the orchestrator through a worker or `mechanical-fixer` as the hooks allow) before the PR is opened. In `record` mode the assessor never lowers a `targets` number: a lowering is a proposal in its report, and a pull request that lowers one carries the request for the `target-change-approved` label (`AGENTS.md` section 9, `target-ratchet`); a `verdict.lines` entry with direction `lower` is allowed only as an argument about lines, not as a target change.
2. `.claude/skills/issue-audit/SKILL.md` (modified, rule (b) at `:470`): the orchestrator runs the assessor in `report` mode on the scope list next to the tests stage; the report is the baseline for the obligations findings.
3. `.claude/agents/test-auditor.md` (modified): inputs gain `artifacts/obligations/*.md` and rule (b) compares a target with the assessor's verdict.
4. `.claude/skills/pr-cycle/SKILL.md` (modified, section 1 "Open"): after the re-stamp of task 1 and before the PR is opened, `dotnet run --file .github/scripts/coverage-report.cs -- --check-verdicts --files-from <changed files>` reports no `missing` or `stale` finding for a touched `src/` file; the pull request is opened with `Refs #2911`, never `Fixes #2911`, while criterion 5 of the issue is open.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: Encina issue #2911, plan docs/plans/test-obligations-assessor-implementation-plan-2911.md, Phase 4. The agent, the schema, the check and the brief gate exist (PR-1 to PR-3).
TASK: Update the three skills and test-auditor.md as in the Tasks.
KEY RULES: skills and agent files are .claude/** (code of the repository, not documentation): the issue-worker edits them with Edit/Write and self-reviews them; keep each change to one paragraph or one step; name the commands with <wt> filled; do not restate the schema (link the methodology page).
REFERENCE FILES: .claude/skills/worker-brief/SKILL.md, .claude/skills/issue-audit/SKILL.md, .claude/skills/pr-cycle/SKILL.md, .claude/agents/test-auditor.md
```

</details>

### Phase 5: Cross-cutting integration and observability

<details>
<summary>Tasks</summary>

1. Validation: the manifest schema is validated by `FindVerdictProblems` (Phase 2) on every pull request through the existing CI step.
2. Idempotency: a verdict whose `sourceBlob` equals the file's current blob and whose `targetsFingerprint` equals the fingerprint of the entry's current targets and justifications is current; the assessor reads it and does not re-assess; a changed target, justification or source is stale and is re-assessed (stated in the agent definition and tested by the `stale` fixtures and their negative).
3. Audit trail: `assessor` (agent and run id), `verdictDate`, `sourceBlob` and `targetsFingerprint` are in git history.
4. Observability: no library telemetry; each spawn is a row of `artifacts/agent-usage/ledger.csv` written by the `record-agent-usage` hook, and `--check-verdicts` writes `check-verdicts.json`.
5. Not applicable: the 12-function evaluation for caching, OpenTelemetry, logging, health, resilience, locks, transactions, multi-tenancy and module isolation (rows in the matrix), because nothing runs at library runtime.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: Encina issue #2911, plan docs/plans/test-obligations-assessor-implementation-plan-2911.md, Phase 5. This phase has no pull request of its own: its items are delivered by the pull requests of Phases 1 to 4.
TASK: Check that each item of the Phase 5 Tasks is covered by the pull request that owns it, and add what is missing to that pull request.
KEY RULES: no new file in this phase; no telemetry or logging is invented for tooling; the usage ledger is written by the SubagentStop hook, never by hand.
REFERENCE FILES: .claude/hooks/record-agent-usage.ps1, .github/scripts/coverage-report.cs
```

</details>

### Phase 6: Testing, documentation and finalization (PR-5 and seeding)

<details>
<summary>Tasks</summary>

1. Tests (delivered inside PR-1 to PR-3): `Test-Hooks.ps1` for the two hook rules and the gate; `coverage-report.cs --self-test` for the schema and the check. Guard, contract, property, integration, load and benchmark tests: not applicable (no C# library API, no database, no concurrency, no hot path); the justification lives in this plan, not in a `tests/` folder, because no test project covers a file under `.claude/` or `.github/scripts/`.
2. `docs-writer`: `docs/testing/coverage-measurement-methodology.md` (a "Verdicts" subsection in "Per-file targets and justifications": schema, modes, staleness rule, the `--check-verdicts` flags), the ADR for the verdict model (number assigned when the ADR pull request opens), `docs/engineering/AI-DEVELOPMENT-MODEL.md` (the role table gains the assessor), `docs/testing/` page for the seeding procedure if the methodology page would exceed one quadrant (a how-to).
3. `changelog.d/2911-test-obligations-assessor.added.md` through `mechanical-fixer`.
4. Seeding: one pull request per package manifest, briefed by the orchestrator with `Obligations: assessed` lines; first the packages with the 223 zero targets, in the order of the zero review of EPIC #2845; the first package is a pilot whose result is reported with the number of files assessed and the number of targets raised, lowered or kept.
5. Build and verification: `dotnet run --file .github/scripts/coverage-report.cs -- --self-test`, `dotnet run .github/scripts/coverage-report.cs -- --check-justifications`, `pwsh -NoProfile -File <wt>\.claude\hooks\tests\Test-Hooks.ps1`, zero warnings from the script build.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT: Encina issue #2911, plan docs/plans/test-obligations-assessor-implementation-plan-2911.md, Phase 6 (PR-5 and the pilot seeding).
TASK: Hand the pages to docs-writer, the fragment to mechanical-fixer, then run the verification commands and report the output.
KEY RULES: documentation never types coverage figures by hand (covref markers); no private client application is named; the ADR number is the one assigned when its pull request opens; documentation goes to docs-writer, the fragment to mechanical-fixer, and the .claude/** and script files stay with the issue-worker.
REFERENCE FILES: .claude/skills/encina-docs/SKILL.md, docs/testing/coverage-measurement-methodology.md, docs/engineering/AI-DEVELOPMENT-MODEL.md, changelog.d/README.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Relevance |
|--------|-----------|
| `AGENTS.md` section 9 | Obligations are justified, demanding and realistic; every file a PR touches under `src/` has per-flag targets; targets never go down (`target-ratchet`) |
| #2890 decision comment (2026-10-26) | Option D: agent for judgment, deterministic tripwire, verdicts in the manifest, distinct party |
| SPEC-003 | Audit-stage agents write only their stage artifact; the assessor runs in report mode there |
| `docs/testing/coverage-measurement-methodology.md` | Per-flag model, per-file targets and justifications, ratchet; gains the verdict subsection |
| #1762, #1763, #2840, #2841, EPIC #2845 | Origin of per-file justifications, rule (b), the zero debts and the parent |
| ADR-062 | Not applicable: no error code is added |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `ManifestFileEntry`, `FindJustificationProblems`, `RunSelfTest` | `.github/scripts/coverage-report.cs:2638`, `:449`, `:1051` | Extended with the verdict block, its validation and fixtures |
| `ZeroClassifier`, `--classify-zero`, `--check-zeros` | `coverage-report.cs:670`, `:728` | The closed construct list the assessor cites and the model of `--check-verdicts` |
| `test-auditor.md` and its hooks block | `.claude/agents/test-auditor.md` | Template of the assessor's frontmatter and rules |
| `block-worker-spawn.ps1`, `enforce-path-ownership.ps1`, `_repo-paths.ps1` | `.claude/hooks/` | Allowlists and path categories extended |
| `check-target-issue-template.ps1` | `.claude/hooks/` | Model of the brief gate (`Size:` line) |
| `Test-Hooks.ps1` | `.claude/hooks/tests/` | Hook regression suite |
| `worker-brief`, `issue-audit`, `pr-cycle` skills | `.claude/skills/` | Gain the assessor step |
| `record-agent-usage.ps1` | `.claude/hooks/` | Writes the usage ledger row of each spawn |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| none | none | Not applicable: no `[LoggerMessage]` and no `src/` file; hook messages go to stderr by design |

### Estimated File Count

| PR | Files | Content |
|----|-------|---------|
| PR-1 | 8 | `test-obligations-assessor.md`, its lessons file, `README.md`, `block-worker-spawn.ps1`, `enforce-path-ownership.ps1`, `_repo-paths.ps1`, `Test-Hooks.ps1`, and `.claude/settings.json` only if the project-wide wiring needs a row (counted); about 650 lines |
| PR-2 | 1 | `coverage-report.cs` only (record, validator, `--check-verdicts`, fixtures); about 650 lines |
| PR-3 | 4 | `check-brief-obligations.ps1`, `settings.json`, `Test-Hooks.ps1`, `README.md`; about 350 lines |
| PR-4 | 4 | `worker-brief/SKILL.md`, `issue-audit/SKILL.md`, `pr-cycle/SKILL.md`, `test-auditor.md`; about 120 lines |
| PR-5 | 5 | methodology page, ADR, `AI-DEVELOPMENT-MODEL.md`, the seeding how-to page, `changelog.d/2911-test-obligations-assessor.added.md`; about 400 lines |
| Seeding | 1 to 3 per package | one manifest per package; each pull request is far below the limits |

Each pull request is at most 15 files and 1,500 lines (counted by file name: no README of a package, no PublicAPI file, no guard or DI test applies because no `src/` file exists). Implementers of changed interfaces: none; the only widened contracts are the two hook allowlists, whose callers are the hook tests. Per-file coverage targets: not applicable (no `src/` file; the CRAP gate does not run on this diff); the numeric obligation is that `--self-test` holds one fixture for each rule of Phase 2 task 2 (13 rules, 13 rejected cases plus 1 valid) and `Test-Hooks.ps1` holds at least 12 new cases for Phases 1 and 3, counted in the PR report from the script output.

---

## Combined AI Agent Prompts

<details>
<summary>Combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina (pre-1.0, .NET 10, C# 14). Issue #2911: the agent test-obligations-assessor decides per file, per line range and per flag which test obligations apply and records a verdict block in .github/coverage-manifest/{Package}.json; #2890 owns the CI tripwire that enforces it. AGENTS.md rules apply: PowerShell or C# file-based scripts only, no python or bash constructs, edit repo files only with the Edit/Write tools, never push, never work around a hook.

IMPLEMENTATION OVERVIEW: (1) PR-1 agent definition, lessons, README rows, spawn allowlist and path ownership; (2) PR-2 verdict schema, FindVerdictProblems, --check-verdicts and self-test fixtures in coverage-report.cs; (3) PR-3 the Obligations line gate for issue-worker briefs that touch src/; (4) PR-4 skills and the test-auditor baseline; (5) PR-5 methodology page, ADR, AI-DEVELOPMENT-MODEL.md and the changelog fragment; (6) seeding, one manifest per pull request.

KEY PATTERNS: the verdict block holds assessor, verdictDate, sourceBlob, targetsFingerprint (SHA-256 of the canonical JSON of the entry's targets and justifications when it was assessed, so a verdict is bound to the numbers it judged and not only to the source) and per-flag notes and line arguments while numbers stay in targets and justifications; staleness is the blob id (choice 5) or the fingerprint of the targets and justifications differing, so a changed target over an unchanged source is stale too; the assessor never edits src/ or tests/, writes a manifest only in record mode outside an audit worktree, and is spawned by the orchestrator only; documentation goes to docs-writer and fragments to mechanical-fixer.

REFERENCE FILES: .claude/agents/test-auditor.md, .claude/agents/README.md, .claude/hooks/block-worker-spawn.ps1, .claude/hooks/enforce-path-ownership.ps1, .claude/hooks/check-target-issue-template.ps1, .claude/hooks/tests/Test-Hooks.ps1, .github/scripts/coverage-report.cs, docs/testing/coverage-measurement-methodology.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Not applicable: no read path; the check reads the manifest and `git hash-object` once per run |
| 2 | OpenTelemetry | ❌ | Not applicable: no runtime operation of the library; usage is a ledger row per spawn |
| 3 | Structured Logging | ❌ | Not applicable: no `src/` code and no `[LoggerMessage]`; hook and script messages go to stderr and stdout |
| 4 | Health Checks | ❌ | Not applicable: no checkable runtime dependency |
| 5 | Validation | ✅ | `FindVerdictProblems` validates the block on every pull request inside `--check-justifications` (Phase 2) |
| 6 | Resilience | ❌ | Not applicable: no external system call |
| 7 | Distributed Locks | ❌ | Not applicable: no shared runtime state; two assessors on two manifests touch different files |
| 8 | Transactions | ❌ | Not applicable: one verdict is one JSON edit inside one commit |
| 9 | Idempotency | ✅ | A verdict whose `sourceBlob` and `targetsFingerprint` both match the current file and entry is never re-assessed; a change of either is stale (Phase 5) |
| 10 | Multi-Tenancy | ❌ | Not applicable: no tenant data; the reserved `default` tenant segment does not apply because no tenant-qualified id is built |
| 11 | Module Isolation | ❌ | Not applicable: no module scoping |
| 12 | Audit Trail | ✅ | `assessor`, `verdictDate`, `sourceBlob` and `targetsFingerprint` live in the versioned manifest (Phase 5) |

---

## Prerequisites & Dependencies

| Prerequisite | State | Effect |
|--------------|-------|--------|
| #2890 (deterministic tripwire) | Open; the zero classifier part is on `main` (`--check-zeros`, `--classify-zero`), the verdict part is not | This plan builds the verdict reader (`--check-verdicts`); turning on `--enforce` in CI is #2890's remainder and a workflow change for the orchestrator |
| #2840 and its `2840-sub-*` drafts, #2841 (closed) | #2840 open | The seeding order starts with the zero targets they list |
| EPIC #2845 | Open | Parent; the zero review names the first seeding packages |
| Hooks load from the main checkout | Rule | Phase 1 and Phase 3 hooks are active only after their PRs merge |

---

## Next Steps

1. Commit this plan and open its pull request; link it from #2911.
2. When #2911 is picked up, re-check the choices against the code and the open issues. Only choice 7 is still a Dilemma for the maintainer (paused with the SPEC-003 audits); choice 3 is decided and choices 4, 5, 6 and 9 are settled, open to the maintainer's veto (see Maintainer Decisions).
3. Brief a worker for PR-1 first (no prerequisite), then PR-2, PR-3, PR-4 and PR-5 in that order; the orchestrator tells the #2890 worker which part (`--enforce` wiring) remains there.

---

## Maintainer Decisions

Recorded on 2026-12-16 (issue #2911). One entry per Design Choice that is no longer an open Dilemma; the orchestrator's settlements are not maintainer decisions and stay open to the maintainer's veto.

**D3** (2026-12-16): Decided by the maintainer on 2026-12-16: A. Only the orchestrator spawns `test-obligations-assessor`; the forged-verdict residual is caught by review. A signature (B) can be added later if the assessor runs on another machine or a forged verdict is found.

**D4** (2026-12-16): Settled by the orchestrator, A, by elimination (open to the maintainer's veto). One verdict block per file; B stores each target twice and the ratchet reads `targets`.

**D5** (2026-12-16): Settled by the orchestrator, C, by elimination (open to the maintainer's veto). `sourceBlob` decides, `verdictDate` records; the date alone misses same-day edits and fails in shallow checkouts. It does not spare comment edits either: the last git change date moves with them.

**D6** (2026-12-16): Settled by the orchestrator, A, by `AGENTS.md` section 9 (open to the maintainer's veto). Touched files are enforced, the rest reported; `--require-all` once seeding ends. B would fail every pull request until about 3,055 verdicts exist.

**D9** (2026-12-16): Settled by the orchestrator, A, by elimination (open to the maintainer's veto). A separate hook that checks the declaration; B duplicates the staleness rule, C overloads a hook that fails closed on `gh`.

**D7**: still open (paused with the SPEC-003 audits); `needs-decision` stays on #2911 because of it.
