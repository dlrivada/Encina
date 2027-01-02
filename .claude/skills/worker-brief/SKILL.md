---
name: worker-brief
description: Write the brief for an issue-worker or docs-writer - the fixed protocol part (worktree, absolute paths, Edit tool only, no push/PR/issues, stay-out paths, changelog fragment, verification, self-review, delegation, report with issue files, model choice) plus the task-specific goal, scope, decisions and acceptance. Use every time the orchestrator hands an issue to a worker.
---

# Worker brief

The orchestrator writes only the variable part; the fixed part below is copied as is, with the `<...>` slots filled. Keep the brief closed: every design decision the worker needs is made here, or the worker stops and reports.

The orchestrator itself does not edit `src/` or `tests/` (the `guard-orchestrator-writes` hook in `.claude/settings.json` denies the edits it can see, in the main checkout and in every worktree): any change there goes through a brief, and so does resolving a rebase conflict there (the worker resolves the conflicts in the worktree, continues the rebase, verifies and reports).

## 1. Before writing

1. Read the issue with its comments before writing the brief: `gh issue view <n> --repo dlrivada/Encina --comments`. Audit and decision comments add acceptance items that "Closes #<n>" silently drops (PR #1598 missed a SPEC-003 audit comment's scanning test and cost a review round); carry every one into the brief's Acceptance list. Check the labels and the decision register in the same read (#2470). **Never write a brief while the issue has an unverified decision register or an open Dilemma.**

   - **Register.** Every implicit choice of the issue (and its plan) is in the decision register that the `decision-extractor` agent produces and the orchestrator places: in the plan's Design Choices (each choice with `Class:`, `Settled by:` for Settled/Trivial, `Verified:`), or, for an issue without a plan, in an issue comment headed "Decision register". Classes: **Trivial** follows a cited convention; **Settled** is the only option that complies, with a verifiable citation (an `AGENTS.md` section or rule, a SPEC id, an ADR number, a law article, a link to an earlier maintainer decision, or named comparable products); **Dilemma** has two or more valid options, each better in a concrete named scenario. A Settled or Trivial entry without a citation is invalid. The brief is written only after `adversarial-reviewer` has tried to break every Settled and Trivial entry and the register records "Verified: adversarial-reviewer <yyyy-MM-dd>" (a credible scenario where another option wins turns the entry into a Dilemma). Settled entries are not asked: the brief's Decisions list them with their citation, and the daily report lists each one in one line so the maintainer can veto it (a vetoed entry becomes a Dilemma; work continues meanwhile). Zero Dilemmas is valid.
   - **Dilemmas.** An issue labelled `needs-decision` has an open Dilemma (the label exists only for that). Only the maintainer answers a Dilemma, never an agent and never the orchestrator. The orchestrator asks the maintainer and records the answer in the repository. For a `[FEATURE]`, the answer goes in the plan's last section, `## Maintainer Decisions`: one dated entry per Dilemma, and `check-plan.ps1` must pass without `-Draft`. For any other issue, the answer goes in the brief's Decisions now, and the worker copies it into the closing PR's knowledge record as a `kind: decision` item with the date (a register kept as an issue comment is copied there too). The orchestrator also posts a short comment on the issue: for a feature it links to the plan's section; for any other issue it states the decision and says where it will be recorded (the brief now, the knowledge record of the closing PR), and links nothing that does not exist yet. Then it removes the label (`gh issue edit <n> --repo dlrivada/Encina --remove-label needs-decision`), and only then writes the brief.

   **Template check (maintainer decision of 2026-10-07, #1980).** An issue whose body does not follow its template (title prefix to `.github/ISSUE_TEMPLATE/<template>`, level-2 headers verbatim and in order) is first rewritten to the template, content preserved and re-checked against today's code, before the brief is written, even months after it was opened. The PreToolUse hook `.claude/hooks/check-target-issue-template.ps1` enforces it: it denies the spawn of `issue-worker` or `docs-writer` when the issue named by the `Issue #<n>` that opens the brief's first line lacks the headers, so the brief must start with `Issue #<n>`.

   **Size rule (EPIC #2845 working rule, #2900).** A worker is briefed only on a ready sub-issue: one worker PR, **one package or provider (or one declared identical sweep: the same mechanical change applied to every listed file across packages, with no new logic, declared as a sweep in the issue and the PR with its file list), at most 15 files and 1500 changed lines**, with an exact file list, a measured baseline (with the command that measured it), per-file targets each with a one-sentence justification (for `src/` changes) and verifiable acceptance (commands). An EPIC, or any issue larger than that, is decomposed into sub-issues first and the sub-issue is briefed; the exception is a non-EPIC issue carrying `size-exception-approved`, which the maintainer approved at its size (an EPIC is always decomposed). The brief declares the size on a line `Size: <files> files, <lines> lines` directly under the `Issue #<n>` line; the same hook, `.claude/hooks/check-target-issue-template.ps1`, denies the spawn when the line is missing, malformed, followed by other text or not the only `Size:` line of the brief, when it is over 15 files or 1500 lines or below 1 file, when the issue's title starts with `[EPIC]`, and when the distinct backticked paths listed in the `- **File(s)**` bullet of the issue's `## Component Affected` or `## Location` section exceed 15 or exceed the declared files. Counted are the backticked paths on the File(s) bullet's first line and the ones that open its nested list items; reference paths in other bullets or sections are ignored, and an issue without a File(s) bullet skips the check. When the issue carries the label `size-exception-approved` (the maintainer applies it), the hook accepts a declared size over both limits (15 files and 1500 lines) and lifts the 15-path limit on the File(s) bullet, but the declared file count must still cover every path the issue lists; the `Size:` line still states the true size. The `pr-size` job reads the label on the pull request instead, so an oversized pull request also needs the label on itself. The hook checks the declaration, not the diff: `adversarial-reviewer` compares `git diff --shortstat` with the `Size:` line in review, and the CI check of the real size is #2901.

2. Create the worktree: `git worktree add D:\Proyectos\Encina\.claude\worktrees\<name> -b <branch> <base>`.
3. Choose the agent: `docs-writer` when the issue is documentation (pages under `docs/`, package READMEs, `CONTRIBUTING.md`); `issue-worker` for everything else, including code changes that also need documentation (the issue-worker spawns `docs-writer` for that part).
4. Choose the model. Workers run on Sonnet. Pass `model: opus` to the Agent call only when the brief states why in one line: the root cause is unknown, or the task is design-heavy. Keep the brief small (this fixed part plus a closed variable part), so the worker finishes within its turn limit: a resume re-reads the whole context it had already paid for.
5. List what the worker must not touch: the shared hot spots of the moment (always `.github/workflows/*`; anything another open PR edits).

## 2. Fixed part (copy it)

`<wt>` is the worktree's absolute path. Every command in the brief names it: the hooks and several scripts resolve relative paths against the current directory, and the worker's shell starts in the main checkout.

```text
Issue #<n> (read it with its comments: gh issue view <n> --repo dlrivada/Encina --comments). Worktree <wt>, branch <branch>, base <base>.
Size: <files> files, <lines> lines

Rules:
- Use ABSOLUTE paths for every read and write, inside the worktree only. Your shell starts in the main
  checkout: prefix every command whose output or inputs are cwd-relative with "Set-Location <wt>;", and use
  git -C <wt> for git. The block-main-checkout-writes hook denies writes it resolves to the main checkout.
- Use the PowerShell tool for every command; your definition has no Bash tool (#1455).
- Edit repo files (.cs, .csproj, .props, .json, .yml, .md, .txt, .sql, .ps1, .xml, ...) only with the
  Edit/Write tools; never PowerShell -replace, Set-Content, Out-File, Tee-Object or [IO.File] writes on them.
- Commit locally, English messages, no AI attribution. Never push, open or edit PRs, open or comment on issues.
- Stay out of: .github/workflows/*<, other paths>.
- Changelog: no edits to CHANGELOG.md. A user-visible change adds changelog.d/<n>-<slug>.<section>.md
  (rules in changelog.d/README.md; an issue-worker has mechanical-fixer write it) and passes:
  Set-Location <wt>; dotnet run --file <wt>/.github/scripts/changelog-fragments.cs -- --check
- Knowledge record (SPEC-003 REQ-031): the PR that closes #<n> adds docs/knowledge/issues/<n>.md, written by
  you (issue-worker, DEC-005: docs/knowledge/** is yours, never the docs-writer's) in the format of the
  existing records (docs/knowledge/issues/1345.md for the front matter and item shapes; schema 1, same source
  and destination kinds, never a new enum value), with prs and linked_prs left as empty lists for the
  orchestrator to fill after the PR opens.
  review: verified only when the writer followed every source link, draft otherwise (SPEC-003 section 3.1); verdict stays not-audited.
  The audit block is required by the validator: checklist and date
  as in the example, verdict not-audited unless this brief hands you a checklist result file, and record
  naming a file only when that file exists (1345.md's target does not exist yet: #1379). Validate it with:
  Set-Location <wt>; dotnet run --file <wt>/.github/scripts/knowledge-records.cs -- --check
  When a docs-writer closes the issue, this brief's variable part says who writes the record (#1379).
- Verify: <commands from §3 for this kind of change, with <wt> filled in>. Paste the actual output in the report.
- CRAP (mandatory when the diff touches src/): "CRAP <= 10" as a sentence is not enough (PR #1420 failed 16
  touched methods, untested ones that a mechanical sync-to-async change re-touched). Run the tests that cover
  the changed files, one project per flag: dotnet test <wt>\tests\Encina.<Flag>Tests -maxcpucount:2 --collect "XPlat Code Coverage"
  --results-directory <wt>\artifacts\coverage\<Flag>Tests (naming the project matters: without it every test
  project writes to one folder and is counted as one flag; every flag that exercises them, one folder per flag: UnitTests, GuardTests, ContractTests, PropertyTests,
  IntegrationTests; coverage-report.cs classifies its inputs by these names, so one set of runs feeds both
  this gate and the per-file table below), create the folder and write the diff to a file with
  New-Item -ItemType Directory -Force <wt>\artifacts\crap-gate | Out-Null (a fresh worktree has no
  git-ignored folders and the redirect does not create them), then
  git -C <wt> diff -U0 origin/main...HEAD > <wt>\artifacts\crap-gate\diff.patch, list the inputs with
  Get-ChildItem <wt>\artifacts\coverage -Recurse -Filter coverage.cobertura.xml (each run puts its file in a
  GUID subfolder), then run
  Set-Location <wt>; dotnet run --file <wt>/.github/scripts/crap-gate.cs -- --report --diff <wt>\artifacts\crap-gate\diff.patch <each coverage.cobertura.xml>
  (the input is a diff FILE, not diff text; flags and design: docs/engineering/crap-gate-design.md), paste the
  script output in the report (it prints only the violations: an empty table means no touched method is over
  the threshold), and make every touched method CRAP <= 10 by lowering its complexity or adding tests.
- Obligations (AGENTS.md §9, #1762): every new file, and every file a PR touches, under src/ gets per-flag
  "targets" and one-sentence "justifications" in its package manifest's per-file entry (demanding and
  realistic; a 0 only with a reason); mechanical-fixer writes them (you decide the numbers). Measure the
  per-flag coverage of those files with the per-flag runs of the CRAP step above, then run
  Set-Location <wt>; dotnet run --file <wt>/.github/scripts/coverage-report.cs -- --input <wt>\artifacts\coverage --output <wt>\artifacts\coverage-report
  and paste the "Per-file targets" table of <wt>\artifacts\coverage-report\encina-coverage-report.md (measured
  against target), and run
  Set-Location <wt>; dotnet run --file <wt>/.github/scripts/coverage-report.cs -- --check-justifications
  (exit 0). A flag with no data for a file reads "no data" and counts as below any target above 0.
  Guard tests are part of the obligation (AGENTS.md §9, #3798): every new or changed public methods or
  constructors with reference-type or validated parameters get their argument tests (null where the parameter is checked, empty/whitespace
  where checked, out-of-range) in tests/Encina.GuardTests (GuardClauses.xUnit or explicit Should.Throw on
  ArgumentNullException/ArgumentException), never only in UnitTests. A nullable parameter that accepts null gets a test of the valid result, not an exception test. The file's per-file guard target is
  demanding and realistic (raised to what the guard tests reach), never 0 with "covered by unit tests" as the
  reason (coverage is per flag). A 0 is allowed only with a reason that guard tests cannot reach the code (no
  parameters, no executable code, internal type without InternalsVisibleTo for Encina.GuardTests, and the
  justification says so).
- Self-review before reporting: an issue-worker whose diff touches production code (src/, .github/scripts/,
  .claude/hooks/) spawns adversarial-reviewer on git -C <wt> diff origin/main...HEAD with this brief's
  acceptance criteria; a docs-writer spawns docs-reviewer on its pages. Fix blockers and majors; list the rest.
- Delegation is mandatory: every step that belongs to a specialist goes to it (the table in your agent
  definition). Never do a specialist's step yourself. Hooks enforce part of it: path ownership on Write/Edit,
  the spawn allowlist, and a check at stop time that the specialists your diff requires were spawned.
- Every specialist spawn runs in the FOREGROUND (run_in_background: false) and names <wt> explicitly in every
  command you give it, even when the specialist "obviously" knows the worktree from context: a background
  spawn's completion notice reaches the orchestrator, not you, so a worker that backgrounds a spawn and then
  ends its turn waiting stalls for good (2026-09-24); a specialist not told <wt> explicitly has committed into
  the main checkout before, and block-main-checkout-writes did not catch it (#1190).
- Never work around a hook. When a hook blocks a command or an edit, do not rephrase the command, split it,
  route it through another tool, build the output another way (for example dotnet build plus running the dll
  instead of dotnet run) or ask a specialist to do it for you: stop that step and report the hook's exact
  message with what you were trying to do. A false positive is fixed in the hook, by the orchestrator's
  decision, never bypassed (#1345; the #1346 worker bypassed block-main-checkout-writes on 2026-09-25).
- When the task changes nature (scope grows, the cause is elsewhere, a decision this brief does not make,
  tests you cannot make pass), stop and report with evidence.
- Report: files changed; verification commands and output; self-review result; delegation (what went to whom);
  follow-ups as issue files in <wt>/artifacts/issues/<slug>.md (template headers verbatim, header block per
  your agent definition, first draft by the local model, or by local-ai-standin when the local model is switched
  off), listed by path; token usage of every nested spawn (subagent_tokens from its completion notice) and each
  line of <wt>/artifacts/local-ai/ledger.csv and <wt>/artifacts/local-ai/standin-ledger.csv, verbatim.
- Usage ledger: do not write it; the record-agent-usage SubagentStop hook appends a row per stopped subagent
  to the main checkout's artifacts/agent-usage/ledger.csv (#2734).
```

### What applies to a docs-writer

The fixed part is the same for both agents; for a `docs-writer` read it with these differences, and state them in the variable part only when the task deviates:

| Rule | issue-worker | docs-writer |
|---|---|---|
| Owns | everything except documentation, changelog fragments, PublicAPI files and coverage manifests (the site's code and data under `docs/` included) | `docs/**/*.md` (not `docs/plans/**`) and the images those pages show, `README.md` and `CONTRIBUTING.md` anywhere, its own changelog fragment, its `artifacts/` issue files |
| Must not edit | documentation (→ `docs-writer`), changelog/PublicAPI/manifests (→ `mechanical-fixer`) | anything outside its allowlist: `src/`, `tests/`, `.claude/`, build files, the site's code and data under `docs/` (→ `mechanical-fixer` if decided, else report) |
| May spawn | `ci-diagnoser`, `mechanical-fixer`, `Explore`, `adversarial-reviewer`, `docs-writer` | `mechanical-fixer`, `docs-reviewer`, `Explore` |
| Self-review | `adversarial-reviewer` when production code changed | `docs-reviewer` when documentation changed |
| Verification (§3) | the row for the kind of change | the Documentation row |
| Rules of the craft | the brief, `AGENTS.md` and `CLAUDE.md` | the `encina-docs` skill, read in full first |

## 3. Verification by kind of change

Fill `<wt>` in every command. Each one either starts with `Set-Location <wt>;` or names the worktree absolutely.

| Change | Commands |
|---|---|
| C# in `src/` | `Set-Location <wt>; dotnet build <wt>\Encina.slnx -c Release -maxcpucount:2` (0 warnings); the affected test projects with `dotnet test <wt>\tests\<Project>\<Project>.csproj -maxcpucount:2 --filter <...> --results-directory <wt>\artifacts\test-results`; `Set-Location <wt>; dotnet format <wt>\Encina.slnx --verify-no-changes --include <files>` |
| Public API | the above, plus `PublicAPI.Unshipped.txt` updated by `mechanical-fixer` (RS0016/RS0017 clean) |
| Tests only | `dotnet test <wt>\tests\<Project>\<Project>.csproj -maxcpucount:2 --filter <new classes> --results-directory <wt>\artifacts\test-results`, run twice for determinism |
| `.github/scripts/*.cs` | `Set-Location <wt>; dotnet run --file <wt>\.github\scripts\<script>.cs -- <the mode the change touches>` against a real input |
| Hooks in `.claude/hooks` | `Set-Location <wt>` as its own tool call first, not chained in the same statement (hooks load from the main checkout, so the live copies govern the worker; see `.claude/agents/README.md`, "Where hooks load from"), then `pwsh -NoProfile -File <wt>\.claude\hooks\tests\Test-Hooks.ps1`, plus an AST parse of each changed hook: `[System.Management.Automation.Language.Parser]::ParseFile('<wt>\.claude\hooks\<hook>.ps1', [ref]$null, [ref]$errors)` with `$errors` empty |
| Changelog fragment | `Set-Location <wt>; dotnet run --file <wt>\.github\scripts\changelog-fragments.cs -- --check` |
| Knowledge record | `Set-Location <wt>; dotnet run --file <wt>\.github\scripts\knowledge-records.cs -- --check` |
| Local-model draft | `Set-Location <wt>; dotnet run --file <wt>\tools\ai\local-ai-ask.cs -- --task <name> --brief <wt>\artifacts\local-ai\briefs\<name>.md --input <file> --out <wt>\artifacts\local-ai\out\<name>.md` (the script appends to `artifacts/local-ai/ledger.csv` under the current directory, hence the `Set-Location`) |
| Documentation | the `encina-docs` skill, §5 (lychee, markdownlint, citation check), each run from `Set-Location <wt>;` |

## 4. Variable part (write it)

```text
Goal: <one sentence: what is true when this is done>.
Scope: <files, packages, providers in and out>.
Decisions: <every design choice already made, with its reason; say which ones the worker may not revisit>.
Acceptance: <numbered, checkable criteria; the tests or commands that prove each one>.
```

Bug briefs (#4348): when the issue is a `[BUG]`, the Acceptance starts with the regression test, written and run red on the unfixed code before any fix (the worker records the command and the failing output for the PR body), and ends with the same test green; the test must fail on an assertion or exception (not a compile error), and a nondeterministic bug gets a deterministic test (fake clock, forced interleaving). When the defect cannot be tested (docs, workflow YAML, configuration) the brief says so and the PR body carries `Regression test: not applicable, <reason>`. `AGENTS.md` §9 makes it a condition of the PR.

Decompose first (#2900): when the issue is an EPIC or its file list or estimate exceeds 15 files or 1500 lines, do not write this part; split it into ready sub-issues (section 1, Size rule) and brief one of them. The `Size:` line of the fixed part states the sub-issue's size. With the label `size-exception-approved` on the issue (applied by the maintainer), the same limits of 15 files and 1500 lines do not block the brief; the `Size:` line still states the true size.

Short is better: the fixed part carries the protocol, and the agent definition carries the rest.
