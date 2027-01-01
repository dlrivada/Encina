---
title: "CI gates against honesty gaps"
layout: default
nav_exclude: true
---

# CI gates against honesty gaps

This page is for contributors who want to understand which CI gates were chosen in [SPIKE #3407](https://github.com/dlrivada/Encina/issues/3407), why, and how they depend on each other.

**Only gate F, the package description rule, and gate G, the extension of check H2, exist** (state on 2027-01-01). Gates A to E are still planned. The page records decisions and plans, so apart from gates F and G it is not a description of what CI checks today.

## Why the gates exist

Green CI shows that the code builds and the tests pass. It does not show that an option does anything, that a promised feature is written, that a code sample compiles, or that a health check can report a failure. It also misses a raw clock read and a note that stands in for integration tests. Many such defects were fixed one issue at a time, and nothing stopped the next one. Each gate closes one of these ways for a gap to hide behind a green build. A gate with a baseline accepts today's offenders, so it can land before the clean-up, and it aims to stop the list from growing while the clean-up runs.

## The gates

The letters are the options of dilemma D-15 in #3407. A *baseline* is a committed list of accepted offenders. A *shrink-only* (or *strict ratchet*) baseline fails on a new offender, and also fails when an offender is fixed but still listed. *Blocking* means that the check can fail a pull request. The *weekly audit* is the [Honesty Audit workflow](https://github.com/dlrivada/Encina/blob/main/.github/workflows/honesty-audit.yml), which runs on a schedule or by hand, so it reports a problem after the merge instead of blocking it.

| Gate | What it catches | Mechanism | Where it runs | Baseline rule | Owner | State |
| --- | --- | --- | --- | --- | --- | --- |
| A. Option has a reader | A public property of an `*Options`, `*Settings` or `*Configuration` class that nothing reads | Architecture test: a planned rule in `src/Encina.Testing.Architecture`, with its gate test in `tests/Encina.UnitTests` | Blocking CI (unit tests) | Shrink-only | [#3480](https://github.com/dlrivada/Encina/issues/3480) | Not implemented |
| B. Stub counter | `NotImplementedException`, "not yet implemented" and "reserved for future use" in `src/` | Planned check H6 in `.github/scripts/honesty-audit.cs`, a text search | Weekly audit | Strict ratchet, target zero | [#3481](https://github.com/dlrivada/Encina/issues/3481) | Not implemented |
| C. Compiled doc samples | C# blocks in `docs/` and READMEs that do not compile or name missing symbols | Planned test project that extracts and compiles the blocks | Blocking CI (planned) | Not decided | [#1759](https://github.com/dlrivada/Encina/issues/1759), phase 4 | Not implemented |
| D. Banned clock APIs | `DateTime.UtcNow`, `DateTime.Now`, `DateTimeOffset.UtcNow` and `DateTimeOffset.Now` in `src/` | `Microsoft.CodeAnalysis.BannedApiAnalyzers`, referenced for `src/` projects only in the root `Directory.Build.props`, with the banned symbols in `src/BannedSymbols.txt`; `.editorconfig` makes RS0030 an error | Blocking CI (the build) | One committed suppression file, `src/BannedApiSuppressions.cs`, with an assembly-level `SuppressMessage` per member; removing an entry without fixing the code fails the build, a left-over entry after a fix does not; a new read inside a listed member is not flagged | [#3482](https://github.com/dlrivada/Encina/issues/3482) | Implemented |
| E. Health checks can fail | An `IHealthCheck` that no `AddEncina*` method registers, or that checks a dependency and has no `Unhealthy` test | Architecture test: a planned rule in `src/Encina.Testing.Architecture` | Blocking CI (unit tests) | Any list of stragglers only shrinks | [#3483](https://github.com/dlrivada/Encina/issues/3483) | Not implemented |
| F. Package description | An empty, blank or missing `Description` in the own csproj of a `src/` project, or a csproj that cannot be parsed | Rule in `.github/scripts/check-src-projects.cs`, which names the csproj | Blocking CI (`coverage-citations` job of `ci.yml`, in the step added for [#2838](https://github.com/dlrivada/Encina/issues/2838)) | None: the offenders were fixed first | [#3484](https://github.com/dlrivada/Encina/issues/3484) | Implemented |
| G. No `.md` instead of integration tests | A `Status: Not Implemented` or `Status: Deferred` justification file for a database feature in `tests/Encina.IntegrationTests` | Check H2 in `.github/scripts/honesty-audit.cs`. A file is a database feature when a folder below that project, at any depth and in any case, is `Cdc`, `Sharding`, `ReferenceTables`, `MongoDB`, `ADO`, `Dapper`, `EFCore`, `EntityFrameworkCore`, `SqlServer`, `PostgreSQL`, `MySQL`, `Outbox`, `Inbox`, `Sagas`, `Scheduling`, `DeadLetter`, `Audit`, `BreakTheGlass`, `DecisionAudit`, `SchemaScripts`, `Concurrency`, `Recoverability`, `Marten` or `Compliance`. For these justification files `Deferred` is forbidden like `Not Implemented` | Weekly audit | Strict ratchet; the accepted CDC offenders are listed in `.github/honesty-audit-baseline.json` | [#3485](https://github.com/dlrivada/Encina/issues/3485) | Implemented |

Some details that do not fit in a cell:

- **A** first measures its false positives and false negatives, for example options bound through `IConfiguration.Bind`, or copied from one options type to another. The result decides how the rule treats them.
- **B** is a text search, so a changed wording evades it. It also does not see a stub that returns a constant success value.
- **D** works on symbols, so a clock name inside a message string is not flagged. Removing a suppression without fixing the code breaks the build. A suppression left behind after a fix does not, and review has to catch a new suppression.
- **E** exempts a check from the `Unhealthy` test when it declares that it verifies no dependency. It must still be registered.
- **F** does not judge whether a description is true. False descriptions were handled by [#3408](https://github.com/dlrivada/Encina/issues/3408) and, for `Encina.gRPC` and `Encina.RabbitMQ`, by [#3391](https://github.com/dlrivada/Encina/issues/3391).
- **G** applies a rule that [AGENTS.md section 9](https://github.com/dlrivada/Encina/blob/main/AGENTS.md) already states. G is implemented in [#3485](https://github.com/dlrivada/Encina/issues/3485): H2 forbids `Status: Not Implemented` files in the unit, guard and contract test projects, and `Status: Not Implemented` or `Status: Deferred` files for database features in `tests/Encina.IntegrationTests`. A database feature is a file below one of the folders listed in row G, which include `EntityFrameworkCore`, `Marten` and `Compliance`.

D and G needed no decision from the maintainer, because they enforce existing rules.

## Order and dependencies

A solid arrow means "has to be done before". A dotted arrow is a preference.

```mermaid
flowchart LR
    M["Measure false results"] --> A["A: option reader"]
    A -. preferred .-> O["Dead-option clean-up"]
    A --> B["B: stub counter and extended description rule"]
    D3416["#3416: fill the empty descriptions"] --> F["F: description rule"]
    D3413["#3413: health-check clean-up"] --> E["E: health checks can fail"]
```

- **A should come before the dead-option clean-up.** [#3480](https://github.com/dlrivada/Encina/issues/3480) asks for its baseline to be merged first, because new dead options can appear while the old ones are removed. [EPIC #3446](https://github.com/dlrivada/Encina/issues/3446) still allows the clean-up to start earlier, at the cost of a longer baseline.
- **B comes after A.** This order is a maintainer decision.
- **E comes after [#3413](https://github.com/dlrivada/Encina/issues/3413).** That clean-up already touches every check and defines how a check declares that it verifies no dependency.
- **F comes after [#3416](https://github.com/dlrivada/Encina/issues/3416).** Otherwise CI would fail as soon as the rule is merged.
- **C, D and G** have no prerequisite recorded. G overlaps [#2844](https://github.com/dlrivada/Encina/issues/2844) and [#2865](https://github.com/dlrivada/Encina/issues/2865).

The spike also recommended an overall order (A and D, then F and G, then B). That was a recommendation, not a decision.

## What was rejected or deferred

| Item | Outcome | Reason |
| --- | --- | --- |
| A test now for every existing health check (the large form of E) | Rejected | The #3413 clean-up already visits each check, so this would duplicate it. The small structural gate stops new inert checks at low cost. |
| Extended description rule (missing README, or a keyword with no public type behind it) | Deferred | Only the empty-description rule was decided for now. The extended rule is evaluated with B and is part of the acceptance criteria of #3481. If it would make that pull request too large, it moves to its own issue. |
| Gate C as a child of #3407 | Moved to #1759 | The documentation quality pipeline already owns code verification of samples. |

The decisions are recorded in the comments of [#3407](https://github.com/dlrivada/Encina/issues/3407). There is no ADR for them.

## Related

- [Source rules](source-rules.md): an existing architecture test with a shrink-only baseline.
- [Coverage measurement methodology](https://github.com/dlrivada/Encina/blob/main/docs/testing/coverage-measurement-methodology.md): the coverage and CRAP gates, which are separate from the gates on this page.
- [EPIC #3446](https://github.com/dlrivada/Encina/issues/3446): the clean-up that these gates protect.
