# tools/ai/session

Scripts that keep the local repository tidy between orchestrator sessions (#5168). The folder has two jobs. The reaper removes the worktrees and local branches of pull requests that are already merged, without ever deleting work that is not merged. The session-start check (#5169) reports, read-only, what is dead, stale or behind.

The workflow around these scripts (when to run them, the handoff) is described in the [session-cycle skill](../../../.claude/skills/session-cycle/SKILL.md).

## What is in this folder

| File | Purpose |
| --- | --- |
| `reap-merged.ps1` | The reaper. Decides, for every worktree and local branch, whether it is safe to delete, and deletes it only with `-Execute`. |
| `_session-lib.ps1` | Shared helpers, dot-sourced by the reaper: git worktree parsing, the "is this path inside `.claude/worktrees`" test and the bulk pull request read (GitHub GraphQL, 100 per page) and the fresh per-pull-request confirmation. It is not run on its own. |
| `reap-merged-selftest.ps1` | The self-test of the reaper. It builds throwaway repositories and checks every decision. |
| `session-start-check.ps1` | The session-start check (#5169): one read-only command that says what is dead, stale or behind. |
| `session-start-check-selftest.ps1` | The self-test of the check. It also covers the heartbeat helper and a real `watch-worktrees.ps1` run. |
| `_heartbeat.ps1` | The heartbeat helper, dot-sourced by `tools/ai/watch-open-prs.ps1`, `watch-pr-events.ps1` and `watch-worktrees.ps1`. It is not run on its own. |

A prompt generator (#5170) is a planned later addition and does not exist yet. Do not rely on it.

## Running the session-start check

Run it from the main checkout.

```powershell
pwsh tools/ai/session/session-start-check.ps1
```

The check is read-only: it changes nothing and runs no fetch. It reads the remote with `git ls-remote` (no credential prompt, 20 second timeout). It prints one block per check: the check, its status, a detail, and a `next:` line with the next command to run.

| Status | Meaning |
| --- | --- |
| `OK` | The check read its source and found nothing to do. |
| `WARN` | Something needs attention. |
| `FAIL` | Something that must run or be in sync does not. |
| `UNKNOWN` | The check could not read its source. It is never reported as `OK`. |

The exit code is 1 only when a check is `FAIL`, otherwise 0; it is 2 when the repository cannot be read.

| Check | What it reads | WARN / FAIL / UNKNOWN |
| --- | --- | --- |
| `watcher:<name>` | `artifacts/session/heartbeat/<name>.json`. Expected watchers: `watch-open-prs`, `watch-worktrees`; any other `*.json` heartbeat file, for example `watch-pr-events-<pr>`, is checked too. | A missing file, a dead process or a heartbeat older than 15 minutes is `FAIL` for an expected watcher and `WARN` for a per-pull-request one. The stale row's next command says to look for a gh-quota back-off before `Stop-Process`. A watcher that is alive and whose heartbeat is fresh is `WARN` ("running but its last successful poll is N min old") when its `lastSuccessUtc` is older than the limit, or when no poll has succeeded since the start and the watcher started longer ago than the limit. An unreadable file, or a file without a pid, is `UNKNOWN`; so is a `heartbeatUtc`, `startedUtc` or `lastSuccessUtc` more than 2 minutes in the future, never `OK`. The next command re-arms it, for example `pwsh -NoProfile -File tools/ai/watch-pr-events.ps1 -Pr <n>`. |
| `main-checkout` | The `HEAD` of the main checkout, not the local branch `main` (the main checkout works on a detached `HEAD` by design), against the remote `main` read by `git ls-remote`. | A detached `HEAD` at `origin/main` is `OK` even when the local branch `main` is behind. `HEAD` ahead of `origin/main` is `FAIL` when the checkout is on the branch `main` and `WARN` otherwise. `HEAD` behind, a stale `origin/main` ref, the checkout being on a named branch other than `main`, or any modified or untracked file other than the expected ones is `WARN`. Modified tracked files under `.claude/agents/lessons/` are expected and only mentioned. A remote that was not read adds an `UNKNOWN` note. The next command (`git fetch origin`, then `git merge --ff-only origin/main`) works on a detached `HEAD`. |
| `priority-data` | `generatedAtUtc` of `artifacts/priority/scores.json`. | Older than 24 hours is `WARN`; unreadable, or more than 2 minutes in the future, is `UNKNOWN`. |
| `board-snapshots` | The newest `artifacts/site-health/board-refresh-*` folder. | Older than 24 hours is `WARN`; none, or dated more than 2 minutes in the future, is `UNKNOWN`. |
| `board-check` | `tools/ai/board/check-board.ps1` on the same export (#5477): freshness, destinations, decisions, drift. | Tabs reported `STALE` are `WARN`, never a blocker. Without an export it is `UNKNOWN`. |
| `board-drift` | `tools/ai/board/reconcile-board.ps1 -DryRun`, run only with `-BoardCurrentDir` and `-BoardVersions` (an ArtifactData export of the board). | `DRIFT` lines are `WARN`. Without both parameters it is `UNKNOWN`, because a script cannot read the live board. |
| `unpushed-branches` | Local branches not merged into `origin/main`, judged with the pull request read of the single reaper dry run. | Only branches checked out in a worktree, or whose last commit is newer than `-UnpushedDays` (14), and whose commits are reachable from no remote ref, are listed (newest first) and set the status (`WARN`). A branch with a merged pull request at its tip (the reaper rows carry `MergedPrAtTip`, true when the bulk read holds a merged pull request whose head sha equals the tip, whatever the reaper decided for the row) is skipped; `MergedPrAtTip` null means unknown. Older branches are only counted in the detail ("N older branch(es) ... not listed") and never change the status. The status is `UNKNOWN` when no branch is listed and a recent local-only branch could not be judged (its `MergedPrAtTip` is null, it has no reaper row, or its git check failed); when a branch is listed, such failures only add a "not judged" note. |
| `merged-worktrees` | The same single reaper dry run (one bulk GraphQL read; its API calls are shown in the detail). | `WARN` when something can be reaped (the detail counts worktrees and branches), also noting worktrees kept for unsaved worker output (issue files or ledger rows). `WARN` also when a worktree or branch whose bulk read holds a merged pull request at its tip (`MergedPrAtTip` true) is kept by the reaper for another reason (dirty, stash, issue files, ledger rows, ...); the detail lists the reasons with counts. `keep: recent activity` (reaper quiet period, only mentioned), the current session, the main checkout, the base branch and audit worktrees are not counted. `OK` only when nothing waits. `UNKNOWN` when the reaper dry run failed, or when nothing waits and the pull request read failed or was incomplete (with something waiting, a failed read only adds a "not judged" note). |

Parameters:

| Parameter | Default and meaning |
| --- | --- |
| `-Repo`, `-Root` | `dlrivada/Encina`; any path inside the repository (the current directory). |
| `-BaseRef` | `origin/main`. |
| `-ExpectedWatchers` | The watchers that must run: `watch-open-prs` and `watch-worktrees`. A comma list is accepted. |
| `-HeartbeatDir`, `-HeartbeatStaleMinutes` | The heartbeat folder of the main checkout; `15`. |
| `-PriorityFile`, `-PriorityMaxAgeHours` | `artifacts/priority/scores.json`; `24`. |
| `-BoardRefreshDir`, `-BoardMaxAgeHours` | `artifacts/site-health`; `24`. |
| `-BoardCurrentDir`, `-BoardVersions` | The board export and its versions sidecar, for `board-drift` and `board-check`. |
| `-BoardCheckScript`, `-BoardSessionStartUtc` | `check-board.ps1` (#5477) and the session start it compares with (default: `-NowUtc`). |
| `-ReconcileScript`, `-ReapScript` | Override the board reconciler and the reaper (tests). |
| `-RemoteTimeoutSeconds` | `20`, the `git ls-remote` timeout. |
| `-UnpushedDays` | `14`. Unpushed branches are listed, and decide the status, only when checked out in a worktree or when their last commit is newer than this many days. |
| `-OutJson` | Writes the rows as JSON. |
| `-PrFixture`, `-NowUtc`, `-NoRemote` | Self-test only: a pull request fixture, a fixed clock, no `git ls-remote`. |
| `-QuietMinutes` | Self-test only: passed to the reaper as its `-QuietMinutes`; the reaper's default (60) applies when it is not given. |

## Heartbeats

Each long-running watcher writes `artifacts/session/heartbeat/<name>.json` in the main checkout, through `_heartbeat.ps1`, once per loop iteration: `watch-open-prs` and `watch-pr-events` every 60 seconds, `watch-worktrees` every 120 seconds (their default `-IntervalSeconds`; the 15 minute limit covers both, and `-HeartbeatStaleMinutes` must stay above any longer interval; it is 15, not 10, because a gh-quota back-off can sleep up to 10 minutes or longer after a primary rate limit). The file holds:

```json
{ "name": "watch-worktrees", "pid": 1234, "startedUtc": "...", "heartbeatUtc": "...", "lastSuccessUtc": "..." }
```

- `heartbeatUtc` says the loop turns. `lastSuccessUtc` is absent until the first successful poll and is written after a successful poll by all three watchers; it keeps its previous value when a poll fails, so a watcher whose polls always fail does not look alive.

- `watch-pr-events` runs one process per pull request, so its name is `watch-pr-events-<pr>`.
- A normal stop (Ctrl+C, or for `watch-pr-events` also its pull request merged or closed) removes the file, but only if that process wrote it.
- A watcher killed by the harness leaves the file. The check then reports it as dead (process gone) or stale, with the re-arm command.
- A `-Once` run writes nothing. The watchers' output lines are unchanged.
- `ENCINA_HEARTBEAT_DIR` overrides the folder (tests).
- A watcher started before this change has no file and shows as not running until it is re-armed.

## Running the reaper

Run it from the main checkout (current directory at the repository root).

```powershell
# Dry run (the default): prints a decision for every worktree and branch, deletes nothing.
pwsh tools/ai/session/reap-merged.ps1

# Acts. -Limit caps how many worktrees/branches one run reaps.
pwsh tools/ai/session/reap-merged.ps1 -Execute -Limit 20
```

Always read the dry run first. `-Execute` is for the orchestrator only: the script refuses it (prints `REFUSED` and exits with code 2) when the current directory, or the script itself, is inside `.claude/worktrees`. Workers never run it.

The refusal only checks paths (the current directory and the script's own location). It is a guard against accidents, not a security boundary: anyone who can run the script from outside `.claude/worktrees` can use `-Execute`.

Other parameters: `-Repo` (default `dlrivada/Encina`), `-Root` (any path inside the repository), `-LogPath`, and `-OutJson` (writes the decisions as JSON). Every row of that JSON carries `MergedPrAtTip` (`true` when the bulk read holds a merged pull request whose head sha equals the row's sha, `false` when it holds none, `null` when the read is unknown) and `MergedPrNumber`, whatever the row's decision, so the session check can skip merged branches. `-PrFixture`, `-PagesFixture` and `-SelfTestHook` exist only for the self-test: `-PrFixture` replaces the GitHub read with a JSON map per branch, `-PagesFixture` replaces the GraphQL calls with a JSON array of GraphQL pages, and `-SelfTestHook` dot-sources a script at the hook points `after-decision`, `after-fresh` and `before-delete` of the `-Execute` loop to simulate a change of state. Do not use any of them outside the self-test. With `-Execute`, the three are refused (`REFUSED`, exit code 2) unless the repository carries the self-test's marker file (`reap-selftest-throwaway`) in its git directory; only the self-test's throwaway repository has it, so a fixture can never drive deletions in a real repository.

## How it reads GitHub

The script never asks GitHub about one branch at a time. A per-branch lookup exhausted the hourly quota, so it now:

1. Reads every pull request of the repository once through GraphQL, 100 per page, with the fields `number`, `state`, `headRefName`, `headRefOid`, `baseRefName`, `isCrossRepository` and `mergedAt`.
2. Builds a branch to pull requests map locally and decides every worktree and branch from it. Pull requests from forks (`isCrossRepository`) are ignored. GraphQL integer variables are passed to `gh` with `-F` and string variables with `-f`.
3. With `-Execute`, confirms each candidate with one fresh GraphQL call right before its removal (see below).

A failed call (each call is tried up to three times), an empty page before the end, or fewer nodes than `totalCount` means the read is UNKNOWN: every branch is kept as `keep: lookup failed`, never as `keep: no PR`.

The last line of the output is `API calls: N`, the number of GraphQL calls made, including retries and the confirmations. Measurement: on 2026-12-15 a dry run of `tools/ai/session/reap-merged.ps1` on this repository made 16 API calls.

At start the reaper clears the repository-local git environment variables (`GIT_DIR`, `GIT_INDEX_FILE`, `GIT_WORK_TREE` and the like), which would otherwise send every `git -C <dir>` call to another repository. The self-test clears them too and restores them at the end.

## What it decides

A worktree or branch is **reaped** only when all of these hold:

- A pull request of that branch, taken from the bulk GraphQL read, is merged (`mergedAt` set), its base is `main`, and its `headRefOid` equals the local branch tip, so the tip is exactly what was merged.
- No open pull request of the branch exists.
- The worktree is clean: no modified, staged or untracked file (`git status` runs with `--untracked-files=all`, so files inside untracked folders count), and no stash on the branch.
- The worktree holds no unsaved worker output that git ignores: no file at all under `artifacts/issues` or `artifacts/decisions` (both folders, recursively; follow-up issue drafts nobody has opened and decision registers), and no `artifacts/local-ai/<name>.csv` ledger with a row (any line after the header) that is missing from the main checkout's `artifacts/local-ai/<name>.csv` (the orchestrator copies those rows to the main checkout first; rows already copied do not block). Rows are compared in an ordinal, case-sensitive set, so rows that differ only in case are different rows. Hidden files under the two `artifacts` folders count.
- It is not the main checkout, the current session's worktree, a locked worktree, a `wia-<n>` audit worktree or a detached HEAD, and the branch is not `main` or `master`.
- It has no recent activity: no HEAD, index or `logs/HEAD` file of its git directory and no file under its `artifacts` folder (hidden files included; `bin`, `obj`, `coverage` and `test-results` under `artifacts` are skipped) was written within `-QuietMinutes` (default 60). The check runs at decision time and again before the removal, so a writer that stopped just now keeps the worktree. An ignored draft is protected only when it is written before that last check: a file written after it, between the check and `git worktree remove`, is not covered. Git runs with optional locks off (`GIT_OPTIONAL_LOCKS=0`), so the reaper's own status call never rewrites the index and never counts as activity. `-QuietMinutes 0` turns the check off (self-test only). Run `-Execute` when no worker is active: the quiet period only covers a worker that has just stopped.

The repository squash-merges, so a merged branch is never an ancestor of `origin/main` and `git branch -d` refuses every one. The worktree is removed without `--force`. The branch is then deleted in four steps:

1. The worktree list is read; a branch checked out in any worktree, or an unreadable list, keeps the branch.
2. The ref is deleted with `git update-ref -d refs/heads/<branch> <decided sha>`. The old value makes it atomic: the ref is deleted only while its tip is still the decided sha, so a moved tip fails and is kept with its new tip (`keep: tip moved`). No git message is parsed.
3. The worktree list is read again. A checkout that appeared during the delete recreates the ref at the decided sha (`git update-ref refs/heads/<branch> <sha> ''`, create only) and the row is kept (`keep: checked out during the delete`). If the recreate fails, the log warning prints the exact restore command.
4. Only then the `[branch "<name>"]` config section is removed.

`update-ref -d` does not refuse a checked-out branch, which is why the list is read before and after it. Known limit: a commit made in a worktree that checks the branch out between step 2 and step 3 starts without a parent; the recreate then fails and the warning says how to restore. A moved tip can also be found with `git fsck --lost-found`.

Order of an `-Execute` removal for each candidate:

1. One fresh GraphQL call for that pull request, because the bulk read may be minutes old. It must be closed with `mergedAt` set, have the same head sha as the local tip and have `main` as its base; otherwise the item is kept as `keep: PR changed or unconfirmed` (also when the call fails).
2. Every local check, then the removal at once: the branch tip, the clean and stash checks, the files under `artifacts/issues` and `artifacts/decisions` (hidden files included), the ledger rows and the worktree identity. If the tip moved or a check now fails, the item is kept.
3. Before `git worktree remove`, the worktree at that path is read again: it must have the same branch, not be detached, not be locked and have HEAD equal to the decided sha; otherwise the item is kept as `keep: worktree changed`.

The slow remote call runs first so that nothing slow runs after the local checks. A small window remains: a few milliseconds between the last check and `git worktree remove`. Git offers no lock to close it.

When a merged and a closed-unmerged pull request exist at the same tip, the merged one decides.

Anything else is kept, and the reason is printed. The script fails safe: when the pull request read is incomplete or fails, it keeps everything.

| Decision | Meaning |
| --- | --- |
| `reap` | Safe to delete (`reaped` after `-Execute`). |
| `keep: main checkout` | The main checkout is never touched. |
| `keep: current session` | The worktree you are running from. |
| `keep: locked` | The worktree is locked. |
| `keep: audit worktree` | A `wia-<n>` audit worktree or branch. |
| `keep: detached` | Detached HEAD, no branch to judge. |
| `keep: base branch` | `main` or `master`. |
| `keep: status failed` | `git status` failed in the worktree. |
| `keep: dirty` | Modified, staged or untracked files. |
| `keep: issue files` | Any file under `artifacts/issues` or `artifacts/decisions`. |
| `keep: unmerged ledger rows (<file>)` | A row of the worktree's `artifacts/local-ai/<file>` is missing from the main checkout's file of the same name; copy the rows first. |
| `keep: checked out in a worktree` | A worktree had the branch checked out before the delete (`keep: worktree list unreadable` when the worktree list could not be read). |
| `keep: checked out during the delete` | A worktree checked the branch out between the delete and the second read; the ref was recreated at the decided sha. |
| `keep: recent activity` | HEAD, index or `logs/HEAD` of the worktree's git directory, or a file under its `artifacts` folder, was written within `-QuietMinutes`. |
| `keep: worktree changed` | `-Execute` only: the worktree at the path no longer has the decided branch and HEAD, is detached or is locked. |
| `partial: worktree removed, branch kept` | The worktree was removed but the branch was kept (checked out before the delete, or the ref delete refused); the log line is `PARTIAL`, not `KEPT`. |
| `partial: worktree removed, branch restored (...)` | The worktree was removed; the branch was checked out during the delete and its ref was recreated. |
| `keep: stash` | A stash exists on the branch. |
| `keep: stash check failed` | `git stash list` failed, so the stash state is unknown. |
| `keep: lookup failed` | The bulk pull request read failed or was incomplete (a failed call, an empty page before the end, fewer nodes than `totalCount`), so the state of every branch is unknown. |
| `keep: no PR` | The complete read found no pull request (from this repository, not a fork) for the branch. |
| `keep: open PR` | A pull request of the branch is still open. |
| `keep: tip moved` | No pull request has a head sha equal to the local tip, or the tip changed during the run. |
| `keep: PR changed or unconfirmed` | `-Execute` only: the fresh call right before the removal failed, or showed a pull request that is not merged, has another head sha or another base. |
| `keep: PR base is not main` | The pull request at the tip was merged or closed into another branch (a stacked PR), so its commits never reached `main`. |
| `keep: PR closed unmerged` | The pull request was closed without merging. |
| `reap (over limit)` | Would be reaped, but `-Limit` was reached. |
| `failed: worktree remove` / `failed: branch delete` | The deletion was attempted and git refused. |

Ignored files (for example under `artifacts/`) do not block a reap; they are printed before the worktree is removed.

## Log and restore

Every `-Execute` deletion (and every failure) is appended to `artifacts/session/reaper.log` of the main checkout, with the branch, head sha and pull request number. A reaped line ends with the restore command:

```powershell
git branch <name> <sha>
```

The worktree removal is logged at once (`REMOVED worktree ...`) and counts once against `-Limit` when it succeeds. A branch failure after that is reported as `partial: worktree removed, branch kept` (log `PARTIAL`), not `KEPT`.

When `git worktree remove` fails (on Windows, usually a file lock), the script logs `FAILED worktree remove`, keeps the branch, continues and still exits 0. Remove that folder later by hand. Exit code 2 is only for a refused `-Execute` or an unusable repository.

## Running the self-tests

```powershell
pwsh tools/ai/session/session-start-check-selftest.ps1
pwsh tools/ai/session/reap-merged-selftest.ps1
```

The session-start check test prints `SELFTEST PASSED` or `SELFTEST FAILED` (exit 0 or 1). It uses throwaway repositories and a stub of the board reconciler, needs no network, and compares `git status` and every file before and after a run to prove the check is read-only.

The reaper test creates throwaway repositories under the temp folder, runs copies of the scripts there with fake pull request fixtures (no GitHub calls), and prints `SELFTEST PASSED` (exit 0) or `SELFTEST FAILED` (exit 1). It runs `-Execute` only against those throwaway repositories, never against the real one, and deletes them at the end.
