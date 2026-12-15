# tools/ai/session

Scripts that keep the local repository tidy between orchestrator sessions (#5168). Today the folder has one job: remove the worktrees and local branches of pull requests that are already merged, without ever deleting work that is not merged.

The workflow around these scripts (when to run them, the handoff) is described in the [session-cycle skill](../../../.claude/skills/session-cycle/SKILL.md).

## What is in this folder

| File | Purpose |
| --- | --- |
| `reap-merged.ps1` | The reaper. Decides, for every worktree and local branch, whether it is safe to delete, and deletes it only with `-Execute`. |
| `_session-lib.ps1` | Shared helpers, dot-sourced by the reaper: git worktree parsing, the "is this path inside `.claude/worktrees`" test and the bulk pull request read (GitHub GraphQL, 100 per page) and the fresh per-pull-request confirmation. It is not run on its own. |
| `reap-merged-selftest.ps1` | The self-test of the reaper. It builds throwaway repositories and checks every decision. |

Planned later additions, which do not exist yet: a session-start check (#5169) and a prompt generator (#5170). Do not rely on them.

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

The repository squash-merges, so a merged branch is never an ancestor of `origin/main` and `git branch -d` refuses every one. The worktree is removed without `--force`, and then the branch is deleted with `git branch -D`, run with `core.abbrev=40` so git reports the full sha it deleted. `branch -D` refuses a branch that is checked out in any worktree, and that refusal is what produces the decision `keep: checked out in a worktree`. It also removes the `[branch "<name>"]` config section, so nothing is left behind. `branch -D` does not compare the sha itself, so the script compares the full deleted sha with the decided one; on a mismatch (the tip moved) it recreates the ref at the deleted sha at once and logs a `KEPT ... the tip moved` line.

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
| `keep: checked out in a worktree` | `git branch -D` refused because a worktree still has the branch checked out. |
| `keep: worktree changed` | `-Execute` only: the worktree at the path no longer has the decided branch and HEAD, is detached or is locked. |
| `partial: worktree removed, branch kept` | The worktree was removed but `git branch -D` refused; the log line is `PARTIAL`, not `KEPT`. |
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

## Running the self-test

```powershell
pwsh tools/ai/session/reap-merged-selftest.ps1
```

The test creates throwaway repositories under the temp folder, runs copies of the scripts there with fake pull request fixtures (no GitHub calls), and prints `SELFTEST PASSED` (exit 0) or `SELFTEST FAILED` (exit 1). It runs `-Execute` only against those throwaway repositories, never against the real one, and deletes them at the end.
