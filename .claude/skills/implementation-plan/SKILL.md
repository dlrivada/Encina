---
name: implementation-plan
description: Produce the implementation plan for an Encina [FEATURE] issue with the maintainer's versioned prompt, save it under docs/plans, open the plan PR and link it from the issue, at the moment the issue is created. Use right after opening a feature issue, when a feature issue has no plan yet, or when asked to plan a feature.
---

# Implementation plan for a feature

`AGENTS.md` §11, Issues, plans and changelog: a `[FEATURE]` issue of any size is opened together with its plan (#4255). This skill runs at FEATURE creation time, right after the issue is created: the plan is written (delegated to the plan writer per CLAUDE.md delegation) and its plan PR is opened in the same work step by whoever may open PRs (the orchestrator, or a lane under the own-PR protocol), and the skill ends with the plan PR open and linked from the issue; it is not deferred to a later queue. A worker that finds a follow-up FEATURE writes an issue file, and the orchestrator opens the issue together with its plan. A `[FEATURE]` with no plan on `main` and no open plan PR 24 hours after creation fails `tools/ai/issues/check-feature-plans.ps1` (by default it checks `[FEATURE]` issues created on or after 2026-11-24; `-Since` moves that cutoff).

## Inputs

- The issue: `gh issue view <n> --repo dlrivada/Encina --comments`.
- The prompt, versioned in the repository: `docs/engineering/prompts/implementation-plan-prompt.md`. Read it in full each time; it changes.
- The style reference: `docs/plans/dsr-implementation-plan-404.md`.
- Any SPEC or ADR the issue names, and SPEC-000 for the 1.0 scope.

## Rules that make this the required path (#1927)

- A `[FEATURE]` gets no worker brief until its plan exists, passes `check-plan`, every Design Choice is classified and verified (Settled/Trivial) or answered by the maintainer (Dilemma).
- The plan is generated with the prompt verbatim: only `{{ISSUE_URL}}`, `{{ISSUE_NUMBER}}` and `{{FEATURE_NAME}}` are replaced. No added, renamed or reordered sections.
- Design Choices are the decision register (#2470). The `decision-extractor` agent lists every implicit choice of the issue and the plan, and each choice carries a class: **Trivial** (follows a cited convention), **Settled** (the only option that complies, with a verifiable citation: an `AGENTS.md` section or rule, a SPEC id, an ADR number, a law article, a link to an earlier maintainer decision, or named comparable products) or **Dilemma** (two or more valid options, each better in a concrete named scenario). A Settled or Trivial choice is written with `**Class:**`, `**Settled by:** <citation>` and `**Verified:** adversarial-reviewer <yyyy-MM-dd>` (set only after `adversarial-reviewer` tried to break it; a credible scenario where another option wins turns it into a Dilemma). A choice without a citation is not Settled.
- A hard plan (cross-package, security-relevant or with several open Dilemmas), an ADR or a `[SPIKE]` is prepared first by `design-architect` (Opus), which writes `artifacts/design/<issue>.md` with the options and a recommendation; the plan is then written from that document. An ordinary plan does not need it. A security-relevant plan also gets a `security-reviewer` pass before its PR merges (#5158).
- Only the maintainer answers a Dilemma, never an agent and never the orchestrator. The agent recommends: a Dilemma is written and merged reading `### Chosen Option: **X — name** (recommended, pending the maintainer)`. Settled choices are not asked.
- The maintainer is asked about the Dilemmas when work on the issue starts, not when the plan is written. The answers go into the plan's last section `## Maintainer Decisions` (step 8) before the worker brief; the section is needed only when a Dilemma exists. Review logs go to PR or issue comments, never into the plan (step 9).
- Zero Dilemmas is valid: the Design Choices section may say "No open design choices" and list the settled choices in a register table (columns `Id | Choice | Class | Settled by | Verified`).

## Procedure

1. Read the prompt and apply it to the issue exactly as written, with only the placeholders filled. Do not summarise or reorder its sections.
2. Ground every statement in the code: name the real files, types and registrations the feature touches. Read them; do not infer them from names.
3. Apply the project rules the prompt asks for:
   - the provider matrix of the feature's category (10 database providers, 8 caching, the 1.0 lock set, AWS and Azure for cloud),
   - the 12 cross-cutting functions of ADR-018, each marked integrate, defer with an issue, or not applicable with a reason,
   - the test types and coverage flags from `.github/coverage-manifest/<Package>.json`,
   - EventId ranges from `src/Encina/Diagnostics/EventIdRanges.cs` for any new logging.
4. Save the plan as `docs/plans/<feature>-implementation-plan-<issue>.md`.
5. Run the structural checker from the repository root with `-Draft`, and fix every gap it names until it exits 0:

   ```powershell
   pwsh tools/ai/plans/check-plan.ps1 -Path docs/plans/<feature>-implementation-plan-<issue>.md -Draft
   ```

   `-Path` judges a plan absent from `origin/main` as new, so the local result matches CI.

   When you write the plan, add `-Draft`: it skips only the decisions check, and it is what the `plan-conformance` workflow always uses, so plans merge with pending recommendations. Without `-Draft` the check is the pre-brief gate: it fails with "Dilemma(s) ... await the maintainer" until step 8 is done, and with a gap for every Settled or Trivial choice that has no `Settled by:` citation or no `Verified: adversarial-reviewer <yyyy-MM-dd>`.

   It checks the section order, the Design Choices (at least 4, each with options, chosen option and rationale, or "No open design choices" with the register table), the per-phase Tasks and Prompt blocks, the four Research tables, the combined prompt, the 12-function matrix, the file name and, without `-Draft`, the decisions (a citation and the adversarial mark for each Settled or Trivial choice; one dated `## Maintainer Decisions` entry for each Dilemma, and for a choice with no class, which counts as a Dilemma; no pending marker left). `-Changed` checks every plan changed against `origin/main`; `-SelfTest` tests the checker. The `plan-conformance` workflow runs the same script on the pull request.
6. Open deferred integrations as issues with the `open-issue` skill and reference them in the plan.
7. Ship the plan in its own PR (use the `pr-cycle` skill), or as the first commit of the feature PR when the maintainer prefers. Comment on the issue with the plan's link.
8. When the issue is picked up for implementation (not when the plan is written), the orchestrator first re-checks every Design Choice against today's code and open issues: a choice may be obsolete, may no longer apply, or may need different options. The plan is updated for any change (an agent may do the re-check; it reports, it never decides). The `decision-extractor` agent then lists any implicit choice the plan left out, `adversarial-reviewer` tries to break every Settled and Trivial entry, and each verified entry gets its `Verified:` line. Then the orchestrator presents every Dilemma, plus any other doubt the re-check raised, to the maintainer in the chat (the question, the options, the scenario in which each wins, the recommendation) and waits for the answers; Settled entries are not asked, they are listed one line each in the daily report for veto. It records the answers in the plan, in the `## Maintainer Decisions` section placed last, after `## Next Steps`: one dated entry per Dilemma, numbered like the choices (`1. (yyyy-MM-dd) ...` or `**D1** (yyyy-MM-dd): ...`; the heading variant "Decisions of the maintainer" is also accepted). Replace the "(recommended, pending the maintainer)" marker and update `Chosen Option` in every Dilemma, so the choices and the section agree; the checker fails any entry that is missing and any marker left behind. Run `check-plan` without `-Draft`; it must pass. Commit the plan change as the first commit of the implementation PR, or in a small plan PR. Also post a short issue comment that links to the section.
9. Put review logs (adversarial review, CodeRabbit resolution) in PR or issue comments, never in the plan.
10. After the `## Maintainer Decisions` section is committed (or, when there is no Dilemma, after the register is verified), remove the `needs-decision` label from the issue if it has one. Implementation starts after that. Write no worker brief for the feature before the plan, a passing `check-plan` (without `-Draft`) and, when a Dilemma exists, the `## Maintainer Decisions` section all exist.

## Delegation

The first draft of mechanical sections can go to the local model with the `local-ai-task` skill, such as the file inventory or the provider table. The design decisions, the cross-cutting evaluation and the final review stay with the main session; a hard design goes to `design-architect` first (see the rules above).
