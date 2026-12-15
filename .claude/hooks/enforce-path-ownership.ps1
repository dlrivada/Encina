# PreToolUse hook (Write|Edit|NotebookEdit and Bash|PowerShell), wired in the frontmatter of issue-worker and
# docs-writer with -Agent <name>: a file belongs to the specialist that owns its kind, and the other agents
# delegate it (#1181; categories in _repo-paths.ps1, Get-PathCategory).
#
# Wired twice, deliberately (#1345 review, minor 3): once per-agent in frontmatter with an explicit -Agent
# <name> (the fallback used when the hook input carries no agent_type at all, i.e. the call is that agent's
# own, not a nested agent's), and once project-wide in .claude/settings.json with no -Agent, so $Agent comes
# entirely from the hook input's agent_type. The project-wide instance is what catches a caller with no
# dedicated frontmatter hook of its own (mechanical-fixer, the SPEC-003 audit-stage agents before their own
# frontmatter existed) and the orchestrator (main session), whose calls carry no agent_type at all and so fall
# through to the same stage-artifact and .authors.json rules below. Removing either copy would reopen a gap:
# dropping the frontmatter copy loses the -Agent fallback for an agent's own top-level calls when its own
# tool-call payload happens to omit agent_type; dropping the project-wide copy loses coverage for every caller
# without a dedicated frontmatter hook.
#
#   issue-worker  may not edit documentation (docs/**/*.md except docs/plans/** and docs/knowledge/**, the
#                 images docs pages show, the root README.md, package READMEs and other .md under src/,
#                 CONTRIBUTING.md): spawn docs-writer. The site's code and data under docs/ (*.js, *.html,
#                 *.json, *.yml, ...) are code: the issue-worker edits them and self-reviews them with
#                 adversarial-reviewer. docs/knowledge/** is the issue-worker's own: SPEC-003 DEC-005 has the
#                 closing issue-worker write the per-issue knowledge record and audit result in the same pull
#                 request that closes the issue, because it holds the facts and the audit outcomes of its own
#                 diff; a record is structured data, not prose (#1311).
#                 may not edit changelog.d/**, **/PublicAPI.*.txt, .github/coverage-manifest/**: spawn
#                 mechanical-fixer with the exact lines.
#   docs-writer   allowlist: documentation, docs/knowledge/** (keeps access so it can still fix a record while
#                 writing the destination page that cites it), README.md and CONTRIBUTING.md anywhere
#                 (.github/**/README.md included), changelog.d/** (fragments the brief asks for) and
#                 artifacts/** (its issue files); never .claude/**. Everything else (src/, tests/, build files,
#                 docs/ site code and data) is denied: spawn mechanical-fixer for an already-decided edit,
#                 otherwise report it.
#   the six SPEC-003 audit-stage agents (issue-archivist, issue-auditor, test-auditor, audit-verifier,
#                 docs-reviewer in audit mode, remediation-drafter; #1345, #1572) each write ONLY their own
#                 stage artifact under artifacts/knowledge/stages/, as tools/ai/audit/pipeline.json assigns it —
#                 never another stage's file, and never src/, tests/, docs/ or .claude/. issue-archivist also
#                 owns the knowledge record under artifacts/knowledge/issues/; remediation-drafter also owns the
#                 open audit's drafts, the MAIN checkout's artifacts/knowledge/remediation/<n>-*.md, which every
#                 other caller (the orchestrator included) is denied (#1572). The stage-ownership check below runs for
#                 EVERY caller, not only these five, so the orchestrator (main session) and any other agent
#                 are denied from writing a stage artifact too — closing the gap that let a coordinator
#                 fabricate a stage's outcome. A successful write records its author in the sidecar
#                 artifacts/knowledge/stages/.authors.json, which audit-commit-stage.ps1 checks before
#                 committing.
#                 Several audits may be open at once (#2234; artifacts/knowledge/open-audits/<n>.json, read
#                 through _open-audits.ps1). Ownership is then per audit too: inside an open audit's worktree
#                 (stage artifacts, knowledge record, coverage scratch) and for its drafts, a stage agent writes
#                 only into the audit its spawn prompt names (the one wia-<n> of the first user message of its own
#                 transcript), so the agent of audit A cannot write, and therefore cannot get committed, audit B's
#                 files. A transcript that cannot be read denies the write while more than one audit is open.
#                 test-auditor and audit-verifier also share one more allowance (#1523): both may write under
#                 artifacts/audit/coverage/** — ephemeral `dotnet test --collect "XPlat Code Coverage"` output,
#                 git-ignored scratch, never a stage artifact — because test-auditor.md's own Method (step 1)
#                 tells it to run coverage with `--results-directory <wt>\artifacts\audit\coverage\<flag>`, and
#                 audit-verifier re-measures the same coverage into its own `verify-<flag>` subdirectories to
#                 check tests.md's numbers without trusting them. Before #1523 the hook denied this path
#                 outright for both agents (the single-owner elseif below let through only each agent's own
#                 stage artifact and, for issue-archivist, the knowledge record), forcing test-auditor to
#                 improvise a session scratch directory outside the repository during audit #18. No other path
#                 under artifacts/ gains anything from this exception: it is scoped to these two agents and this
#                 one prefix, not a broad artifacts/** allowance.
#   site-steward  (#1382) writes ONLY under artifacts/site-health/** (its own report and the issue/comment
#                 drafts the site-health skill prepares); everything else in the repository is denied, because
#                 the agent is read-only on the repository (it never fixes a broken workflow itself: a failing
#                 publisher goes to ci-diagnoser).
#   decision-extractor (#2470) writes ONLY artifacts/decisions/<issue>.md (its decision register);
#                 everything else in the repository is denied, the agent is read-only.
#   design-architect (#5158) writes ONLY artifacts/design/<issue>.md or artifacts/design/<issue>-<slug>.md
#                 (<issue> digits; its design document); everything else in the repository is denied, the agent
#                 never edits docs/architecture/adr or docs/plans.
#   security-reviewer (#5158) writes NOTHING inside the repository (any Write/Edit or shell write target there is
#                 denied, and a shell write target it cannot resolve is denied too, fail closed); read-only
#                 commands stay allowed. Writes outside the repository (scratchpad) are not restricted.
#   researcher    (#5173) the same as security-reviewer: writes NOTHING inside the repository, fail closed on an
#                 unresolved shell write target; its report is its final message.
#   pr-reviewer  (#1447) writes ONLY under artifacts/pr-review/** (its own review of one published PR);
#                 everything else in the repository is denied, because the agent is read-only on the
#                 repository (it never posts to GitHub itself: the orchestrator posts its report as a PR
#                 review).
#   local-ai-standin  (#1593) writes ONLY under artifacts/local-ai/out/** (main checkout or a worktree), the
#                 drafting stand-in for the local model while it is switched off; its ledger row is the caller's.
#   others        not restricted (mechanical-fixer is the delegate).
#
# docs/plans/** stays with the issue-worker: an implementation plan is an issue-scoped working document
# produced with the implementation-plan prompt, not published documentation.
#
# The rule applies to the agent named by -Agent; when the hook input names a different agent_type (a nested
# agent that inherited the hook), the call is allowed, since that agent has its own hooks. Paths outside the
# project are allowed, except that the six audit-stage agents may not write under ~/.claude/projects (their own
# transcripts, which the #2234 binding reads), nor to an unresolvable or \\?\, \\.\, UNC path (#2244). Known limit:
# a shell write whose target is built with a variable cannot be resolved by Get-ShellWrites and is not checked.
#
# Both the file tools AND shell writes are covered (#1345 review): a Set-Content, Add-Content, Out-File,
# redirection, [IO.File]/[IO.StreamWriter] call, Copy-Item/Move-Item or their Bash equivalents (cp, mv, touch,
# tee, >, >>) that targets a stage artifact bypasses the ownership rule exactly like a Write/Edit call would,
# and block-main-checkout-writes.ps1's "Edit tool only for source files" rule explicitly excludes `artifacts/`
# (its own Test-RepoFile), so nothing else stood in the way of a stage agent using its own Bash/PowerShell tool
# to fabricate another stage's file. Every write target Get-ShellWrites (_write-targets.ps1) recognises is
# checked the same way as a Write/Edit target.
#
# git itself is also a bypass vector (#1345 review), closed two ways:
#   - `git checkout <rev> -- <path>` / `git restore <path>` can overwrite a stage artifact's working-tree
#     content without going through any tool this hook otherwise inspects; every path Get-ShellWrites resolves
#     for those verbs (`.Git[].Paths`) goes through the same Test-PathOwnership check as a Write/Edit target.
#   - `git commit` / `git apply` / `git am`, run directly instead of through tools/ai/audit/audit-commit-stage.ps1
#     (which alone checks the .authors.json sidecar), would let anyone commit a fabricated stage artifact, or
#     apply a patch whose content this analysis cannot inspect. Since that script has no legitimate reason to
#     be reached any other way inside an open audit's own worktree
#     (`.claude/worktrees/wia-<n>`), those three verbs are denied outright there for every caller when they are
#     the command's own top-level git invocation (not when they run inside a `pwsh -File` script this hook does
#     not execute) — fail-closed, per AGENTS.md §3, rather than trying to parse patch content.
#   - `.authors.json` itself: its only legitimate writer is this hook's own Set-Content call below, never a
#     tool call, so a direct Write/Edit/shell-write to it is always denied, including for the orchestrator
#     (previously it fell through to the default allow, since it names no pipeline.stages entry).
#
# #1374: the hook is wired twice on purpose (see above), so two of its own instances can update the sidecar
# concurrently for the same tool call. Their read-modify-write on .authors.json is serialized with a named
# System.Threading.Mutex derived from the sidecar's full path (a hex SHA-256 of the lower-cased path, so it is
# stable across processes and short enough for a kernel object name), WaitOne with a 5-second timeout; a
# timeout denies the write (exit 2) rather than racing the other instance. The write itself is atomic: the
# updated JSON goes to a per-process temp file next to the sidecar, then [System.IO.File]::Move(...,
# overwrite: true) replaces the sidecar in one filesystem operation, so a reader never observes a half-written
# or concatenated file. A sidecar that exists but fails to parse as a single JSON object denies the write
# (fail closed, AGENTS.md §3) with the parse error and the repair instruction ("run
# tools/ai/audit/audit-stage.ps1 -RepairAuthors from the main checkout") instead of being silently swallowed
# and masking the real cause, as it did before #1374.
#
# Exit code 2 blocks the call and shows stderr to Claude; any other failure of the hook itself allows the call,
# except two that deny instead: the authorship-sidecar write above (#1374), and open-audit state that cannot be
# loaded (_open-audits.ps1 missing, open-audits/ unlistable or a state file unreadable, #2234), which denies every
# write under a wia-<n> worktree, every stage artifact and every remediation draft.

param([string]$Agent)

$ErrorActionPreference = 'Stop'

try {
    . (Join-Path $PSScriptRoot '_command-text.ps1')
    . (Join-Path $PSScriptRoot '_repo-paths.ps1')
    . (Join-Path $PSScriptRoot '_write-targets.ps1')

    . (Join-Path $PSScriptRoot '_read-payload.ps1')
    $payload = Read-HookStdin | ConvertFrom-Json
    $tool = [string]$payload.tool_name
    if ($tool -notin 'Write', 'Edit', 'MultiEdit', 'NotebookEdit', 'Bash', 'PowerShell') { exit 0 }

    # agent_id/agent_type: present for a subagent's own tool call, absent for the main session's
    # (https://code.claude.com/docs/en/hooks.md, https://code.claude.com/docs/en/sub-agents.md). A missing
    # $caller falls back to -Agent (this frontmatter hook's own agent); a different, non-empty $caller (a
    # nested agent that inherited the hook) is a mismatch: that agent has its own hooks, so the call is let
    # through here.
    $caller = [string]$payload.agent_type
    if ([string]::IsNullOrWhiteSpace($Agent)) { $Agent = $caller }
    elseif (-not [string]::IsNullOrWhiteSpace($caller) -and $caller -ne $Agent) { exit 0 }

    $projectDir = [string]$env:CLAUDE_PROJECT_DIR
    if ([string]::IsNullOrWhiteSpace($projectDir)) { exit 0 }
    $layout = Get-RepoLayout $projectDir
    if ($null -eq $layout) { exit 0 }

    $cwd = if ($payload.cwd) { [string]$payload.cwd } else { (Get-Location).Path }

    # A short, stable, filesystem-independent name for a named Mutex guarding $Path: a hex SHA-256 of the
    # lower-cased full path (#1374), so two hook processes racing on the very same sidecar always compute the
    # same mutex name regardless of case differences the filesystem itself ignores.
    function Get-PathLockName([string]$Path) {
        $bytes = [System.Text.Encoding]::UTF8.GetBytes($Path.ToLowerInvariant())
        $hash = [System.Security.Cryptography.SHA256]::HashData($bytes)
        $hex = -join ($hash | ForEach-Object { $_.ToString('x2') })
        return "Local\Encina.AuthorsSidecar.$hex"
    }

    # Records $Agent as the last writer of $Stage in $Root's authorship sidecar (#1374). Serializes the
    # read-modify-write across every concurrent instance of this hook with a named Mutex (5-second timeout),
    # writes atomically (temp file next to the sidecar, then an overwriting File.Move), and fails closed: a
    # lock timeout, an unparseable existing sidecar, or any other exception returns $false (denying the write
    # that triggered it) with the reason on stderr, instead of silently doing nothing as the previous
    # `catch { }` did. An existing sidecar that is not a single JSON object is reported with the exact parse
    # error and the sanctioned repair command, never masked.
    function Set-StageAuthor([string]$Root, [string]$Stage, [string]$Agent) {
        $mutex = $null
        $acquired = $false
        $tempPath = $null
        try {
            $authorsPath = Join-Path $Root 'artifacts\knowledge\stages\.authors.json'
            $mutex = [System.Threading.Mutex]::new($false, (Get-PathLockName $authorsPath))
            try { $acquired = $mutex.WaitOne(5000) }
            catch [System.Threading.AbandonedMutexException] { $acquired = $true }
            if (-not $acquired) {
                [Console]::Error.WriteLine("Blocked: could not acquire the lock on 'artifacts/knowledge/stages/.authors.json' within 5 seconds (another hook instance may be stuck); the '$Stage' stage authorship was not recorded (#1374).")
                return $false
            }

            $authors = @{}
            if (Test-Path -LiteralPath $authorsPath) {
                $raw = Get-Content -LiteralPath $authorsPath -Raw
                if (-not [string]::IsNullOrWhiteSpace($raw)) {
                    try {
                        $parsed = $raw | ConvertFrom-Json -AsHashtable
                        if ($null -ne $parsed) { $authors = $parsed }
                    }
                    catch {
                        [Console]::Error.WriteLine("Blocked: 'artifacts/knowledge/stages/.authors.json' is not valid JSON ($($_.Exception.Message)); run 'pwsh -NoProfile -File tools/ai/audit/audit-stage.ps1 -RepairAuthors -Issue <n>' from the main checkout to repair it, then have $Agent re-write the '$Stage' stage artifact (#1374).")
                        return $false
                    }
                }
            }

            $authors[$Stage] = @{ agent = $Agent; utc = [DateTime]::UtcNow.ToString('yyyy-MM-ddTHH:mm:ssZ') }
            $dir = Split-Path -Parent $authorsPath
            New-Item -ItemType Directory -Force $dir | Out-Null
            $tempPath = Join-Path $dir ".authors.json.$PID.$([guid]::NewGuid().ToString('N')).tmp"
            ($authors | ConvertTo-Json -Depth 5) | Set-Content -LiteralPath $tempPath -Encoding utf8
            [System.IO.File]::Move($tempPath, $authorsPath, $true)
            $tempPath = $null
            return $true
        }
        catch {
            [Console]::Error.WriteLine("Blocked: could not record authorship for the '$Stage' stage in artifacts/knowledge/stages/.authors.json: $($_.Exception.Message) (#1374).")
            return $false
        }
        finally {
            # A leftover temp file means the move never completed (Move throws before renaming, e.g. the
            # destination is locked by an antivirus scan or another process): clean it up so a failed write
            # never leaves a stray '.authors.json.<pid>.<guid>.tmp' behind in a directory that gets committed.
            if ($null -ne $tempPath -and (Test-Path -LiteralPath $tempPath)) { Remove-Item -LiteralPath $tempPath -Force -ErrorAction SilentlyContinue }
            if ($acquired) { $mutex.ReleaseMutex() }
            if ($null -ne $mutex) { $mutex.Dispose() }
        }
    }

    # #1572, #2234: the open SPEC-003 audits of the MAIN checkout (artifacts/knowledge/open-audits/<n>.json, plus a
    # pre-#2234 current-audit.json the scripts have not converted yet; _open-audits.ps1), read once per hook run.
    # A state file that exists but cannot be read makes every rule that needs the open audits fail closed
    # (AGENTS.md section 3).
    # PR #2243 review: a failure to load the helper or to enumerate open-audits/ must not reach the hook's global
    # catch (which allows the call): it is recorded as one more unreadable entry, so every audit path (stage
    # artifacts, drafts, and anything under a wia-<n> worktree) is denied below, as audit-stage-guard.ps1 denies
    # the spawn (fail closed). Writes outside the audit paths are not affected.
    $script:OpenAuditsLoadError = $null
    try { . (Join-Path $PSScriptRoot '_open-audits.ps1') }
    catch { $script:OpenAuditsLoadError = "the helper _open-audits.ps1 cannot be loaded ($($_.Exception.Message))" }
    $script:OpenAudits = $null
    function Get-OpenAuditState {
        if ($null -eq $script:OpenAudits) {
            if ($null -eq $script:OpenAuditsLoadError) {
                try { $script:OpenAudits = Get-HookOpenAudits $layout.MainRoot }
                catch { $script:OpenAuditsLoadError = "artifacts/knowledge/open-audits/ cannot be read ($($_.Exception.Message))" }
            }
            if ($null -ne $script:OpenAuditsLoadError) {
                $script:OpenAudits = [pscustomobject]@{ Audits = @(); Unreadable = @($script:OpenAuditsLoadError) }
            }
        }
        return $script:OpenAudits
    }

    # #1763: the pipeline file that assigns the stage artifacts of the tree at $Root. A delta audit (its state file
    # has `mode = 'delta'`) runs tools/ai/audit/pipeline-delta.json in ITS OWN worktree, so its stage files
    # (docs.md, tests.md, remediation.md, verification.md) belong to the agents that file assigns; any other tree
    # keeps pipeline.json. An unreadable state file: $null, and the caller denies the stage write (fail closed).
    function Get-StagePipelineFileName([string]$Root) {
        $state = Get-OpenAuditState
        if ($state.Unreadable.Count -gt 0) { return $null }
        $audit = Get-HookAuditByWorktree $state.Audits $Root
        if ($null -ne $audit -and $null -ne $audit.PSObject.Properties['mode'] -and [string]$audit.mode -eq 'delta') { return 'pipeline-delta.json' }
        return 'pipeline.json'
    }

    # #2234: with several audits open, an audit-stage agent writes only into the audit it was spawned for. The
    # audit is the one wia-<n> its spawn prompt names (Get-SpawnPromptWiaNumbers reads the first user message of
    # the agent's own transcript; audit-stage-guard.ps1 allowed that spawn only for exactly one open wia-<n>). An
    # agent whose prompt names another audit, or whose transcript cannot be read while more than one audit is
    # open, is denied (fail closed); with a single open audit there is no other audit to confuse it with.
    $script:SpawnWia = $null
    $script:SpawnWiaRead = $false
    function Test-AuditBinding([string]$Issue, [string]$Relative) {
        if (-not $script:SpawnWiaRead) { $script:SpawnWiaRead = $true; $script:SpawnWia = Get-SpawnPromptWiaNumbers $payload }
        $state = Get-OpenAuditState
        if ($null -eq $script:SpawnWia) {
            if (@($state.Audits).Count -le 1) { return $true }
            [Console]::Error.WriteLine("Blocked: '$Relative' belongs to the open SPEC-003 audit #$Issue, but $Agent's own transcript (its spawn prompt) cannot be read, so it cannot be told which of the $(@($state.Audits).Count) open audits it was spawned for (#2234, fail closed).")
            return $false
        }
        if ($script:SpawnWia.Count -eq 1 -and $script:SpawnWia[0] -eq $Issue) { return $true }
        $named = if ($script:SpawnWia.Count -gt 0) { 'wia-' + ($script:SpawnWia -join ', wia-') } else { 'no audit worktree' }
        [Console]::Error.WriteLine("Blocked: '$Relative' belongs to the open SPEC-003 audit #$Issue (wia-$Issue), but this $Agent was spawned for $named; a stage agent writes only into its own audit (#2234).")
        return $false
    }

    # The open audit whose worktree is $Root, when this caller is an audit-stage agent writing there; Test-PathOwnership
    # checks the binding for it. $null when $Root is no open audit's worktree.
    function Get-BoundAudit([string]$Root) {
        $state = Get-OpenAuditState
        if ($state.Unreadable.Count -gt 0) { return $null }
        return (Get-HookAuditByWorktree $state.Audits $Root)
    }

    # Checks one resolved absolute path against every ownership rule. Returns $true (allowed) or $false
    # (blocked; the reason is already on stderr). A path outside the project is always allowed.
    function Test-PathOwnership([string]$Full) {
        # #2244: the transcript folder (~/.claude/projects/**) is outside the project, so the "outside the project"
        # allow would let an audit-stage agent rewrite its own transcript, the first user message
        # Get-SpawnPromptWiaNumbers trusts for the #2234 per-audit binding. Denied to the six audit-stage agents,
        # before that allow; no other caller changes.
        if ($Agent -in 'issue-archivist', 'issue-auditor', 'test-auditor', 'audit-verifier', 'docs-reviewer', 'remediation-drafter') {
            # Fail closed on a path that cannot be resolved (Get-FullPath returns $null past 400 characters) and on
            # the \\?\, \\.\ and UNC forms, which GetFullPath leaves unchanged and so would evade the prefix test.
            if ([string]::IsNullOrWhiteSpace($Full) -or $Full.StartsWith('\\') -or $Full.StartsWith('//')) {
                [Console]::Error.WriteLine("Blocked: $Agent may not write to a path that cannot be resolved or that uses a \\?\, \\.\ or UNC form ('$Full'), because it could reach the Claude Code transcript folder that the per-audit binding reads (#2244, #2234, fail closed).")
                return $false
            }
            $homeDir = [Environment]::GetFolderPath('UserProfile')
            if (-not [string]::IsNullOrWhiteSpace($homeDir)) {
                $transcriptRoot = ([System.IO.Path]::GetFullPath((Join-Path (Join-Path $homeDir '.claude') 'projects'))).TrimEnd('\', '/')
                try { $fullNorm = ([System.IO.Path]::GetFullPath($Full)).TrimEnd('\', '/') }
                catch {
                    [Console]::Error.WriteLine("Blocked: $Agent may not write to '$Full', which cannot be normalised ($($_.Exception.Message)); it could reach the Claude Code transcript folder (#2244, #2234, fail closed).")
                    return $false
                }
                if ($fullNorm.Equals($transcriptRoot, [StringComparison]::OrdinalIgnoreCase) -or
                    $fullNorm.StartsWith($transcriptRoot + '\', [StringComparison]::OrdinalIgnoreCase) -or
                    $fullNorm.StartsWith($transcriptRoot + '/', [StringComparison]::OrdinalIgnoreCase)) {
                    [Console]::Error.WriteLine("Blocked: '$Full' is under the Claude Code transcript folder (~/.claude/projects), which holds this $Agent's own spawn prompt; an audit-stage agent may not write there, because the per-audit binding reads that prompt (#2244, #2234).")
                    return $false
                }
            }
        }

        # #5158: security-reviewer is read-only on the whole repository and reads untrusted pull request content, so
        # a write target it cannot resolve (a variable path, past 400 characters, a \\?\, \\.\ or UNC form) is denied
        # rather than assumed to be outside the repository (fail closed). Known targets outside the repository
        # (scratchpad) stay allowed, as for every other read-only agent.
        if ($Agent -cin 'security-reviewer', 'researcher' -and ([string]::IsNullOrWhiteSpace($Full) -or $Full.StartsWith('\\') -or $Full.StartsWith('//'))) {
            [Console]::Error.WriteLine("Blocked: $Agent may not write to a path that cannot be resolved or that uses a \\?\, \\.\ or UNC form ('$Full'), because it could be inside the repository, which this agent never writes (#5158, fail closed).")
            return $false
        }

        $location = Get-RepoLocation $Full $layout
        if ($null -eq $location) { return $true }

        $relative = $location.Relative
        $category = Get-PathCategory $relative

        # #2234, PR #2243 review: while the open-audit state cannot be read (a state file, the open-audits/ folder or
        # the helper itself), nobody can tell which audit a wia-<n> worktree belongs to or who owns its files: every
        # write under an audit worktree is denied, for every caller (fail closed).
        if ($location.InWorktree -and (Split-Path -Leaf $location.Root) -match '^wia-\d+$') {
            $wiaState = Get-OpenAuditState
            if ($wiaState.Unreadable.Count -gt 0) {
                [Console]::Error.WriteLine("Blocked: '$relative' is in the audit worktree $(Split-Path -Leaf $location.Root), but the open-audit state cannot be read ($($wiaState.Unreadable -join '; ')), so its owner cannot be decided; repair it first (#2234, fail closed).")
                return $false
            }
        }

        # #1345 review: the authorship sidecar has exactly one legitimate writer — this hook's own Set-Content
        # call below, invoked directly by the hook process, never through a Write/Edit/shell tool call. Denied
        # unconditionally, including for the orchestrator (an empty $Agent), which would otherwise fall through
        # every rule below to the default allow, since '.authors.json' names no pipeline.stages entry.
        if ($relative -match '(?i)^artifacts/knowledge/stages/\.authors\.json$') {
            [Console]::Error.WriteLine("Blocked: '$relative' is the stage-authorship sidecar, written only by enforce-path-ownership.ps1 itself when it allows a stage-artifact write; no tool call may write it directly, including the orchestrator (#1345 review).")
            return $false
        }

        # #1466: the same treatment as .authors.json above, for the same reason. The rerun-archivist marker's
        # only legitimate writers are tools/ai/audit/audit-done.ps1 (creates it, #1457) and
        # tools/ai/audit/audit-commit-stage.ps1 (removes it, #1457/#1466) — both acting from inside their own
        # script text, which this analysis never inspects (Get-ShellWrites sees only the literal top-level
        # command, e.g. `pwsh -File tools/ai/audit/audit-done.ps1`, not the Set-Content/Remove-Item calls
        # inside that file), so denying every DIRECT Write/Edit/shell-write to the marker here never blocks
        # either script's own internal write; it only closes the gap that let any other caller fabricate the
        # marker (e.g. with a literal Set-Content call) and force an out-of-order archivist re-spawn.
        if ($relative -match '(?i)^artifacts/knowledge/stages/\.rerun-archivist$') {
            [Console]::Error.WriteLine("Blocked: '$relative' is the audit rerun-archivist marker, created only by tools/ai/audit/audit-done.ps1 and removed only by tools/ai/audit/audit-commit-stage.ps1 (both from inside their own script text); no tool call may write it directly, including the orchestrator (#1466).")
            return $false
        }

        # #1345 fabrication gap: a SPEC-003 audit-stage artifact (artifacts/knowledge/stages/<file>) may be
        # written ONLY by the agent tools/ai/audit/pipeline.json assigns to that stage — never the orchestrator
        # (main session, an empty/absent $Agent) and never a different agent, so a coordinator or a wrong stage
        # cannot fabricate another stage's outcome. This runs for every caller (not only the audit-stage agents
        # below), because the gap is exactly a caller OTHER than the assigned agent writing the file. Every stage
        # has an agent since #1572 (the remediation stage's is remediation-drafter). The one exception, by
        # construction rather than by name here: stages/lessons.md is not a pipeline.stages entry (the
        # orchestrator fills its "Applied:" lines with the Write/Edit tool, so it must reach the default allow at
        # the end of this function).
        # Matched case-insensitively: the filesystem this project runs on is case-insensitive, so
        # 'Artifacts\Knowledge\Stages\code.md' resolves to the very same on-disk file as
        # 'artifacts/knowledge/stages/code.md' and must not evade this check by casing alone.
        $stageArtifactMatch = [regex]::Match($relative, '^artifacts/knowledge/stages/(?<file>[^/]+)$', [System.Text.RegularExpressions.RegexOptions]::IgnoreCase)
        if ($stageArtifactMatch.Success) {
            $pipelineFileName = Get-StagePipelineFileName $location.Root
            if ($null -eq $pipelineFileName) {
                [Console]::Error.WriteLine("Blocked: '$relative' is under artifacts/knowledge/stages/, but an open-audit state file under artifacts/knowledge/ (open-audits/<n>.json or current-audit.json) cannot be read, so it cannot be decided whether this tree's audit is a delta audit (pipeline-delta.json) or a full one (pipeline.json); repair it first (#1763, #2234, fail closed).")
                return $false
            }
            $pipelinePath = Join-Path $location.Root ('tools\ai\audit\' + $pipelineFileName)
            # #1572 review: a missing or unreadable pipeline.json must not fall through to the default allow --
            # nobody may write a stage artifact whose owner cannot be decided (fail closed, AGENTS.md §3).
            $pipeline = $null
            if (Test-Path -LiteralPath $pipelinePath) {
                try { $pipeline = Get-Content -LiteralPath $pipelinePath -Raw | ConvertFrom-Json -ErrorAction Stop }
                catch { $pipeline = $null }
            }
            if ($null -eq $pipeline -or $null -eq $pipeline.stages) {
                [Console]::Error.WriteLine("Blocked: '$relative' is under artifacts/knowledge/stages/, but $pipelinePath is missing or cannot be parsed, so the stage's owner cannot be decided; repair pipeline.json first (#1572, fail closed).")
                return $false
            }
            $stageDef = if ($null -ne $pipeline) { @($pipeline.stages) | Where-Object { $_.artifact -ieq $stageArtifactMatch.Groups['file'].Value } | Select-Object -First 1 } else { $null }
            if ($null -ne $stageDef) {
                $expectedAgent = [string]$stageDef.agent
                $callerLabel = if ([string]::IsNullOrWhiteSpace($Agent)) { 'the orchestrator (main session)' } else { $Agent }
                if ($Agent -ne $expectedAgent) {
                    [Console]::Error.WriteLine("Blocked: '$relative' is the '$($stageDef.stage)' stage artifact, owned by $expectedAgent (tools/ai/audit/pipeline.json); $callerLabel may not write it (#1345: a stage artifact is written only by the agent the pipeline assigns to that stage — this closes the gap that let a coordinator fabricate a stage's outcome).")
                    return $false
                }
                # #2234: the assigned agent of the right stage, but of WHICH audit: only the one it was spawned for.
                $boundAudit = Get-BoundAudit $location.Root
                if ($null -ne $boundAudit -and -not (Test-AuditBinding ([string]$boundAudit.issue) $relative)) { return $false }
                # Allowed: record authorship in the sidecar so audit-commit-stage.ps1 can refuse to commit a
                # stage whose last recorded writer does not match the agent pipeline.json assigns to it.
                # #1374: this hook runs twice concurrently for the same tool call (see header comment), so the
                # read-modify-write below is serialized with a named mutex and written atomically via a
                # temp-file-and-move, and any failure (lock timeout, unparseable sidecar, anything else) DENIES
                # the write instead of silently allowing it — a swallowed failure here previously masked a
                # corrupted sidecar as "no recorded author" downstream (#1374).
                if (-not (Set-StageAuthor $location.Root $stageDef.stage $Agent)) { return $false }
                return $true
            }
            # $stageArtifactMatch succeeded but the file names no pipeline.stages entry (e.g. lessons.md): not
            # covered by this gap-closing check; the rules below (and the default allow for the orchestrator) apply.
        }

        # #1572: an open audit's remediation drafts (the MAIN checkout's artifacts/knowledge/remediation/<n>-*.md,
        # <n> any open audit, #2234) belong to remediation-drafter alone (of that audit), for the
        # same reason a stage artifact belongs to its agent: no other caller, the orchestrator included, may write
        # or rewrite a draft the verifier will judge. The script's own _input-<n>-*/_manifest-<n>.json files start
        # with '_' and are not drafts; another audit's drafts are not covered. The dry-run sandbox's drafts and
        # stage-file preview (_dryrun-<n>/<n>-*.md, _dryrun-<n>/remediation.md, #1540) follow the same rule, so a
        # dry run can be completed by the drafter too. An unreadable open-audit state file fails closed: nobody may
        # write any draft until it is repaired.
        if (-not $location.InWorktree -and $relative -match '(?i)^artifacts/knowledge/remediation/(?:_dryrun-(?<n>\d+)/(?:\d+-[^/]+\.md|remediation\.md)|(?<n>\d+)-[^/]+\.md)$') {
            $draftIssue = $Matches['n']
            $state = Get-OpenAuditState
            if ($state.Unreadable.Count -gt 0) {
                [Console]::Error.WriteLine("Blocked: '$relative' looks like a SPEC-003 remediation draft, but the open-audit state cannot be read ($($state.Unreadable -join ', ') under artifacts/knowledge/), so its owner cannot be decided; repair it first (#1572, #2234, fail closed).")
                return $false
            }
            if ($null -ne (Get-HookAuditByIssue $state.Audits $draftIssue)) {
                if ($Agent -ne 'remediation-drafter') {
                    $callerLabel = if ([string]::IsNullOrWhiteSpace($Agent)) { 'the orchestrator (main session)' } else { $Agent }
                    [Console]::Error.WriteLine("Blocked: '$relative' is a remediation draft of the open SPEC-003 audit (#$draftIssue), owned by remediation-drafter (#1572); $callerLabel may not write it. Re-spawn remediation-drafter with the correction instead.")
                    return $false
                }
                # #2234: the drafter of audit A may not write audit B's drafts.
                return (Test-AuditBinding $draftIssue $relative)
            }
        }

        if ($Agent -eq 'issue-worker') {
            if ($category -eq 'docs') {
                [Console]::Error.WriteLine("Blocked: '$relative' is documentation, which docs-writer owns (#1181; .claude/agents/issue-worker.md, Delegation). Spawn docs-writer in the foreground on this worktree with the facts and decisions the page needs, and make no edits to it yourself. docs/plans/** and docs/knowledge/** are the only documentation an issue-worker writes (the latter per SPEC-003 DEC-005, #1311).")
                return $false
            }
            if ($category -in 'changelog', 'publicapi', 'manifest') {
                $kind = @{ changelog = 'a changelog fragment'; publicapi = 'a PublicAPI file'; manifest = 'a coverage manifest' }[$category]
                [Console]::Error.WriteLine("Blocked: '$relative' is $kind; these already-decided edits belong to mechanical-fixer (#1181; .claude/agents/issue-worker.md, Delegation). Spawn mechanical-fixer in the foreground on this worktree with the exact lines to add or change, and make no edits until it returns.")
                return $false
            }
        }
        elseif ($Agent -eq 'docs-writer') {
            $allowed = $relative -notmatch '^\.claude(/|$)' -and (
                $category -in 'docs', 'knowledge', 'changelog' -or
                $relative -match '(^|/)README\.md$' -or
                $relative -match '(^|/)CONTRIBUTING\.md$' -or
                $relative -match '^artifacts/')
            if (-not $allowed) {
                [Console]::Error.WriteLine("Blocked: docs-writer edits only documentation (docs/**/*.md and the images they show, READMEs, CONTRIBUTING.md), changelog fragments and its artifacts/ files; '$relative' is not one of them (#1181; .claude/agents/docs-writer.md, Delegation). Code, tests, .claude/, build files and the site's code and data under docs/ (*.js, *.html, *.json, *.yml such as docs/_config.yml) belong to others: spawn mechanical-fixer for an already-decided edit; otherwise list the change in your report for the orchestrator.")
                return $false
            }
        }
        elseif ($Agent -in 'issue-archivist', 'issue-auditor', 'test-auditor', 'audit-verifier', 'docs-reviewer', 'remediation-drafter') {
            # A write to its own stage artifact already returned above (the stage-ownership check runs for every
            # caller before this branch), and so did remediation-drafter's write to an open-audit draft (#1572).
            # What is left to allow here is issue-archivist's knowledge record and, for
            # test-auditor/audit-verifier only, their shared coverage-scratch prefix (#1523); anything else
            # under artifacts/knowledge/stages/ that names no pipeline stage (e.g. lessons.md) or that lies
            # outside artifacts/knowledge/ entirely is denied for these single-owner roles.
            # #2234: inside an open audit's worktree, only into the audit this agent was spawned for.
            $ownAudit = Get-BoundAudit $location.Root
            if ($relative -match '^artifacts/knowledge/issues/[^/]+\.md$') {
                if ($Agent -ne 'issue-archivist') {
                    [Console]::Error.WriteLine("Blocked: the knowledge record ('$relative') belongs to issue-archivist, not $Agent (#1345 single-owner roles).")
                    return $false
                }
                if ($null -ne $ownAudit) { return (Test-AuditBinding ([string]$ownAudit.issue) $relative) }
                return $true
            }
            # #1523: test-auditor writes `dotnet test` coverage results here (test-auditor.md Method step 1);
            # audit-verifier re-measures the same coverage into its own verify-<flag> subdirectories to check
            # tests.md's numbers independently (Method step 5). Git-ignored scratch, not a stage artifact — no
            # other agent, including the other three single-owner roles above, gains anything from this prefix.
            if ($Agent -in 'test-auditor', 'audit-verifier' -and $relative -match '^artifacts/audit/coverage/') {
                if ($null -ne $ownAudit) { return (Test-AuditBinding ([string]$ownAudit.issue) $relative) }
                return $true
            }
            [Console]::Error.WriteLine("Blocked: $Agent writes only its own SPEC-003 audit-stage artifact under artifacts/knowledge/stages/, for issue-archivist the knowledge record under artifacts/knowledge/issues/, for test-auditor/audit-verifier coverage scratch under artifacts/audit/coverage/, and for remediation-drafter the open audit's drafts under the main checkout's artifacts/knowledge/remediation/<n>-*.md (#1345, #1523, #1572); '$relative' is not one of them. This is a single-owner audit-stage role: report anything else to the orchestrator instead of editing it.")
            return $false
        }
        elseif ($Agent -eq 'site-steward') {
            if ($relative -notmatch '^artifacts/site-health/') {
                [Console]::Error.WriteLine("Blocked: site-steward writes only under artifacts/site-health/** (its own report and the issue/comment drafts the site-health skill prepares, #1382); '$relative' is not one of them. It is read-only on the rest of the repository: report anything else to the orchestrator, or hand a failing publisher to ci-diagnoser, instead of editing it.")
                return $false
            }
        }
        elseif ($Agent -eq 'local-ai-standin') {
            if ($relative -notmatch '^artifacts/local-ai/out/') {
                [Console]::Error.WriteLine("Blocked: local-ai-standin writes only the output file under artifacts/local-ai/out/** that its brief names (#1593); '$relative' is not under it. It is a drafting stand-in for the local model: report anything else to the caller instead of editing it.")
                return $false
            }
        }
        elseif ($Agent -eq 'decision-extractor') {
            if ($relative -notmatch '^artifacts/decisions/[^/]+\.md$') {
                [Console]::Error.WriteLine("Blocked: decision-extractor writes only its register file artifacts/decisions/<issue>.md (#2470); '$relative' is not one. It is read-only on the rest of the repository: report anything else to the orchestrator instead of editing it.")
                return $false
            }
        }
        elseif ($Agent -cin 'security-reviewer', 'researcher') {
            [Console]::Error.WriteLine("Blocked: $Agent is read-only on the repository (#5158, #5173); '$relative' is inside it. It writes no repository file at all, reports are its final message: report anything else to the orchestrator instead of editing it.")
            return $false
        }
        elseif ($Agent -eq 'design-architect') {
            if ($relative -notmatch '^artifacts/design/\d+(-[^/]+)?\.md$') {
                [Console]::Error.WriteLine("Blocked: design-architect writes only its design document artifacts/design/<issue>.md or artifacts/design/<issue>-<slug>.md (#5158); '$relative' is not one. It is read-only on the rest of the repository, ADRs and plans included: report anything else to the orchestrator instead of editing it.")
                return $false
            }
        }
        elseif ($Agent -eq 'pr-reviewer') {
            # #3038: the folder itself (`New-Item -ItemType Directory artifacts/pr-review`) is the agent's own
            # tree: a fresh worktree has no git-ignored folders, so the review file cannot be written without it.
            if ($relative -notmatch '^artifacts/pr-review(/|$)') {
                [Console]::Error.WriteLine("Blocked: pr-reviewer writes only under artifacts/pr-review/** (its own review of one published PR, #1447); '$relative' is not one of them. It is read-only on the rest of the repository: report anything else to the orchestrator instead of editing it.")
                return $false
            }
        }

        return $true
    }

    if ($tool -in 'Write', 'Edit', 'MultiEdit', 'NotebookEdit') {
        $target = [string]$payload.tool_input.file_path
        if ([string]::IsNullOrWhiteSpace($target)) { $target = [string]$payload.tool_input.notebook_path }
        if ([string]::IsNullOrWhiteSpace($target)) { exit 0 }
        if (-not (Test-PathOwnership (Get-FullPath $target $cwd))) { exit 2 }
        exit 0
    }

    # Bash/PowerShell: every write target the command contains (Set-Content, redirection, [IO.File] calls,
    # Copy-Item/Move-Item, Bash cp/mv/touch/tee, ...) is checked the same way, so a stage agent cannot reach a
    # stage artifact (or, for issue-worker/docs-writer, a category it does not own) through the shell instead
    # of the Write/Edit tool.
    $command = [string]$payload.tool_input.command
    if ([string]::IsNullOrWhiteSpace($command)) { exit 0 }
    $scan = Get-ShellWrites -Command $command -Bash:($tool -eq 'Bash') -Cwd $cwd
    foreach ($w in $scan.Writes) {
        # #5158, #5173: for security-reviewer and researcher an unresolved target is denied by Test-PathOwnership (fail closed).
        if ($null -eq $w.Full -and $Agent -cnotin 'security-reviewer', 'researcher') { continue }
        if (-not (Test-PathOwnership ([string]$w.Full))) { exit 2 }
    }

    # git as a bypass vector (#1345 review; see the header comment). `checkout <rev> -- <path>` / `restore
    # <path>` can overwrite a stage artifact's content directly: every resolved path goes through the same
    # ownership check. `commit` / `apply` / `am`, run as this command's own top-level git invocation (not
    # inside a `pwsh -File` script this analysis does not execute), are denied outright inside an open audit's
    # worktree (`.claude/worktrees/wia-<n>`) for every caller: neither verb has a legitimate direct use there
    # (tools/ai/audit/audit-commit-stage.ps1 is the only sanctioned committer, and calling it is a `pwsh`
    # command, never a bare `git commit`/`apply`/`am`),
    # and `apply`/`am` can touch file content this text-only analysis cannot inspect, so this fails closed.
    $auditWorktreePattern = '[\\/]\.claude[\\/]worktrees[\\/]wia-\d+(?:[\\/]|$)'
    foreach ($g in $scan.Git) {
        foreach ($p in @($g.Paths)) { if (-not (Test-PathOwnership $p)) { exit 2 } }
        if ($g.Verb -in 'commit', 'apply', 'am' -and $g.Dir -match $auditWorktreePattern) {
            [Console]::Error.WriteLine("Blocked: 'git $($g.Verb)' inside an open audit's worktree ($($g.Dir)) is denied for every caller; only tools/ai/audit/audit-commit-stage.ps1 (which checks the .authors.json sidecar) may commit changes there (#1345 review: a bare git commit/apply/am would bypass the stage-authorship check entirely).")
            exit 2
        }
    }
    exit 0
}
catch {
    # The analysis budget (#3984) denies; every other failure of the hook allows the call.
    if ("$($_.Exception.Message)".StartsWith('ENCINA_HOOK_BUDGET_EXCEEDED', [StringComparison]::Ordinal)) {
        [Console]::Error.WriteLine('Blocked: enforce-path-ownership analysis budget exceeded, so this command cannot be checked. Split it into smaller commands (#3984).')
        exit 2
    }
    exit 0
}
