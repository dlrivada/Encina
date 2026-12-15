---
title: "Weekly retro record template"
layout: default
nav_exclude: true
---

# Weekly retro record template

For the orchestrator who runs the [weekly-retro skill](../../.claude/skills/weekly-retro/SKILL.md): copy this shape into one record per closed ISO week, kept locally at `artifacts/reports/retro/<week>.md` (git-ignored, next to the collector's `<week>.json`). Only a `rule` outcome writes committed text, in the place the row links.

## Record shape

```markdown
# Retro <yyyy>-W<ww>

- Week: <yyyy>-W<ww>
- From (UTC): <Monday 00:00>
- To (UTC, exclusive): <next Monday 00:00>
- Collector JSON: artifacts/reports/retro/<week>.json

## Patterns

| Section | Key | Count | Outcome | Link or reason |
| --- | --- | --- | --- | --- |
| <section> | <key> | <count> | automate / rule / discard | <see the rules below> |

## Watch list

- <single sighting that looks like the start of a pattern>

## Limits

- Hook denials are read from the Claude Code transcripts, not from a hook log; the unparsed count is shown, never guessed.
- A multi-row id is an id found in ledger notes with two or more rows in the week; it is a resumed or respawned agent, not a proven respawn.
- Flaky detection is at CI job granularity (attempts of one run); per-test flakiness is out of scope.
```

## What each column holds

- Section, key, count: copied from an entry of `patterns` in the collector JSON (every pattern there was seen at least twice and starts as `pending`). Review each key before it goes into a public issue or a committed file: hook denial keys are normalised messages from local transcripts, with local absolute paths replaced by `<path>`.
- Outcome: exactly one of `automate`, `rule` or `discard`. Never two, never none; the week is done when no pattern is `pending`.

## Rules for each outcome

| Outcome | Use it when | Link or reason column |
| --- | --- | --- |
| `automate` | A script, hook, check or workflow change would stop the pattern or show it earlier. | The issue opened with the `open-issue` skill (`[DEBT]`, `[INFRA]` or `[TEST]`, per its template). The issue is the deliverable, not the fix. |
| `rule` | A written rule would stop it and people and agents can already follow it. | The `AGENTS.md` section or the `docs/knowledge/issues/<n>.md` record where the rule was written. Until #2893 lands, not the `.claude/agents/lessons/*.md` files. |
| `discard` | It is noise, already fixed or not worth a change. | One sentence saying why. A bare "not important" is not a reason. |

## Watch list

A pattern with a single sighting is not forced to an outcome. List it here only when it looks like the start of a pattern, so next week's reader can check it.

## Example rows

The keys below are made up.

| Section | Key | Count | Outcome | Link or reason |
| --- | --- | --- | --- | --- |
| hookDenials | example-hook: the brief for issue N must state its size | 3 | automate | The issue opened with `open-issue` for the hook (use its real issue number here) |
| reviewFindings | example-topic | 4 | rule | The `AGENTS.md` section where the missing rule was written |
| redMain | workflow example-workflow | 2 | discard | Both red intervals came from one outage of an outside service, already over |

## Where this fits

The collector and its sources are described in [the retro tools README](../../tools/ai/retro/README.md). The procedure that produces the record is the [weekly-retro skill](../../.claude/skills/weekly-retro/SKILL.md).
