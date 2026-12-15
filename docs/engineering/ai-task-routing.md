# AI Task Routing for Encina

## 1. Purpose

This document complements `AI-DEVELOPMENT-MODEL.md` and `ENCINA-1.0-RECONCILIATION.md`. Those two define *what* engineering process we want (SDD, SwarmForge-style roles, backlog reconciliation). This one answers a narrower, operational question:

> Of the roles defined in `AI-DEVELOPMENT-MODEL.md` §8, which can a local AI (free, but with known limitations) take on, and which must stay with Claude (paid, but with more reliable reasoning)?

The economic goal is concrete: reduce paid-token consumption on high-volume, low-risk work (Dependabot triage, mechanical fixes requested by automated reviewers, bulk reading of history) without compromising reliability on the decisions that matter.

This document is **not permanently normative**. It is a routing hypothesis, to be revised as we observe how the local AI actually behaves on Encina.

---

## 2. Local AI setup (reference)

> **Current model (2026-12-08):** Muse Glimmer 30B (`Q4_K_M`, low reasoning strength, DFlash drafter) on the llama.cpp-next build, served by `llama-server` on `127.0.0.1:8080` under the alias `muse-glimmer-30b`. It replaced Qwen 3.8 27B after a blind A/B recorded in [`local-ai-model-selection-2026-12.md`](local-ai-model-selection-2026-12.md). Qwen 3.6, Qwen 3.8 and every Ollama model were deleted. The rest of this section and §2.1 record the earlier Qwen setup and its measured limits (dated 2026-09-22); the limits are still the safe assumption until measured again.

- Models (until 2026-12-08): Qwen 3.6 (fast, ~65–100 tok/s with MTP speculative decoding) and Qwen 3.8 27B (slower, ~60–70 tok/s, but with observably deeper investigation).
- Engine: `llama-server` (llama.cpp built with CUDA) on a single local consumer GPU, with MTP speculative decoding enabled.
- Orchestration: opencode, pointing at the local `llama-server` through an OpenAI-compatible provider (until 2026-12-08 also at Ollama). Role prompts live in `.opencode/agents/`, rule-like knowledge in `.opencode/skills/`.
- Known limitations, verified empirically (not theoretical):
  - It may skip parts of a multi-point instruction unless the points are enumerated explicitly.
  - On very open-ended research tasks it can enter a re-exploration loop after context compaction. Partially mitigated by opencode ≥ 1.18.31, which recognises the `llama-server` error pattern as a context overflow instead of retrying indefinitely.
  - It did not hallucinate verifiable data when it had real tools available (confirmed with `gh api` while investigating an issue comment), but this has not been tested exhaustively and must not be assumed.

---

### 2.1 Verified setup and limits (maintainer's trials, consolidated 2026-09-22)

- **Engine and model for delegated work:** `llama-server` (llama.cpp, CUDA) serving Qwen 3.8 27B `UD-Q4_K_XL`, OpenAI-compatible on `127.0.0.1:8080`, one request at a time (`-np 1`). Ollama is the fallback for this specific setup (Qwen 3.8 setup, until 2026-12-08): the maintainer's Ollama build failed on the MTP `nextn` layer of the `UD-Q4_K_XL` GGUF, and Ollama's own MTP-enabled Qwen tags were not part of the trials, so this is a statement about the tested configuration, not a general limitation of Ollama. Qwen 3.6 is faster (~80–100 tok/s vs ~60–70) but shallower: in a head-to-head on the same prompt only 3.8 found the `TESTING.md` coverage drift.
- **Tuned flags:** `--spec-type draft-mtp --spec-draft-n-max 4` (empirical optimum: n=2 ~64, n=4 ~68, n=8 ~62 tok/s), `-c 49152` (safe VRAM margin; 65536 runs with <2 GB free), `-fa on -ctk q8_0 -ctv q8_0`, `--no-mmproj`, `--temp 1.0` for Qwen 3.8.
- **Thinking must be disabled per request, via the API** (Qwen 3.8 setup, until 2026-12-08: `chat_template_kwargs.enable_thinking=false` on llama-server, `reasoning_effort: none` on Ollama); template tricks do not work. The Ollama models were removed on 2026-12-08, and Muse Glimmer 30B now reasons always at low strength (see `local-ai-model-selection-2026-12.md`).
- **Strengths with evidence:** no hallucination on verifiable data when tools are available (checked against `gh api`); correct reading of Encina's non-standard docs (mutation methodology, obligations coverage model).
- **Limits with evidence:** (1) silently drops parts of multi-point instructions — enumerate every point and say "without omitting any"; (2) re-exploration loop on open-ended research (one session: ~968k tokens, 75 % in tool calls, no deliverable) — split into "investigate and write findings to a file" and "now write the deliverable, no more searching"; (3) speed is not the bottleneck, reliability over long sessions is — no unattended overnight batches until the opencode ≥ 1.18.31 loop fix is confirmed stable.
- **Brief template:** one bounded task, numbered points, the exact output file path, the sources it may read, and the sentence "stop when the file is written". Claude (or the maintainer) verifies a sample by following the provenance links the brief requires.
- **Contention on the one llama-server slot (#1345):** `llama-server` serves one request at a time (`-np 1`), and the SPEC-003 audit pipeline's pre-draft queue (`tools/ai/audit/qwen-predraft.ps1`) shares that slot with a worker's own local-model call. `tools/ai/local-ai-ask.cs` retries its health check for about two minutes (six attempts, 20 s apart) before reporting the server down, so a busy server is not mistaken for a dead one from a single failed probe. When the orchestrator needs the model for a worker right away, it creates `artifacts/knowledge/predraft/PAUSE` (any content) under the main root; the queue loop (not `-Issue` single-issue mode, which `audit-next.ps1` needs to complete immediately) waits, rechecking every 30 s, until that file is removed.

## 3. Routing criterion

Each role in the `AI-DEVELOPMENT-MODEL.md` §8 pipeline (`HISTORIAN → AUDITOR → SPECIFIER → ARCHITECT → HUMAN DECISION GATE → IMPLEMENTER → VERIFIER → ADVERSARIAL REVIEWER`) is evaluated on two axes:

1. **Cost of an error**: is an omission or a subtle reasoning failure easy to detect afterwards, or does it propagate silently into later decisions?
2. **Nature of the task**: is it mostly volume (reading, summarising, mechanical writing), or does it require deep reasoning and trade-off judgement?

High volume + low error cost → local AI candidate. Low volume + high error cost → Claude.

Rule (maintainer, 2026-10-02): the local model is used only for tasks it does reliably. Free is not cheap when its output needs rework, so a task whose local drafts have to be repaired, regenerated or re-verified goes to Claude. The evidence for the first task moved under this rule is in §7.

---

## 4. Proposed routing by role

| Role / task | Routing | Reason |
|---|---|---|
| **HISTORIAN** — mine historical issues/PRs into ADRs and durable artifacts | 🟢 Local, with Claude sampling | Bulk reading and summarising. Because the output feeds durable repository knowledge, every extracted claim must carry provenance (link + date, see `AI-DEVELOPMENT-MODEL.md` §9); Claude verifies a sample by following the links before anything is promoted to an ADR or rule. |
| **AUDITOR** — Pass 1/2 (repository topology, rule extraction from `AGENTS.md`/ADRs/CI) | 🟢 Local | Mechanical, high volume, low risk; an error is caught when the report is read. |
| **AUDITOR** — Pass 4/6 (consistency analysis, technical gaps) | 🟡 Local drafts, Claude consolidates | The local model can detect real drift (verified: it found the mismatch between `TESTING.md` and the coverage methodology), but the report feeds `SPEC-000`, so Claude gives the final sign-off. |
| **SPECIFIER** — formal REQ-*/AC-* | 🔴 Claude | Requirements are the source of truth everything downstream is verified against; a subtle omission here is too expensive. |
| **ARCHITECT** — alternatives and trade-offs | 🔴 Claude | Deep reasoning; exactly where Claude's cost is justified. |
| **HUMAN DECISION GATE** | 👤 Maintainer | Not delegable, by definition (`AI-DEVELOPMENT-MODEL.md` §7). |
| **IMPLEMENTER** — mechanical/bounded changes (a dependency bump, a one-line fix literally suggested by CodeRabbit/Copilot at a specific location, a workflow tweak already specified) | 🟢 Local | Low risk, high volume. |
| **IMPLEMENTER** — new feature following an approved SPEC | 🔴 Claude | Interpreting the nuances of a specification is not a bounded task. |
| **VERIFIER** — first mechanical pass (tests, documentation drift, gates such as `--check-dangling`) | 🟢 Local | Cheap, and verified reliable for this kind of cross-check. |
| **VERIFIER** — final gate before merging anything non-trivial | 🔴 Claude | `ENCINA-1.0-RECONCILIATION.md` §19 names "false confidence from metrics" as a risk; the last word on correctness must not come from a model tier that sometimes skips parts of an instruction. |
| **REMEDIATION DRAFTER** — SPEC-003 audit stage that turns findings into remediation issue drafts | 🔴 Claude (`remediation-drafter`, Sonnet) | Moved from the local model on 2026-10-02 (#1572): its drafts contradicted their findings and needed rework (evidence in §7). The preparation (`-Prepare`) and the checks (`-Finalize`) of `audit-draft-remediation.ps1` are deterministic and call no model. |
| **ADVERSARIAL REVIEWER** | 🔴 Claude | The most demanding reasoning task in the pipeline. |

### Claude subagent tiers

The table above routes *roles* between the local model and Claude. Within the Claude side, the main session further delegates to Claude Code subagents, each pinned to the cheapest model and effort that does its job. This is the Claude Code subagent tier table, kept verbatim in sync with `.claude/agents/README.md`:

| Agent | Model / effort | Role | Writes? |
|---|---|---|---|
| `pr-watcher` | Haiku 4.5 / low | Judgement only: spawned for a PR whose events need triage, and then reports each failed check, bot review and the merge. Routine watching is `tools/ai/watch-pr-events.ps1` run as a background monitor, which costs no model tokens | No |
| `ci-diagnoser` | Sonnet 5 / medium | Root-causes one failed job or test and proposes the minimal fix | No |
| `site-steward` | Haiku 4.5 / low | Checks every published site and feed in `tools/ai/sites.json` with scripts, prepares the control board's `dash/*`/`stats/*` snapshots, and has the local model draft a tracking-issue comment or a new issue file for each failure | Yes (only `artifacts/site-health/**`) |
| `mechanical-fixer` | Haiku 4.5 / low | Executes an already-decided change in a given worktree, verifies, commits | Yes (in its worktree) |
| `adversarial-reviewer` | Sonnet 5 / high (Opus only for design-changing PRs, passed by the orchestrator; security and personal data go to `security-reviewer`) | SDD Adversarial Reviewer: verified findings against spec, providers, cross-cutting rule, tests, API and claims | No |
| `security-reviewer` | Opus / high | Read-only adversarial security review of one PR, plan or specification that touches security, personal data or compliance (authentication, authorization, tenancy isolation, encryption and keys, audit trail, GDPR and the other compliance packages, secrets); adds to `adversarial-reviewer`, never replaces it. Spawned by the orchestrator only (#5158) | No |
| `design-architect` | Opus / high | Prepares one hard design (an ADR, a `[SPIKE]`, or a cross-package, security-relevant or multi-Dilemma `[FEATURE]` plan): verifies the code, lays out the real options with costs, failure modes and winning scenarios, recommends, and never decides a Dilemma. Not for an ordinary plan. Spawned by the orchestrator only; may spawn `Explore` (#5158) | Yes (only `artifacts/design/<issue>.md` or `artifacts/design/<issue>-<slug>.md`, never pushes/comments/opens) |
| `researcher` | Sonnet 5 / medium | Read-only repository researcher: answers one question or classifies a batch (issues, PRs, plans, files, commits) from code, docs, git history and issues and PRs through read-only `gh`; no web research. Every claim carries a `file:line` or an issue or PR number checked in the run, unknowns are listed as unknown, docs-versus-code contradictions are reported; its final message is the report and it writes no file. Spawned by the orchestrator only, spawns nothing. The agent to use instead of `general-purpose` for read-only research (#3507 class; not enforced: the hooks still let the orchestrator spawn `general-purpose`). Delegation rule: batch research and classification goes to `researcher`, code search to `Explore`, decided edits to `mechanical-fixer`. Read-only is enforced by the tool list (no Write or Edit) and by the path-ownership hook for the write forms it recognises, while not running `git reset`, `git clean`, `git checkout`, `Remove-Item`, `dotnet build` or `dotnet test`, or mutating web calls, is an instruction to the agent, not a hook (tracked in [#5195](https://github.com/dlrivada/Encina/issues/5195)) (#5173) | No |
| `decision-extractor` | Sonnet 5 / high | Read-only extractor of every implicit choice in one issue (and its plan): defaults, error semantics, storage, public names, behaviour on missing context, dependencies, ordering, retention. Writes the decision register `artifacts/decisions/<issue>.md` with each choice classed Trivial, Settled (with a verifiable citation) or Dilemma, and never decides a Dilemma (#2470) | Yes (only `artifacts/decisions/<issue>.md`, never pushes/comments/opens) |
| `pr-reviewer` | Sonnet 5 / medium (Opus only for an unusually large diff, passed by the orchestrator; security, personal-data and compliance reviews go to `security-reviewer`) | CodeRabbit-style review of a *published* PR against `AGENTS.md`, `CLAUDE.md`, the `path_instructions` of `.coderabbit.yaml` and its linked issue's acceptance criteria; fallback for when CodeRabbit is unavailable or rate-limited (#1447). Distinct from `adversarial-reviewer`, which reviews a pre-push diff against a closed brief | Yes (only `artifacts/pr-review/**`, never pushes/comments/opens) |
| `remediation-drafter` | Sonnet / high | Remediation stage of the SPEC-003 audit pipeline (#1572): writes one remediation issue draft per non-duplicate finding group from the manifest `audit-draft-remediation.ps1 -Prepare` produced, and `stages/remediation.md` | Yes (the remediation drafts and its stage file, never code) |
| `issue-worker` | Sonnet 5 / medium (Opus when the root cause is unknown) | Implements one issue from the orchestrator's brief in a pre-created worktree, verifies, reports | Yes (in its worktree, never pushes) |

Since 2026-12-11 (maintainer order, [#5079](https://github.com/dlrivada/Encina/issues/5079)) small work is routed as follows, within the reliability rule of §3:

- **Text work** goes to the free local model by default, not to Claude Haiku: drafts, digests, summaries, classification, board assessments, and comment and issue bodies (`local-ai-task` skill).
- **A decided step that only needs a command** (post an approved comment from a body file, add a label, close an issue or pull request with a comment) runs through the deterministic script `tools/ai/gh-post.ps1`, which calls no model: `-Action comment|add-label|close-with-comment`, with `-WhatIf` to print the requests without sending them. It uses REST only, its repository is fixed to `dlrivada/Encina`, and it refuses the labels reserved for the maintainer. In a session marked as orchestrator, the delegation guard's messages for a denied `gh` comment or close point to it; the agents that carry the `block-worker-publish` hook are blocked from running it.
- **Claude exceptions**, because the local model cannot run tools: `mechanical-fixer` (an already-decided edit that must be applied and verified in a worktree), `site-steward` (the checks are scripts and the local model writes the drafts) and `pr-watcher` (judgement only). While the local model is switched off, the stand-in route of §8 drafts on Haiku.

---

## 5. Concrete use cases already identified

- **Issue priority scoring (#1552)**: `tools/ai/priority/score-issues.ps1` routes the judged criteria (importance, regulatory risk, transversality, method acceleration, and effort when the issue's own Effort Estimate checkbox is not ticked) to the local model, once per issue, against the rubric in `tools/ai/priority/rubric.md`; the deterministic criteria (unblocking, fit with 1.0, age, and effort when the checkbox is ticked) are plain PowerShell in `tools/ai/priority/_priority-lib.ps1`, no model call. `-Issue <n>` scores one newly opened issue and merges it in. `-All` is incremental and is the weekly Friday run: `pwsh -NoProfile -File tools/ai/priority/score-issues.ps1 -All`. Only new issues and issues whose title or body (first 4000 characters) changed reach the local model; a label, milestone, age or dependents change only recomputes the deterministic fields. Judgements are kept in `artifacts/priority/judgements.json` (the record of what is already scored; `scores.json` is output only), keyed by a fingerprint of title + body, and `collect-issues.ps1` reads only issues updated since its last run (`-FullCollect` is the repair path). Manual priority adjustments live in the versioned `tools/ai/priority/adjustments.json` (entries `issue`, `delta`, `reason`, `by`, `atUtc`); the scripts only read it, and each delta is added after the urgent/p0-mandatory label bonus on every run. A full re-judge is explicit: `-RejudgeAll` prints the cost (issues and estimated time) and stops; `-RejudgeAll -Force` runs it. A rubric change does not re-judge anything by itself; `-All` warns with the count. `collect-issues.ps1`'s `gh api graphql` call, which refreshes the issue cache for `-All`, is blocked for an issue-worker agent by `block-worker-publish.ps1`, so `-All` runs from the orchestrator, not from a worker.
- **Dependabot**: the local AI's job is *triage*, not implementation (Dependabot already produces the PR). Scope each task to **one PR at a time** ("read the diff of this Dependabot PR and summarise the risk in one paragraph"), never "review all of Dependabot" in a single open-ended session, which triggers the re-exploration loop described in §2.
- **CodeRabbit/Copilot requesting point changes**: if the suggestion is mechanical and localised (e.g. "add a null check here"), local AI + human gate before merge. If the reviewer questions a design decision, escalate to Claude (the boundary between IMPLEMENTER and ARCHITECT).

---

## 6. Coordinating two AIs

Principles already set in `AI-DEVELOPMENT-MODEL.md` §4, applied explicitly here:

1. **Durable handoffs, never shared conversational context**: the local AI does not "talk" to Claude or vice versa. It delivers an artifact (a `.md` report, a PR, an issue comment) that Claude or the maintainer reads afterwards.
2. **Branch/worktree isolation**: never both AIs on the same branch at the same time, and worktrees are removed when the task ends (`AI-DEVELOPMENT-MODEL.md` §4).
3. **Routing labels**: the GitHub labels `ai:local-candidate` and `ai:claude-required` (created 2026-09-21) are applied to issues so that routing is decided consciously before a task is launched.
4. **Supervision while the opencode loop is not confirmed fixed**: do not leave local tasks unattended overnight yet. Warning sign: the same `n_tokens` value repeating without progress in the `llama-server` log. After a period of confirmed stability with opencode ≥ 1.18.31, unattended night batches for routine work (Dependabot triage) can be reconsidered.

---

## 7. Routing evidence (2026-09-23/24)

Findings from the orchestrator sessions of 2026-09-23 and 2026-09-24, each dated and stated as observed fact, no prices. These are inputs to the `ai:local-candidate` / `ai:claude-required` labelling decision (§6.3), not a change to the routing table in §4.

Reliable for the local model:

- **Translation with a reference** (2026-09-23): SQL scripts translated against an existing store's SQL as the reference produced 10 of 10 usable drafts.
- **Mirroring an existing pattern across providers** (2026-09-23): given one provider's implementation as the template, drafting the equivalent for another provider.
- **Drafting an issue from given facts** (2026-09-23/24): the local model writes the first draft of a follow-up issue file when the facts (title, location, behaviour, root cause) are already established; this excludes the audit's remediation drafts, which need judgement over findings and moved to Claude on 2026-10-02 (below); see the Delegation table in `.claude/agents/README.md`.
- **Triage and classification tasks** (2026-09-23/24): labelling or sorting a batch of items against a stated rule.

Unreliable for the local model:

- **Type-level reasoning** (2026-09-24): a task requiring reflection over `ValueTask` produced a draft that was not usable.
- **Any task where the target API is not included in its input** (2026-09-23/24): the model invents members it cannot see. Asking it to list which parts of its draft are "unverified" helps the reviewer find where to look first, but does not replace the reviewer checking every identifier.

Unreliable for the local model, moved to Claude on 2026-10-02 (#1572):

- **Remediation drafting for the SPEC-003 audit** (audit #18): the local model's drafts contradicted their own findings. A finding that named five packages was attributed to one package, the test-category checkboxes were ticked wrongly, coverage figures were invented, the described code behaviour was wrong and some drafts contained meta-text. Audit #18 failed verifier pass 4 on them, two regenerations did not converge, and the deterministic regex repairs proposed in #1565 (PR #1571, closed unmerged) damaged drafts that were correct. The `remediation-drafter` agent (Sonnet) now writes the drafts; the script only prepares its input and checks its output. The details are in the audit #18 stage files and in #1572 and #1565. The decision is recorded in [SPEC-003](../specifications/SPEC-003-closed-issue-knowledge-migration-and-quality-audit.md) §5.4 and §16.

Firm rule, not a suggestion: every local-model draft is audited by the delegating agent before use (`local-ai-task` skill §4).

---

## 8. When the local model is switched off

The maintainer can switch the local model off, for example when the GPU runs too hot. The switch is a file, `artifacts/local-ai/state.json` in the main checkout, managed by `tools/ai/local-ai-state.ps1` (`-Off -Reason <text>`, `-On`, `-Status`); only the main session runs `-Off` and `-On`.

- `tools/ai/local-ai-ask.cs` reads the switch first. When it is OFF, the script drafts through the stand-in engine without the caller doing anything: the Claude Code CLI on Haiku at low effort, with no tool, no MCP server (`--tools "" --strict-mcp-config`) and no project settings (`--setting-sources ""`), and the body of `.claude/agents/local-ai-standin.md` as the system prompt. The script reads the CLI's init event and fails closed: if it lists any tool or MCP server, the process is killed and the call exits 1. It writes `--out` exactly as a llama reply would be written. `--engine local|standin|auto` forces a route.
- On the stand-in route `--max-tokens` is passed to the CLI, a hung CLI is killed after `--standin-timeout-seconds` (default 600), API keys are removed from the child process so it always uses the subscription login, and `--url`, `--health-attempts` and `--health-wait-seconds` are ignored (no health retries).
- The stand-in is paid (the CLI's reported cost per call lands in the `costUsd` column). Each call appends a row to `artifacts/local-ai/standin-ledger.csv` (the columns of `ledger.csv` plus `costUsd` and `totalTokens`), never to the free `ledger.csv`, so the two costs are not mixed. The agent route (`-RecordStandin`) fills `totalTokens` and leaves `promptTokens`, `completionTokens`, `tokensPerSecond` and `costUsd` empty. Free-text fields are CSV-quoted. `check-issue-template` accepts a local-draft pointer to a stand-in row from the last 24 hours the same way as a `ledger.csv` row, and `build-board-stats` reports stand-in rows separately (`standinCalls`, `standinTokens`, `standinCostUsd`).
- Exit code 3 means the switch is off and the Claude Code CLI is unavailable. The caller (main session, `issue-worker` or `docs-writer`) then spawns the `local-ai-standin` agent in the foreground with the same task, brief, inputs and output file, and records it with `local-ai-state.ps1 -RecordStandin -Task -OutFile -Tokens [-Seconds]`. The agent runs on Haiku at low effort, has only Read, Write, Glob and Grep, and writes only under `artifacts/local-ai/out/`.
- Exit code 4 means the switch is off and the CLI failed on a login or usage-limit problem; the agent fallback does not apply, and the cause (login, limit) is fixed first.
- The batch scripts (`score-issues`, `classify-issues`, historian, archaeology, consolidate and `history-sections`) work through the stand-in automatically and stop the whole run on exit code 3 or 4. The audit's `tools/ai/audit/qwen-predraft.ps1` also works through it, but it handles a non-zero exit its own way (per item); it was not changed.
- The routing does not change and the audit rule of §7 still applies: the delegating agent reviews every stand-in draft as it reviews a local-model draft.

This is the same idea as `pr-reviewer`, which stands in for CodeRabbit when CodeRabbit is unavailable or rate-limited (#1447): a paid Claude route behind the same contract, used only while the preferred free one is down. The step-by-step procedure is in the `local-ai-task` skill.

---

## 9. Reviewing this document

Revise this routing when:

- the local AI fails on a task marked 🟢 (demote that task to 🟡 or 🔴);
- the opencode loop bug is confirmed fixed and stable (allows relaxing §6.4);
- the local model changes (a more capable version could absorb roles currently marked 🟡 or 🔴).
