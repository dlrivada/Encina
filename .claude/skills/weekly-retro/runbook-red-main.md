# Runbook: red `main`

Use when a push-triggered run of a required workflow on the default branch fails (the collector's `redMain` section, a failed-run
notification, or a failing check on a merge you just made). Owner of every step: the orchestrator session, unless a step
names another owner.

1. First command: list the recent runs of the failing workflow on `main` and find the OLDEST red run of the current stretch,
   that is the first failure after the latest success (not the latest failure).

   ```powershell
   gh run list --workflow "<workflow name>" --branch main --limit 30 --json databaseId,conclusion,headSha,createdAt,event
   ```

2. Identify the first red commit: the `headSha` of that oldest red run. Spawn `ci-diagnoser` on its failed job
   (`gh run view <run-id> --log-failed`) when the cause is not obvious from the first error lines.
3. Open or find the issue and label it `urgent` (SPEC-004 REQ-010, #1552). Without the label the red is not tracked.
4. Decide revert or fix, and write the decision on the issue:
   - Revert when the cause is not understood in a few minutes, or the fix is not a few lines: `git revert <sha>` in a
     worktree, a PR, merge when green.
   - Fix forward when the cause is clear and small; an `issue-worker` brief with the failing job's log as evidence. Owner:
     the worker who wrote the change when it is still open.
5. Recommendation, not a repository rule: while a push-triggered required workflow of `main` is red, merge only the revert or
   fix, so the red does not spread. A red scheduled or non-required run does not freeze merges.
6. If the cause is a flaky job (it passed on rerun), switch to [runbook-flaky-test.md](runbook-flaky-test.md).

Stop condition: a run of the same workflow on `main` succeeds on the revert or fix commit and the `urgent` issue is closed.
Record the first red commit and the interval in the week's retro record.
