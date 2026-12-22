# Control board tooling (#1382, #1732)

This directory holds the tooling behind the maintainer's private control board (a claude.ai
artifact). Two scripts produce the data of the "Week" tab (#1382): what was done since a given
date, broken down by session and by day (time, prompts, reply latency, tokens per model, agents,
PRs and issues, the local model). The board reconciler (#1732, last section) is a manual tool that
can bring the board's work, flow and audit collections up to date when run by hand; no scheduled
run exists. The board check (#5477) proves that every tab is fresh and every recommendation has a
destination. None of the scripts publishes anything; the orchestrator uploads the resulting files
to the board.

## `session-stats.cs`

A C# file-based app that reads Claude Code transcripts under `~/.claude/projects/<project>/*.jsonl`
and, for each session, its subagent transcripts under `<session>/subagents/*.jsonl` (paired with
`.meta.json` files naming the agent type and model). For every session and every day since a given
timestamp it computes active time (events merged across a 5-minute gap), human prompts, reply
latency (split at 30 minutes into "review" and "away"), tokens per model (de-duplicated by
`requestId`), and agent spawns and token totals by agent type.

```powershell
dotnet run --file tools/ai/board/session-stats.cs -- <projectDir> <sinceIsoUtc> <outJson>
```

Writes a single JSON object (`{ generatedUtc, since, sessions: [...], days: [...] }`) to
`<outJson>`.

## `build-board-stats.ps1`

Runs `session-stats.cs`, collects GitHub activity (`gh api repos/dlrivada/Encina/pulls` / `gh api repos/dlrivada/Encina/issues`, created or
closed since `-Since`) and every `artifacts/local-ai/ledger.csv` under the main checkout and its
`.claude/worktrees/*`, and merges them into the three files the board reads:

- `db-summary.json` — totals for the window (active/review/away minutes, prompts, spawns, PRs and
  issues, local-model calls) plus tokens by model and agents by total tokens.
- `db-days.json` — one row per day (tokens by model, PRs/issues opened or closed that day, local
  model calls and tokens/second).
- `db-sessions.json` — one row per session (id, title, assessment, timing, tokens by model, top
  agents by total tokens).

```powershell
pwsh -File tools/ai/board/build-board-stats.ps1 -Since 2026-09-21
```

Parameters:

| Parameter | Required | Default | Meaning |
| --- | --- | --- | --- |
| `-Since` | yes | — | ISO date (`yyyy-MM-dd`) the report starts from. |
| `-OutDir` | no | `artifacts/board` under the repository root | Where every output file (including the intermediate `session-stats.json`, `github.json`, `localai.json`) is written. |
| `-ProjectDir` | no | the Claude Code project folder derived from the main checkout's path (e.g. `D:\Proyectos\Encina` -> `~/.claude/projects/D--Proyectos-Encina`) | The transcript folder `session-stats.cs` reads. |
| `-SessionMeta` | no | none (sessions carry no title or assessment) | Path to a **private** JSON file of `{ "<8-char session id prefix>": { "title": "...", "assessment": "..." } }`. Holds the maintainer's own assessment of each session; never commit its content. |
| `-Plan` | no | none (`db-summary.json`'s `"plan"` field is `null`) | Path to a plan-usage JSON file, copied verbatim into `db-summary.json`'s `"plan"` field. |

`-SessionMeta` and `-Plan` are both optional and both private: keep the files themselves under
`artifacts/` (git-ignored), never under version control.

## Board reconciler (#1732)

`reconcile-board.ps1` is a manual tool: nothing runs it on a schedule. When run by hand, it brings the
board's db collections `work/<id>`, `flow/<issue>`, `audits/<n>` and
`meta/board` up to date from GitHub (open PRs, PRs merged in the last 14 days with `Fixes #n`, closed
issues), the git worktrees (commits ahead of `origin/main`) and, in the **main** checkout,
`artifacts/knowledge/open-audits/<n>.json` (one per open audit; a not-yet-converted `current-audit.json` is read too) and `progress.csv`. It is deterministic (no model), only
reads and emits `ArtifactData` batch writes (it never applies them), never deletes a document and
never touches `dash/*`, `stats/*`, `gates/*` or `prio/*`.

```powershell
pwsh -NoProfile -File tools/ai/board/reconcile-board.ps1 -CurrentDir <tmp> -Versions <tmp>/versions.json -Out <tmp>/batch.json
```

It needs PowerShell 7.5+ (`ConvertFrom-Json -DateKind`).

| Parameter | Required | Default | Meaning |
| --- | --- | --- | --- |
| `-CurrentDir` | yes | — | The folder an `ArtifactData list ... out_dir` call produced: `work/*.json`, `flow/*.json`, `audits/*.json`, `meta/board.json`. Each file holds a document's data only; the file name is the `doc_id`. |
| `-Versions` | yes | — | The versions sidecar (see below). |
| `-Out` | yes, unless `-DryRun` | — | The batch file to write. |
| `-DryRun` | no | off | List the drift without writing or deleting anything (see below). |
| `-Repo` | no | `dlrivada/Encina` | The GitHub repository queried through `gh`. |
| `-MainRoot` | no | derived from `git rev-parse --git-common-dir` | The main checkout, where the audit progress files are read. |
| `-NowUtc` | no | the current UTC time | The reference time (tests pass a fixed value). |
| `-CreateOp` | no | `set` | The batch operation name for a new document. |
| `-UpdateOp` | no | `update` | The batch operation name for an existing document. |
| `-MergedDays` | no | `14` | How far back merged PRs and closed issues are read. |
| `-MaxWrites` | no | `50` | Writes per batch file. |

The output is a JSON array of `{ op, collection, doc_id, if_version?, data }`, only for documents
whose data differ. At most 50 writes go in one file: when there are more, `-Out` becomes
`<name>-001.json`, `<name>-002.json` and so on. Stdout prints `WRITES <n> SKIPPED <m>` followed by the
file paths, one per line. ArtifactData batch ops are `set` (replace/create), `update` (merges fields
into an existing document) and `delete` (never used); because `update` merges, the reconciler sends
only the changed top-level fields for existing documents and the full document (`set`) for new ones.

### Dry run

With `-DryRun`, `-Out` is not required. A dry run computes the same patches as a real run and prints one
line per drifting document:

```text
DRIFT <collection>/<id>: <comma-separated changed fields>[ (would skip: no version)]
```

The field list is `new` for a document that does not exist yet. A document that a real run would
SKIP, because it exists but has no version in the `-Versions` sidecar, is marked on its DRIFT line with
` (would skip: no version)`. The summary is `DRY-RUN: <n> documents drift (<k> would be skipped), nothing written`.
A real run on the same input reports `WRITES` equal to n - k and `SKIPPED` equal to k.

A dry run writes no file and deletes no file: old batch files are kept. When `-Out` is given together
with `-DryRun`, it is ignored and one line `DRY-RUN: -Out ignored` is printed (no error, nothing
written or deleted). Without `-DryRun` and without `-Out` the script fails with
`-Out is required (or pass -DryRun ...)`.

```powershell
pwsh -NoProfile -File tools/ai/board/reconcile-board.ps1 -CurrentDir <tmp> -Versions <tmp>/versions.json -DryRun
```

```text
DRIFT work/1732: new
DRIFT meta/board: status, updatedUtc
DRY-RUN: 2 documents drift (0 would be skipped), nothing written
```

### Deviation from #1732

The issue says audits come from "archived stage files". The reconciler derives them instead from
`artifacts/knowledge/progress.csv` and the `open-audits/<n>.json` files (`Get-BoardFacts` in `reconcile-board.ps1`).
`progress.csv` is the audit queue's status record, written by the audit scripts (`audit-done.ps1`
appends a `done` row when an audit completes), and each `open-audits/<n>.json` marks an open audit (several may be open at once). The
stage files are archived per audit and do not carry a single status, so they cannot say whether an
audit is open or closed.

### The versions sidecar

`ArtifactData list` with `out_dir` writes only each document's data; the document's version appears
only in the tool result text (for example `1698 ... version 8`). Whoever runs the
reconciler by hand writes `<dir>/versions.json` from those results before running it:

```json
{ "work/1698": 8, "flow/1698": 3, "meta/board": 2, "audits/29": 5 }
```

Every write to an existing document is pinned with `if_version`. An existing document missing from
the sidecar is skipped with a `WARN` on stderr and never written unpinned (a write without a version
could overwrite a concurrent manual edit); the run still exits 0 so the other writes can be applied.
New documents carry no version.

### Rules

| Situation | Result |
| --- | --- |
| Card or flow front with a merged PR | Card `merged` (flow `merged` + stage `done`), with the merge time. |
| Open PR | Card `pr-open`; flow `in-progress` + stage `review`. |
| Draft open PR | A running card stays `running` and flow is left alone; only the PR number is recorded. |
| a `queued` or `running` card with a worktree ahead of main and no PR | Card `running`. |
| `running` worker card with no worktree and no PR | Card `stopped`, with a note. Only when its startedUtc is more than 2 hours old; a freshly spawned worker may not have a worktree yet. |
| PR closed without merging | Card `stopped`, with a note. |
| Card that groups several issues | Finished only by a PR that closes all of them. |
| PR older than the window | Resolved with `gh api repos/dlrivada/Encina/pulls/<n>`. |
| Flow front whose issue closed with no PR | Flow `closed`, stage `close-out`. |
| Open, non-bot PR that closes an issue and has no card | New card (id = the issue number). |
| `progress.csv` row `done` | Audit `closed` / `done`. |
| Audit missing from the board | Created. |
| Audit with an `open-audits/<n>.json` (or in a not-yet-converted `current-audit.json`) | Audit `open`. |
| `meta/board` status | Regenerated: open audits ("Audits #a #b open." when several), open PRs, PRs merged in the last 48 hours (capped at 12), card counts. Hand-written text after ` Notes: ` is preserved. On the first run an existing hand-written status that is not a generated one moves, whole, behind ` Notes: ` automatically. |

The reconciler is idempotent: a second run on a reconciled board writes nothing.

### Reconciliation behavior and safety

1. A merged PR that does not close every issue a card/front covers (plan or docs PR "Refs #n", or a PR for one issue of a group) does not finish it: the reconciler then searches the open/merged PRs by the issues for the implementation PR (a front advances to review when the "Fixes #n" PR opens and to done when it merges, and the card/front pr field follows). Exception: a plan card (kind `plan` or `docs`, or a title containing the word plan) is finished (merged) by its own merged plan PR.

2. An open PR moves only queued/running/pr-open cards: a hand-set blocked or stopped card is left alone; a queued card with a draft PR becomes running (not pr-open); a running card stays running.

3. Flow front: PR closed without merging -> status stopped with a note; issue closed whatever its age (the issue state of every open front is queried, not only the 14-day window) -> closed / close-out, or closed / not-planned when the stateReason is not planned.

4. Audits created by the reconciler take outcome and pipeline only from progress.csv columns of those names (otherwise null) and the counts go in the note; nothing is invented.

5. meta/board.current is the lowest open audit and meta/board.openAudits lists all open audits; both are cleared (null, empty) when no audit is open.

6. Safety: the run aborts with an error and writes no batch file if the export lacks work/, flow/, audits/ or meta/board.json, or the versions sidecar is missing; list all four collections fully before running, so that an incomplete export can never make an existing document look new (a `set` is unpinned).

7. -Out may be a bare file name (resolved against the current directory); earlier -Out files are removed first.

8. Self-test: also runs the script's main block end to end with stubbed gh/git (bare -Out name, split, stale file removal, incomplete-export abort).

9. Self-test, dry run: a dry run with `-Out` pointing into a directory that holds a stale batch leaves its file set and hashes unchanged; the number of DRIFT lines equals the changes the real run computes; the would-skip count equals the real run's `SKIPPED` and n - k equals its `WRITES`; the `DRY-RUN: -Out ignored` line is printed.

### Running it by hand

To reconcile the board manually:

1. `ArtifactData list` for `work`, `flow`, `audits` and `meta` with `out_dir` set to `<tmp>/work`, `<tmp>/flow`, `<tmp>/audits` and `<tmp>/meta`.
2. Write `<tmp>/versions.json` from the versions in those list results.
3. Run `pwsh -NoProfile -File tools/ai/board/reconcile-board.ps1 -CurrentDir <tmp> -Versions <tmp>/versions.json -Out <tmp>/batch.json`.
4. Apply each printed batch file with `ArtifactData batch`. The batch call takes inline writes, so the session reads the file and passes its array as the `writes` argument, one call per file.
5. Report the `WRITES`/`SKIPPED` line. If `SKIPPED` is above 0, list again and retry once.

## Board check (#5477)

`check-board.ps1` answers one question: is every tab of the board up to date, and does every recommendation
have somewhere to go? It is deterministic (no model, no network of its own), reads an export of the board as files like
the reconciler does, prints one line per tab and never writes to the board. A session may say "the board is up to date"
only when it exits 0, and then quotes the output. The output names tabs, positions and keys, never the text or the values of
an assessment, but it is board data: never paste it into a pull request or an issue.

```powershell
pwsh -NoProfile -File tools/ai/board/check-board.ps1 -ExportDir <tmp> -SessionStartUtc 2026-12-22T07:00:00Z
```

```text
status                     OK
assess/week                STALE updatedUtc 2026-12-21T09:00:00Z is older than the session start 2026-12-22T07:00:00Z
assess/quality             STALE action 2 [q2] points at an issue that is closed: done and off the board, or closed too early
dash/coverage              OK
decisions                  OK
reconcile                  STALE 1 document(s) drift: DRIFT work/100: status, endedUtc
check-board: 6 tabs, 3 STALE
```

Exit code: 0 every tab OK, 1 at least one tab STALE, 2 the check could not run (missing `-ExportDir` or `-SessionStartUtc`, a
folder that does not exist, a date that does not parse). Parameters: `-ExportDir`, `-SessionStartUtc` (required), `-Versions`
(the reconciler's versions sidecar; defaults to `<ExportDir>/versions.json`), `-ReconcileScript` (defaults to the sibling
`reconcile-board.ps1`), `-Repo`, `-SelfTest`.

### The export

The `ArtifactData list ... out_dir` export the reconciler reads (`work`, `flow`, `audits`, `meta`) plus the collections the
check reads. Every file is one document's data; the file name without `.json` is its id.

| Path | Holds | Read for |
| --- | --- | --- |
| `meta/board.json` | `status`, `updatedUtc` | the `status` tab |
| `assess/<tab>.json` | `updatedUtc`, `actions[]` | the `assess/<tab>` tabs |
| `assess-history/<tab>/*.json` | earlier assessments of that tab, same shape | case 4 |
| `dash/<name>.json` | `asOf`, `runId`, `url`, ... (weekly; no `updatedUtc`) | the `dash/<name>` tabs: up to date when `runId` is the published one |
| `stats/<name>.json` | `updatedUtc` (`build-board-stats.ps1` writes it into `github` and `session-stats` too) | the `stats/<name>` tabs |
| `gates/<id>.json` | `updatedUtc`, `issue`, `status` (`open` and `paused` are pending) | the `gates` and `decisions` tabs |
| `prio.json` | `updatedUtc` (or `generatedUtc`); not a collection: the file of the artifact, at the export root or given with `-PrioFile` | the `prio` tab; missing is `STALE` |
| `lanes.json` | an array of lane names an action may name as its front (the lane of every running card or front counts too) | case 2 |
| `published.json` | `{ "dash/<name>": <runId> }`, the runId published today | case 1 |
| `issues.json` | `{ "<n>": { state, labels, updatedUtc } }`, what the caller read with `gh` for every issue the board names | cases 2 to 5 |
| `needs-decision.json` | the open issues that carry `needs-decision` (`gh issue list --label needs-decision --state open --limit 1000 --json number`: `gh issue list` returns only 30 issues without `--limit`, and the open ones number in the hundreds; an empty file is unreadable, write `[]` for none), including those the board does not name: numbers, `"#n"` or `{ "number": n }` objects; any other entry makes `decisions` `STALE` | case 5, reverse direction |
| `tabs.json` | `{ "assess": [...], "dash": [...], "stats": [...] }`, the tabs the board must have (the orchestrator writes it); exactly these three keys, each a list, otherwise `STALE` | expected tabs |
| `assess-history/<tab>/<utc>.json` | a copy of each assessment the orchestrator replaces, written when it publishes the new one | case 4 |
| `versions.json` | the reconciler's sidecar | case 6 |

The expected tabs are the names in `tabs.json`, every exported document and every `dash/` or `stats/` key of `published.json`.
An expected tab with no document gets a `STALE` line ("expected but missing"), so a partial export never reads as up to date;
without `tabs.json` the `export` line is `STALE`. The `gates` and `prio` lines are always printed. A timestamp needs an offset
(`Z` or `+hh:mm`): one without it is unusable, and a date more than 10 minutes in the future is `STALE`. The lines never
print the text or the values of an assessment: an action is named by its position and `key`. The reconciler's "skipped"
warnings name only `<collection>/<id>`.

Every collection folder (`meta`, `assess`, `assess-history`, `dash`, `stats`, `gates`, `work`, `flow`, `audits`) must exist in the export,
even when empty: a missing one makes the `export` line `STALE`, so a partial export never reads as up to date. Only open gates
are checked for freshness; a decided gate may keep its date.

An action of an assessment (the format the orchestrator writes its conclusions in):

```json
{ "key": "a1", "text": "...", "issue": 123, "front": "<card id | lane | main-session>" }
{ "key": "a2", "text": "...", "issue": 123, "gate": "<open or paused gate id>" }
{ "key": "a3", "text": "...", "issue": 123, "wait": "<why it waits>" }
{ "key": "a4", "text": "...", "front": "main-session" }
{ "key": "a5", "text": "...", "gate": "<gate id>" }
{ "key": "a6", "text": "...", "discarded": "<reason>" }
```

`front` names a `work/<id>` or `flow/<id>` card, a lane (a running one, or one in `lanes.json`) or `main-session`. Without an
issue only a gate and the front `main-session` are attended. `key` is the stable id that case 4 counts across assessments;
without it the lower-cased text is used.

### The six cases

A tab is `STALE` when:

1. **Freshness.** Its `updatedUtc` is before `-SessionStartUtc` (status line, assessments, statistics, open gates, `prio.json`),
   or a `dash` snapshot has a `runId` that differs from the one in `published.json` (dashboards are weekly and are judged
   only by their `runId`; a missing published `runId` is `STALE`). An export with no assessment at all is `STALE` too:
   nothing can be attested.
2. **Attended.** A recommendation counts as attended only with an `issue` AND exactly one of `front`, `gate` or `wait`; or
   `discarded` with a non-blank reason, alone; or, without an issue, a `gate` or the front `main-session`. An issue alone is
   not attended, nor is a lane or a reason without an issue, nor a blank reason. Its destination must also exist: an issue
   missing from `issues.json`, a `front` that is not a `work/<id>`/`flow/<id>` card with a permitted running status (work: `running`, `pr-open`,
   `queued`; flow: `in-progress`, `ready`, `waiting`; anything else, a missing status included, is not running; when a work card
   and a flow front share the id, either one qualifies), a running lane or `main-session`, a `gate` that is neither open nor paused.
3. **Closed issue.** An action's issue is closed: the work is done and leaves the board, or the issue was closed too early.
4. **Repeated.** An action with an issue is in three assessments of its tab (the current one and the history) and the issue
   has not changed since the oldest of the three: raise it to the maintainer or change its priority. An unreadable or
   undated earlier assessment makes the tab `STALE`, because the check could not be completed.
5. **Decisions.** An open gate whose issue lacks the label `needs-decision`, or an open issue with the label that has a running
   card or front in `work/` or `flow/` and no gate that is open or paused. Only the decisions of active work are brought to
   the board: every other open `needs-decision` issue is counted in one informational line (`decisions OK 234 open issues
   ...`), never a reason to be `STALE`.
6. **Drift.** `reconcile-board.ps1 -DryRun` reports any `DRIFT` line, skips a document (a card, front or audit with text where a number belongs), or
   cannot run (no versions sidecar, script failure): never reported as `OK`.

That the issue is really about the recommendation cannot be read by a script: it stays the session's judgement when it writes
the destination. The assessments themselves are written by the local model from the fresh data and corrected by the session.

### Where it runs

The `session-cycle` skill runs it at the start of a session, after every change of the board that is reported as complete,
and at the close. `tools/ai/session/session-start-check.ps1` runs it as the `board-check` row when given `-BoardCurrentDir`
(`WARN` with the first three `STALE` lines, never a blocker; `UNKNOWN` without an export).

### Check self-test

```powershell
pwsh -NoProfile -File tools/ai/board/check-board.ps1 -SelfTest
```

Writes the example export (`Write-OkExport`: invented sample data, no real board content) to a temp folder at run time,
applies one defect per case and expects that tab to turn `STALE`; the reconciler is replaced by a stub written to the same
folder, which is removed at the end. It also runs the script end to end for the exit codes 0, 1 and 2.

### Event reminder hook

`.claude/hooks/board-event-reminder.ps1` is a `PostToolUse` hook (matcher `Bash|PowerShell|Agent|Task`
in `.claude/settings.json`). It fires after `gh pr create`, `gh pr merge`, `audit-done.ps1`,
`audit-commit-stage.ps1` and after an `issue-worker` or `docs-writer` spawn, and adds the context
`Board: update work/flow/audits for <event> now`. It never
blocks. Its tests are in `.claude/hooks/tests/Test-Hooks.ps1`.

### Self-test

```powershell
pwsh -NoProfile -File tools/ai/board/reconcile-board-selftest.ps1
```

Runs the reconciler against fixtures with stubbed `gh` and `git`; exits 1 on any failure. It includes the regression for a
card or front whose `pr` field holds text (for example `#3802 (merged), #3848 (merged)`): the reconciler warns on stderr
that the document is skipped and goes on with the others, instead of ending with an `InvalidArgument` error.
