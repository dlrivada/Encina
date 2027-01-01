# Runbook: flaky test

Use when a job fails and then passes on rerun with no code change (the collector's `flakyJobs` section, or a rerun you
needed). Owner of every step: the orchestrator session, with an `issue-worker` for the fix.

1. First command: rerun only the failed jobs, and count the reruns.

   ```powershell
   gh run rerun <run-id> --failed
   ```

   Rerun at most 3 times. Pass on the first rerun: record one flaky sighting. Failing three times: it is not flaky, use
   [runbook-red-main.md](runbook-red-main.md).
2. Name the test: read the failed job log (`gh run view <run-id> --log-failed`), the failing test name and its message.
   Spawn `ci-diagnoser` on the log when the cause is not obvious from the first error lines.
3. Open an issue (`open-issue` skill) with the test name, the run links and the collector's counts for the job. The
   collector sees jobs only; the test name comes from the log. Use `[TEST]` when the test itself is the problem (a race in
   the test, a shared state, a timing assumption); use `[BUG]` when the cause is a defect in Encina code that the test
   exposes (AGENTS.md section 11), and that fix then carries its regression test.
4. Quarantine rule (AGENTS.md section 9): fix or delete. Never `Thread.Sleep`, never ignore or skip the test to get green,
   never hard-code dates. Make it deterministic (fake clock, forced interleaving) in the same issue.
5. Do not merge a change that adds a skip or an `[Fact(Skip = ...)]` for the test.

Stop condition: the `[BUG]` or `[TEST]` issue is open and linked in the retro record, or the test is fixed or deleted and a later run of
the job passes on its first attempt.
