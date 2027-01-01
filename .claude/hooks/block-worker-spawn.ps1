# PreToolUse hook (Agent), wired in the frontmatter of every agent that may delegate and, with
# -Agent orchestrator, in the project .claude/settings.json: blocks spawning any subagent type outside the
# caller's allowlist (#1181).
#
#   orchestrator      issue-worker, mechanical-fixer, docs-writer, docs-reviewer, adversarial-reviewer,
#                     ci-diagnoser, site-steward, Explore, Plan, claude-code-guide, general-purpose,
#                     issue-archivist, issue-auditor, test-auditor, remediation-drafter (#1572), audit-verifier
#                     (the SPEC-003 audit pipeline's stage agents, #1345 — audit-stage-guard.ps1 enforces which
#                     one, in which order, and for which open audit), local-ai-standin (#1593)
#                     plus, since #5399, the built-ins web-fetch and statusline-setup. web-fetch (read a public page) is
#                     also allowed for issue-worker, docs-writer, design-architect, security-reviewer and ci-diagnoser;
#                     security-reviewer and ci-diagnoser may spawn nothing else. researcher and the audit-pipeline
#                     agents never get it. The `claude` catch-all is denied with its reason; a name that is neither a
#                     project agent nor in the built-in table is denied as "not classified".
#   issue-worker      ci-diagnoser, mechanical-fixer, Explore, adversarial-reviewer (self-review), docs-writer,
#                     docs-reviewer (#1345: the docs stage of the SPEC-003 audit pipeline spawns docs-reviewer
#                     directly, without going through docs-writer), local-ai-standin (#1593), web-fetch (#5399)
#   docs-writer       mechanical-fixer, docs-reviewer (self-review), Explore, local-ai-standin (#1593), web-fetch (#5399)
#   mechanical-fixer  ci-diagnoser, Explore
#   site-steward      ci-diagnoser (#1382): a failing publisher or freshness check goes there for root-causing;
#                     site-steward never diagnoses it itself.
#   pr-reviewer       Explore only (#1447): read-only cross-file research while reviewing a published PR; it
#                     never diagnoses CI, it reviews, so ci-diagnoser is not in its allowlist.
#   issue-archivist, issue-auditor, test-auditor, remediation-drafter, audit-verifier, docs-reviewer,
#   adversarial-reviewer, local-ai-standin, decision-extractor   empty (#1345, #1572, #1593, #2470). Each is either a SPEC-003 audit stage agent (single-owner,
#                     no delegation) or a read-only specialist whose own definition lists no Agent tool; any
#                     spawn they attempt is denied.
#   security-reviewer web-fetch only (#5158, #5399): a read-only reviewer on Opus, spawned by the orchestrator only.
#   ci-diagnoser      web-fetch only (#5399).
#   design-architect  Explore and web-fetch (#5158, #5399): read-only cross-file research while preparing a design; spawned by
#                     the orchestrator only (no worker may spawn it or security-reviewer, so Opus use stays the
#                     orchestrator's decision). A subagent with no allowlist entry of its own (general-purpose, ...)
#                     is denied both before it falls back to the orchestrator list; the main session stays allowed.
#   researcher        empty (#5173): a read-only repository researcher on Sonnet; the orchestrator spawns it, no
#                     worker does (it is not in any worker's list).
#
# The orchestrator (the main session) spawns the specialists and the read-only research agents. It may spawn
# general-purpose for research: whether that agent only reads cannot be enforced here, but
# guard-orchestrator-writes.ps1 treats every subagent other than issue-worker, mechanical-fixer and
# docs-writer like the main session, so a general-purpose agent cannot edit src/ or tests/ either. Any other
# type (claude, plugin agents, ...) is blocked; statusline-setup is the orchestrator's only (#5399).
# No worker spawns another issue-worker (which could recurse and bypass the orchestrator's per-issue worktree
# and brief) or a general-purpose agent (which has no protocol constraints at all). The `tools:` line of each
# agent lists the same types as `Agent(...)`, but Claude Code ignores that list inside a subagent definition
# (it applies only to a main thread started with `claude --agent`), so this hook is the enforcement.
#
# The caller is the hook input's agent_type when it has an allowlist (set for tool calls inside a subagent);
# otherwise the -Agent argument of the command (the frontmatter's agent, or orchestrator in settings.json, so
# an ungoverned subagent gets the orchestrator's list). A caller without an allowlist is not restricted.
# agent_id/agent_type are present for a subagent's own tool call and absent for the main session's
# (https://code.claude.com/docs/en/hooks.md, https://code.claude.com/docs/en/sub-agents.md); an absent
# agent_type falls back to -Agent below, which is how the main session's own PreToolUse Agent call (wired with
# -Agent orchestrator in settings.json) is told apart from a subagent's.
# Inspected: the `subagent_type` of the Agent tool call; missing or empty means the default `general-purpose`
# agent. Exit code 2 blocks the call and shows stderr to Claude; any failure of the hook itself allows the call
# (fail open).

param([string]$Agent)

$ErrorActionPreference = 'Stop'

try {
    . (Join-Path $PSScriptRoot '_read-payload.ps1')
    $payload = Read-HookStdin | ConvertFrom-Json

    $allowlists = @{
        'orchestrator'          = @('issue-worker', 'mechanical-fixer', 'docs-writer', 'docs-reviewer', 'adversarial-reviewer', 'ci-diagnoser', 'site-steward', 'pr-reviewer', 'Explore', 'Plan', 'claude-code-guide', 'general-purpose', 'issue-archivist', 'issue-auditor', 'test-auditor', 'remediation-drafter', 'audit-verifier', 'local-ai-standin', 'decision-extractor', 'security-reviewer', 'design-architect', 'researcher', 'web-fetch', 'statusline-setup')
        'issue-worker'          = @('ci-diagnoser', 'mechanical-fixer', 'Explore', 'adversarial-reviewer', 'docs-writer', 'docs-reviewer', 'local-ai-standin', 'web-fetch')
        'docs-writer'           = @('mechanical-fixer', 'docs-reviewer', 'Explore', 'local-ai-standin', 'web-fetch')
        'mechanical-fixer'      = @('ci-diagnoser', 'Explore')
        'site-steward'          = @('ci-diagnoser')
        'pr-reviewer'           = @('Explore')
        'issue-archivist'       = @()
        'issue-auditor'         = @()
        'test-auditor'          = @()
        'remediation-drafter'   = @()
        'audit-verifier'        = @()
        'docs-reviewer'         = @()
        'adversarial-reviewer'  = @()
        'ci-diagnoser'          = @('web-fetch')
        'local-ai-standin'      = @()
        'decision-extractor'    = @()
        'security-reviewer'     = @('web-fetch')
        'design-architect'      = @('Explore', 'web-fetch')
        'researcher'            = @()
    }

    # #5399: every built-in agent of Claude Code has an explicit decision and a one-line reason. A name that is in
    # neither this table nor an agent definition of the project is "not classified" and is denied with its own message.
    $builtIns = @{
        'Explore'           = @('allow', 'read-only search with no write tools')
        'Plan'              = @('allow', 'read-only planning with no write tools')
        'claude-code-guide' = @('allow', 'answers questions about Claude Code from its documentation, read-only')
        'general-purpose'   = @('allow', 'research agent; guard-orchestrator-writes.ps1 stops it editing src/ and tests/')
        'web-fetch'         = @('allow', 'reads public web pages with a single WebFetch tool and nothing else (#5399)')
        'statusline-setup'  = @('allow', 'edits only the status line setting with Read and Edit (#5399)')
        'claude'            = @('deny', 'a catch-all with every tool, so it would bypass the specialists (#1181)')
    }

    $caller = [string]$payload.agent_type
    # #5158: a subagent without an allowlist entry (general-purpose, ...) must not reach the orchestrator's list
    # through the -Agent fallback below for the two Opus specialists: only the orchestrator spawns them. The main
    # session sends no agent_type and stays allowed.
    if (-not [string]::IsNullOrWhiteSpace($caller) -and -not $allowlists.ContainsKey($caller) -and
        [string]$payload.tool_input.subagent_type -cin 'security-reviewer', 'design-architect', 'researcher', 'statusline-setup') {
        [Console]::Error.WriteLine("Blocked: a '$caller' subagent may not spawn '$($payload.tool_input.subagent_type)': only the orchestrator spawns the Opus specialists, the researcher and statusline-setup (#5158, #5173, #5399; .claude/agents/README.md, Delegation). Report the need to the orchestrator instead.")
        exit 2
    }
    if ([string]::IsNullOrWhiteSpace($caller) -or -not $allowlists.ContainsKey($caller)) { $caller = $Agent }
    if ([string]::IsNullOrWhiteSpace($caller) -or -not $allowlists.ContainsKey($caller)) { exit 0 }
    $allowed = $allowlists[$caller]
    $definition = if ($caller -eq 'orchestrator') { '.claude/agents/README.md, Delegation' } else { ".claude/agents/$caller.md" }
    $instead = if ($caller -eq 'orchestrator') { 'Use the specialist that owns the step.' } else { 'Report the step to the orchestrator instead.' }

    if ($allowed.Count -eq 0) {
        [Console]::Error.WriteLine("Blocked: $caller cannot spawn any subagent - a stage agent or a read-only specialist never delegates (#1345). See $definition. $instead")
        exit 2
    }

    $subagentType = [string]$payload.tool_input.subagent_type
    if ([string]::IsNullOrWhiteSpace($subagentType)) {
        if ($allowed -ccontains 'general-purpose') { exit 0 }
        [Console]::Error.WriteLine("Blocked: a $caller never spawns a general-purpose agent (empty/missing subagent_type). Allowed subagent types: $($allowed -join ', ') (see $definition; #1181). $instead")
        exit 2
    }

    if ($allowed -cnotcontains $subagentType) {
        if ($builtIns.ContainsKey($subagentType) -and $builtIns[$subagentType][0] -eq 'deny') {
            [Console]::Error.WriteLine("Blocked: the built-in agent '$subagentType' is denied: $($builtIns[$subagentType][1]) (see .claude/agents/README.md, Built-in agents). $instead")
            exit 2
        }
        $isClassified = $builtIns.ContainsKey($subagentType) -or $allowlists.ContainsKey($subagentType) -or $allowlists['orchestrator'] -ccontains $subagentType
        if (-not $isClassified) {
            [Console]::Error.WriteLine("Blocked: '$subagentType' is not classified: it is neither a project agent nor a built-in agent with a decision. Tell the maintainer so it gets one in the built-in agents table of block-worker-spawn.ps1 and .claude/agents/README.md (#5399).")
            exit 2
        }
        [Console]::Error.WriteLine("Blocked: a $caller may only spawn these subagent types: $($allowed -join ', ') (see $definition; #1181). '$subagentType' is not one of them. $instead")
        exit 2
    }

    exit 0
}
catch {
    exit 0
}
