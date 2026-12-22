# Implementation Plan: `dependency-audit` skill, daily advisory and outdated-package audit (the Dependabot fallback)

> **Issue**: [#1451](https://github.com/dlrivada/Encina/issues/1451) - [FEATURE] dependency-audit skill: scheduled vulnerable/outdated package audit as the Dependabot fallback
> **Status**: Revised plan (first written against `origin/main` 3bccacc1c on 2026-11-25; revised against `dd2d15820` on 2026-12-22 for the scope added in the issue comment of that day). The three Dilemmas were decided by the maintainer on 2026-12-22 (see "Maintainer Decisions").
> **Epic**: [#1453](https://github.com/dlrivada/Encina/issues/1453) (Fallback system for external review bots)
> **Scope note**: repository tooling and one new workflow. No `src/` code, no EventIds.
> **Design input**: the 2026-12-22 design document (`artifacts/design/1451.md`, local, not committed). Feed figures below were measured on 2026-12-22 against the live services.

---

## Summary

**What it implements.** A C# 14 file-based app `tools/ai/dependency-audit.cs` that, once a day, builds an inventory of every resolved package and version, asks several advisory sources about it, enriches the findings with CISA KEV and FIRST EPSS, and writes a JSON and a Markdown report. A scheduled workflow runs it and publishes the report. A skill `.claude/skills/dependency-audit/SKILL.md` turns each new finding into an issue file through `open-issue`, one issue per advisory, without duplicates (under the recommended option of Dilemma 1; under option B the workflow opens them).

**Why the scope grew (comment of 2026-12-22).** YamlDotNet CVE-2026-142212 (GHSA-r5w3-c3gf-w53h) was public on CVE.org and EUVD on 2 December, fixed in 18.1.2 on 20 December, and reviewed by GitHub on 21 December. Only then did NuGetAudit report it and break every restore. An audit that reads only `dotnet list package --vulnerable` would have been blind for those 19 days. All live feed figures in this plan (counts, timings, replay results) were measured on 2026-12-22 by the design input and were not re-measured while revising the plan. Replay of five past advisories (design document, section 2): the extra sources closed the gap in one case of five and would not have caught two 5-hour windows. The reviewed-advisory path carries most of the value and ships first.

**Sources and roles.**

| Source | Role | Match kind |
| --- | --- | --- |
| `dotnet list package --vulnerable --include-transitive --format json` | Authority on GitHub-reviewed advisories: the ones that break the build | Confirmed |
| OSV `querybatch` | Cross-check and alias source (832 package versions in 2 seconds). Same reviewed-GHSA basis: its CVE record has git ranges only, so it does not close the gap alone | Confirmed (OSV range) |
| CVE.org daily delta (`CVEProject/cvelistV5`, `*_delta_CVEs_at_end_of_day.zip`) | Early discovery: the YamlDotNet record carried `packageURL: pkg:nuget/YamlDotNet` since 2 December. Only 323 of 5425 records of 21 December had a `packageURL`, so the product name is matched too | purl is confirmed; name only is a candidate |
| EUVD search API | Backfill by exact product name; finds 4 of the 5 replayed advisories. Fuzzy (a search for `Quartz` returns 64 results, none the package) and rate limited | Candidate |
| CISA KEV and FIRST EPSS | Enrichment only: can raise a priority, never lowers one and never removes a finding | n/a |
| .NET release metadata (`releases.json` of the channel in `global.json`) | SDK and runtime advisories, one finding per security release | Confirmed |

**What exists today.** `.github/dependabot.yml` (NuGet in `/src`, `/tests`, `/tools`, plus GitHub Actions, weekly on Monday, grouped, cooldown; healthy through 2026-12-21). `Directory.Build.props:28` adds `NU*` to `WarningsAsErrors`, so a GitHub-reviewed advisory of any severity breaks every restore (#2338, #2993, #3491, #5401). `.github/release-checklist.json:235-242` blocks `rc` and `final` on an open alert at medium or higher. `global.json` pins SDK `11.0.100` with `rollForward: latestFeature` (a floor, not an exact version); workflows install `11.0.x`. `link-check.yml` is an existing workflow that opens and updates its own issue (`.github/scripts/link-health-report.ps1`); its #1758 still has no milestone, no priority and no `needs-triage` 11 weeks later. Dependabot alerts are blind (#5416), and the bot registry that would detect a silent Dependabot is not built (#1448). Nothing scans the base branch on a schedule.

**Boundary.** The audit detects and records; it never opens a dependency pull request and never edits `Directory.Packages.props` or `global.json`. Fixing a package stays a normal issue.

**Estimated scope.** Four pull requests, one sub-issue each (section "Implementation Phases"). The earlier estimate of 8 files and 650 lines no longer holds: the added scope is about 2600 lines (750 + 500 + 850 + 500) over 25 file touches (7 + 6 + 5 + 7), above the 15 files and 1500 lines of AGENTS.md section 11.

**Affected packages.** None of the Encina packages (`tools/ai/`, `.claude/skills/`, `.github/workflows/`, `docs/engineering/`).

**Provider category.** None.

**Maintainer decision already recorded on the issue.** Comment of 2026-10-17: a scheduled `dependency-audit` file-based app (no `.csproj`, AGENTS.md section 2), run by a scheduled workflow, routing findings through `open-issue`; Dependabot-only, a third-party SaaS and a `ci.yml`-only audit are rejected. Comment of 2026-12-22 adds the scope above.

**Invariants (they bind every phase).**

1. A failed or stale source is never "clean": the report says `INCOMPLETE: <source>` and the run exits 2, still listing what it found.
2. Enrichment (KEV, EPSS) can raise a priority, never lower it and never remove a finding.
3. Feed text is data. Only allow-listed identifiers, versions and URLs reach an issue or the job summary.
4. A name-only or range-only match is a **candidate** that somebody must read; a purl, OSV range or SDK match is **confirmed**. Candidates are never dropped silently.
5. The same advisory under a CVE, GHSA or EUVD id is one finding.
6. A finding already tracked by an open issue does not turn the run red again; otherwise an advisory with no fix (YamlDotNet had none for 18 days) makes the run red daily and the signal dies.

---

## Design Choices

<details>
<summary><strong>1. Implementation form: C# file-based app, not a project</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `tools/ai/dependency-audit.cs` (file-based app)** | Complies with the scripting rule; same form as `local-ai-ask.cs` | None |
| **B) `tools/ai/DependencyAudit.csproj`** | Familiar | The issue sketch says so, but AGENTS.md forbids a `.csproj` for tools |

### Chosen Option: **A - File-based app**

### Rationale

- AGENTS.md section 2 scripts only in PowerShell or file-based apps, and forbids a `.csproj` for tools; the form is the same as `local-ai-ask.cs`.
- The maintainer comment of 2026-10-17 on #1451 names the same form ("no `.csproj`, AGENTS.md section 2").

**Class:** Settled
**Settled by:** AGENTS.md section 2; maintainer comment on issue #1451 (2026-10-17)

</details>

<details>
<summary><strong>2. Read the SDK's JSON, not its text table; restore once with the audit warnings relaxed</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `dotnet list package ... --format json` after one `dotnet restore -p:WarningsNotAsErrors=...`, listing with `--no-restore`** | Stable structure; the restore, not the list, carries the property | A restore of the whole solution is slow on a cold runner |
| **B) Parse the text output** | Works on any SDK | Column layout and localisation make it fragile |
| **C) Pass `-p:` to `dotnet list package`** | One command | `dotnet list package` does not accept `-p:`: it prints its help text and exits non-zero ("Unrecognized command or argument"; checked on SDK 11.0.101 and 10.0.116), so the option cannot work and an unchecked exit code would hide the failure |

### Chosen Option: **A**

### Rationale

- The first plan said the app's own `dotnet list package` calls pass the property; that is a plan error (the list command prints help and exits non-zero) and is removed. The property goes to `dotnet restore` only (tested: exit 0 and NU1903 becomes a warning), and the list runs with `--no-restore`.
- Any entry of level `error` in the JSON `problems` array (an unrestored project) is exit 2. Set `DOTNET_CLI_UI_LANGUAGE=en`, because messages are localised.
- The `NU*` line of `Directory.Build.props` is line 28 (the first plan said 25).

**Class:** Settled
**Settled by:** `Directory.Build.props:28` (`NU*` in `WarningsAsErrors`); behaviour of `dotnet list package` with `-p:` (help text, non-zero exit; reviewer check on two SDKs); invariant 1 (an error entry is never "clean")

</details>

<details>
<summary><strong>3. Issue type, prefix and priority of a finding (KEV, EPSS and severity)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `[DEBT]` with `technical_debt.md`, labels `technical-debt`, `dependencies`, priority by the rule below** | An existing template and prefix | The mapping is a default the maintainer can change in the skill |
| **B) A `[DEPENDENCY]` prefix as the issue says** | Matches the text | AGENTS.md section 11 has a closed prefix table; `check-issue-template` rejects it |
| **C) The first plan's mapping (Moderate to `p1`, Low to `p2-post-1.0`)** | Simple | Contradicts the precedents (moderate advisories were `p0-mandatory`: #2338, #2993) and the release gate (medium and above blocks) |

### Chosen Option: **A, with this rule (first match wins)**

| Condition | Label |
| --- | --- |
| Restore is broken on `main` (reviewed advisory, NU190x) | `p0-mandatory` + `urgent` (a reading of SPEC-004 REQ-010; precedents are mixed: #2993 and #3491 carry `urgent`, #2338 and #5401 only `p0-mandatory`). |
| CVE is in KEV | `p0-mandatory` + `urgent` (Dilemma 3 = C) |
| Severity Critical, High or Medium, or not scored yet | `p0-mandatory`; also `urgent` when the finding is a confirmed Critical or High advisory in a NuGet package we use that has a fixed version (Dilemma 3 = C). SDK and runtime findings do not get `urgent` through this clause and stay `p0-mandatory` (a KEV-listed one gets it through the KEV row). Unknown severity counts as High for the label only, not for `urgent`: an unscored finding is not "confirmed Critical or High". The unscored rule is a worker addition, open to veto |
| Severity Low and EPSS at or above 0.1 | `p0-mandatory` (EPSS raises only) |
| Severity Low otherwise | `p1-recommended` (its review will still break restore with NU1901) |

`p2-post-1.0` is never used: its label means "must not block the first stable release", and an open advisory can.

### Rationale

Details: take the highest severity any source gives; match KEV **by CVE only** (KEV added a ".NET Framework" entry on 9 December, which is not .NET); change an issue only when its label would change, not on daily EPSS drift; take EPSS from FIRST only (EUVD's `epss` field is a percentage, 0.99 for a CVE that FIRST scores 0.00988). Failure modes: KEV or EPSS down, or stale (KEV `dateReleased` older than 14 days, EPSS `score_date` older than 7), keeps the finding, shows "not read", takes the priority from severity and exits 2 when the missing data could have raised it; no CVE id (59 of 1219 NuGet advisories; MySqlConnector) means KEV and EPSS do not apply and severity decides; with no finding the enrichment is not called.

Calibration (1219 NuGet advisories in OSV): 16 are in KEV; of 1158 with an EPSS score, 200 reach 0.1, but of the 450 published in the last 12 months only one does. EPSS is nearly always low for a fresh advisory, which is when this tool acts: YamlDotNet scored 0.00988 while being High and breaking `main`.

**Class:** Settled (the `urgent` part of the rule is Dilemma 3, decided C on 2026-12-22)
**Settled by:** AGENTS.md section 11 (template and prefix table); `.github/workflows/issue-hygiene.yml` (the three priority labels); `.github/release-checklist.json:235-242` (the gate blocks at medium or higher); `Directory.Build.props:28`; precedents #2338, #2993, #3491, #5401; SPEC-004 REQ-010. Resolved by rule, open to veto: EPSS lowering a priority fails on the very incident that motivated the scope, and `p1`/`p2` for medium contradicts the gate and the precedents. The 0.1 cut and the 14 and 7 day staleness limits are reversible constants.

</details>

<details>
<summary><strong>4. Deduplication key, aliases and untrusted fields</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A marker `<!-- dependency-audit: CVE-... GHSA-... EUVD-... -->` listing every known id of the advisory; any shared id means the same issue; package and version go in the body; ids and URLs pass anchored allow-lists; URLs are built from the id with a fixed prefix, never copied from a feed** | One issue per advisory however many aliases and packages; a hostile feed value cannot inject Markdown or links | The marker grows when an alias appears (the skill updates it) |
| **B) The first plan's marker `<packageId>@<version> <advisoryId>`** | Simple | An advisory that hits two packages, or is first seen as CVE and later as GHSA, becomes duplicate issues; accepts only `github.com/advisories/GHSA-*` URLs, so the new sources are dropped |
| **C) Match on the title only** | No marker | Titles are edited; the match is fuzzy |

### Chosen Option: **A**

### Rationale

- Allowed identifiers: `GHSA-xxxx-xxxx-xxxx`, `CVE-yyyy-n`, `EUVD-yyyy-n` and OSV `MAL-` ids, by anchored patterns; package ids `^[A-Za-z0-9._-]+$`; versions `^[0-9]+(\.[0-9]+){0,3}(-[0-9A-Za-z.-]+)?(\+[0-9A-Za-z.-]+)?$` (NuGet versions with an optional prerelease and build suffix). Feed text echoed to the job log is neutralised first (workflow-command prefixes such as `::` and newlines removed, so a feed value cannot inject a `::command::`), in addition to the Markdown escaping of the summary and report.
- Update path (the first plan only opened): a comment when a fix appears, KEV lists the CVE or the severity rises. A closed issue whose package is still vulnerable is reopened, unless the advisory is listed in a reviewed `dismissed.json` (id, reason, expiry), which can also feed VEX (#1253).
- An EUVD range never clears a package: EUVD listed Aspire.Hosting as `13.6.4 <13.6.5` and WebUtilities as `2.3.12 <2.3.14` while the repository used 13.5.4 and 2.3.0, both vulnerable per GitHub. A range-only match stays a candidate.

**Class:** Settled
**Settled by:** issue #1451 comment of 2026-12-22, item 4 ("one issue per advisory"); issue #1451 (Cross-Cutting row 9, idempotency: no duplicate issue); invariants 3 to 5; the comment's conflicts table (marker keyed on the advisory with aliases). The "untrusted input never decides on its own" sentence the first plan attributed to AGENTS.md section 3 does not exist in that file and is not cited. Dismissals: AGENTS.md section 3 ("the only opt-out is explicit and logged"). Resolved by rule, open to veto.

</details>

<details>
<summary><strong>5. .NET SDK and runtime advisories: one issue per .NET security release</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One finding per security release, keyed `dotnet-<version>`, listing its CVEs** | A release carried 24 CVEs on 8 December (11.0.1, `security: true`, SDK 11.0.101); all share one edit of `global.json` | The CVE list lives in the body |
| **B) One issue per CVE** | Per-CVE tracking | 24 issues for one edit; contradicts "one issue is one pull request" |

### Chosen Option: **A**

### Rationale

- Read `releases.json` of the channel in `global.json`; a release with `security: true` above the pinned floor is one finding meaning "raise the floor" (CI already runs the newest 11.0 SDK). The first run will report 11.0.1.
- SDK and runtime findings are excluded from the `urgent` clause "confirmed Critical or High with a fixed NuGet version" (Dilemma 3, decided C), or it would fire at almost every monthly .NET release; they stay `p0-mandatory`. A KEV-listed SDK or runtime CVE is still `urgent` (reading of the maintainer's answer, open to veto).

**Class:** Settled
**Settled by:** AGENTS.md section 11 (a worker's issue is one pull request: 24 CVEs share one edit of `global.json`). Resolved by rule, open to veto.

</details>

<details>
<summary><strong>6. Install the SDK from `global.json`</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `global-json-file: global.json` in `actions/setup-dotnet`** | With `rollForward: latestFeature` setup-dotnet v6 installs the newest 11.0 SDK, the same as the `11.0.x` of today's workflows, with no second place to edit | None |
| **B) The first plan's `10.0.x`** | Matches AGENTS.md section 1 | The repository pins `11.0.100`; a 10.x SDK cannot build it |

### Chosen Option: **A**

### Rationale

- AGENTS.md section 1 still says .NET 10 (#4918, #4325 track the drift); the pin in `global.json` is what the build uses.

**Class:** Settled
**Settled by:** issue #1451 comment of 2026-12-22 (conflicts table: "Install from `global.json`"); `global.json` (SDK `11.0.100`, `latestFeature`). Resolved by rule, open to veto.

</details>

<details>
<summary><strong>7. Source failure behaviour, unknown severity and the red-run rule</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A failed, empty, malformed or stale source exits 2 and is named; unknown severity counts as High for the label, not for `urgent`; a finding already tracked by an open issue does not turn the run red again** | Fails closed; the daily signal does not die | Needs the tracked-issue check |
| **B) Skip a failed source with a warning** | Run stays green | A missed advisory is reported as clean |

### Chosen Option: **A**

### Rationale

- The audit is a security gate, and AGENTS.md section 3 says such gates fail closed: a failed, empty, malformed or stale source exits 2 and is named, never reported as clean (invariant 1).
- A finding already tracked by an open issue does not turn the run red again, so an advisory with no fix does not make the run red daily and the signal does not die (invariant 6).

**Class:** Settled
**Settled by:** AGENTS.md section 3 (compliance and security gates fail closed); issue #1451 comment of 2026-12-22 (a tool failure is never reported as clean). Resolved by rule, open to veto.

</details>

<details>
<summary><strong>8. Retry and timeouts per source (Resilience)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Retry with backoff and a timeout per source; query EUVD serially by date window** | EUVD refused requests ("Too many concurrent search requests") during a small serial replay | A little code |
| **B) Defer: the next run is the retry (the first plan)** | No code | A daily run that loses a source loses a day of the 19-day window |

### Chosen Option: **A**

### Rationale

- EUVD refused requests ("Too many concurrent search requests") during a small serial replay, so a source needs retry with backoff and a timeout.
- Deferring to the next run (option B) loses a day of the 19-day window each time a source fails.

**Class:** Settled
**Settled by:** AGENTS.md section 6 (cross-cutting function 6: an external integration needs resilience); measured EUVD rate limiting (design document, section 2). Resolved by rule, open to veto.

</details>

---

## Implementation Phases

Issue #1451 stays the parent and owns this plan; each phase is one sub-issue and one pull request (AGENTS.md section 11), and the sub-issues carry the exact file lists. The orchestrator applies workflow edits. Line counts are estimates.

Order: 1 and 2 give a working daily audit; 3 closes the YamlDotNet gap; 4 adds KEV, EPSS, the priority rule and the REQ-010 phrase. Sub-issues: PR 1 = #5436, PR 2 = #5437, PR 3 = #5438, PR 4 = #5439. If PR 3 should go before PR 2, move its docs-page edit out (it then has 4 files and no PR 2 dependency). Related, not part of this: #5416 restores Dependabot alerts; until it is fixed the release gate item `dependabot-no-alerts` reads an empty list and passes without having checked anything.

### Phase 1: the audit app with the SDK source, report, exit codes and daily workflow (PR 1)

**Pull request 1 (#5436).** Content: SDK audit, inventory, report, exit codes, final alias marker, daily workflow. Files: `tools/ai/dependency-audit.cs`; four fixtures; `.github/workflows/dependency-audit.yml`; `.github/workflows/ci.yml` (7). Lines: ~750. Blocked by: None.

<details>
<summary><strong>Tasks</strong></summary>

1. **`tools/ai/dependency-audit.cs`** (new): usage `dotnet run --file tools/ai/dependency-audit.cs -- [--solution Encina.slnx] [--out artifacts/dependency-audit] [--fail-on high] [--outdated] [--no-restore] [--self-test]`. Inventory from `project.assets.json` after restore; `dotnet list package --vulnerable --include-transitive --format json --no-restore` (Design Choice 2); normalise per package id and resolved version (projects, direct or transitive, severity, advisory ids); write `dependency-audit.json` and `dependency-audit.md`. The final alias marker (Design Choice 4) ships in this PR, so later PRs never change its shape. Exit codes: 0 (nothing at or above `--fail-on`), 1 (a finding at or above it), 2 (tool failure).
2. A tool failure is not a clean result: a non-zero exit from `dotnet restore` or `dotnet list package`, an empty output for a solution that has projects, a `problems` entry of level `error`, or unreadable JSON exits 2.
3. Fixtures under **`tools/ai/dependency-audit/fixtures/`** (new): `vulnerable.json`, `problems.json`, `outdated.json`, `hostile.json`.
4. **`.github/workflows/dependency-audit.yml`** (new, applied by the orchestrator: `.github/workflows/*` is a shared hot spot) and the **`ci.yml`** self-test step: `schedule` cron `23 4 * * *` (daily; vulnerable) and `23 5 * * 1` (adds outdated; `dependabot.yml` sets no `time`, so Dependabot's Monday run time is its default and the plan does not assume it finished before 05:23), plus `workflow_dispatch`; one job with `permissions: contents: read` declared on the job (AGENTS.md section 10), `timeout-minutes: 30`; `concurrency` group; setup-dotnet with `global-json-file: global.json`; `dotnet restore Encina.slnx "-p:WarningsNotAsErrors=NU1901%3BNU1902%3BNU1903%3BNU1904"` then the app with `--no-restore`; the cron that fired reaches the app through `env: SCHEDULE: ${{ github.event.schedule }}`, never interpolated into the `run` text; feed text is allow-listed, Markdown-escaped before the report or the job summary, and neutralised before it reaches the job log (no `::command::` injection); upload the report artifact (retention 30 days); write the Markdown to the job summary. The job fails on exit 1 or 2.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
You are implementing Phase 1 of #1451 (sub-issue PR 1).

CONTEXT:
- C# 14 file-based app, no .csproj (AGENTS.md section 2). Model the layout on tools/ai/local-ai-ask.cs and the --self-test pattern of .github/scripts/check-pr-size.cs.

TASK:
Create tools/ai/dependency-audit.cs and its fixtures as described in the plan Phase 1; output the exact YAML for the workflow and the ci.yml step (the orchestrator applies .github/workflows edits).

KEY RULES:
- Exit 2 on any tool failure; never a clean report from a failed command.
- Never pass -p: to dotnet list package (it prints help and exits non-zero); pass it to dotnet restore only.
- Identifiers and URLs pass the allow-lists of Design Choice 4; URLs are built from ids.
- No secrets, no write permission, no pull_request trigger; event values reach scripts through env only.

REFERENCE FILES:
- tools/ai/local-ai-ask.cs, .github/scripts/check-pr-size.cs, .github/workflows/sbom.yml, Directory.Build.props
```

</details>

### Phase 2: skill, documentation page, dismissals, "already tracked" check, session-start look at the last run (PR 2)

**Pull request 2 (#5437).** Content: Skill, page, dismissals, "already tracked" check, session-start look at the last run. Files: `SKILL.md`; docs page; `dismissed.json`; `dependency-audit.cs`; `dependency-audit.yml`; `tools/ai/session/session-start-check.ps1` (6). Lines: ~500. Blocked by: PR 1 (no Dilemma: all decided).

<details>
<summary><strong>Tasks</strong></summary>

1. **`.claude/skills/dependency-audit/SKILL.md`** (new): when to run (a red scheduled run, weekly, before a release); fetch the report with `gh run download` or run the app locally; for each finding with no open issue carrying one of its ids in the marker, draft an issue file per `open-issue` (`[DEBT]`, labels per Design Choice 3, marker, projects that reference it, fix version); update path of Design Choice 4. The skill never opens an issue itself (Dilemma 1, decided A): the orchestrator opens it through `open-issue`. Weekly outdated packages are a table in the report only (Dilemma 2, decided A).
2. **`docs/engineering/dependency-audit.md`** (new, by `docs-writer`): schedule, exit codes, report fields, how it differs from Dependabot.
3. **`tools/ai/dependency-audit/dismissed.json`** (new): reviewed dismissals (id, reason, expiry).
4. The "already tracked" check (invariant 6) in the app and the workflow. It reads open issues, so the job declares `issues: read` explicitly next to `contents: read` (job level, AGENTS.md section 10).
5. **`tools/ai/session/session-start-check.ps1`** (existing, changed; added to the scope by Dilemma 1 = A, tracked in #5437, the PR 2 sub-issue): at the start of every session it looks at the last run of the `dependency-audit` workflow (`gh run list --workflow dependency-audit.yml`) and reports a red or missing run, so a failure is seen even if the e-mail never arrives. Before editing it, read the file: its existing checks and output format decide the shape.
6. No changelog fragment: developer tooling, not user-visible.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
You are implementing Phase 2 of #1451 (sub-issue PR 2, #5437). Phase 1 is merged.

CONTEXT:
- The audit app and the workflow exist; the report JSON is the skill's input. The maintainer decided the Dilemmas on 2026-12-22: the session opens the issues, and outdated packages are a weekly table in the report only.

TASK:
Write the SKILL.md, the documentation page, dismissed.json, the "already tracked" check in the app and the workflow, and the session-start look at the last run in session-start-check.ps1, as described in the plan Phase 2. The orchestrator applies the .github/workflows edit.

KEY RULES:
- The skill drafts issue files and never opens an issue itself; the orchestrator opens them through open-issue.
- A finding already tracked by an open issue does not turn the run red again (invariant 6); the job declares issues: read next to contents: read at job level.
- A dismissal is explicit and has a reason and an expiry (AGENTS.md section 3).
- The documentation page follows .claude/skills/encina-docs/SKILL.md and is written by docs-writer.

REFERENCE FILES:
- .claude/skills/open-issue/SKILL.md, .claude/skills/site-health/SKILL.md, tools/ai/session/session-start-check.ps1, .github/workflows/issue-hygiene.yml
```

</details>

### Phase 3: OSV, CVE.org and EUVD, alias merge, confirmed and candidate, retry (PR 3)

**Pull request 3 (#5438).** Content: OSV, CVE.org and EUVD, alias merge, confirmed or candidate, retry. Files: `dependency-audit.cs`; three fixtures; docs page (5). Lines: ~850. Blocked by: PR 1 and PR 2 (the page it edits is created by PR 2).

<details>
<summary><strong>Tasks</strong></summary>

1. Query OSV `querybatch` for the inventory; read the last 7 daily CVE.org deltas (a missed run loses nothing); query EUVD serially by date window with retry, exact-name match only.
2. Merge aliases into one finding (invariant 5); mark each as confirmed or candidate (invariant 4); an EUVD range never clears a package.
3. Fixtures `osv.json`, `cve-record.json`, `euvd.json`; self-tests per "Risks and tests".

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
You are implementing Phase 3 of #1451 (sub-issue PR 3, #5438). Phases 1 and 2 are merged.

CONTEXT:
- The app already reads the SDK source and writes the final alias marker. This phase adds the three early-discovery sources that would have closed the 19-day YamlDotNet window.

TASK:
Add OSV querybatch, the last 7 daily CVE.org deltas and EUVD (serial, by date window, with retry) to tools/ai/dependency-audit.cs, with the fixtures osv.json, cve-record.json and euvd.json and the docs page update, as described in the plan Phase 3.

KEY RULES:
- A purl or OSV range match is confirmed; a name-only or range-only match is a candidate and is never dropped silently (invariant 4).
- An EUVD range never clears a package; EUVD is matched by exact product name only.
- The same advisory under a CVE, GHSA or EUVD id is one finding (invariant 5).
- A failed, empty, malformed or stale source exits 2 and is named INCOMPLETE; retry with backoff and a timeout per source.
- Until PR 4 merges, findings from these sources are labelled by severity only.

REFERENCE FILES:
- tools/ai/dependency-audit.cs, tools/ai/dependency-audit/fixtures/, docs/engineering/dependency-audit.md
```

</details>

### Phase 4: .NET releases, KEV, EPSS, priority rule (PR 4; Dilemma 3 decided)

**Pull request 4 (#5439).** Content: .NET releases, KEV, EPSS, priority rule with the decided `urgent` rule, the REQ-010 phrase. Files: `dependency-audit.cs`; three fixtures; `SKILL.md`; docs page; `docs/specifications/SPEC-004-bounded-wip-stage-pipeline.md` (7). Lines: ~500. Blocked by: PR 2 and PR 3 (no Dilemma: all decided).

<details>
<summary><strong>Tasks</strong></summary>

1. Read `releases.json` (Design Choice 5); read KEV and EPSS with the staleness limits of Design Choice 3; apply the priority rule.
2. Fixtures `dotnet-releases.json`, `kev.json`, `epss.json`; update `SKILL.md` and the docs page.
3. The `urgent` rule of Dilemma 3 (C) is implemented in the tool and the skill, and the REQ-010 phrase (proposed wording under Dilemma 3) is edited into `docs/specifications/SPEC-004-bounded-wip-stage-pipeline.md`, following that file's own change-log convention (PR 4, sub-issue #5439).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
You are implementing Phase 4 of #1451 (sub-issue PR 4, #5439). Phases 1 to 3 are merged.

CONTEXT:
- The maintainer decided Dilemma 3 = C on 2026-12-22: urgent for a broken build, a CVE listed in KEV, or a confirmed Critical or High advisory in a NuGet package with a fixed version. An SDK or runtime finding stays p0-mandatory unless its CVE is in KEV (a reading of the answer, open to veto). Unknown severity counts as High for the label, not for urgent.

TASK:
Add the .NET releases source, KEV and EPSS enrichment and the priority rule to tools/ai/dependency-audit.cs, with the fixtures dotnet-releases.json, kev.json and epss.json, the SKILL.md and docs page updates, and the REQ-010 phrase in SPEC-004, as described in the plan Phase 4.

KEY RULES:
- One finding per .NET security release, keyed dotnet-<version>, listing its CVEs.
- KEV is matched by CVE only; EPSS comes from FIRST only; enrichment only raises a priority, never lowers it.
- KEV older than 14 days or EPSS older than 7 days is stale: the finding is kept, shown as not read, and the run exits 2 when the missing data could have raised the priority.
- Never p2-post-1.0; an issue changes only when its label would change.

REFERENCE FILES:
- tools/ai/dependency-audit.cs, docs/specifications/SPEC-004-bounded-wip-stage-pipeline.md (REQ-010), .github/release-checklist.json
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard | Requirement | Key Details |
|----------|-------------|-------------|
| AGENTS.md section 2 | File-based apps for tooling | No `.csproj` |
| AGENTS.md section 3 | Gates fail closed; opt-outs explicit and logged | Source failure, unknown severity, `dismissed.json` |
| AGENTS.md section 11 | Issue templates, prefixes, one issue one pull request | `[DEBT]` for a finding; the four-way split |
| AGENTS.md section 10 | `permissions:` per job | Read-only job |
| SPEC-004 REQ-010 | The `urgent` lane | Dilemma 3 (decided C); the phrase is edited by PR 4 (#5439) |
| ADR-054 D4 / ADR-062 | Telemetry tags and error categories | Not applicable: no telemetry, no `EncinaError` |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| Dependabot | `.github/dependabot.yml` | Unchanged; the audit is independent of it |
| Central versions | `Directory.Packages.props`, `Directory.Build.props` (`NU*` as errors, line 28) | The audit reads resolved versions |
| Release gate | `.github/release-checklist.json:235-242` | Medium and above blocks `rc` and `final` |
| Issue routing | `.claude/skills/open-issue/SKILL.md` | The skill's output format |
| Self-test pattern | `.github/scripts/check-pr-size.cs --self-test` | `--self-test` |
| Workflow that opens its own issue | `link-check.yml`, `.github/scripts/link-health-report.ps1` | Precedent for Dilemma 1 option B (and the incomplete issue #1758, see Dilemma 1) |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| none | none | File-based app: no `[LoggerMessage]`; no block claimed |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| New | 14 | `dependency-audit.cs`, ten fixtures, `SKILL.md`, docs page, `dismissed.json` |
| Workflows | 2 | `dependency-audit.yml` (new) and the `ci.yml` step, applied by the orchestrator |
| Existing, changed | 2 | `tools/ai/session/session-start-check.ps1` (PR 2); SPEC-004 REQ-010 phrase (PR 4, #5439) |
| Coverage flags | 0 | Manifests cover `src/`; the self-test carries the assertions of "Risks and tests" |

Four pull requests of 5 to 7 files each, under the limits.

### Risks and tests (self-test fixtures)

| Risk | Test |
| --- | --- |
| Missed advisory reported as clean | Each source failing, empty, malformed or stale gives exit 2 and is named |
| Regression of the motivating case | Fixture replay: YamlDotNet 18.1.0 with only the CVE.org record is found as confirmed, High, `p0-mandatory` (and `urgent` from PR 4: a confirmed High with a fixed version) |
| Wrong range clears a package | Aspire.Hosting 13.5.4 with the EUVD range stays a candidate |
| False name match | `Quartz` against `QUARTZ-GOLD` gives nothing |
| EPSS unit mix-up | 0.00988 does not reach 0.1 |
| Duplicate issues | The same advisory first as CVE, later as GHSA, is one finding |
| Hostile feed text | `hostile.json`: Markdown, a foreign URL and an injected id are rejected |
| `dotnet list` help text and non-zero exit mistaken for a result | `-p:` on the list command is never passed; a non-zero exit or empty output exits 2 |

### Not verified

Run time on a runner (locally `dotnet list` over the solution took more than 3 minutes on a partly unrestored checkout); the exit code of `dotnet list` when `problems` is present; the retention of old CVE.org delta releases; whether GitHub e-mails the maintainer for a failed scheduled run (Dilemma 1 = A relies on it; check on the first red run, and switch to option C if the e-mail does not arrive); whether NuGetAudit already covers OSV `MAL-` malware records.

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT:
- Encina issue #1451: daily dependency and advisory audit as the Dependabot fallback. Tooling only. Work is split into four sub-issues (PR 1 to PR 4); do only the one you are briefed for.

IMPLEMENTATION OVERVIEW:
PR 1 tools/ai/dependency-audit.cs (SDK source, report, exit codes, alias marker, fixtures) and the workflow; PR 2 skill, docs page, dismissals; PR 3 OSV, CVE.org, EUVD; PR 4 .NET releases, KEV, EPSS and the priority rule.

KEY PATTERNS:
- Detect and record; never fix or open a dependency PR.
- A tool failure or stale source is exit 2, never a clean report.
- Enrichment only raises a priority. Name-only matches are candidates.
- Decided (2026-12-22): the session opens the issues (the workflow stays read-only); outdated packages are a weekly table only; `urgent` for a broken build, KEV (SDK and runtime included), or a confirmed Critical or High NuGet advisory with a fixed version (an SDK or runtime finding without KEV stays `p0-mandatory`).

REFERENCE FILES:
- tools/ai/local-ai-ask.cs, .github/dependabot.yml, Directory.Packages.props, .claude/skills/open-issue/SKILL.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ Not applicable | Each run reads fresh data |
| 2 | OpenTelemetry | ❌ Not applicable | A tool, not a service |
| 3 | Structured Logging | ❌ Not applicable | Job log and summary, no EventIds |
| 4 | Health Checks | ❌ Not applicable | No running service; per-source status is in the report |
| 5 | Validation | ✅ Integrate | Identifier, package and version allow-lists (Design Choice 4) |
| 6 | Resilience | ✅ Integrate | Retry with backoff and a timeout per source (Design Choice 8); the first plan deferred it |
| 7 | Distributed Locks | ❌ Not applicable | A workflow `concurrency` group is enough |
| 8 | Transactions | ❌ Not applicable | Read-only |
| 9 | Idempotency | ✅ Integrate | Alias marker and the 7-day delta overlap |
| 10 | Multi-Tenancy | ❌ Not applicable | Single repository |
| 11 | Module Isolation | ❌ Not applicable | A tooling app has no modules |
| 12 | Audit Trail | ✅ Integrate | Issues, `dismissed.json`, 30-day report artifact |

---

## Next Steps

1. All three Dilemmas are decided (2026-12-22), so no `needs-decision` label is needed on #1451 or its sub-issues. The settled entries are listed in the decision register (`artifacts/decisions/1451.md`) for veto.
2. PR 1 can start now. PR 2 follows PR 1; PR 3 waits for PR 2 (it edits the page PR 2 creates); PR 4 (#5439) follows PR 2 and PR 3 and also edits the REQ-010 phrase into SPEC-004.
3. The orchestrator applies `dependency-audit.yml` and the `ci.yml` step.
4. On the first red run of the workflow, check that GitHub e-mails the maintainer's account; if it does not, switch to option C of Dilemma 1 (one permanent alarm issue edited by the workflow).

---

## Maintainer Decisions

The maintainer decided the three Dilemmas on 2026-12-22. No Dilemma is open, so #1451 and its sub-issues need no `needs-decision` label. The options are kept below as the record of what was weighed.

| # | Dilemma | DECIDED | Consequences |
| --- | --- | --- | --- |
| 1 | Who opens the issues | **A: the session opens them** (the orchestrator through `open-issue`) | The workflow stays read-only (`contents: read`, `issues: read`). At the start of every session the last run of the workflow is looked at with `tools/ai/session/session-start-check.ps1`; that check is added to the scope of PR 2 (#5437). If the failure e-mail does not arrive on the first red run, switch to option C: one permanent alarm issue, created once and complete by hand, edited by the workflow (that adds `issues: write` to one job) |
| 2 | Routing of outdated packages | **A: weekly table in the report, no issue** | Outdated-only packages never become issues; #1448 stays the Dependabot alarm. Vulnerable packages always become findings |
| 3 | Which findings get `urgent` | **C: `urgent` for a broken build, a CVE listed in KEV, or a confirmed Critical or High advisory in a NuGet package we use that has a fixed version** | The SDK and runtime exclusion applies only to the "confirmed Critical or High advisory in a NuGet package with a fix" clause (it would otherwise fire at almost every monthly .NET release): an SDK or runtime finding stays `p0-mandatory` unless its CVE is listed in KEV, which is `urgent`. This is a reading of the maintainer's answer, open to veto. The REQ-010 phrase (proposed wording below) is edited into SPEC-004 by PR 4 (sub-issue #5439) |

Consequences for the work: PR 2 is no longer blocked by Dilemmas 1 and 2, and PR 4 is not blocked by Dilemma 3. The PR order dependencies stay: PR 3 comes after PR 1 and PR 2 (it edits the page PR 2 creates), PR 4 after PR 2 and PR 3.

<details>
<summary><strong>Dilemma 1. Who opens the issues (earlier choice 3) - DECIDED: A</strong></summary>

*Story.* It is Saturday. At 04:23 the audit finds that a library we use has a hole. Nobody is at the computer until Monday.

### Options Considered

| Option | How | Cost | Fails when | Wins when |
|--------|-----|------|------------|-----------|
| **A) The orchestrator, through `open-issue` (DECIDED)** | Read-only run, red on a new untracked finding; the skill runs at session start, someone reads the finding and opens a complete issue | A wait until the next session; the weekend is lost | No session for days and the failure e-mail is missed | Sessions happen most days |
| **B) The workflow opens one issue per advisory** | A separate job with `issues: write` reads only the validated JSON | Needs an exception to #1926 ("complete or it does not exist"): project 1 is unreachable without the token dropped in #1987, and candidates get filed unread | It repeats #1758: an issue opened by `github-actions[bot]` stays without milestone and priority; EUVD name collisions become public issues | The maintainer wants a complete backlog with no session at all |
| **C) A, plus one permanent alarm issue edited by the workflow** | The alarm issue is created once, complete, by hand; the workflow only edits, reopens or closes it | One more issue and a job with `issues: write` | The alarm is ignored like any long-lived issue | The maintainer is away and watches the issue list, not e-mail |

### Decision: **A** (maintainer, 2026-12-22)

The recommendation was A and the maintainer chose it. It loses hours to days when no session runs. Choosing B loses completeness and the human reading of candidates (invariant 4); choosing C costs a write permission and one permanent issue. B breaks an existing rule unless the maintainer grants an exception; A and C both comply.

### Dependency on an unverified notification, and the fallback

GitHub sends the notification for a scheduled workflow run to the user who created the workflow, or who last changed its cron line ([notifications for workflow runs](https://docs.github.com/en/actions/concepts/workflows-and-actions/notifications-for-workflow-runs)). It is **not verified** that this notification is on for the maintainer's account, so option A depends on it: until it is checked on the first red run, "the run turns red and GitHub e-mails you" is an assumption, not a fact. Whoever last edits the cron line of `dependency-audit.yml`, or re-enables the workflow after any disable (by GitHub or by hand), becomes the recipient.

Decided mitigation: at the start of every session `tools/ai/session/session-start-check.ps1` looks at the last run of the workflow (scope of PR 2, #5437), so a red run is seen even without the e-mail. If the e-mail does not arrive on the first red run, switch to option C.

### What changed since the first plan

Earlier text said every workflow-opened issue starts as `needs-triage`. That is not reliable: #1758, opened by `github-actions[bot]` on 2026-10-05, has no `needs-triage`, no milestone and no priority, and the maintainer's account added it to the project 16 days later. Part of that is history: `issue-hygiene.yml` was added on 2026-10-06, after #1758. The lasting mechanism is that events created with `GITHUB_TOKEN` do not trigger other workflows, so an issue a workflow opens with the default token cannot start `issue-hygiene`. An incomplete workflow-opened issue can therefore stay invisible until someone looks. This strengthens A.

**Class:** Dilemma, DECIDED A (maintainer, 2026-12-22)

</details>

<details>
<summary><strong>Dilemma 2. Routing of outdated packages (earlier choice 4) - DECIDED: A</strong></summary>

*Story.* Dependabot opens pull requests for old packages every Monday, and it works. One day it stops, and nobody notices, because silence looks like "everything is up to date".

### Options Considered

| Option | Pros | Cons | Wins when |
|--------|------|------|-----------|
| **A) Weekly table in the report only, no issue (DECIDED)** | Dependabot already groups updates; no noise | Nobody is told if Dependabot dies | Dependabot works (today) |
| **B) One issue per outdated package** | Each is tracked | 169 central versions, mostly routine; AGENTS.md section 11 makes each issue its own pull request, against Dependabot's grouped ones | Never at this size |
| **C) One rolling summary issue updated weekly** | Visible; noticed sooner if Dependabot stops | A permanent issue that repeats what Dependabot already shows | Dependabot stops, before #1448 exists |

### Decision: **A**, with #1448 as the Dependabot alarm (maintainer, 2026-12-22)

The recommendation was A and the maintainer chose it. Staying with A means a silent Dependabot goes unnoticed until #1448 lands; choosing C now adds a permanent issue. B is out because of the section 11 one-issue-one-pull-request rule. The added scope does not touch this Dilemma and no rule picks between A and C. Vulnerable packages always become findings.

**Class:** Dilemma, DECIDED A (maintainer, 2026-12-22)

</details>

<details>
<summary><strong>Dilemma 3. Which findings get the `urgent` label - DECIDED: C</strong></summary>

*Story.* On 20 December YamlDotNet published its fix. `main` was still green. On the night of the 21st GitHub reviewed the advisory and every pull request broke. A one-line change on the 21st would have avoided it, but the `urgent` rule covers only a build that is already broken.

### Options Considered

| Option | Rule | Consequence |
|--------|------|-------------|
| **A) Only when the build is broken** | SPEC-004 REQ-010 as written (`SPEC-004-bounded-wip-stage-pipeline.md:108`: broken CI on `main`, an audit blocker, or a defect that blocks other fronts); everything else is `p0-mandatory` | YamlDotNet would have broken `main` again |
| **B) Also when CISA lists it (KEV)** | A, plus exploitation in the wild | Very rare: 16 of 1219 NuGet advisories ever |
| **C) B, plus confirmed Critical or High packages that already have a fix (DECIDED)** | B, plus a small change that prevents a broken `main`. SDK and runtime findings are excluded from this second clause only (KEV-listed ones stay `urgent` through B), or it would fire at almost every monthly .NET release | Needs the REQ-010 phrase proposed below |

### Decision: **C** (maintainer, 2026-12-22)

The recommendation was C and the maintainer chose it: `urgent` for a broken build, a CVE listed in KEV, or a confirmed Critical or High advisory in a NuGet package we use that has a fixed version. The SDK and runtime exclusion applies only to the last clause (confirmed Critical or High with a fixed NuGet version): an SDK or runtime finding stays `p0-mandatory` unless its CVE is in KEV, which is `urgent` (reading of the maintainer's answer, open to veto). B and C need one added phrase in SPEC-004 REQ-010 (the `urgent` lane); issue #5439 is the PR 4 sub-issue and PR 4 edits SPEC-004 with it. `urgent` adds +100 and `p0-mandatory` adds +50 to the priority total (REQ-010). Proposed wording for B (append to the first sentence of REQ-010): "or a dependency advisory listed in the CISA Known Exploited Vulnerabilities catalogue that affects a package or SDK the repository uses"; option C adds: "or a confirmed Critical or High advisory in a NuGet package (not the .NET SDK or runtime) for which a fixed version exists". The wording is for PR 4 (#5439) and may be reworded there.

A finding whose restore is already broken on `main` is `urgent` under every option (A included), but that is a reading of REQ-010 ("a broken CI check on `main`"), not an explicit rule, and the precedents are mixed: #2993 and #3491 carry `urgent`, while #2338 and #5401 carry only `p0-mandatory`.

The decided rule applies to the tool's labels from PR 4 on. Until PR 4 merges, only row 1 of the priority rule (restore broken on `main`) gets `urgent`; findings from the PR 3 sources are labelled by severity only (`p0-mandatory` or `p1-recommended`).

**Class:** Dilemma, DECIDED C (maintainer, 2026-12-22)

</details>
