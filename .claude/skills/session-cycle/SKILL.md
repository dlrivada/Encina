---
name: session-cycle
description: Open and close an orchestrator session in a fixed order - sync the main checkout, read the state, work, then clean up the worktrees and local branches of merged pull requests with the safe reaper (tools/ai/session/reap-merged.ps1) and leave a handoff, with a read-only session-start check (tools/ai/session/session-start-check.ps1) at the start. Use at the start and at the end of every orchestrator session.
---

# Session cycle

The checklists that open and close an orchestrator session. Main session (orchestrator) only: workers never run the reaper, and the script refuses `-Execute` from inside `.claude/worktrees`.

## 1. Start of session

1. Sync the main checkout: `git -C D:\Proyectos\Encina fetch origin` then `git -C D:\Proyectos\Encina merge --ff-only origin/main`. Stay in the main checkout (cwd at the repository root); use `git -C <worktree>` for worktrees.
2. Read the handoff of the last session (`artifacts/handoff/next-session-<date>.md` and `prompt-<date>.md`) and the plan of the area you will work on.
3. Check the open pull requests and the contributors' activity (`pr-cycle` skill, section 2).
4. Run the session-start check (read-only; it changes nothing) and act on every `FAIL`, `WARN` and `UNKNOWN` row before choosing work:

```powershell
pwsh tools/ai/session/session-start-check.ps1
```

   It prints one table (check, status, detail, next command). `OK`, `WARN`, `FAIL`, or `UNKNOWN` when a check could not read its source (never read `UNKNOWN` as fine). Exit code 1 means a `FAIL`. The checks:

   | Check | Looks at | `FAIL` when |
   | --- | --- | --- |
   | `watcher:<name>` | the heartbeat file of each watcher (`artifacts/session/heartbeat/<name>.json`): `watch-open-prs`, `watch-worktrees` (expected) and any `watch-pr-events-<pr>` | an expected watcher has no file, its process is gone (killed with its session) or its heartbeat is older than 15 minutes (a gh-quota back-off can sleep that long: read the process output before `Stop-Process`); `WARN` when the loop turns but its last successful poll (`lastSuccessUtc`) is older than 15 minutes; `UNKNOWN` for a time in the future; the row names the command that re-arms it |
   | `main-checkout` | the HEAD of the main checkout (it works on a detached HEAD by design, so not the local `main` branch) against the remote `origin/main`, and cleanliness (modified lessons files under `.claude/agents/lessons/` are expected) | HEAD has commits that are not on `origin/main` while on the branch `main` (`WARN` when only behind, detached or dirty) |
   | `priority-data` | `artifacts/priority/scores.json` `generatedAtUtc` | never (`WARN` older than 24 h) |
   | `board-snapshots` | newest `artifacts/site-health/board-refresh-*` snapshot | never (`WARN` older than 24 h) |
   | `board-drift` | `reconcile-board.ps1 -DryRun`, only when given `-BoardCurrentDir` and `-BoardVersions` (an `ArtifactData` export; `tools/ai/board/README.md`) | never (`WARN` on `DRIFT` lines, `UNKNOWN` without an export) |
   | `board-check` | `tools/ai/board/check-board.ps1` on the same export: every tab fresh against the session start, every recommendation with one destination, closed issues, repeated recommendations, `needs-decision` agreement, reconciler drift (#5477) | never (`WARN` listing the first three `STALE` tabs; `UNKNOWN` without an export) |
   | `unpushed-branches` | local branches with commits that are neither on the remote nor in a merged pull request | never (`WARN`) |
   | `merged-worktrees` | the reaper dry run | never (`WARN` when something can be reaped, or when a worktree with a merged pull request at its tip is kept for dirty files, a stash, issue files or ledger rows; the row lists the reasons; recently active worktrees are only mentioned) |

   Watchers started before the heartbeat existed show as not running until they are re-armed with the command in the row.

5. Do not run the reaper again to find what can be reaped: the check ran the reaper dry run once and its single result feeds both the `unpushed-branches` and the `merged-worktrees` rows. That run costs one bulk GraphQL read of the pull requests (measured on 2026-12-15 on the maintainer's checkout with about 1,300 local branches, running `pwsh tools/ai/session/session-start-check.ps1`: 16 API calls, 3 min 47 s for the whole check; your numbers depend on the branch count and the network); the `merged-worktrees` row repeats the reaper's `API calls: N`. A failed or incomplete read makes both rows `UNKNOWN` (`keep: lookup failed`), never `OK`. Run the reaper yourself only when you need the full decision table (for example to see why a worktree is kept), and read it before choosing work: a worktree that shows `keep: dirty` or `keep: issue files` holds work somebody has not finished.

```powershell
pwsh tools/ai/session/reap-merged.ps1
```

A prompt generator is planned as a later addition (#5170); it does not exist yet, so do not rely on it.

## 2. During the session

- Board check (#5477): export the board (`tools/ai/board/README.md`, "The export"), then run `pwsh -NoProfile -File tools/ai/board/check-board.ps1 -ExportDir <export> -SessionStartUtc <session start>` at the start, after every change of the board that you report as complete, and at the close (section 4). Refresh each `STALE` tab, export again and rerun. Say "the board is up to date" only with exit code 0, and quote the output. Never paste this output into a pull request or an issue: it is board data.
- One issue, one worker, one worktree under `.claude/worktrees/<name>` (`worker-brief` skill). Keep `artifacts/issues/*.md` follow-up drafts until the orchestrator opens them: the reaper keeps a worktree that holds any.
- Merge through the `pr-cycle` skill; its section 4 removes the worktree of the PR it just merged by hand.

## 3. End of session: clean up

The reaper removes the worktrees and local branches of merged pull requests. Always look at the dry run first.

```powershell
pwsh tools/ai/session/reap-merged.ps1                      # dry run (the default): prints the decision per worktree and branch
pwsh tools/ai/session/reap-merged.ps1 -Execute -Limit 20   # acts; orchestrator only, cwd in the main checkout
```

A worktree or branch is reaped only when all of these hold; otherwise it is kept and the reason printed (`keep: dirty`, `keep: tip moved`, `keep: open PR`, `keep: no PR`, `keep: lookup failed`, `keep: locked`, `keep: audit worktree`, `keep: issue files`, `keep: stash`, `keep: current session`, `keep: detached`, `keep: PR closed unmerged`, `keep: checked out during the delete`, `keep: recent activity`):

- a pull request of the branch is merged into `main` and its head sha equals the local branch tip. The script reads every pull request of the repository once through GraphQL (100 per page, one page per 100 pull requests: 16 API calls in the dry run of 2026-12-15 (tools/ai/session/reap-merged.ps1), never one call per branch, so it is safe at every session start; its last line prints `API calls: N`); an incomplete read is unknown and keeps everything, and each removal is confirmed with one fresh call first. The repository squash-merges, so the branch is never an ancestor of `origin/main` and `git branch -d` would refuse every one; the branch is deleted with `git update-ref -d <ref> <decided sha>`, which deletes it only while its tip is still the decided sha (a moved tip is kept). The worktree list is read before and after the delete: a checkout found at either point keeps the branch, and a checkout after the delete recreates the ref at the decided sha. The `branch.<name>` config section is removed last. When a merged and a closed-unmerged PR sit at the same tip, the merged one decides;
- no open pull request of the branch exists;
- the worktree is clean (no modified, staged or untracked file, no stash on the branch). Any file under `artifacts/issues` or `artifacts/decisions` (follow-up drafts and decision registers, which are git-ignored and would be deleted with the worktree) blocks it, and so does an `artifacts/local-ai/*.csv` ledger with a row missing from the main checkout's ledger of the same name: the reason is printed so you copy them first (rows already copied do not block). Other ignored files under `artifacts/` are printed before the removal. These checks run again right before each removal;
- it is not the main checkout, the current session's worktree, a locked worktree, a `wia-<n>` audit worktree or a detached HEAD;
- it has no recent activity: nothing written within `-QuietMinutes` (default 60) in its HEAD, index or `logs/HEAD` or under its `artifacts` folder (`keep: recent activity`). Checked at decision time and again before the removal. Run `-Execute` only when no worker is active.

Each deletion is logged to `artifacts/session/reaper.log` with the branch, head sha and PR number. Restore a branch with `git branch <name> <sha>`. When `git worktree remove` fails (on Windows, a file lock) the script logs it, continues and exits 0: remove that folder later by hand.

Never run `-Execute` from a worker or from inside a worktree. The script's own tests (`pwsh tools/ai/session/reap-merged-selftest.ps1`) run `-Execute` only against throwaway repositories under the temp folder.

## 4. Handoff

Run the board check one last time (section 2) before the note says the board is current.

Generate the next prompt and note from the template and a state file instead of editing the previous prompt: see `tools/ai/handoff/README.md`. The note (`artifacts/handoff/next-session-<date>.md`) holds: open pull requests and what each waits for, worktrees kept by the reaper and why, issues opened, and the next fronts.
