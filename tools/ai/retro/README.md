# tools/ai/retro

Read-only tooling for the weekly retrospective ([weekly-retro skill](../../../.claude/skills/weekly-retro/SKILL.md), #5171).

- `collect-weekly.ps1` counts the repeated problems of one closed ISO week and lists every pattern seen at least twice with `outcome: pending`.
- `collect-weekly-selftest.ps1` checks the collector offline against fixtures.

The record that each pattern ends up in is shaped by [retro-record-template.md](../../../docs/engineering/retro-record-template.md).

## Run the collector

```powershell
pwsh -NoProfile -File tools/ai/retro/collect-weekly.ps1 -Week 2026-W50
```

It prints the counts and the patterns and writes `<OutDir>/<week>.json` (default `artifacts/reports/retro`, git-ignored).

### Parameters

| Parameter | Default | Meaning |
| --- | --- | --- |
| `-Week` (required) | none | ISO week as `yyyy-Www`, for example `2026-W50`. Monday to Sunday, UTC. |
| `-RepoRoot` | the repository that holds the script | Repository used for `git log` and for the default `-OutDir`. |
| `-DataRoot` | the parent of the git common directory (the main checkout) | Where `artifacts/pr-review` and `artifacts/agent-usage/ledger.csv` are read; shared by every worktree. |
| `-TranscriptRoot` | `~/.claude/projects/<DataRoot with : \ / replaced by ->` | Claude Code transcripts (`*.jsonl`) searched for hook denials. |
| `-OutDir` | `<RepoRoot>/artifacts/reports/retro` | Where `<week>.json` is written. |
| `-Ref` | `origin/main` | Git ref whose commits are scanned for fix chains. |
| `-Repo` | `dlrivada/Encina` | GitHub repository queried for workflow runs. |
| `-Branch` | `main` | Branch whose workflow runs are checked for red intervals and flaky jobs. |
| `-GhFixtureDir` | none | Reads `runs.json` and `jobs-<run>-<attempt>.json` from this folder instead of calling `gh`; used by the self-test. |
| `-Now` | current UTC time | The clock used to decide whether the week is closed; used by the self-test. |

### Exit codes

| Code | Meaning |
| --- | --- |
| 0 | Done; the JSON was written. |
| 2 | Bad week (not `yyyy-Www` or not an ISO week), a week that has not ended, or a source that could not be read. Nothing is written. |

## Output

The JSON has these members: `week`, `fromUtc`, `toUtcExclusive`, `generatedUtc`, `notes` (the limits below, repeated), `counts`, `hookDenials`, `reviewFindings`, `multiRowIds`, `fixChains`, `fixSameFile`, `redMain`, `flakyJobs`, `flakyJobsUnreadableRuns` and `patterns`. `counts` includes `fixSameFileCount` and `flakyRunsUnreadable` next to the other counts. Each entry of `patterns` has `section`, `key`, `count`, `outcome` (`pending`) and `ref`; the section names are those of the members above, including `fixSameFile`.

## Sources and limits

Closed ISO weeks only is a design choice of this tooling, not a repository rule.

| Member | Source | Definition and limits |
| --- | --- | --- |
| `hookDenials` | Claude Code transcripts | No hook logs a denial, so they are read from the transcripts. Only the hook name and its own denial message are kept, with digits and quoted fragments normalised and the message cut at 140 characters. A tool result that mentions `hook error:` but is not a `Blocked:` denial is counted in `unparsed`. |
| `reviewFindings` | `artifacts/pr-review/*.md` written in the week | Lines shaped `N. **severity** - text`. The topic buckets are keyword heuristics. |
| `multiRowIds` | `artifacts/agent-usage/ledger.csv` | The ledger has no id column; ids are parsed from the notes (`agent-<id>`). A multi-row id has two or more ledger rows in the week: a resumed or respawned agent, not proof of a respawn. |
| `fixChains` | `git log` of `-Ref` | Three or more `fix(` commits in the week that name the same issue (`Fixes`, `Closes` or `Resolves` `#n` in the body, else the first `#n` of the subject: a squash subject `fix(x): text (#issue) (#pr)` names the issue first, so the first `#n` is the issue). |
| `fixSameFile` | `git log --name-only` of `-Ref` | Files touched by two or more `fix(` commits of the week, whatever issue they name. Entries have `file`, `fixCommits` and `commits`; `counts.fixSameFileCount` is the number of files. A second view of the same problem as `fixChains`. |
| `redMain` | GitHub workflow runs of `-Branch` | Failed runs, per workflow, until the next successful run of the same workflow. |
| `flakyJobs` | `runs/{id}/attempts/{n}/jobs` | Job granularity only: a job that failed in one attempt and succeeded in a later attempt of the same run. Per-test flakiness is out of scope because it needs downloaded logs. A run whose jobs endpoint could not be read after 3 tries is listed in `flakyJobsUnreadableRuns` and counted in `counts.flakyRunsUnreadable`: reported, never guessed. |

## Read-only guarantee

The collector changes no repository file and makes no network write: only GET requests through `gh api`. Its one output is `<OutDir>/<week>.json`.

## Self-test

```powershell
pwsh -NoProfile -File tools/ai/retro/collect-weekly-selftest.ps1
```

It runs offline on fixture transcripts, ledger, review files, a throwaway git history and a fake run list in a temp folder. It exits 0 when all cases pass and 1 when any fails.

## Related follow-up

Hooks do not log their denials, which is why the transcripts are parsed. Having the hooks write them to `artifacts/hooks/denials.jsonl` is a separate follow-up, [issue #5180](https://github.com/dlrivada/Encina/issues/5180), and is not part of this tooling.
