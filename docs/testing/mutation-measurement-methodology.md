# Mutation Measurement Methodology

> **Status**: Living document — updated as the methodology evolves.
> **Tracking issues**: [#957](https://github.com/dlrivada/Encina/issues/957) (workflow stabilization), [#962](https://github.com/dlrivada/Encina/issues/962) (scope widening), [#1440](https://github.com/dlrivada/Encina/issues/1440) and [#1441](https://github.com/dlrivada/Encina/issues/1441) (Stryker.NET 5 with the Microsoft Testing Platform runner), [#1682](https://github.com/dlrivada/Encina/issues/1682) (lost shard runners)
> **Implementation**: `.github/scripts/run-stryker.cs`, `mutation-history.cs`, `update-mutation-summary.cs`, `mut-docs-render.cs`
> **Dashboard**: <https://dlrivada.github.io/Encina/mutations/>

## Purpose

This document explains **how** Encina measures mutation testing — the rules, formulas, and conventions adopted to produce honest, reproducible mutation data given the practical constraints of the test infrastructure (xUnit v3 + Stryker.NET 5.0.0 with the Microsoft Testing Platform runner + GitHub-hosted runners).

It is the contract between the mutation infrastructure and the people who consume its output. Anyone reading a mutation score in a doc, a PR comment, or the dashboard should be able to come here, understand the formula that produced it, and be able to reproduce the result.

## Scope

Today the run mutates only `src/Encina/Encina.csproj` (`.github/stryker-config.json` sets `"project": "Encina.csproj"`), a choice of the Stryker configuration, not a limit of the test project. That is the current state of the infrastructure, not the intended scope. [ADR-056](../architecture/adr/056-mutation-testing-scope.md) decides the scope: risk-based now, all packages as the final goal.

- A package enters the scope if it contains a fail-closed gate, security or personal-data handling, a state machine or concurrency, or high cyclomatic complexity. The criterion is applied per package by the assessment of [#2911](https://github.com/dlrivada/Encina/issues/2911).
- The list only grows. Removing a package needs a reviewed pull request.
- Just before 1.0 the scope is re-opened to get as close to all packages as is realistic.
- Extending Stryker beyond `src/Encina` is tracked in [#2829](https://github.com/dlrivada/Encina/issues/2829).
- The per-package decision (`required`, `excluded` or `deferred`) is recorded in `.github/inventory/mutation-scope.json`, and rule INV-7 of the [inventory gate](coverage-measurement-methodology.md#inventory-gate) checks that it exists and also fails a `required` entry that is changed or removed without the maintainer's approval.

The sections below describe the run as it is today, for the core project.

## Why a methodology document exists

Off-the-shelf mutation testing assumes that every commit can re-run the full mutant set against the full test suite. That is not feasible for Encina:

- The Stryker `--mutate` glob produces ~6,181 mutants for `src/Encina/Encina.csproj` alone.
- xUnit v3 + Stryker's `coverage-analysis: perTest` mode is broken upstream ([stryker-mutator/stryker-net#3117](https://github.com/stryker-mutator/stryker-net/issues/3117)). Without per-test coverage, every mutant runs the whole `Encina.UnitTests` project (`AllTests` mode).
- The Microsoft Testing Platform (MTP) runner ignores `test-case-filter` ([stryker-mutator/stryker-net#3757](https://github.com/stryker-mutator/stryker-net/issues/3757)), so a mutant cannot be narrowed to the tests of its folder.
- A full single-job run, at about 35.6 s per mutant measured in the [#1087 spike](../engineering/stryker-5-mtp-spike-1087.md), exceeds GitHub's 6-hour job limit. The repository is public, so `ubuntu-latest` has 4 vCPU and 16 GB ([GitHub-hosted runners reference](https://docs.github.com/en/actions/reference/runners/github-hosted-runners)); the cause of the lost runners in [#1682](https://github.com/dlrivada/Encina/issues/1682) and [#1441](https://github.com/dlrivada/Encina/issues/1441) is not proven, and [Runner protection and telemetry](#runner-protection-and-telemetry) describes how the workflow limits the damage and records what the runner was doing.

Encina instead runs **76 shards per weekly run** (indexes 0 to 75), each mutating a slice of `src/Encina/` sized by its number of tested mutants, not by folder (see [Matrix execution](#matrix-execution)). The `aggregate` job merges the shard reports into a single `mutation-report.json` that the downstream publish workflow treats as one normal Stryker run. The formulas below define exactly what the merged dataset means and how to interpret the numbers.

## The mutation score formula

The score reported by the dashboard, the README badge, and `update-mutation-summary.cs` is:

```
mutation_score = 100 × detected / total_considered
```

where:

| Term | Definition |
|------|------------|
| `detected` | Mutants whose status is `Killed`, `Timeout`, or `RuntimeError` (any test reaction is detection). |
| `total_considered` | Mutants whose status is `Killed`, `Survived`, `NoCoverage`, `RuntimeError`, or `Timeout`. **Excludes** `CompileError` and `Ignored`. |

Compile errors are not the test suite's fault — they reflect Stryker producing a syntactically valid but semantically broken mutation that never makes it into the testable surface. Ignored mutants are filtered by the `mutate` glob or the `since` filter and never run. Excluding both keeps the score honest.

The formula lives in `.github/scripts/mutation-history.cs` (`MutationCounts.Detected` and `MutationCounts.TotalConsidered`).

## The accumulation model

Stryker's report is per-run. Encina's dashboard is per-file across runs. Two layers of merging produce the final dataset:

1. **Per-run aggregation** (`.github/workflows/mutation-tests.yml`): the weekly workflow fans out into a 76-shard matrix (see [Matrix execution](#matrix-execution)). An `aggregate` job then merges the shard reports into a single `mutation-report.json` by combining their `files` maps mutant by mutant (see [Merging the shard reports](#merging-the-shard-reports)).
2. **Cross-run carry-forward** (`mutation-history.cs --merge-from`): `publish-mutations.yml` reads the aggregated report and the previous `latest.json`. Before it builds either `history.json` or the previous `latest.json` used by `--merge-from`, the publisher runs `pages-dashboard-data.ps1 -Mode Read -Domain mutations -OutDir base/mutations` and builds its base files from the `dashboard-data` branch copy. For `history.json` it uses the branch copy when it is present and non-empty; otherwise it uses the larger, by entry count, of the live Pages copy and the copy committed in `docs/mutations/data/`. The previous `latest.json` used by `--merge-from` comes from the branch copy, else from the live Pages copy; the copy committed in `docs/mutations/data/` is **never** used for it, because it holds old shard results that would be merged back in. When the branch carries both base files the live read is skipped; otherwise the publisher runs `pages-dashboard-data.ps1 -Mode Live -Domain mutations -OutDir live/mutations`, which reads the live `latest.json` and `history.json`. A 404 writes nothing, and when neither the branch nor the live site has a `latest.json` (the first run) nothing is merged. Any other failure (HTTP error, timeout, empty or invalid JSON) fails the job, so an outage is never mistaken for a first run or an empty history. For every file in the previous snapshot **not** touched by this run, the per-file counts are carried forward unchanged. Files the new run mutated get fresh data. The overall score is **recomputed** across the merged file set.

With matrix execution every shard gets a fresh measurement every week, so the carry-forward layer mostly handles files outside the shard scopes (or occasional intermittent shard failures). If a shard fails or uploads no report, the previous week's data for its files survives until the next successful run — the dashboard never silently regresses to zero for transient infrastructure issues. A file that the matrix splits between shards by text span (several parts) follows the same rule when one of its parts uploads no report: the previous entry is kept whole and marked partial (see [Merging the shard reports](#merging-the-shard-reports) for the exact behavior). The aggregate job names every shard that uploaded no report (see [Guards](#guards)).

This model deliberately picks **completeness over freshness**. The alternative — overwriting the dashboard with each run's narrow snapshot — would make the score swing wildly when shards fail and lose the cumulative work.

### Live snapshot of folders measured so far

The two folders measured during the workflow stabilization (smoke test + Health). These rows date from 2026-04-14, before the migration to the MTP runner, so they are not a measure of test quality; the first run of the new runner replaces them:

<!-- mutref-table: mut:Encina/Sharding/Migrations/Strategies/* -->

| File | Score | Killed | Survived | NoCov | Total | Last run |
|------|------:|-------:|---------:|------:|------:|----------|
| <a id="mutref-mut-Encina-Sharding-Migrations-Strategies-CanaryFirstStrategy-cs"></a>[`Sharding/Migrations/Strategies/CanaryFirstStrategy.cs`](https://dlrivada.github.io/Encina/mutations/#pkg-Encina) | 0.00% | 0 | 9 | 0 | 9 | 2026-04-14 |
| <a id="mutref-mut-Encina-Sharding-Migrations-Strategies-ParallelMigrationStrategy-cs"></a>[`Sharding/Migrations/Strategies/ParallelMigrationStrategy.cs`](https://dlrivada.github.io/Encina/mutations/#pkg-Encina) | 0.00% | 0 | 21 | 0 | 21 | 2026-04-14 |
| <a id="mutref-mut-Encina-Sharding-Migrations-Strategies-RollingUpdateStrategy-cs"></a>[`Sharding/Migrations/Strategies/RollingUpdateStrategy.cs`](https://dlrivada.github.io/Encina/mutations/#pkg-Encina) | 0.00% | 0 | 15 | 0 | 15 | 2026-04-14 |
| <a id="mutref-mut-Encina-Sharding-Migrations-Strategies-SequentialMigrationStrategy-cs"></a>[`Sharding/Migrations/Strategies/SequentialMigrationStrategy.cs`](https://dlrivada.github.io/Encina/mutations/#pkg-Encina) | 21.43% | 3 | 11 | 0 | 14 | 2026-04-14 |

*4 file(s) matched `mut:Encina/Sharding/Migrations/Strategies/*`. Data from [mutations dashboard](https://dlrivada.github.io/Encina/mutations/). See [mutation-measurement-methodology.md](mutation-measurement-methodology.md).*

<!-- /mutref-table -->

<!-- mutref-table: mut:Encina/Sharding/Health/* -->

| File | Score | Killed | Survived | NoCov | Total | Last run |
|------|------:|-------:|---------:|------:|------:|----------|
| <a id="mutref-mut-Encina-Sharding-Health-ShardHealthResult-cs"></a>[`Sharding/Health/ShardHealthResult.cs`](https://dlrivada.github.io/Encina/mutations/#pkg-Encina) | 0.00% | 0 | 12 | 0 | 12 | 2026-04-14 |
| <a id="mutref-mut-Encina-Sharding-Health-ShardReplicaHealthCheck-cs"></a>[`Sharding/Health/ShardReplicaHealthCheck.cs`](https://dlrivada.github.io/Encina/mutations/#pkg-Encina) | 0.00% | 0 | 29 | 0 | 29 | 2026-04-14 |
| <a id="mutref-mut-Encina-Sharding-Health-ShardedHealthSummary-cs"></a>[`Sharding/Health/ShardedHealthSummary.cs`](https://dlrivada.github.io/Encina/mutations/#pkg-Encina) | 0.00% | 0 | 12 | 0 | 12 | 2026-04-14 |

*3 file(s) matched `mut:Encina/Sharding/Health/*`. Data from [mutations dashboard](https://dlrivada.github.io/Encina/mutations/). See [mutation-measurement-methodology.md](mutation-measurement-methodology.md).*

<!-- /mutref-table -->

For the canonical view across all packages and history, go to the [mutations dashboard](https://dlrivada.github.io/Encina/mutations/).

## Matrix execution

`.github/workflows/mutation-tests.yml` fans the weekly run out into 76 shards (indexes 0 to 75, at most 8 running at once so a full run does not take every runner from PR CI) via a GitHub Actions matrix. Before [#1028](https://github.com/dlrivada/Encina/issues/1028) the workflow rotated through a list of folders one per week; since then every shard runs every week.

### Why shards are sized by mutant count

The MTP runner ignores `test-case-filter` ([stryker-net#3757](https://github.com/stryker-mutator/stryker-net/issues/3757)), so every mutant runs the whole `Encina.UnitTests` project. A local smoke on 2026-10-03 found 22,069 tests in that project, and the [#1087 spike](../engineering/stryker-5-mtp-spike-1087.md) measured 35.6 s per mutant on its pilot shard. A shard's duration therefore grows with its number of tested mutants (statuses Killed, Survived or Timeout), not with the folder it mutates. CI run 39422580958 measured a median of 22.9 minutes of setup per shard plus a median of 1.67 minutes per tested mutant (p90 1.85), so the shards hold at most about 30 tested mutants (23 + 1.7 x 30, about 75 minutes expected); see [Timeouts](#timeouts). An earlier run (39406760645) had measured 24 minutes and 1.2 minutes per mutant, but those shards were small and the runners fast; the larger shards of the next run ran at 1.6 to 2.3 minutes per mutant, which is why the earlier rate under-sized the timeouts. The per-folder test filter of [#1027](https://github.com/dlrivada/Encina/issues/1027) no longer exists: the `FILTERS` array and the `test-case-filter` patching were removed in [#1441](https://github.com/dlrivada/Encina/issues/1441).

### Pipeline shape

| Job | Purpose |
|-----|---------|
| `select-matrix` | Emits the shard list as a JSON array (76 entries by default; 1 entry when a dispatch override collapses the matrix). |
| `test-baseline` | Runs once in parallel with the matrix (not per shard) and builds and tests only `tests/Encina.UnitTests`. Diagnostic aid that shows which test fails when every shard's initial test run breaks. |
| `run-mutation-tests` | Matrix job (`fail-fast: false`, job-level `continue-on-error: true`). Each shard restores and builds only `tests/Encina.UnitTests` (Debug) and uploads `mutation-report-shard-<idx>` and `stryker-logs-shard-<idx>`. A shard failure does **not** fail the workflow. |
| `aggregate` | Downloads every `mutation-report-shard-*` artifact, applies the [guards](#guards), merges the reports (see [Merging the shard reports](#merging-the-shard-reports)) and uploads the result as a single `mutation-report` artifact (the shape `publish-mutations.yml` expects). |

### Shard definitions

The `SHARDS` array in the `select-matrix` job is the source of truth; the comments next to each entry hold the tested-mutant count that sized it. Each entry is one or more Stryker `mutate` globs separated by `;`, and a glob that starts with `!` excludes files. Rules:

- A folder with few mutants shares a shard with others (for example the shard that holds `Validation`, `Results` and `Sharding/Health`).
- A folder with too many mutants for one shard is split by file: one or more shards name its largest files, and the folder's last shard takes the folder glob minus those files. A file added to the folder later therefore always lands in some shard.
- A single file with more than about 30 tested mutants (for example `SqlServerPermissionScriptGenerator.cs` and `PostgreSqlPermissionScriptGenerator.cs` in `Modules/Isolation`) is cut into parts with a span suffix (see [Span splits of one file](#span-splits-of-one-file)), one part per shard.
- The counts of the shards that completed come from the logs of CI run 39422580958. The layout was first sized from run 36959365309 (2026-10-02), and source files grew since: shards 0, 1, 18 and 46 held 98, 87, 178 and 40 tested mutants instead of the planned 26, 42, 29 and 39 and hit their timeout. They were re-split (`AmbientRequestContext.cs` into four spans, the `Core` remainder into three shards, `EndpointValidator.cs` into three spans plus two `Validation` shards, the `TimeBased` remainder into two shards), with the extra parts appended as shards 66 to 75. The counts of those shards are estimates marked "estimated, re-measure" in the workflow, to be measured on the first run with this layout. Shard 49 failed in its initial test run on a flaky unit test and keeps its planned count.

#### Span splits of one file

A `SHARDS` glob may end with Stryker's span suffix `{start..end}`. The bounds are **character** offsets in the file (UTF-16, with the LF line endings of the runner's checkout), not line numbers (checked with a Stryker 5.0.0 probe on 2026-10-03). To split `Big.cs` in two, use the same `N` in both shards:

```text
**/Dir/Big.cs{0..N}                    first shard
**/Dir/Big.cs;!**/Dir/Big.cs{0..N}     second shard
```

Stryker keeps a mutant only when an include span contains it whole and no exclude span contains it whole. A mutant that straddles `N` therefore goes to the second shard, and every mutant lands in exactly one shard whatever `N` is; `N` only balances the two halves, so pick an offset between two members of the file. The "Build matrix" step fails when a span glob lacks its twin (`X{a..b}` needs `!X{a..b}` and the other way round), because a lone half would drop or double-test the mutants of the rest of the file. The [merge](#merging-the-shard-reports) combines the halves mutant by mutant.

### Timeouts

Each shard's `timeout-minutes` comes from the `TIMEOUTS` array, same index as `SHARDS`. The values are `max(60, ceil(measured minutes x 1.5))` from the 71 clean shards of full-matrix run 39611628419 (setup median 22.4 minutes; 1.67 minutes per mutant median, but runner speed is bimodal per job: slow draws take 1.73, fast draws 1.34). Each value is then raised to at least `ceil(1.5 x (26 + 2.2 x tested mutants))`, so a shard measured on a fast runner survives a slow draw. Shards 16, 31, 52, 55 and 58 were cancelled by their old job timeout in that run (planned count equals tested count, slow runners); they carry predictions (`26 + 2.47 x mutants`, x1.5) until custom-scope runs re-measure them. The cap is 340 minutes, below GitHub's 360-minute job limit ([#1441](https://github.com/dlrivada/Encina/issues/1441)). Read the per-shard values in the workflow; they are not repeated here.

### Dispatch overrides

Operators can override via the `workflow_dispatch` inputs; any of them collapses the matrix to a single shard:

| Input | Effect |
|-------|--------|
| (default) | Full 76-shard matrix. |
| `custom_scope: "<glob>"` | Single shard (index `custom`) mutating the given scope. The value takes the same form as a `SHARDS` entry: one glob, or several separated by `;` with `!` for exclusions, and it must contain at least one include glob. If it equals a `SHARDS` entry, that shard's timeout is reused; otherwise the largest configured timeout applies. |
| `diff_mode: true` | Single shard with `--since:main` — mutate only files changed vs main. Useful for PR-style validation. |
| `full_mode: true` | Single shard mutating the entire `**/*.cs` glob. Will exceed the 340-minute per-shard timeout in the current configuration. |

### Guards

- **A shard that killed no mutant fails (matrix mode only).** When a shard's report has more than 0 tested mutants (Killed, Survived or Timeout) and 0 Killed, the step "Fail a shard that killed no mutant" fails the shard. The `aggregate` job also fails without publishing when any report has that shape. In matrix mode one zero-kill shard therefore blocks the publishing of the whole run; this is by design, because nothing from a runner that cannot activate mutants is published ([#1440](https://github.com/dlrivada/Encina/issues/1440)). The guard does not apply to `custom_scope`, `diff_mode` or `full_mode` dispatches, because a small scope can legitimately kill no mutant. The VsTest runner reported 0 killed on every shard for weeks while every job stayed green ([#1440](https://github.com/dlrivada/Encina/issues/1440)).
- **Missing reports are named.** The report and summary upload steps run with `if: always()`, so a report Stryker wrote before failing is still uploaded (except for a shard that ran out of memory, see the next bullet). Each shard writes `shard-id.txt` (its matrix index) next to `mutation-report.json` before the upload, and the `aggregate` job runs `.github/scripts/mutation-shard-reports.cs`, which identifies every downloaded report by that marker, not by its folder: `actions/download-artifact` with a `pattern` that matches a single artifact extracts it straight into `shards/` without the artifact-name directory, which made the old folder check report the `custom` shard of run 37149399906 as missing although its report was merged. The script fails the job when a report has no marker, names a shard outside the matrix, or shares its shard with another report; `dotnet run --file .github/scripts/mutation-shard-reports.cs -- --self-test` covers both download layouts and runs in the "Merge shard reports" step before any report is attributed, so a broken attribution fails the job instead of misnaming shards. A shard that lost its runner, timed out before Stryker wrote the report, or failed earlier uploads nothing; the `aggregate` job then writes a `::warning` and a "Missing shard reports" block in the step summary naming every such shard, adds a "Shards missing a report" row to the aggregation table, and merges the other reports. The files of a missing shard keep their previous dashboard data ([#1682](https://github.com/dlrivada/Encina/issues/1682)). A missing report alone does not fail the merge; it fails with "No shard reports found" only when no shard uploaded one.
- **A shard whose run ran out of memory fails (every mode).** The step "Fail a shard whose run ran out of memory" (id `oom-guard`) runs whenever the Stryker step ran. When `memory-cap.txt` exists (an OOM kill occurred under the [hard memory cap](#hard-memory-cap); if `memory.oom.group` could not be set, a killed and restarted test host may count as a kill) or `stryker-console.log` contains `OutOfMemoryException`, it fails the shard with an error, and "Upload shard mutation report" skips that shard, so its files keep their previous dashboard data instead of a score skewed by inflated kills. The console check only sees what reaches Stryker's console; the calibration compares the Killed count of `**/Dispatchers/Strategies/*.cs` with a local concurrency-1 run to check the rest ([#1441](https://github.com/dlrivada/Encina/issues/1441)). See [GC heap cap](#gc-heap-cap).
- **Runner resources are recorded.** See [Runner protection and telemetry](#runner-protection-and-telemetry).
- **The merge guards.** See the next section.

### Runner protection and telemetry

Calibration run 37130291929 lost its runner about an hour into the Stryker step and left no log. Exhaustion of the 16 GB runner is the most likely cause; it is not proven. The "Run mutation tests" step of `run-mutation-tests` therefore limits memory and CPU use, keeps the runner agent alive under pressure, and records what the runner was doing. Validation run 37150985477 lost its runner although the heap cap below was set, which added the [hard memory cap](#hard-memory-cap) and the per-process readings.

#### Concurrency 1

`concurrency` is 1 in `.github/stryker-config.json` (it was 2). Stryker.NET 5.0.0 under-reports kills nondeterministically with the MTP runner at concurrency above 1: the upstream issue [stryker-mutator/stryker-net#3832](https://github.com/stryker-mutator/stryker-net/issues/3832) is open, and its reporter measured, on Stryker 5.0.0, roughly 20 % at concurrency 8 against roughly 70 % at concurrency 1 (see the tables in that issue). Each concurrency slot also keeps one multi-GB test host alive for every mutant. The value is set in the config, not on the command line, because `.github/scripts/run-stryker.cs` reads `-c` as `--configuration` (the build configuration), so `-c 1` would select a build configuration named "1".

#### GC heap cap

The step sets `DOTNET_GCHeapHardLimit: "0x100000000"` (hexadecimal bytes, 4 GiB) for every .NET process of the step. The intent is that a test host that runs out of memory throws `OutOfMemoryException` instead of the kernel stalling the runner VM. That effect on a shard is a hypothesis, which the phase-2 calibration runs of [#1441](https://github.com/dlrivada/Encina/issues/1441) check: the local measurement below used one fresh process, while Stryker reuses one test host for every mutant and the heap growth across those runs is unmeasured. An `OutOfMemoryException` inside a mutant run fails some test, which Stryker may count as a kill; the guard "Fail a shard whose run ran out of memory" (see [Guards](#guards)) catches what reaches Stryker's console. A local observation, not a CI measurement (2026-10-03, Windows, `Encina.UnitTests` in Debug, 22,233 tests, `-maxthreads 4` to match the runner's 4 vCPU):

| Cap | Result |
|-----|--------|
| 2 GiB | Fails with one `OutOfMemoryException`. |
| 3 GiB | Passes, about 30 % slower (125 s against 74-102 s). |
| 4 GiB | Passes at full speed. |

A full rebuild of `Encina.UnitTests` with in-process compilation also passes under the 4 GiB cap (MSBuild peak 1.3 GiB), so the cap is not scoped to the test host. It applies only in CI; to reproduce it locally, set the environment variable before running `run-stryker.cs`.

#### Hard memory cap

In run 37150985477 the heap cap did not hold: one process whose command name is `dotnet` grew about 4 GB a minute to 14.5 GB of RSS, the VM went down to 122 MB available with 3 GB of swap in use, telemetry stopped five minutes after the growth began, and the runner was lost 45 minutes after that. The step therefore puts Stryker and everything it starts in a cgroup v2 of its own:

1. Before Stryker it runs `dotnet build-server shutdown`, because the compiler server left by the Build step would otherwise keep running outside the cap.
2. With `sudo` it creates `/sys/fs/cgroup/encina-stryker-<run id>-<shard>` and sets `memory.max` to `STRYKER_MEMORY_MAX` (12 GiB of the runner's 16 GB, which leaves the rest to the agent, the monitor and the kernel), `memory.swap.max` to 0 and `memory.oom.group` to 1, so the kernel kills the whole tree at once. The last two are best effort: a failure only logs a warning. If the cgroup or `memory.max` cannot be set, the shard fails before Stryker starts with the error "No memory cap".
3. The Stryker subshell captures its own `$BASHPID` before any pipeline (the left side of a pipeline is a forked child with another pid), root writes that pid to the cgroup's `cgroup.procs`, and the step checks that the pid reads back from `cgroup.procs` before it `exec`s Stryker; otherwise the shard fails with the same "No memory cap" error (exit status 90) instead of running uncapped. `tee` and the telemetry monitor stay outside, so the console log is complete when the cap kills the tree.
4. After Stryker, an `oom_kill` count above 0 in the cgroup's `memory.events` (an OOM kill occurred under the cap) fails the step with the error "Memory cap reached", which gives the peak, the kill count, the kernel's OOM lines from `dmesg` when it is readable (they name the killed process exactly; the error shows the last one) and the largest process of the last reading. A fuller version of this text, with up to five kernel lines, goes to `artifacts/mutation/logs/memory-cap.txt` and into the summary of the telemetry check run, whose title gains the suffix "memory cap reached". The file also makes the step "Fail a shard whose run ran out of memory" fail the shard and withhold its report (see [Guards](#guards)).

The cgroup is created by the step and not with `systemd-run --user --scope`: the runner service is not expected to have a user manager (unverified; the step logs the output of `systemctl --user is-system-running`), and a transient scope is removed with its last process, together with the `memory.events` that prove the kill. The 4 GiB heap cap, `oom_score_adj` 1000 and `nice` below stay in force.

#### Protecting the runner agent

Before starting Stryker the step runs `echo 1000 > /proc/self/oom_score_adj`, which Stryker, its builds and the test hosts inherit (the monitor keeps the default score), and starts Stryker under `nice -n 10`. A failed write to `oom_score_adj` only logs a warning; it does not fail the shard. Under memory or CPU pressure the kernel then kills Stryker or a test host, not the GitHub runner agent, and the agent keeps its heartbeat. No swap is added, because swapping starves the agent; `swapon --show` is recorded instead.

#### Telemetry that survives a lost runner

GitHub archives no log of a job whose runner is lost (the API returns 404 even for steps that finished), but the last update of a check run stays. The job therefore has `checks: write`, and the step creates a check run named "mutation telemetry (shard N)" on the commit (N is the shard index, or `custom`, `full` or `diff`), with `external_id` `<run id>-<attempt>-<shard>`. A background monitor takes a reading every minute:

- the date, `/proc/loadavg`, `free -m`, `swapon --show` and `df -h / /mnt`;
- every process over 200 MB of RSS, largest first, with its pid, ppid and RSS in MB; for a .NET process (one that maps `libcoreclr.so`) also `gc_limit`, the `DOTNET_GCHeapHardLimit` value in the environment the process started with (`/proc/<pid>/environ`; `absent` or `unreadable` when it cannot be read), and the anonymous, file and swap MB from `/proc/<pid>/smaps_rollup`; then the first 400 characters of its command line. The GC heap size itself is not read: `dotnet-counters` would have to be installed and would attach one more .NET process every minute to a VM that is short of memory;
- the state of the memory cap's cgroup (`cg_mem`, `cg_peak`, `cg_oom_kill`, `cg_procs`, and the `memory.events` counters `cg_ev_max`, `cg_ev_high` and `cg_ev_oom`; `cg_ev_high` is expected to stay 0 because only `memory.max` is set, so it is a sanity field);
- the count of `dotnet` processes, plus the count of processes whose command line names `Encina.UnitTests` (test hosts and builds);
- the kernel OOM lines from `dmesg`, when it is readable;
- the last 400 bytes of the Stryker console.

The `stryker-logs-shard-<idx>` artifact (folder `artifacts/mutation/logs`) holds:

| File | Content |
|------|---------|
| `runner-resources.log` | Every full reading. |
| `runner-resources-latest.log` | The latest full reading. |
| `runner-processes-latest.log` | The process lines of the latest reading. |
| `runner-resources-history.log` | One compact line per minute. After the timestamp comes `top=<pid>/<comm>:<MB>` (the largest process) and the cgroup state (including `cg_ev_max`, `cg_ev_high` and `cg_ev_oom` next to `cg_oom_kill`), followed by memory, load, `dotnet=N` and `encina_unittests=N`. |
| `memory-cap.txt` | Only when an OOM kill occurred under the cap: peak, kill count, the largest process of the last reading and the kernel's OOM lines. |
| `stryker-console.log` | Stryker's console output. |

The check run is updated every `PUBLISH_EVERY` minutes, which is `ceil(shard count / 6)`, computed as `(SHARD_COUNT + 5) / 6`: every minute up to 6 shards, every 2 minutes up to 12, every 4 minutes for 20. The whole matrix then stays at or below about 360 periodic check-run updates per hour. The reason is that, besides the 1,000 REST requests per hour per repository of the `GITHUB_TOKEN`, shared by every shard, GitHub documents a lower secondary limit for content-creating requests (500 per hour). Its title shows the first 180 characters of the newest compact line, so the largest process and the cap come first. Its summary holds the last 45 compact lines and the process lines of the latest reading (the text field of run 37150985477's check run came back empty, so the process lines are not left to it), and its text the latest full reading; summary and text are reduced to printable ASCII. The step log still gets a `[runner-resources]` block at minute 0 and every fifth minute.

The step "Complete mutation telemetry (shard N)" completes the check run with the conclusion `neutral` (a title ending in "memory cap reached" and a summary with the `memory-cap.txt` text when the cap fired): it is a record, not a verdict. For a lost runner, which never reaches that step, the `aggregate` job's step "Close telemetry check runs left open" completes it (status and conclusion only; the last readings stay). Every `gh` call tolerates failure, so telemetry never fails a shard, and every call has a timeout (30 s; 60 s for the paginated list in the `aggregate` job), so a hung call cannot stall the monitor. The token reaches the step as the environment variable `TELEMETRY_TOKEN`, which the script copies into a shell variable and unsets, so Stryker, its builds and the test hosts (which run mutated code) never see it; only the `gh` calls receive it, as `GH_TOKEN`. To read the readings, open the commit's Checks list or the run's checks.

#### Stryker console and exit code

The step runs `set -o pipefail` and pipes Stryker through `tee -a artifacts/mutation/logs/stryker-console.log`. `pipefail` is required: without it the step would report the exit code of `tee`, and a failing Stryker run would look green (verified: a failing command still fails the step through `tee`).

### Merging the shard reports

Each shard report lists every file of the project, including files that belong to other shards ([#1681](https://github.com/dlrivada/Encina/issues/1681)). Files outside the shard's globs have an empty `mutants` array, and Stryker 5.0.0 lists the mutants of a span-split file that fall outside the shard's span with status `Ignored` and `statusReason` "Removed by mutate filter". Both are placeholders. The merge is per mutant. The `aggregate` job:

1. Drops the placeholders, so one shard's empty entry cannot overwrite another shard's results, and a file that no shard measured is not published. A file with placeholders only keeps its previous dashboard data.
2. Fails, naming the file and the mutant key, when the same tested mutant (location, mutator name and replacement) is held as a result by two reports: the globs overlap or a span pair is broken. Untested mutants (status `CompileError`, or `Ignored` for a reason other than the placeholder one) are exempt: every shard of a span-split file reports the file's untested mutants whichever span they fall in, so they are not duplicates. Should Stryker rename the placeholder reason, its placeholders would count as results and this check would fail loudly instead of merging silently.
3. Concatenates a file's remaining mutants across shards, so the parts of a span-split file merge. A file's untested mutants are deduplicated by mutant key during the concatenation and stay in the report (`mutation-history.cs` reads `CompileError`). When a part of a split file has no report, the aggregate job writes `split-parts.json` (`--parts-out`), which lists for each split file the parts expected, received and missing (a part is a matrix shard index). If the previous snapshot has the file, its previous entry is kept whole, and the entry in `latest.json` is marked partial with `expectedParts`, `receivedParts`, `missingParts` and `keptPrevious` set to `true`. If there is no previous entry, the part that ran is published flagged partial (`keptPrevious` is `false`). A file with all its parts is replaced by the new data as usual. The dashboard shows a "partial: parts X missing" badge next to the file path, and the warning names the missing shard. The metadata (thresholds, project root and so on) comes from the first report.
4. Fails when the merged mutant count differs from the number of results in the shard reports (tested results once per report, untested ones once per file and mutant key), so the merge neither loses nor invents mutants ([#1684](https://github.com/dlrivada/Encina/issues/1684)).

The script is the "Merge shard reports" step of the `aggregate` job in `.github/workflows/mutation-tests.yml`.

## Mutate filter

The `mutate` array in `.github/stryker-config.json` is the global allow/deny list. Patterns are interpreted **relative to the target project** (`src/Encina/Encina.csproj`, project mode), not the repository root — Stryker's behavior was unintuitive on this point and produced the original 0-mutants bug ([#957](https://github.com/dlrivada/Encina/issues/957)).

Standard exclusions (appended to every shard's `--mutate` arguments by the workflow):

```
!**/Log.cs
!**/LogMessages.cs
!**/Diagnostics/*ActivitySource.cs
!**/Diagnostics/*Metrics.cs
!**/*Errors.cs
!**/*Constants.cs
```

These exclude files where mutation testing has no value (logging surface, diagnostic plumbing, error-code/constant tables). They are not exhaustive — surviving mutants in these files are still uninteresting and should be filtered as they appear.

## Coverage analysis: why `off`

`stryker-config.json` sets `coverage-analysis: "off"` despite `perTest` being the recommended Stryker mode. The reason is the upstream xUnit v3 incompatibility documented in [stryker-mutator/stryker-net#3117](https://github.com/stryker-mutator/stryker-net/issues/3117). When the bug is fixed, switching back to `perTest` would reduce per-mutant test execution from the whole `Encina.UnitTests` project to the tests covering the mutated line, which could shrink the work per mutant, but the #1087 spike could not finish the MTP `perTest` coverage capture within its time box, so that is not measured. `perTest` coverage stays off for now; [#1026](https://github.com/dlrivada/Encina/issues/1026) stays open.

Until then, `AllTests` mode is the only working configuration.

## Runner and project mode

Since [#1441](https://github.com/dlrivada/Encina/issues/1441) Encina runs Stryker.NET 5.0.0 (pinned in `.config/dotnet-tools.json`) with the Microsoft Testing Platform runner. `.github/stryker-config.json` sets `"test-runner": "mtp"`, `coverage-analysis: "off"` and `project: Encina.csproj`, and has no `solution`, `test-projects` or `test-case-filter` key. `.github/scripts/run-stryker.cs` starts Stryker with `tests/Encina.UnitTests` as its working directory.

Why:

- **The VsTest runner kills 0 mutants under xUnit v3** ([#1440](https://github.com/dlrivada/Encina/issues/1440)). CI run 36304862790, the first complete run of the old 17-shard matrix on Stryker 4.14.0, reported 0 killed on every shard. The [#1087 spike](../engineering/stryker-5-mtp-spike-1087.md) reproduced it locally in Stryker 4.14.0 and 5.0.0. Scores the VsTest-based workflow published are not a measure of test quality, because no mutant was activated.
- **Solution mode breaks the MTP runner's initial run.** The MTP runner ignores `test-projects`, and run from the repository root it starts every test project of the solution, including `Encina.IntegrationTests` and the benchmark executable, so the initial test run fails. In project mode from `tests/Encina.UnitTests`, only that project runs.
- **`run-stryker.cs` does not pass `--log-to-file` by default.** File logging is trace level and, under MTP, writes a JSON-RPC log per test server that grows about 40 MB for each run of the whole project (58-88 MB for a 4-mutant run, measured locally). A 42-mutant shard would write gigabytes. Pass the flag through for a short diagnostic run: `dotnet run --file .github/scripts/run-stryker.cs -- --log-to-file --mutate:...`.
- **The build configuration stays Debug.** A local comparison on 2026-10-03 (same conditions as the [GC heap cap](#gc-heap-cap) observation) found a Release build not materially faster: 86-97 s against 74-102 s per suite run. The shard builds and `run-stryker.cs` therefore keep the project default.

The MTP runner is in preview: Stryker logs "The Microsoft Test Platform testrunner is currently in preview".

### Smoke check

On 2026-10-03, on Windows with Stryker 5.0.0, the MTP runner, coverage off and project mode, this command:

```bash
dotnet run --file .github/scripts/run-stryker.cs -- --mutate:**/Dispatchers/Strategies/SequentialDispatchStrategy.cs
```

plus the standard exclusions tested 4 mutants, killed all 4 and left 0 survivors, in 8 min 41 s of wall time (the initial test run took about 4 min 40 s). It is a sanity check that mutants are activated, not a measurement.

### Test project baseline

Every mutant runs the whole `Encina.UnitTests` project, so a failing test there breaks the initial test run of every shard (`break-on-initial-test-failure`). The `test-baseline` job shows which test fails.

## History: the per-folder test filter (removed)

From [#1027](https://github.com/dlrivada/Encina/issues/1027) until [#1441](https://github.com/dlrivada/Encina/issues/1441), the workflow paired each shard folder with a test-namespace substring (a `FILTERS` array parallel to `FOLDERS`) and patched `test-case-filter` in `stryker-config.json` to `FullyQualifiedName~<substring>`, so a mutant ran about 20-500 tests instead of the whole suite. That worked only on the VsTest runner, which kills no mutants under xUnit v3. The MTP runner ignores `test-case-filter`, so the filter, the `FILTERS` and `FOLDERS` arrays and the 17 folder shards are gone; the [shard design](#matrix-execution) replaces them. The edge-case notes of that design (root-namespace folders, the empty `Results` filter of [#1401](https://github.com/dlrivada/Encina/issues/1401), the slow `Pipeline` shard) no longer apply and were removed.

## DocRef convention

Mutation results are cited from documentation via stable identifiers:

```
mut:<package>/<relative-file-path>
```

Examples:

- `mut:Encina/Sharding/Migrations/Strategies/CanaryFirstStrategy.cs`
- `mut:Encina/Pipeline/Behaviors/CommandActivityPipelineBehavior.cs`

Files in the rotation snapshot are exposed as DocRef entries by `mutation-history.cs` (it emits `docref-index.json` alongside `latest.json`). `publish-mutations.yml`'s `publish-data` job stages both under `overlay/mutations/data/` and persists them to the orphan `dashboard-data` branch (`.github/scripts/pages-dashboard-data.ps1 -Mode Persist -Domain mutations`), and its `deploy` job calls `docs.yml` — the only workflow that deploys GitHub Pages (#1381) — whose `deploy` job lays that branch over the site, so the live copy ends up at `mutations/data/docref-index.json` on Pages. The copy tracked at `docs/mutations/data/docref-index.json` is only a fallback seed and is not current. Each entry contains:

| Field | Meaning |
|-------|---------|
| `package` | Source NuGet package name (e.g. `Encina`) |
| `path` | File path relative to the package root |
| `score` | `100 × detected / total` for that file |
| `total`, `killed`, `survived`, `noCoverage`, `timeouts` | Raw counts |
| `lastRun` | ISO timestamp of the run that produced the data |
| `runId` | GitHub Actions run ID — links back to the raw artifact |
| `dashboardUrl` | Deep link into the dashboard for this file |

### Citation markers in documentation

Documentation references mutation data via two HTML comment marker forms, mirroring the performance dashboard's pattern:

**Tables** — expanded to a markdown table by `mut-docs-render.cs`:

```html
<!-- mutref-table: mut:Encina/Sharding/Migrations/Strategies/* -->
(generated table — do not edit)
<!-- /mutref-table -->
```

**Inline values** — expanded to a single metric value in prose:

```html
The current mutation score for canary-first migrations is
<!-- mutref: mut:Encina/Sharding/Migrations/Strategies/CanaryFirstStrategy.cs:score -->0.00%<!-- /mutref -->.
```

The pattern after `mutref-table:` is a glob matched against known DocRef IDs. `*` alone matches everything in the index.

### Cited-by index

`mut-docs-render.cs` builds a reverse index, `cited-by.json`, mapping each DocRef ID to the list of `path:lineNumber` locations where it is cited (markers + free-form prose mentions). It runs inside `docs.yml`'s `build-docs` job (`continue-on-error: true`, per INV-002: a rendering problem never blocks the deploy), against the `docref-index.json` staged in `_dashboards/mutations/data/`, so it writes `cited-by.json` there too; `build-docs` then copies it into the built site, which the `deploy` job publishes, so it is served live at `mutations/data/cited-by.json` on Pages. The mutation dashboard surfaces this in the "Cited in" column.

This makes documentation drift visible:

- An **orphan mutation result** is a file that has mutation data but is not cited from any doc. The dashboard does not flag this as an error — many files do not need to be documented — but the `cited-by.json` is the source of truth for "what's actually consumed".
- A **dangling citation** is a mutref in a document whose DocRef is not in the index. `mut-docs-render.cs` emits a warning row in the table and logs it.

## Recalculation

If a formula in this document changes, `mutation-history.cs` can be re-run against any historical artifact (raw `mutation-report.json` files are uploaded by `publish-mutations.yml` as `stryker-logs` artifacts; `publish-mutations.yml`'s `publish-data` job also stages a timestamped snapshot alongside `latest.json` before persisting it to the orphan `dashboard-data` branch, but `pages-dashboard-data.ps1 -Mode Persist` prunes earlier timestamped snapshots on every persist, so only the latest `mutations/data/{timestamp}.json` stays live on Pages at any time; nothing commits it to `docs/mutations/data/` in the repository).

The recalculation does NOT re-run Stryker. It re-applies the formulas to the same raw data so that historical numbers in the dashboard stay consistent with the current methodology.

## Relationship with coverage and performance

| Dashboard | What it measures | Where it lives |
|-----------|------------------|----------------|
| [Coverage](../coverage/) | Which lines are covered, by which test type ("obligations" model, see [coverage-measurement-methodology.md](coverage-measurement-methodology.md)) | `docs/coverage/` |
| [Performance](../performance/) | Stable median latency and stability under load (see [performance-measurement-methodology.md](performance-measurement-methodology.md)) | `docs/performance/` |
| [Mutations](../mutations/) | How well the existing tests detect injected defects (see this document) | `docs/mutations/` |

These three answer different questions:

- Coverage answers **"is this line tested?"**
- Mutation answers **"is the test that covers this line meaningful?"** (will it fail when the code changes?)
- Performance answers **"does this code path stay fast?"**

A high coverage score with a low mutation score indicates tests that touch the code without verifying its behavior — pure coverage padding. A low coverage score with a high mutation score is mathematically impossible (mutation requires coverage). The two are complementary, not redundant.
