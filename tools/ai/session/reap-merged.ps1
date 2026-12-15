param(
    # Without -Execute nothing is deleted: the script prints the decision for every worktree and local branch.
    [switch]$Execute,
    # Caps the number of reaped worktrees/branches of one -Execute run.
    [int]$Limit = [int]::MaxValue,
    [string]$Repo = 'dlrivada/Encina',
    # Any path inside the repository; defaults to the current directory.
    [string]$Root = (Get-Location).Path,
    [string]$BaseRef = 'origin/main',
    # Self-test only: JSON map branch -> pull requests (or "error") instead of the GitHub REST lookup.
    [string]$PrFixture,
    # Writes the decisions as JSON (self-test and tooling).
    [string]$OutJson,
    # Self-test only: a script dot-sourced after the decisions and before the -Execute loop, to simulate a
    # change of state in between.
    [string]$AfterDecisionHook,
    # Self-test only: JSON array of GraphQL pages (totalCount, pageInfo, nodes) instead of the GitHub calls.
    [string]$PagesFixture,
    # Log of reaped items; defaults to artifacts/session/reaper.log of the main checkout.
    [string]$LogPath
)

# Safe reaper for the worktrees and local branches of merged pull requests (#5168). Orchestrator-only.
#
# The repository squash-merges, so a merged branch is never an ancestor of origin/main and "git branch -d"
# refuses it. A branch is reaped (worktree removed without --force, branch deleted by compare-and-delete
# with update-ref) only when ALL hold:
#   - a pull request of that branch, read once for the whole repository through GraphQL (100 per page, about
#     50 calls instead of one per branch; an incomplete read is UNKNOWN and keeps everything), is MERGED, into
#     the base branch, and its head sha equals the local branch tip; each one is confirmed again with one fresh
#     call right before its removal;
#   - no open pull request of the branch exists;
#   - the worktree is clean: no modified, staged or untracked file, no stash on the branch, no file under
#     artifacts/issues or artifacts/decisions, and no local-ai ledger row missing from the main checkout;
#   - it is not the main checkout, the current session's worktree, a locked worktree, a wia-<n> audit
#     worktree or a detached HEAD, and the branch is not main/master.
# Anything else is kept and the reason is printed (fail safe: a lookup failure keeps too).
# Dry run is the default. Exit code 0 in both modes (a worktree that cannot be removed, for example because of
# a Windows file lock, is logged and skipped); exit 2 only when -Execute is refused or the repository is unusable.

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '_session-lib.ps1')

if ($Execute) {
    # block-worker-publish.ps1 does not read script contents, so the script refuses itself from a worker.
    $cwd = (Get-Location).Path
    if ((Test-InsideClaudeWorktrees $cwd) -or (Test-InsideClaudeWorktrees $PSCommandPath)) {
        Write-Host 'REFUSED: -Execute is orchestrator-only; the current directory or this script is inside .claude/worktrees.'
        exit 2
    }
}

try { $worktrees = @(Get-GitWorktrees -Root $Root) }
catch { Write-Host "ERROR: $($_.Exception.Message)"; exit 2 }
$mainPath = $worktrees[0].Path

# The self-test switches replace the real pull request data, so they may only drive deletions in the
# self-test's throwaway repository (it carries the marker file below in its git directory).
if ($Execute -and ($PrFixture -or $PagesFixture -or $AfterDecisionHook)) {
    if (-not (Test-Path -LiteralPath (Join-Path $mainPath '.git\reap-selftest-throwaway'))) {
        Write-Host 'REFUSED: -PrFixture, -PagesFixture and -AfterDecisionHook are self-test switches; -Execute with them is allowed only in the self-test repository.'
        exit 2
    }
}
if (-not $LogPath) { $LogPath = Join-Path $mainPath 'artifacts\session\reaper.log' }

$cur = Invoke-GitText -Path (Get-Location).Path -GitArgs @('rev-parse', '--show-toplevel')
$currentPath = if ($cur.Exit -eq 0) { ConvertTo-NormalPath $cur.Out } else { $null }

function Get-WorkGuard {
    # Checks for unsaved work of a worktree (when -Path is given) and of the branch (stash). Returns
    # @{ Reason; Ignored }; Reason is empty when nothing blocks the removal. Run at decision time and again
    # right before each removal.
    param([string]$Path, [string]$Branch)
    $g = @{ Reason = ''; Ignored = 0 }
    if ($Path) {
        $st = Invoke-GitText -Path $Path -GitArgs @('status', '--porcelain', '--ignored', '--untracked-files=all')
        if ($st.Exit -ne 0) { $g.Reason = 'keep: status failed'; return $g }
        $lines = @($st.Out -split "`n" | Where-Object { $_ })
        $g.Ignored = @($lines | Where-Object { $_ -like '!! *' }).Count
        if (@($lines | Where-Object { $_ -notlike '!! *' }).Count -gt 0) { $g.Reason = 'keep: dirty'; return $g }
        # Ignored but unsaved worker output: follow-up issue drafts and decision registers (any file blocks).
        foreach ($sub in 'artifacts\issues', 'artifacts\decisions') {
            $dir = Join-Path $Path $sub
            if ((Test-Path -LiteralPath $dir) -and @(Get-ChildItem -LiteralPath $dir -Recurse -File -ErrorAction SilentlyContinue).Count -gt 0) {
                $g.Reason = 'keep: issue files'; return $g
            }
        }
        # Local-AI ledger rows (every line after the header) that the main checkout's ledger of the same name
        # does not hold yet: the orchestrator copies them first. Rows already copied do not block.
        $ledgers = Join-Path $Path 'artifacts\local-ai'
        if (Test-Path -LiteralPath $ledgers) {
            foreach ($csv in Get-ChildItem -LiteralPath $ledgers -Filter '*.csv' -File -ErrorAction SilentlyContinue) {
                $rows = @(Get-Content -LiteralPath $csv.FullName | Where-Object { $_.Trim() } | Select-Object -Skip 1 | ForEach-Object { $_.Trim() })
                if ($rows.Count -eq 0) { continue }
                $mainLedger = Join-Path $mainPath "artifacts\local-ai\$($csv.Name)"
                $have = @{}
                if (Test-Path -LiteralPath $mainLedger) { foreach ($l in Get-Content -LiteralPath $mainLedger) { $have[$l.Trim()] = $true } }
                if (@($rows | Where-Object { -not $have.ContainsKey($_) }).Count -gt 0) {
                    $g.Reason = "keep: unmerged ledger rows ($($csv.Name))"; return $g
                }
            }
        }
    }
    $stash = Invoke-GitText -Path $mainPath -GitArgs @('stash', 'list', '--format=%gs')
    if ($stash.Exit -ne 0) { $g.Reason = 'keep: stash check failed'; return $g }
    if ($stash.Out -split "`n" | Where-Object { $_ -match "^(WIP on|On) $([regex]::Escape($Branch)):" }) { $g.Reason = 'keep: stash' }
    return $g
}

function Get-Decision {
    # Returns @{ Decision; Pr; Sha; Ignored } for one branch/worktree candidate.
    param([string]$Branch, [string]$Tip, $Wt)

    $res = @{ Decision = ''; Pr = ''; Sha = $Tip; Ignored = 0 }
    if ($Wt) {
        if ($Wt.Main) { $res.Decision = 'keep: main checkout'; return $res }
        if ($currentPath -and (ConvertTo-NormalPath $Wt.Path) -ieq $currentPath) { $res.Decision = 'keep: current session'; return $res }
        if ($Wt.Locked) { $res.Decision = 'keep: locked'; return $res }
        if ((Split-Path -Leaf $Wt.Path) -like 'wia-*' -or ($Branch -and $Branch -like 'wia-*')) { $res.Decision = 'keep: audit worktree'; return $res }
        if ($Wt.Detached -or -not $Branch) { $res.Decision = 'keep: detached'; return $res }
    }
    if ($Branch -in 'main', 'master') { $res.Decision = 'keep: base branch'; return $res }

    $guard = Get-WorkGuard -Path $(if ($Wt) { $Wt.Path } else { $null }) -Branch $Branch
    $res.Ignored = $guard.Ignored
    if ($guard.Reason) { $res.Decision = $guard.Reason; return $res }

    $lookup = Get-PullRequestsOfBranch -Repo $Repo -Branch $Branch -FixtureFile $PrFixture -Index $script:prIndex
    if (-not $lookup.Ok) { $res.Decision = 'keep: lookup failed'; return $res }
    $prs = @($lookup.Prs)
    if ($prs.Count -eq 0) { $res.Decision = 'keep: no PR'; return $res }
    $open = @($prs | Where-Object { $_['state'] -eq 'open' })
    if ($open.Count -gt 0) { $res.Pr = "$($open[0]['number'])"; $res.Decision = 'keep: open PR'; return $res }
    # A PR merged into another branch (stacked PR) never put its commits on the base branch.
    $baseName = $BaseRef -replace '^origin/', ''
    $atTip = @($prs | Where-Object { $_['head']['sha'] -eq $Tip -and $_['base']['ref'] -eq $baseName })
    if ($atTip.Count -eq 0 -and @($prs | Where-Object { $_['head']['sha'] -eq $Tip }).Count -gt 0) {
        $res.Pr = "$($prs[0]['number'])"; $res.Decision = 'keep: PR base is not main'; return $res
    }
    if ($atTip.Count -eq 0) { $res.Pr = "$($prs[0]['number'])"; $res.Decision = 'keep: tip moved'; return $res }
    # A merged and a closed-unmerged PR at the same tip: the merged one decides.
    $pr = @($atTip | Where-Object { $_['merged_at'] }) + $atTip | Select-Object -First 1
    $res.Pr = "$($pr['number'])"
    if (-not $pr['merged_at']) { $res.Decision = 'keep: PR closed unmerged'; return $res }
    $res.Decision = 'reap'
    return $res
}

# One bulk read of every pull request of the repository (about 50 GraphQL calls of 100) instead of one call per
# branch (about 1300). An incomplete read is UNKNOWN: every branch is kept with "lookup failed".
$script:prIndex = $null
if (-not $PrFixture) {
    $script:prIndex = Get-AllPullRequests -Repo $Repo -PagesFixture $PagesFixture
    if (-not $script:prIndex.Ok) { Write-Host "WARN: $($script:prIndex.Error); every branch is kept" }
}

$rows = New-Object System.Collections.Generic.List[object]
$checkedOut = @{}
foreach ($wt in $worktrees) {
    $tip = $wt.Head
    if ($wt.Branch) { $checkedOut[$wt.Branch] = $true }
    $d = Get-Decision -Branch $wt.Branch -Tip $tip -Wt $wt
    $rows.Add([pscustomobject]@{ Kind = 'worktree'; Name = if ($wt.Branch) { $wt.Branch } else { Split-Path -Leaf $wt.Path }; Path = $wt.Path; Branch = $wt.Branch; Sha = $tip; Pr = $d.Pr; Ignored = $d.Ignored; Decision = $d.Decision })
}
$refs = Invoke-GitText -Path $mainPath -GitArgs @('for-each-ref', 'refs/heads', '--format=%(refname:short) %(objectname)')
foreach ($line in ($refs.Out -split "`n" | Where-Object { $_ })) {
    $name, $sha = $line -split ' ', 2
    if ($checkedOut.ContainsKey($name)) { continue }
    $d = Get-Decision -Branch $name -Tip $sha -Wt $null
    $rows.Add([pscustomobject]@{ Kind = 'branch'; Name = $name; Path = ''; Branch = $name; Sha = $sha; Pr = $d.Pr; Ignored = 0; Decision = $d.Decision })
}

function Write-ReapLog {
    param([string]$Line)
    # A log failure must not abort after a deletion: the line goes to the console instead.
    $stamped = "{0} {1}" -f [DateTime]::UtcNow.ToString('yyyy-MM-ddTHH:mm:ssZ'), $Line
    try {
        $dir = Split-Path -Parent $LogPath
        if (-not (Test-Path -LiteralPath $dir)) { New-Item -ItemType Directory -Force -Path $dir | Out-Null }
        Add-Content -LiteralPath $LogPath -Value $stamped
    }
    catch { Write-Host "LOG-FAILED $stamped" }
}

if ($Execute) {
    if ($AfterDecisionHook) { . $AfterDecisionHook }
    $done = 0
    foreach ($row in $rows) {
        if ($row.Decision -ne 'reap') { continue }
        if ($done -ge $Limit) { $row.Decision = 'reap (over limit)'; continue }
        # Re-check that the tip did not move since the decision (fail safe).
        $now = Invoke-GitText -Path $mainPath -GitArgs @('rev-parse', "refs/heads/$($row.Branch)")
        if ($now.Exit -ne 0 -or $now.Out -ne $row.Sha) { $row.Decision = 'keep: tip moved'; continue }
        # Re-run the work checks right before the removal: the state may have changed since the decision.
        $guard = Get-WorkGuard -Path $(if ($row.Kind -eq 'worktree') { $row.Path } else { $null }) -Branch $row.Branch
        if ($guard.Reason) { $row.Decision = $guard.Reason; continue }
        # One fresh call for this pull request right before the removal (the bulk read may be minutes old).
        if (-not $PrFixture) {
            $fresh = Get-FreshPullRequest -Repo $Repo -Number ([int]$row.Pr) -PagesFixture $PagesFixture
            $baseName = $BaseRef -replace '^origin/', ''
            if (-not $fresh -or $fresh['state'] -ne 'closed' -or -not $fresh['merged_at'] -or $fresh['head']['sha'] -ne $row.Sha -or $fresh['base']['ref'] -ne $baseName) {
                $row.Decision = 'keep: PR changed or unconfirmed'; continue
            }
        }
        if ($row.Kind -eq 'worktree') {
            if ($row.Ignored -gt 0) {
                $ig = Invoke-GitText -Path $row.Path -GitArgs @('status', '--porcelain', '--ignored')
                foreach ($l in ($ig.Out -split "`n" | Where-Object { $_ -like '!! *' })) { Write-Host "  ignored in $($row.Name): $($l.Substring(3))" }
            }
            $rm = Invoke-GitText -Path $mainPath -GitArgs @('worktree', 'remove', $row.Path)
            if ($rm.Exit -ne 0) {
                $row.Decision = 'failed: worktree remove'
                Write-ReapLog "FAILED worktree remove branch=$($row.Branch) sha=$($row.Sha) pr=$($row.Pr) path=$($row.Path) git=$($rm.Out -replace '\s+', ' ')"
                continue
            }
        }
        # "git update-ref -d" does not refuse a branch that is checked out, unlike "git branch -D": re-read the
        # worktree list right before the delete and keep the branch when any worktree has it checked out.
        try { $nowTrees = @(Get-GitWorktrees -Root $mainPath) } catch { $nowTrees = $null }
        if ($null -eq $nowTrees -or @($nowTrees | Where-Object { $_.Branch -eq $row.Branch }).Count -gt 0) {
            $row.Decision = 'keep: checked out in a worktree'
            Write-ReapLog "KEPT branch=$($row.Branch) sha=$($row.Sha): checked out in a worktree (or worktree list unreadable) at delete time"
            continue
        }
        # Compare-and-delete: fails when the branch moved since the decision. Unlike "git branch -D" it leaves the
        # [branch "<name>"] config section behind, so remove that section explicitly (best effort).
        $del = Invoke-GitText -Path $mainPath -GitArgs @('update-ref', '-d', "refs/heads/$($row.Branch)", $row.Sha)
        if ($del.Exit -eq 0) { $null = Invoke-GitText -Path $mainPath -GitArgs @('config', '--remove-section', "branch.$($row.Branch)") }
        if ($del.Exit -ne 0) {
            $row.Decision = 'failed: branch delete'
            Write-ReapLog "FAILED branch delete branch=$($row.Branch) sha=$($row.Sha) pr=$($row.Pr) git=$($del.Out -replace '\s+', ' ')"
            continue
        }
        $row.Decision = 'reaped'
        $done++
        Write-ReapLog "REAPED $($row.Kind) branch=$($row.Branch) sha=$($row.Sha) pr=$($row.Pr) restore: git branch $($row.Branch) $($row.Sha)"
    }
}

$rows | Format-Table Kind, Name, Pr, Ignored, Decision -AutoSize | Out-String -Width 220 | Write-Host
Write-Host 'Decisions:'
$rows | Group-Object Decision | Sort-Object Name | ForEach-Object { Write-Host ("  {0,-28} {1}" -f $_.Name, $_.Count) }
Write-Host ("API calls: {0}" -f $script:ApiCalls)
Write-Host ("Mode: {0}" -f $(if ($Execute) { 'EXECUTE' } else { 'dry run (nothing deleted)' }))
if ($OutJson) { $rows | ConvertTo-Json -Depth 4 -AsArray | Set-Content -LiteralPath $OutJson -Encoding utf8 }
exit 0
