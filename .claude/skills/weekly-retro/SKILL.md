---
name: weekly-retro
description: Runs the weekly retrospective of the last closed ISO week - the read-only collector counts hook denials, review findings, multi-row agent ids, fix chains, red main intervals and flaky CI jobs, and every pattern seen at least twice gets exactly one outcome (automate, rule or discard with a reason) recorded in the retro record. Carries the red main and flaky test runbooks. Use once a week (Monday, after the week closes) and whenever main is red or a test flakes.
---

# Weekly retrospective

The same defects repeat for weeks because nothing forces a decision about a repeated pattern. This skill is the
20-minute weekly procedure that does: a read-only collector lists the patterns of one closed ISO week, and each pattern
seen at least twice leaves the retrospective with exactly one outcome.

Closed ISO weeks only (the collector refuses a running week): that is a design choice of this tooling, not a repository
rule. The collector is `tools/ai/retro/collect-weekly.ps1`; its sources, limits and self-test are in
`tools/ai/retro/README.md`.

## Procedure

1. Run the collector for the last closed week (Monday to Sunday UTC):

   ```powershell
   pwsh -NoProfile -File tools/ai/retro/collect-weekly.ps1 -Week 2026-W50
   ```

   It prints the counts and the patterns, and writes `artifacts/reports/retro/<week>.json` (git-ignored). It changes no
   repository file and makes no network write.
2. Read the limits the output states before trusting a number: hook denials come from the Claude Code transcripts because no
   hook logs them (the unparsed count is shown, never guessed; #5180 proposes that hooks log denials so the transcripts are no longer needed); the agent-usage ledger has no id column, so the
   "multi-row ids" are resumed or respawned agents found through the ids in the notes, not proven respawns; flaky detection
   is per CI job (attempts of one run), not per test, because per-test flakiness needs downloaded logs.
3. For every entry of `patterns` (each one seen at least twice, `outcome: pending`) choose exactly one outcome below and write
   it in a retro record shaped by `docs/engineering/retro-record-template.md`.
4. A pattern with a single sighting is not forced; list it in the record's watch list only when it looks like the start of a
   pattern.
5. Hand the record's `automate` rows to the `open-issue` skill and keep the `rule` and `discard` rows in the record. The week
   is done when no pattern is `pending`.

Privacy: the output keeps only hook names and normalised denial messages (local absolute paths are replaced, ledger task text is
not copied), but review a pattern key before it goes into a public issue or a committed file: it is derived from local
transcripts and must carry no name, handle, e-mail address or private project name. Run `git fetch origin` before the collector
so `-Ref` is current; the output records the sha and date of the ref it read.

## The three outcomes

Every pattern gets one, never two and never none.

| Outcome | When | What it must link |
| --- | --- | --- |
| `automate` | A script, hook, check or workflow change would stop the pattern, or make it visible earlier. | The issue opened with the `open-issue` skill (a `[DEBT]`, `[INFRA]` or `[TEST]`, per its template). The issue is the deliverable, not the fix. |
| `rule` | A written rule would stop it: people and agents already can follow it. | The `AGENTS.md` section or the `docs/knowledge/issues/<n>.md` record where the rule was written. Until #2893 lands, a rule does not go to `.claude/agents/lessons/*.md`; after it lands, append in the lesson-file format that issue defines. |
| `discard` | It is noise, already fixed, or not worth a change. | One sentence saying why. A bare "not important" is not a reason. |

Rules of thumb: a repeated hook false positive is `automate` (fix the hook, #1345); a repeated finding that a rule already
covers but nobody read is `rule` only when the rule is missing, otherwise `automate` a check; a red interval caused by an
outside outage is `discard` with the outage named.

## Runbooks

- Red `main`: [runbook-red-main.md](runbook-red-main.md)
- Flaky test: [runbook-flaky-test.md](runbook-flaky-test.md)

## Done when

- `artifacts/reports/retro/<week>.json` exists for the week and the retro record has an outcome for every pattern.
- Every `automate` row links an opened issue; every `rule` row links the text written; every `discard` row has its reason.
