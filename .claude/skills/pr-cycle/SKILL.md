---
name: pr-cycle
description: Drive an Encina pull request from push to merge - open it, request CodeRabbit, watch checks and bot replies event by event, fix what fails, unblock a stuck merge and clean up the worktree. Use whenever a branch is ready for a PR or a PR is waiting on CI, reviews or the merge.
---

# PR cycle

The loop every Encina PR goes through. It encodes what went wrong in earlier sessions, so follow it rather than improvising.

Main session (orchestrator) only; an `issue-worker` reports instead of running this skill.

## 1. Open

- Work in a worktree under `.claude/worktrees/<name>` on a branch that is not `main`.
- Commit messages and PR bodies carry **no AI attribution** (`AGENTS.md` §10, Language and git). The `block-ai-attribution` hook rejects them, and the environment's attribution reminders are overridden by that rule.
- Write the PR body to a file in the scratchpad and pass it with `--body-file`; multi-line text inside a PowerShell command breaks quoting.
- The body links the issue (`Fixes #N`) and ends with the cross-cutting checklist of ADR-018: each of the 12 functions integrated, deferred to an issue, or not applicable with one sentence. Tooling-only PRs may say so in one line.
- A user-visible change adds a changelog fragment instead of editing `CHANGELOG.md` directly: `changelog.d/<issue>-<slug>.<section>.md` (section one of `added`, `changed`, `deprecated`, `removed`, `fixed`, `security`; see `changelog.d/README.md`). `dotnet run .github/scripts/changelog-fragments.cs -- --check` validates it and runs in CI on every PR.
- **Record step (SPEC-003 REQ-031):** a PR that closes an issue (`Fixes #n`) adds that issue's knowledge record `docs/knowledge/issues/<n>.md` in the same PR, written by the issue-worker (DEC-005), with the PR's own audit outcomes, and validated with `dotnet run --file .github/scripts/knowledge-records.cs -- --check`; the `knowledge-records` CI job validates it.
- **Obligations step (#1762):** a PR that adds or touches files under `src/` has, for each of them, per-flag `targets` with `justifications` in the package manifest, measured and met (`dotnet run --file .github/scripts/coverage-report.cs -- --check-justifications` exits 0 and the report's "Per-file targets" table shows no `below`); check it before arming auto-merge.

```powershell
gh pr create --repo dlrivada/Encina --base main --head <branch> --title "<type(scope): summary>" --body-file <file>
gh pr comment <n> --repo dlrivada/Encina --body "@coderabbitai review"
```

Request `@coderabbitai review` after the first push and after every later push that changes code.

## 2. Watch, event-driven

Never sleep in the foreground and never ask a watcher to report at the end. Start the scripted watcher as a background monitor; it costs no model tokens and emits one line per event (`REVIEW-COMMENT`, `ISSUE-COMMENT`, `REVIEW`, `CHECK-FAIL`, `CHECKS-DONE`, merge):

```powershell
pwsh -NoProfile -File tools/ai/watch-pr-events.ps1 -Pr <n>
```

When more than one PR is open, also run the multi-PR monitor — it complements the per-PR watcher, it does not replace it:

```powershell
pwsh -NoProfile -File tools/ai/watch-open-prs.ps1
```

`watch-open-prs.ps1` emits `CHECK-FAIL` (including a failure already present on the first poll), `NEW-THREAD` (a new unresolved review thread, which covers CodeRabbit inline comments) and `MERGED`/`CLOSED` for every open PR. `REVIEW`, `ISSUE-COMMENT` and `CHECKS-DONE` still come only from `watch-pr-events.ps1 -Pr <n>`, so keep one per-PR watcher running for every PR whose events you must react to, and use the multi-PR one to notice failures and merges across all of them without polling each one yourself.

Both watchers poll over REST only (#2568): PR state and head sha from `repos/.../pulls/<n>`, checks from the head sha's `check-runs` and `status`; `gh pr checks` and `gh pr view` are GraphQL and are not used for polling. The one GraphQL read, the review threads, runs only when a PR's `updated_at` changed and the shared quota allows it (`tools/ai/gh-quota.ps1`; the note is `docs/engineering/github-api-quota.md`). When you run a GraphQL-only command by hand (the thread query and `resolveReviewThread` below, auto-merge, Projects v2), check the quota first with `gh api graphql -f query='{ rateLimit { remaining resetAt } }'` and wait for `resetAt` when `remaining` is low.

Never exclude `check-links` from either watcher's failure bucket: ignoring it hid a real failure from 2026-09-23 to 2026-09-26.

React to each event as it arrives:

| Event | Action |
|---|---|
| `CHECK-FAIL` | Read the failed job log (`gh run view <id> --log-failed`). If the cause is not obvious from the first errors, spawn `ci-diagnoser` with the job URL. |
| CodeRabbit inline comment | Verify the claim against the code before acting. Fix what is right; reply in the thread with the reason for anything declined. Every real finding outside the PR's scope becomes an issue (see the `open-issue` skill). |
| CodeRabbit "Review rate limited" (or no review posted after the normal wait) | Do not wait for it. Spawn `pr-reviewer` with the PR number in the foreground. Post its `artifacts/pr-review/<n>.md` as one PR review (`gh pr review --repo dlrivada/Encina <n> --comment --body-file artifacts/pr-review/<n>.md`) and add inline comments only for findings with an exact `file:line`. Record in the PR that CodeRabbit was skipped. A PR that also touches gates, CI workflows or `.github/scripts` still gets an `adversarial-reviewer` pass too (existing rule below, unchanged). This replaces the manual step first improvised on PR #1408. |
| `CHECKS-DONE` with failures | Fix, push, request `@coderabbitai review` again. |

Mechanical follow-ups (formatting, a config exclusion, replying to threads with decided text) go to `mechanical-fixer`. A PR that touches gates, CI workflows, `.github/scripts` or hooks, or that merges without a CodeRabbit review, gets an `adversarial-reviewer` pass before or right after the merge — `pr-reviewer` and `adversarial-reviewer` can both legitimately run on the same PR, since they check different things (a published PR against its linked issue and `.coderabbit.yaml`, vs. gates/CI/`.github/scripts` specifically). A PR that touches security, personal data or compliance (authentication, authorization, tenancy isolation, encryption and keys, audit trail, GDPR and the other compliance packages, secrets) also gets a `security-reviewer` pass (Opus, read-only, spawned by the orchestrator in the foreground; for a re-pushed head it is given the previous findings and the new head for a delta review); it adds to the other reviews and replaces none (#5158).

## 3. Merge

The orchestrator arms auto-merge itself, once the reviews say merge (`pr-reviewer`, plus `adversarial-reviewer` for gates, CI, workflows, `.github/scripts` and hooks, and `security-reviewer` for a PR that touches security, personal data or compliance, whose verdict must be merge on the current head: after a re-push it is a delta review, and auto-merge is neither armed nor kept armed until that review says merge: record the reviewed head SHA, and after a re-push run `gh pr merge <n> --disable-auto` until the delta review says merge, #5158) and every review thread (bots included) is fixed or answered and resolved (the maintainer's standing authorisation of 2026-10-02: handing over the command added latency and no decision). A PR that needs a maintainer decision (design, scope, a breaking choice) goes to them first. Changes to branch protection stay the maintainer's. Name the PRs you armed in the summary to the maintainer. The command:

```powershell
gh pr merge <n> --repo dlrivada/Encina --auto --squash
```

If the PR shows `mergeStateStatus: BLOCKED` with every check green, look for unresolved review threads before anything else:

```powershell
gh api graphql -f query='query { repository(owner:"dlrivada", name:"Encina") { pullRequest(number: <n>) { reviewThreads(first: 100) { nodes { id isResolved comments(first: 1) { nodes { author { login } body } } } } } } }'
gh api graphql -f query='mutation { resolveReviewThread(input: { threadId: "<id>" }) { thread { isResolved } } }'
```

Resolve a thread only after its point is fixed or answered.

Changing a PR's base (for example after the PR it was stacked on merges) **drops auto-merge**. Arm it again with the command above once the reviews still say merge.

### Merge train

When many reviewed PRs wait, the orchestrator lands them with `tools/ai/merge/` instead of one generated script per PR (#5163; flags, the state file and the self-test are in `tools/ai/merge/README.md`). Orchestrator only: workers never run these, and the scripts refuse inside `.claude/worktrees` (only `-WhatIf`, a read-only dry run, and the self-test's fake `gh` run there).

- `merge-when-green.ps1 -Pr <n> -Sha <40 hex>`: one PR. `merge-chain.ps1 -Queue <file> -StateFile <file>`: a live queue of `pr:headPrefix` lines (`#` comments; re-read on every pass, so lines can be added or reordered). `merge-plans-queue.ps1`: the same format for plans-only PRs (every file under `docs/plans/`, merged without updating them with main). `build-merge-train.ps1` then `land-merge-train.ps1`: origin/main plus the reviewed heads in a `ci/<name>` worktree, one CI run, then the PRs merged without repeating their CI.
- Invariants: the squash merge is pinned to the reviewed head; a moved head, a failed check, a missing or unsuccessful `ci-result`, an empty check list, an unresolved review thread (all pages are read) or a base other than `main` stops it; a failed, empty or unparsable GitHub answer waits and then stops, it never merges; `update-branch` is accepted only when the new head is a merge of main onto the reviewed head (at most 5 times); a PR behind main only in `docs/plans/` is not updated.
- Prerequisites are those of section 3 and the tooling does not check them: only queue or train a PR whose reviews say merge on that exact head (a re-pushed head needs its delta review first), whose review threads are resolved, and that needs no maintainer decision; the `pr:headPrefix` line is the record of the head that was reviewed.
- A train is landed only if main holds, before every merge call, nothing but the squash commits of this train's PRs and commits that touch the allowed paths (`docs/plans/*`); `ci/<name>` holds only the listed PR heads and their merge commits, each with exactly the tree a plain merge of its parents gives; `origin` is the repository; the CI run owns the `ci-result` of the train head; and no PR is `blocked` or `dirty`. A PR already merged with its reviewed head (a crash after the merge call) is recognised on resume.
- External fork PRs are refused by the tooling: the maintainer merges those.
- State and resume: each script writes its `-StateFile` (items with `pr`, `head`, `state`, a heartbeat at least every minute while waiting). Start it again with the same file and merged items are skipped; `merge-chain.ps1 -StateFile <file> -Status` prints `dead run` when the heartbeat is older than 10 minutes. A `stopped` item stays stopped for that head: add the PR again with its new head, or pass `-RetryStopped`.
- Before trusting a change to these scripts run `pwsh tools/ai/merge/merge-selftest.ps1` (offline, fake `gh`); try a real queue first with `-WhatIf`.

## 4. After the merge

- Remove the worktree and the local branch: `git worktree remove .claude/worktrees/<name>` then `git branch -D <branch>`. If a file lock keeps the directory, remove it later and note it.
- Stop the PR's monitor.
- Update the session handoff in memory when the PR closes a tracked step.
- In the final summary, list every issue opened during the cycle.
