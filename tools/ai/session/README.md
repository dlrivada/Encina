# tools/ai/session

Scripts that keep the local repository tidy between orchestrator sessions (#5168). Today the folder has one job: remove the worktrees and local branches of pull requests that are already merged, without ever deleting work that is not merged.

The workflow around these scripts (when to run them, the handoff) is described in the [session-cycle skill](../../../.claude/skills/session-cycle/SKILL.md).

## What is in this folder

| File | Purpose |
| --- | --- |
| `reap-merged.ps1` | The reaper. Decides, for every worktree and local branch, whether it is safe to delete, and deletes it only with `-Execute`. |
| `_session-lib.ps1` | Shared helpers, dot-sourced by the reaper: git worktree parsing, the "is this path inside `.claude/worktrees`" test and the pull request lookup (GitHub REST only, never GraphQL). It is not run on its own. |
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

Other parameters: `-Repo` (default `dlrivada/Encina`), `-Root` (any path inside the repository), `-LogPath`, and `-OutJson` (writes the decisions as JSON).

## What it decides

A worktree or branch is **reaped** only when all of these hold:

- A pull request of that branch (REST `pulls?head=<owner>:<branch>&state=all`) is merged, and its `head.sha` equals the local branch tip, so the tip is exactly what was merged.
- No open pull request of the branch exists.
- The worktree is clean: no modified, staged or untracked file, no stash on the branch, and no `artifacts/issues/*.md` file (those are follow-up issues nobody has opened yet).
- It is not the main checkout, the current session's worktree, a locked worktree, a `wia-<n>` audit worktree or a detached HEAD, and the branch is not `main` or `master`.

The repository squash-merges, so a merged branch is never an ancestor of `origin/main` and `git branch -d` refuses every one. The script uses `git branch -D` only for that reason, and only after the check that the tip equals the merged `head.sha`. The worktree is removed without `--force`.

Anything else is kept, and the reason is printed. The script fails safe: when the pull request lookup fails, it keeps.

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
| `keep: issue files` | `artifacts/issues/*.md` present. |
| `keep: stash` | A stash exists on the branch. |
| `keep: lookup failed` | The pull request lookup failed. |
| `keep: no PR` | The branch has no pull request. |
| `keep: open PR` | A pull request of the branch is still open. |
| `keep: tip moved` | No pull request has a `head.sha` equal to the local tip, or the tip changed during the run. |
| `keep: PR closed unmerged` | The pull request was closed without merging. |
| `reap (over limit)` | Would be reaped, but `-Limit` was reached. |
| `failed: worktree remove` / `failed: branch delete` | The deletion was attempted and git refused. |

Ignored files (for example under `artifacts/`) do not block a reap; they are printed before the worktree is removed.

## Log and restore

Every `-Execute` deletion (and every failure) is appended to `artifacts/session/reaper.log` of the main checkout, with the branch, head sha and pull request number. A reaped line ends with the restore command:

```powershell
git branch <name> <sha>
```

When `git worktree remove` fails (on Windows, usually a file lock), the script logs `FAILED worktree remove`, keeps the branch, continues and still exits 0. Remove that folder later by hand. Exit code 2 is only for a refused `-Execute` or an unusable repository.

## Running the self-test

```powershell
pwsh tools/ai/session/reap-merged-selftest.ps1
```

The test creates throwaway repositories under the temp folder, runs copies of the scripts there with a fake pull request fixture, and prints `SELFTEST PASSED` (exit 0) or `SELFTEST FAILED` (exit 1). It runs `-Execute` only against those throwaway repositories, never against the real one, and deletes them at the end.
