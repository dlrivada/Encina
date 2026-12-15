# Runbook: red `main`

Use when a push or scheduled run of the default branch fails (the collector's `redMain` section, a failed-run
notification, or a failing check on a merge you just made). Owner of every step: the orchestrator session, unless a step
names another owner.

1. First command: list the failed runs of `main` and take the oldest one of the current red stretch.

   ```powershell
   gh api "repos/dlrivada/Encina/actions/runs?branch=main&status=failure&per_page=10" --jq ".workflow_runs[] | [.id, .name, .created_at, .head_sha] | @tsv"
   ```

2. Identify the first red commit: the `head_sha` of the oldest failed run of that workflow after its last successful run.
   Read its failed job: `gh run view <run-id> --log-failed`.
3. Open or find the issue and label it `urgent` (SPEC-004 REQ-010, #1552). Without the label the red is not tracked.
4. Decide revert or fix, and write the decision on the issue:
   - Revert when the cause is not understood in a few minutes, or the fix is not a few lines: `git revert <sha>` in a
     worktree, a PR, merge when green.
   - Fix forward when the cause is clear and small; an `issue-worker` brief with the failing job's log as evidence. Owner:
     the worker who wrote the change when it is still open.
5. While `main` is red, merge nothing else except the revert or fix.
6. If the cause is a flaky job (it passed on rerun), switch to [runbook-flaky-test.md](runbook-flaky-test.md).

Stop condition: a run of the same workflow on `main` succeeds on the revert or fix commit and the `urgent` issue is closed.
Record the first red commit and the interval in the week's retro record.
