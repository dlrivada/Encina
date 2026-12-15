param(
    # Without -Execute nothing is deleted: the script prints the decision for every worktree and local branch.
    [switch]$Execute,
    # Caps the number of reaped worktrees/branches of one -Execute run.
    [int]$Limit = [int]::MaxValue,
    [string]$Repo = 'dlrivada/Encina',
    # Any path inside the repository; defaults to the current directory.
    [string]$Root = (Get-Location).Path,
    [string]$BaseRef = 'origin/main',
    # Self-test only: JSON map branch -> pull requests (or "error") instead of the GitHub GraphQL reads.
    [string]$PrFixture,
    # Writes the decisions as JSON (self-test and tooling). Every row carries MergedPrAtTip (true when the bulk
    # read holds a merged pull request whose head sha equals the row's sha, false when it holds none, null when
    # the read is unknown) and MergedPrNumber, whatever the row's decision: the session check can skip merged branches.
    [string]$OutJson,
    # Self-test only: a script dot-sourced at the named points of the -Execute loop ($HookPoint is
    # 'after-decision', 'after-fresh', 'before-delete' or 'after-delete'; $row is the current row) to simulate a change of state.
    [string]$SelfTestHook,
    # Self-test only: JSON array of GraphQL pages (totalCount, pageInfo, nodes) instead of the GitHub calls.
    [string]$PagesFixture,
    # Log of reaped items; defaults to artifacts/session/reaper.log of the main checkout.
    [string]$LogPath,
    # A worktree with activity (HEAD, index or logs/HEAD of its git directory, or a file under its artifacts folder)
    # written within this many minutes is kept as "keep: recent activity". 0 turns the check off (self-test only).
    # -Execute is meant to run when no worker is active; the quiet period only covers a worker that just stopped.
    [int]$QuietMinutes = 60
)

# Safe reaper for the worktrees and local branches of merged pull requests (#5168). Orchestrator-only.
#
# The repository squash-merges, so a merged branch is never an ancestor of origin/main and "git branch -d"
# refuses it. A branch is reaped (worktree removed without --force, then the ref deleted with
# "git update-ref -d <ref> <decided sha>", which deletes only while the tip is still the decided sha; the
# worktree list is read before and after the delete, and a checkout found at either point recreates the ref)
# only when ALL hold:
#   - a pull request of that branch, read once for the whole repository through GraphQL (one page per 100
#     pull requests instead of one call per branch; an incomplete read is UNKNOWN and keeps everything), is MERGED, into
#     the base branch, and its head sha equals the local branch tip; each one is confirmed again with one fresh
#     call right before its removal;
#   - no open pull request of the branch exists;
#   - the worktree is clean: no modified, staged or untracked file, no stash on the branch, no file under
#     artifacts/issues or artifacts/decisions, and no local-ai ledger row missing from the main checkout;
#   - it is not the main checkout, the current session's worktree, a locked worktree, a wia-<n> audit
#     worktree or a detached HEAD, and the branch is not main/master.
#   - no activity within -QuietMinutes (default 60): the HEAD, index and logs/HEAD of the worktree's git directory
#     and every file under its artifacts folder (bin, obj, coverage and test-results excluded) are older than that,
#     checked at decision time and again before the removal (a writer that just stopped, or an ignored draft
#     written after the last guard, keeps the worktree). -Execute is meant to run when no worker is active.
# Anything else is kept and the reason is printed (fail safe: a lookup failure keeps too).
# Order of an -Execute removal: the fresh pull request call first, then every local check (tip, clean, stash,
# issue/decision files, ledgers, worktree identity) and the removal at once. The remaining window is the few
# milliseconds between the last check and "git worktree remove"; git offers no lock to close it.
# Then the branch: the worktree list is read, the ref is deleted with its decided value, the worktree list is read
# again (a checkout that appeared at either point keeps the branch, the ref recreated at the decided sha), and only
# then the branch.<name> config section is removed. Known limit: a commit made in a worktree that checks the branch
# out between the delete and the second read starts without a parent; the recreate then fails and the warning
# prints the restore command.
# Dry run is the default. Exit code 0 in both modes (a worktree that cannot be removed, for example because of
# a Windows file lock, is logged and skipped); exit 2 only when -Execute is refused or the repository is unusable.

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '_session-lib.ps1')
# Inherited GIT_DIR / GIT_INDEX_FILE / ... would redirect "git -C <dir>" to another repository.
$null = Clear-GitLocalEnv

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
if ($Execute -and ($PrFixture -or $PagesFixture -or $SelfTestHook)) {
    if (-not (Test-Path -LiteralPath (Join-Path $mainPath '.git\reap-selftest-throwaway'))) {
        Write-Host 'REFUSED: -PrFixture, -PagesFixture and -SelfTestHook are self-test switches; -Execute with them is allowed only in the self-test repository.'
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
    $g = @{ Reason = ''; Ignored = 0; IgnoredList = @() }
    if ($Path) {
        $st = Invoke-GitText -Path $Path -GitArgs @('status', '--porcelain', '--ignored', '--untracked-files=all')
        if ($st.Exit -ne 0) { $g.Reason = 'keep: status failed'; return $g }
        $lines = @($st.Out -split "`n" | Where-Object { $_ })
        $g.IgnoredList = @($lines | Where-Object { $_ -like '!! *' })
        $g.Ignored = $g.IgnoredList.Count
        if (@($lines | Where-Object { $_ -notlike '!! *' }).Count -gt 0) { $g.Reason = 'keep: dirty'; return $g }
        # Ignored but unsaved worker output: follow-up issue drafts and decision registers (any file blocks).
        foreach ($sub in 'artifacts\issues', 'artifacts\decisions') {
            $dir = Join-Path $Path $sub
            if ((Test-Path -LiteralPath $dir) -and @(Get-ChildItem -LiteralPath $dir -Recurse -File -Force -ErrorAction SilentlyContinue).Count -gt 0) {
                $g.Reason = 'keep: issue files'; return $g
            }
        }
        # Local-AI ledger rows (every line after the header) that the main checkout's ledger of the same name
        # does not hold yet: the orchestrator copies them first. Rows already copied do not block.
        $ledgers = Join-Path $Path 'artifacts\local-ai'
        if (Test-Path -LiteralPath $ledgers) {
            foreach ($csv in Get-ChildItem -LiteralPath $ledgers -Filter '*.csv' -File -Force -ErrorAction SilentlyContinue) {
                $ledgerRows = @(Get-Content -LiteralPath $csv.FullName | Where-Object { $_.Trim() } | Select-Object -Skip 1 | ForEach-Object { $_.Trim() })
                if ($ledgerRows.Count -eq 0) { continue }
                $mainLedger = Join-Path $mainPath "artifacts\local-ai\$($csv.Name)"
                # Ordinal, case-sensitive: rows that differ only in case are different rows.
                $have = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::Ordinal)
                if (Test-Path -LiteralPath $mainLedger) { foreach ($l in Get-Content -LiteralPath $mainLedger) { $null = $have.Add($l.Trim()) } }
                if (@($ledgerRows | Where-Object { -not $have.Contains($_) }).Count -gt 0) {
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

function Test-RecentActivity {
    # True when the worktree was written within the quiet period: HEAD, index or logs/HEAD of its git directory, or
    # any file under its artifacts folder (hidden files too; artifacts\bin, obj, coverage and test-results are
    # skipped to stay fast). Unreadable git directory: true (fail safe). Git runs with optional locks off, so the
    # reaper's own status call never rewrites the index and never counts as activity.
    param([Parameter(Mandatory)][string]$Path)
    if ($QuietMinutes -le 0) { return $false }
    $since = [DateTime]::UtcNow.AddMinutes(-$QuietMinutes)
    $gd = Invoke-GitText -Path $Path -GitArgs @('rev-parse', '--absolute-git-dir')
    if ($gd.Exit -ne 0) { return $true }
    foreach ($f in 'HEAD', 'index', 'logs\HEAD') {
        $p = Join-Path $gd.Out $f
        if ((Test-Path -LiteralPath $p) -and (Get-Item -LiteralPath $p -Force).LastWriteTimeUtc -ge $since) { return $true }
    }
    $art = Join-Path $Path 'artifacts'
    if (-not (Test-Path -LiteralPath $art)) { return $false }
    $hit = Get-ChildItem -LiteralPath $art -Recurse -File -Force -ErrorAction SilentlyContinue | Where-Object {
        $_.LastWriteTimeUtc -ge $since -and $_.FullName.Substring($art.Length) -notmatch '^[\\/](bin|obj|coverage|test-results)[\\/]' } | Select-Object -First 1
    return [bool]$hit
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
    if ($Wt -and (Test-RecentActivity -Path $Wt.Path)) { $res.Decision = 'keep: recent activity'; return $res }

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

# One bulk read of every pull request of the repository (one GraphQL call per page of 100) instead of one call
# per branch. An incomplete read is UNKNOWN: every branch is kept with "lookup failed".
$script:prIndex = $null
if (-not $PrFixture) {
    $script:prIndex = Get-AllPullRequests -Repo $Repo -PagesFixture $PagesFixture
    if (-not $script:prIndex.Ok) { Write-Host "WARN: $($script:prIndex.Error); every branch is kept" }
}

function Get-MergedAtTip {
    # Whether the pull request read holds a MERGED pull request whose head sha equals $Tip, for every row,
    # whatever its decision. $null when it cannot be known (unknown read, no branch name).
    param([string]$Branch, [string]$Tip)
    $r = @{ At = $null; Number = '' }
    if (-not $Branch) { return $r }
    $lookup = Get-PullRequestsOfBranch -Repo $Repo -Branch $Branch -FixtureFile $PrFixture -Index $script:prIndex
    if (-not $lookup.Ok) { return $r }
    $hit = @(@($lookup.Prs) | Where-Object { $_['head']['sha'] -eq $Tip -and $_['merged_at'] } | Select-Object -First 1)
    $r.At = ($hit.Count -gt 0)
    if ($hit.Count -gt 0) { $r.Number = "$($hit[0]['number'])" }
    return $r
}

$rows = New-Object System.Collections.Generic.List[object]
$checkedOut = @{}
foreach ($wt in $worktrees) {
    $tip = $wt.Head
    if ($wt.Branch) { $checkedOut[$wt.Branch] = $true }
    $d = Get-Decision -Branch $wt.Branch -Tip $tip -Wt $wt
    $m = Get-MergedAtTip -Branch $wt.Branch -Tip $tip
    $rows.Add([pscustomobject]@{ Kind = 'worktree'; Name = if ($wt.Branch) { $wt.Branch } else { Split-Path -Leaf $wt.Path }; Path = $wt.Path; Branch = $wt.Branch; Sha = $tip; Pr = $d.Pr; Ignored = $d.Ignored; MergedPrAtTip = $m.At; MergedPrNumber = $m.Number; Decision = $d.Decision })
}
$refs = Invoke-GitText -Path $mainPath -GitArgs @('for-each-ref', 'refs/heads', '--format=%(refname:short) %(objectname)')
foreach ($line in ($refs.Out -split "`n" | Where-Object { $_ })) {
    $name, $sha = $line -split ' ', 2
    if ($checkedOut.ContainsKey($name)) { continue }
    $d = Get-Decision -Branch $name -Tip $sha -Wt $null
    $m = Get-MergedAtTip -Branch $name -Tip $sha
    $rows.Add([pscustomobject]@{ Kind = 'branch'; Name = $name; Path = ''; Branch = $name; Sha = $sha; Pr = $d.Pr; Ignored = 0; MergedPrAtTip = $m.At; MergedPrNumber = $m.Number; Decision = $d.Decision })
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
    $HookPoint = 'after-decision'; if ($SelfTestHook) { . $SelfTestHook }
    $done = 0
    $baseName = $BaseRef -replace '^origin/', ''
    foreach ($row in $rows) {
        if ($row.Decision -ne 'reap') { continue }
        if ($done -ge $Limit) { $row.Decision = 'reap (over limit)'; continue }

        # 1. The slow remote confirmation first (the bulk read may be minutes old). Nothing slow runs after the
        #    local checks below, so the window in which a worker could write protected output is only the
        #    few milliseconds between the checks and "git worktree remove".
        if (-not $PrFixture) {
            $fresh = Get-FreshPullRequest -Repo $Repo -Number ([int]$row.Pr) -PagesFixture $PagesFixture
            if (-not $fresh -or $fresh['state'] -ne 'closed' -or -not $fresh['merged_at'] -or $fresh['head']['sha'] -ne $row.Sha -or $fresh['base']['ref'] -ne $baseName) {
                $row.Decision = 'keep: PR changed or unconfirmed'; continue
            }
        }
        $HookPoint = 'after-fresh'; if ($SelfTestHook) { . $SelfTestHook }

        # 2. All local checks, then the removal at once.
        $now = Invoke-GitText -Path $mainPath -GitArgs @('rev-parse', "refs/heads/$($row.Branch)")
        if ($now.Exit -ne 0 -or $now.Out -ne $row.Sha) { $row.Decision = 'keep: tip moved'; continue }
        $guard = Get-WorkGuard -Path $(if ($row.Kind -eq 'worktree') { $row.Path } else { $null }) -Branch $row.Branch
        if ($guard.Reason) { $row.Decision = $guard.Reason; continue }
        if ($row.Kind -eq 'worktree' -and (Test-RecentActivity -Path $row.Path)) { $row.Decision = 'keep: recent activity'; continue }
        if ($row.Kind -eq 'worktree') {
            # The worktree at this path must still be the one decided: same branch, not detached, same HEAD.
            try { $nowTrees = @(Get-GitWorktrees -Root $mainPath) } catch { $nowTrees = $null }
            $same = $null -ne $nowTrees -and @($nowTrees | Where-Object {
                    (ConvertTo-NormalPath $_.Path) -ieq (ConvertTo-NormalPath $row.Path) -and $_.Branch -eq $row.Branch -and -not $_.Detached -and -not $_.Locked -and $_.Head -eq $row.Sha }).Count -eq 1
            if (-not $same) { $row.Decision = 'keep: worktree changed'; continue }
            foreach ($l in $guard.IgnoredList) { Write-Host "  ignored in $($row.Name): $($l.Substring(3))" }
            $rm = Invoke-GitText -Path $mainPath -GitArgs @('worktree', 'remove', $row.Path)
            if ($rm.Exit -ne 0) {
                $row.Decision = 'failed: worktree remove'
                Write-ReapLog "FAILED worktree remove branch=$($row.Branch) sha=$($row.Sha) pr=$($row.Pr) path=$($row.Path) git=$($rm.Out -replace '\s+', ' ')"
                continue
            }
            # The candidate is charged against -Limit and logged as soon as its first deletion succeeds, once only.
            $done++
            Write-ReapLog "REMOVED worktree branch=$($row.Branch) sha=$($row.Sha) pr=$($row.Pr) path=$($row.Path)"
        }

        # 3. Branch deletion, atomic (#5168). "git update-ref -d" deletes the ref only while it still holds the decided
        #    sha (the old value makes the ref transaction atomic), but it does not refuse a checked-out branch, so the
        #    worktree list is read before and after it:
        #    3a. the list is read: a branch checked out in any worktree, or an unreadable list, keeps the branch;
        #    3b. the ref is deleted with its decided value: a moved tip fails and is kept with its new tip;
        #    3c. the list is read again: a checkout that appeared during the delete recreates the ref at the decided
        #        sha (create only: the empty old value) and keeps the row;
        #    3d. only then the [branch "<name>"] config section is removed.
        $partial = $row.Kind -eq 'worktree'
        $pre = Get-CheckedOutBranches -Root $mainPath
        if ($null -eq $pre -or $pre -contains $row.Branch) {
            $why = if ($null -eq $pre) { 'worktree list unreadable' } else { 'checked out in a worktree' }
            $row.Decision = if ($partial) { 'partial: worktree removed, branch kept' } elseif ($null -eq $pre) { 'keep: worktree list unreadable' } else { 'keep: checked out in a worktree' }
            Write-ReapLog "$(if ($partial) { 'PARTIAL' } else { 'KEPT' }) branch=$($row.Branch) sha=$($row.Sha) pr=$($row.Pr): $why, before the delete"
            continue
        }
        $HookPoint = 'before-delete'; if ($SelfTestHook) { . $SelfTestHook }
        $del = Invoke-GitText -Path $mainPath -GitArgs @('update-ref', '-d', "refs/heads/$($row.Branch)", $row.Sha)
        if ($del.Exit -ne 0) {
            $now = Invoke-GitText -Path $mainPath -GitArgs @('rev-parse', '--verify', '--quiet', "refs/heads/$($row.Branch)")
            if ($now.Exit -eq 0 -and $now.Out -ne $row.Sha) {
                $row.Decision = if ($partial) { 'partial: worktree removed, branch kept (tip moved)' } else { 'keep: tip moved' }
                Write-ReapLog "$(if ($partial) { 'PARTIAL' } else { 'KEPT' }) branch=$($row.Branch) expected=$($row.Sha) now=$($now.Out): the tip moved before the delete, the ref was kept"
            }
            else {
                $row.Decision = if ($partial) { 'partial: worktree removed, branch kept' } else { 'failed: branch delete' }
                Write-ReapLog "$(if ($partial) { 'PARTIAL' } else { 'KEPT' }) branch=$($row.Branch) sha=$($row.Sha) pr=$($row.Pr): ref delete refused: $($del.Out -replace '\s+', ' ')"
            }
            continue
        }
        $HookPoint = 'after-delete'; if ($SelfTestHook) { . $SelfTestHook }
        $post = Get-CheckedOutBranches -Root $mainPath
        if ($null -eq $post -or $post -contains $row.Branch) {
            $why = if ($null -eq $post) { 'worktree list unreadable after the delete' } else { 'checked out during the delete' }
            $restore = Invoke-GitText -Path $mainPath -GitArgs @('update-ref', "refs/heads/$($row.Branch)", $row.Sha, '')
            $recreated = $restore.Exit -eq 0
            if (-not $recreated) { Write-ReapLog "WARNING branch=$($row.Branch): could not recreate the ref after the delete; restore by hand (create-only, so it refuses when the branch exists again): first check that the commit still exists with git fsck --lost-found, then git update-ref refs/heads/$($row.Branch) $($row.Sha) '' ($($restore.Out -replace '\s+', ' '))" }
            $row.Decision = if ($partial) { "partial: worktree removed, branch restored ($why)" } else { "keep: $why" }
            Write-ReapLog "$(if ($partial) { 'PARTIAL' } else { 'KEPT' }) branch=$($row.Branch) sha=$($row.Sha) pr=$($row.Pr): $why, ref $(if ($recreated) { "recreated at $($row.Sha)" } else { 'NOT recreated' })"
            continue
        }
        # Only now: update-ref -d does not remove the [branch "<name>"] section. Its absence is not an error.
        $null = Invoke-GitText -Path $mainPath -GitArgs @('config', '--remove-section', "branch.$($row.Branch)")
        $row.Decision = 'reaped'
        if (-not $partial) { $done++ }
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
