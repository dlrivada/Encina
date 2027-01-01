# Merge tooling

PowerShell scripts that merge reviewed pull requests safely, one at a time or as a "merge train". They replace the one-off scripts that used to live in `artifacts/handoff/scripts/` (see [section 8](#8-what-happened-to-the-old-scripts)). Issue: #5163.

The short workflow is in the [pr-cycle skill, "Merge train"](../../../.claude/skills/pr-cycle/SKILL.md). This file is the reference for flags, files and rules, and does not repeat that workflow.

## 1. What it is and who runs it

The orchestrator runs these scripts, nobody else. Workers never merge: they publish nothing and open no pull requests.

The hook `block-worker-publish.ps1` blocks a worker's `gh` and `git push` commands, but it does not read what a script does inside. So the scripts defend themselves: if the script or the current directory is inside `.claude/worktrees`, they refuse and throw, with two exceptions.

| Allowed inside `.claude/worktrees` | Why it is safe |
| --- | --- |
| `-WhatIf` | Only GitHub reads run: no GitHub write, no worktree, merge or branch creation, no state or log write. `git fetch` still runs in the train scripts, but it only updates remote-tracking refs. |
| The self-test's fake `gh` | The call resolves to a PowerShell function and `GH_HOST` is the invalid host `selftest.invalid`, so nothing reaches GitHub. |

Run the scripts from the main checkout.

## 2. The scripts

| Script | Purpose | Key parameters |
| --- | --- | --- |
| `merge-when-green.ps1` | Waits until one PR is green on its reviewed head, then squash-merges it pinned to that head. | `-Pr`, `-Sha` (40 hex, both mandatory), `-MaxMinutes` (120), `-PollSeconds` (60), `-StateFile`, `-Log`, `-AllowedOnMain`, `-WhatIf` |
| `merge-chain.ps1` | The live chain: merges the lines of a queue file one after another. Also reports a run's health. | `-Queue`, `-PlansQueue`, `-StateFile` (mandatory), `-Log`, `-MaxMinutes` (840), `-PollSeconds` (120), `-ExitWhenEmpty`, `-RetryStopped`, `-Status`, `-AllowedOnMain`, `-WhatIf` |
| `merge-plans-queue.ps1` | Merges reviewed plans-only PRs (every file under `docs/plans/`) without updating them with main. | `-Queue`, `-StateFile` (both mandatory), `-Log`, `-MaxMinutes` (600), `-PollSeconds` (120), `-Once`, `-RetryStopped`, `-WhatIf` |
| `build-merge-train.ps1` | Builds branch `ci/<Name>`: `origin/main` plus every reviewed PR head, in order, in its own worktree. Pushes nothing. | `-Name`, `-Items` (both mandatory), `-WorktreeRoot`, `-Log`, `-WhatIf` |
| `land-merge-train.ps1` | After the train's CI run succeeded, merges the train's PRs without repeating their CI. | `-Name`, `-RunId`, `-Base`, `-Items`, `-StateFile` (all mandatory), `-Log`, `-AllowedOnMain`, `-WhatIf` |
| `merge-selftest.ps1` | Offline self-test of everything above (see [section 7](#7-the-self-test)). | none |
| `_merge-lib.ps1` | The shared library with all the logic; the scripts dot-source it. Not run directly. | |

Parameters that replace the fixed repository, base, ids, dates and paths of the old scripts. Not every script has every one: check the table above (`merge-plans-queue` has no `-AllowedOnMain`; `build-merge-train` has no `-AllowedOnMain`, `-StateFile` or `-MaxMinutes`; `land-merge-train` has no `-MaxMinutes`).

| Parameter | Meaning | Default |
| --- | --- | --- |
| `-Repository` | `owner/name` of the repository. | `dlrivada/Encina` |
| `-BaseBranch` | Branch the PRs must target and the train is built on. | `main` |
| `-AllowedOnMain` | Path patterns (`-like`) in which main may move without invalidating a review. | `docs/plans/*` |
| `-StateFile`, `-Log` | Progress file and log file; put both under `artifacts/` (git-ignored), for example `artifacts/merge/`. | none |
| `-MaxMinutes` | Time budget of the whole run (per PR for `merge-when-green`). | per script |
| `-WhatIf` | Dry run, see [section 6](#6--whatif). | off |

`merge-chain.ps1` only: `-Queue` and `-PlansQueue` take queue files, `-Status` prints the state of a run and exits, `-ExitWhenEmpty` ends the run when no unfinished line is left (otherwise it keeps waiting for new lines), `-RetryStopped` tries stopped items again. `merge-plans-queue.ps1 -Once` makes one pass and exits. `-Queue` is required for `merge-chain.ps1` unless `-Status` is given. The chain gives each PR at most 360 minutes, runs the `-PlansQueue` pass after each PR and whenever the main queue is empty. `build-merge-train.ps1 -WorktreeRoot` defaults to `<repo top level>/.claude/worktrees`. For `land-merge-train.ps1`, `-Base` is the `origin/main` sha the train was built on (the build log prints its first 9 characters, which git accepts as a prefix). It must be a lowercase hex commit sha of 7 to 40 characters and an ancestor of both the train and `origin/main`; otherwise the landing stops.

The chain continues with the next queue line after an item that stopped. Put the lines in an order where that is safe (a PR must not depend on an earlier one that may stop), or stop the chain yourself when an item stops.

Exit codes:

| Script | Exit code |
| --- | --- |
| `merge-when-green` | 0 for Merged or WouldMerge, otherwise 1 (a `-WhatIf` that would wait or update also gives 1) |
| `merge-chain` | 0 when the run ends, even if some items are `stopped`; check the state file. `-Status`: 2 for `dead run`, else 0 |
| `merge-plans-queue` | 0 when it ends, even if some items are `stopped` |
| `build-merge-train` | 1 if any PR was left out (the train is still built), else 0 |
| `land-merge-train` | 0 only if the train landed, else 1 |
| any script | non-zero from an exception (refused, unreadable state file, bad argument) |

## 3. Queue format

A queue file is plain text, one PR per line:

```text
# reviewed 2026-12-14, order matters
5159:a1b2c3d4e
5177:f6e5d4c3b7a8
```

- A line is `pr:headPrefix`: the PR number, a colon, and the first 9 to 40 lowercase hex characters of the head commit that was reviewed.
- Lines starting with `#` and blank lines are ignored. Any other line is ignored with one warning in the log.
- The file is re-read on every pass, so you can add, remove or reorder lines while a run is in progress.
- If the PR's head no longer starts with the prefix (someone pushed after the review), the item is skipped, never merged.

`build-merge-train.ps1` and `land-merge-train.ps1` take the same items as one comma-separated string: `-Items '5159:a1b2c3d4e,5177:f6e5d4c3b'`.

## 4. The decision rules

Principle: **any failed, empty or unparsable GitHub answer means do not merge.** They never merge on a doubt. What happens instead depends on the script:

| Script | On a Wait or an unknown answer |
| --- | --- |
| `merge-when-green`, `merge-chain` | Wait and ask again; after 5 consecutive unknown answers, stop (the item becomes `stopped`). |
| `merge-plans-queue` | The item is left for the next pass (no counter); with `-Once` or `-WhatIf` it simply stays unmerged. |
| `land-merge-train` | Stops the whole landing at once on any answer that is not Merge, including Wait, Closed and unknown. |

In the table below, "Wait (5 in a row: stop)" describes the first row of this table.

The decision for one PR is made on the exact reviewed head, in this order. The first matching row wins.

| Condition | Decision |
| --- | --- |
| The PR answer failed or is unparsable | Wait (5 in a row: stop) |
| PR closed or already merged | Record it, nothing to do (in a landing: stops it) |
| Draft | Stop |
| Head repository differs from the base repository, or the fork was deleted (external fork PR) | Stop: the maintainer merges those |
| Base branch is not `-BaseBranch` | Stop |
| Head is no longer the reviewed head | Stop |
| Check runs answer failed or pages do not add up to `total_count` | Wait (5 in a row: stop) |
| Any completed check failed (not success, neutral or skipped) | Stop |
| Check list is empty | Wait |
| Any check still pending | Wait |
| `ci-result` is missing on the head | Wait |
| `ci-result` is not successful | Stop |
| Plans queue: `Analyze` not success or skipped yet | Wait |
| Plans queue: files answer failed or empty | Wait (5 in a row: stop) |
| Plans queue: a file outside `docs/plans/` (a renamed file counts both its new and its old path) | Stop |
| Compare with main failed or unparsable (single PR and chain) | Wait (5 in a row: stop) |
| Behind main, and main moved outside `-AllowedOnMain` (single PR and chain), with the review-thread query failed or fewer threads read than `totalCount` | Wait (5 in a row: stop); no update commit is pushed |
| Behind main, and main moved outside `-AllowedOnMain` (single PR and chain), with one or more unresolved review threads | Stop; no update commit is pushed |
| Behind main, and main moved outside `-AllowedOnMain` (single PR and chain), threads clear | Update the branch, see below |
| Review-thread query failed, or fewer threads read than `totalCount` | Wait (5 in a row: stop) |
| One or more unresolved review threads | Stop |
| Landing only: `mergeable_state` is `blocked` or `dirty` | Stop |
| None of the above | Merge, squash, pinned to the reviewed head |

Two holes of the old scripts are closed:

- **An empty check-run list used to pass.** Now `ci-result` must be present and successful on the exact head, with no failed or pending check; otherwise the decision is Wait.
- **A failed compare call used to read as "not behind".** Now it is an unknown answer: wait, stop after 5 in a row, never merge.

Other details:

- Review threads are read page by page with a cursor, and check runs and PR files are paged too. A count that does not reach `totalCount` (or `total_count`) fails closed.
- The train mode (`land-merge-train.ps1`) skips the compare-with-main step, because the train's own CI covered the combination; it checks main's movement itself (see [section 5](#5-the-state-file)).
- For a PR behind main the review threads are checked before `update-branch`: an unresolved thread stops it, a failed thread query waits, and no update commit is pushed to a branch the threads would block anyway.
- Update with main (`update-branch`): the call is pinned to the reviewed head and is accepted only if the new head is a merge commit whose first parent is the reviewed head and whose second parent is on the base branch. At most 5 updates per PR. The plans queue never updates.
- The merge call counts as success only when the call succeeded and its answer text contains `"merged": true` (the text is matched, not parsed as JSON, because error output may be mixed into it).

## 5. The state file

`-StateFile` is JSON that records progress so a run can be stopped and resumed:

```json
{
  "version": 1,
  "context": "chain",
  "startedUtc": "2026-12-14T20:00:00.0000000Z",
  "heartbeatUtc": "2026-12-14T20:03:30.0000000Z",
  "endedUtc": null,
  "endReason": null,
  "pid": 12345,
  "items": [ { "pr": 5159, "head": "<40 hex>", "prefix": "a1b2c3d4e", "state": "merged", "mergeSha": "<40 hex>", "atUtc": "2026-12-14T20:01:10.0000000Z" } ]
}
```

`endReason` is set when the run ends (together with `endedUtc`): `finished` for a normal end, `timed out` when the run hit its time limit (`-MaxMinutes`). `mergeSha` is the sha of the squash commit that the merge produced; a landing records it for every PR it merged (see below).

The `context` field names the job the file belongs to: `chain`, `plans`, `wg` (`merge-when-green`) or `land:<name>:<runId>:<base>` (a landing). A state file of another context is refused with an error, so a reused file can never count as a resume of another job. Each item carries `prefix`, the queue prefix it was read from. There is one item per PR and prefix; its `head` is updated when `update-branch` moves the head, so the item stays findable.

| Item state | Meaning |
| --- | --- |
| `queued` | Only a dry run records it (the item would be merged or waited for). |
| `running` | The item is being processed now. |
| `merged` | Merged (also set when GitHub says it was already merged). Never repeated. |
| `closed` | Closed without merging. Never repeated. |
| `skipped` | The head no longer matched the reviewed prefix. Never repeated. |
| `stopped` | A rule said stop, or time ran out. Stays stopped for that head unless you add the PR again with its new head or pass `-RetryStopped`. |

Behaviour to know:

- The heartbeat is written at least every minute while waiting (the wait sleeps in slices of at most 30 seconds).
- **Resume** by starting the same command with the same file: finished items are skipped. This applies to the chain, the plans queue and the landing; `merge-when-green` always re-evaluates its PR.
- For `skipped` items (and a PR unreadable 5 times) the `head` field holds the queue prefix, not 40 hex.
- `merge-chain.ps1 -StateFile <file> -Status` prints `running`, `finished`, `timed out` (the run ended with `endReason` `timed out`), `dead run` or `no state`, then the items. It prints `dead run` and exits with code 2 when the run has not ended and the heartbeat is older than 10 minutes.
- A second start is refused while another live process owns the file (its pid is alive, the run has not ended and the heartbeat is under 10 minutes old); under `-WhatIf` this check is skipped.
- An unreadable or wrong-version state file stops the run with an error and is never overwritten.
- `land-merge-train.ps1` verifies every PR that is not yet merged again in full on resume, even a `stopped` one. A PR that is already merged with its reviewed head and a `merge_commit_sha` (a crash after the merge call, before the state write) is recognised on resume and recorded as `merged` with that sha, but only if the PR is from this repository (not a fork) and its base is `-BaseBranch` (main).
- Before it merges anything, `land-merge-train.ps1` requires:
  - `origin` is `github.com/<repository>` (`-Repository`): the host is compared too, in the https and the ssh forms;
  - the CI run `-RunId` is completed and successful on the train head;
  - the train head has a `ci-result` check run that belongs to `-RunId` (its details URL names the run), and that check run is completed and successful; a `ci-result` of another run does not count, and any other check of the head that failed still stops the landing (a green run of some other workflow is not enough);
  - each PR has the reviewed head, is in the train, passes the decision rules and has a `mergeable_state` that is not `blocked` or `dirty`;
  - `ci/<name>` (`-Base` to the train head) holds nothing but the listed PR heads and the commits that joined them. Each commit beyond the listed heads must be a two-parent commit whose subject is exactly `Merge PR <n> into the train` for a listed PR, and its tree must equal what `git merge-tree --write-tree <parent1> <parent2>` produces, so it has no hand-made content. If git cannot verify that (older than git 2.38, which has no `merge-tree --write-tree`), the landing is refused.
- Before every merge call, retries included, `land-merge-train.ps1` fetches and requires that main since `-Base` holds only the squash commits recorded for this train's PRs (the item field `mergeSha`) and commits that touch only `-AllowedOnMain` paths. A failed merge call may mean main moved, so a retry never goes onto an unchecked main. An unknown merge commit or a foreign commit stops the landing, also on resume, so a foreign edit to a file of the train stops a resumed landing.
- A merge answer without the merge commit sha does not stop the landing at once: the PR's `merge_commit_sha` is used instead. If that is not a 40-hex sha either, the landing stops, because main cannot be checked against the merge.
- At the end of a landing, main's tree must equal the train's tree, apart from `-AllowedOnMain`; otherwise the script reports "LANDED but main differs from the tested tree".

State, queue and log files belong under `artifacts/` (for example `artifacts/merge/`), which is git-ignored. Never commit them.

## 6. -WhatIf

`-WhatIf` evaluates once and prints what the script would do, for example `WHATIF would run: gh api -X PUT ...`. It performs:

- no GitHub write (every write goes through one function that only prints under `-WhatIf`),
- no worktree, merge or push (the train builder creates no worktree and merges nothing); `git fetch` still runs in the train scripts and updates remote-tracking refs,
- no state file and no log file write.

The only GitHub calls are reads. The review-thread query is a GraphQL call, but a read. Because it needs no write, `-WhatIf` is also the one mode that works inside `.claude/worktrees`. Try every real queue with `-WhatIf` first.

## 7. The self-test

```powershell
pwsh -NoProfile -File tools/ai/merge/merge-selftest.ps1
```

It is offline: a fake `gh` and a fake `git`, both PowerShell functions, drive the real library. `GH_HOST` is set to an invalid host and the test asserts that every call went to the fake, so a stray real `gh` could not reach GitHub. It exits 0 when every case passes.

The cases cover single merges, the chain, the state file and resume, the plans queue, the merge train, and the guards. They include both former fail-open holes (empty check list, failed compare call), the refusal of fork, draft and non-main-base PRs, moved heads, unresolved and paged review threads, the `update-branch` acceptance rule, the dead-run report and the refusal inside `.claude/worktrees`. Run it before trusting any change to these scripts.

## 8. What happened to the old scripts

| Old script | Now |
| --- | --- |
| `merge-when-green` | Ported: `merge-when-green.ps1` |
| `merge-chain-live` and `merge-chain` | Merged into the single `merge-chain.ps1` |
| `merge-plans-queue` | Ported: `merge-plans-queue.ps1` |
| `build-merge-train` | Ported: `build-merge-train.ps1` |
| `land-merge-train` | Ported: `land-merge-train.ps1` |
| generated per-PR `mwg-*` scripts | Superseded by `merge-when-green.ps1 -Pr -Sha` |
| `train-unattended.ps1` | **Dropped, not absorbed** |

`train-unattended.ps1` waited for one hard-coded CI run id in an endless polling loop: an empty or failed answer just kept the loop going, with errors hidden by `2>$null`. Then it ran the land script and one plans pass with hard-coded ids, a base and 15 PR items, unattended. The land script now checks the CI run itself: the run must already be successful on the train head. The sequence "land, then one plans pass" is two explicit commands (`land-merge-train.ps1 ...`, then `merge-plans-queue.ps1 -Once`), so the orchestrator decides when to start each.

## 9. Worked example

Placeholders in angle brackets. Run from the main checkout.

```powershell
# 1. Preview the train: nothing is created.
pwsh -NoProfile -File tools/ai/merge/build-merge-train.ps1 -Name train-1 -Items '<pr1>:<head1>,<pr2>:<head2>' -WhatIf

# 2. Build it for real (a ci/train-1 worktree, nothing pushed), then push the branch and let CI run on it yourself.
pwsh -NoProfile -File tools/ai/merge/build-merge-train.ps1 -Name train-1 -Items '<pr1>:<head1>,<pr2>:<head2>' -Log artifacts/merge/build.log

# 3. When the CI run <run-id> on the train head succeeded, check what landing would do, then land.
pwsh -NoProfile -File tools/ai/merge/land-merge-train.ps1 -Name train-1 -RunId <run-id> -Base <base-sha> -Items '<pr1>:<head1>,<pr2>:<head2>' -StateFile artifacts/merge/land-state.json -WhatIf
pwsh -NoProfile -File tools/ai/merge/land-merge-train.ps1 -Name train-1 -RunId <run-id> -Base <base-sha> -Items '<pr1>:<head1>,<pr2>:<head2>' -StateFile artifacts/merge/land-state.json -Log artifacts/merge/land.log

# 4. PRs that are not in the train go through the live chain; edit artifacts/merge/queue.txt while it runs.
pwsh -NoProfile -File tools/ai/merge/merge-chain.ps1 -Queue artifacts/merge/queue.txt -StateFile artifacts/merge/chain-state.json -Log artifacts/merge/chain.log

# 5. From another terminal: is it alive? (exit code 2 means "dead run")
pwsh -NoProfile -File tools/ai/merge/merge-chain.ps1 -StateFile artifacts/merge/chain-state.json -Status
```
