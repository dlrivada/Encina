# Shared library of the orchestrator's merge tooling (#5163). Dot-sourced by the scripts of this folder and by
# merge-selftest.ps1; it holds all the logic so the self-test drives the real code with a fake gh and a fake git.
# Rule everywhere: a failed, empty or unparsable GitHub or git answer means "do not merge" (wait, then stop).
# Orchestrator only: workers never run these (they publish); see Assert-MergeAllowed.

$script:DefaultRepository = 'dlrivada/Encina'
$script:GitHost = 'github.com'
$script:MaxPages = 10
$script:StaleHeartbeatMinutes = 10
$script:QueueLine = '^(?<pr>\d+):(?<pre>[0-9a-f]{9,40})$'

function New-MergeContext {
    param(
        [string]$Repository,
        [string]$StateFile,
        [string]$Log,
        [string]$BaseBranch = 'main',
        [string[]]$AllowedOnMain = @('docs/plans/*'),
        [switch]$WhatIf,
        [switch]$FakeGhOnly
    )
    if (-not $Repository) { $Repository = $script:DefaultRepository }
    if ($Repository -notmatch '^[\w.-]+/[\w.-]+$') { throw "Repository must look like owner/name, got '$Repository'." }
    $owner, $name = $Repository.Split('/')
    [pscustomobject]@{
        Repository = $Repository; Owner = $owner; Name = $name; StateFile = $StateFile; Log = $Log
        BaseBranch = $BaseBranch; AllowedOnMain = $AllowedOnMain; WhatIf = [bool]$WhatIf; FakeGhOnly = [bool]$FakeGhOnly
        MaxUnknown = 5; UpdateWaitSeconds = 15; State = $null; Lines = [System.Collections.Generic.List[string]]::new(); Warned = [System.Collections.Generic.HashSet[string]]::new()
        Now = { [DateTime]::UtcNow }; Sleep = { param($s) Start-Sleep -Seconds $s }
    }
}

function Test-InWorktrees([string]$Path) { "$Path".Replace('\', '/') -match '/\.claude/worktrees(/|$)' }

# Workers run inside .claude/worktrees, and block-worker-publish.ps1 does not read script contents, so the scripts
# refuse there. Two ways in: -WhatIf (every GitHub write and git write is skipped, only reads run) and the
# self-test's fake gh (the context says so AND gh resolves to a function AND the host marker is the invalid one).
function Assert-MergeAllowed {
    param($Ctx, [string]$ScriptRoot)
    if (-not ((Test-InWorktrees $ScriptRoot) -or (Test-InWorktrees (Get-Location).Path))) { return }
    if ($Ctx.WhatIf) { return }
    if ($Ctx.FakeGhOnly -and (Get-Command gh -ErrorAction SilentlyContinue).CommandType -eq 'Function' -and $env:GH_HOST -eq 'selftest.invalid') { return }
    throw 'Refused: the merge tooling is orchestrator-only and this script or the current directory is inside .claude/worktrees. Run it from the main checkout, or use -WhatIf for a read-only dry run.'
}

function Write-MergeLog {
    param($Ctx, [string]$Message)
    $line = "$((& $Ctx.Now).ToString('MM-dd HH:mm:ss'))Z $Message"
    $Ctx.Lines.Add($line)
    Write-Host $line
    if ($Ctx.Log -and -not $Ctx.WhatIf) { Add-Content -Path $Ctx.Log -Value $line }
}

# ---- GitHub access -------------------------------------------------------------------------------------------

# Returns $null on a non-zero exit, empty output or invalid JSON; otherwise an object whose .Data is the parsed answer.
function Invoke-GhRead {
    param($Ctx, [string[]]$GhArgs)
    $global:LASTEXITCODE = 0
    $out = & gh @GhArgs 2>$null
    if ($LASTEXITCODE -ne 0) { return $null }
    $text = ($out | Out-String).Trim()
    if (-not $text) { return $null }
    try { return [pscustomobject]@{ Data = ($text | ConvertFrom-Json -ErrorAction Stop) } } catch { return $null }
}

# The only path to a GitHub write. Under -WhatIf nothing runs and Ok is false, so no caller can read it as success.
function Invoke-GhWrite {
    param($Ctx, [string[]]$GhArgs)
    if ($Ctx.WhatIf) { Write-MergeLog $Ctx "WHATIF would run: gh $($GhArgs -join ' ')"; return [pscustomobject]@{ Ok = $false; Dry = $true; Text = '' } }
    $global:LASTEXITCODE = 0
    $out = & gh @GhArgs 2>&1
    [pscustomobject]@{ Ok = ($LASTEXITCODE -eq 0); Dry = $false; Text = (($out | Out-String).Trim()) }
}

function Get-PullRequest { param($Ctx, [int]$Pr) $r = Invoke-GhRead $Ctx @('api', "repos/$($Ctx.Repository)/pulls/$Pr"); if ($r -and $r.Data.number -eq $Pr) { $r.Data } }

# All check runs of a commit, paged; $null when any page fails or the pages do not add up to total_count.
function Get-CheckRuns {
    param($Ctx, [string]$Sha)
    $all = @()
    for ($page = 1; $page -le $script:MaxPages; $page++) {
        $r = Invoke-GhRead $Ctx @('api', "repos/$($Ctx.Repository)/commits/$Sha/check-runs?per_page=100&page=$page")
        if (-not $r -or $null -eq $r.Data.check_runs -or $null -eq $r.Data.total_count) { return $null }
        $chunk = @($r.Data.check_runs)
        $all += $chunk
        if ($all.Count -ge [int]$r.Data.total_count) { return , $all }
        if ($chunk.Count -eq 0) { return $null }
    }
    return $null
}

# Unresolved review threads, following the cursor over every page; $null when a page fails, the shape is wrong or
# fewer threads were read than totalCount says exist.
function Get-UnresolvedThreadCount {
    param($Ctx, [int]$Pr)
    $q = 'query($n:Int!,$o:String!,$r:String!,$after:String){repository(owner:$o,name:$r){pullRequest(number:$n){reviewThreads(first:100,after:$after){totalCount pageInfo{hasNextPage endCursor} nodes{isResolved}}}}}'
    $after = $null; $open = 0; $seen = 0
    for ($i = 0; $i -lt 30; $i++) {
        $a = @('api', 'graphql', '-f', "query=$q", '-F', "n=$Pr", '-f', "o=$($Ctx.Owner)", '-f', "r=$($Ctx.Name)")
        if ($after) { $a += @('-f', "after=$after") }
        $r = Invoke-GhRead $Ctx $a
        $t = $r.Data.data.repository.pullRequest.reviewThreads
        if ($null -eq $t -or $null -eq $t.nodes -or $null -eq $t.pageInfo -or $null -eq $t.totalCount) { return $null }
        $nodes = @($t.nodes)
        $seen += $nodes.Count
        $open += @($nodes | Where-Object { $_.isResolved -ne $true }).Count
        if (-not $t.pageInfo.hasNextPage) { if ($seen -lt [int]$t.totalCount) { return $null }; return $open }
        $after = $t.pageInfo.endCursor
        if (-not $after) { return $null }
    }
    return $null
}

# The files of a PR, paged; $null on any failure.
function Get-PullFiles {
    param($Ctx, [int]$Pr)
    $all = @()
    for ($page = 1; $page -le 30; $page++) {
        $r = Invoke-GhRead $Ctx @('api', "repos/$($Ctx.Repository)/pulls/$Pr/files?per_page=100&page=$page")
        if (-not $r -or $null -eq $r.Data) { return $null }
        $chunk = @($r.Data)
        $all += @($chunk | ForEach-Object { $_.filename; if ($_.previous_filename) { $_.previous_filename } })  # a rename also deletes the old path
        if ($chunk.Count -lt 100) { return , $all }
    }
    return $null
}

function Test-PathAllowed { param([string]$Path, [string[]]$Patterns) foreach ($p in $Patterns) { if ($Path -like $p) { return $true } }; return $false }

# ---- State file ----------------------------------------------------------------------------------------------

# ConvertFrom-Json turns ISO date strings into DateTime in PowerShell 7; accept both forms.
function ConvertTo-UtcDate { param($Value) if ($Value -is [datetime]) { $Value.ToUniversalTime() } else { [DateTime]::Parse("$Value", [Globalization.CultureInfo]::InvariantCulture, 'RoundtripKind').ToUniversalTime() } }

function Save-MergeState {
    param($Ctx)
    if ($Ctx.WhatIf -or -not $Ctx.StateFile -or $null -eq $Ctx.State) { return }
    $Ctx.State.heartbeatUtc = (& $Ctx.Now).ToString('o')
    $dir = Split-Path -Parent $Ctx.StateFile
    if ($dir -and -not (Test-Path $dir)) { New-Item -ItemType Directory -Force -Path $dir | Out-Null }
    $tmp = "$($Ctx.StateFile).tmp"
    [IO.File]::WriteAllText($tmp, ($Ctx.State | ConvertTo-Json -Depth 6))
    Move-Item -Force -Path $tmp -Destination $Ctx.StateFile
}

function Read-MergeStateFile {
    param([string]$Path)
    $s = Get-Content -Raw -Path $Path | ConvertFrom-Json -ErrorAction Stop
    if ($s.version -ne 1 -or -not $s.startedUtc) { throw "State file $Path is not a version 1 merge state." }
    $s.items = [System.Collections.ArrayList]@($s.items)
    $s
}

# Starts a run or resumes one. An unreadable state file stops the run (it is never overwritten), and a state whose
# owner process is alive with a fresh heartbeat is another active run.
# $Context names what the file belongs to (for example "chain" or the train's name, run and base): a file of another
# context is refused, so a reused file can never count as the resume of a different job.
function Initialize-MergeState {
    param($Ctx, [string]$Context = '')
    $now = & $Ctx.Now
    $Ctx.State = [pscustomobject]@{ version = 1; context = $Context; startedUtc = $now.ToString('o'); heartbeatUtc = $now.ToString('o'); endedUtc = $null; pid = $PID; items = [System.Collections.ArrayList]::new() }
    if (-not $Ctx.StateFile -or -not (Test-Path $Ctx.StateFile)) { Save-MergeState $Ctx; return }
    $old = Read-MergeStateFile $Ctx.StateFile
    if ("$($old.context)" -ne $Context) { throw "State file $($Ctx.StateFile) belongs to '$($old.context)', not '$Context'; use another file." }
    $age = ($now - (ConvertTo-UtcDate $old.heartbeatUtc)).TotalMinutes
    if (-not $Ctx.WhatIf -and -not $old.endedUtc -and $old.pid -and $old.pid -ne $PID -and $age -lt $script:StaleHeartbeatMinutes -and (Get-Process -Id $old.pid -ErrorAction SilentlyContinue)) {
        throw "Another run (pid $($old.pid)) is active on $($Ctx.StateFile); heartbeat $([int]$age) min ago."
    }
    $old | Add-Member -NotePropertyName pid -NotePropertyValue $PID -Force
    $old | Add-Member -NotePropertyName endedUtc -NotePropertyValue $null -Force
    $Ctx.State = $old
    Write-MergeLog $Ctx "RESUME $($old.items.Count) item(s) from $($Ctx.StateFile)"
    Save-MergeState $Ctx
}

# -TimedOut records that the run stopped because it hit its time limit, not because it finished its work.
function Close-MergeState {
    param($Ctx, [switch]$TimedOut)
    if (-not $Ctx.State) { return }
    $Ctx.State.endedUtc = (& $Ctx.Now).ToString('o')
    $Ctx.State | Add-Member -NotePropertyName endReason -NotePropertyValue $(if ($TimedOut) { 'timed out' } else { 'finished' }) -Force
    Save-MergeState $Ctx
}

function Find-MergeItem { param($Ctx, [int]$Pr, [string]$Prefix) @($Ctx.State.items | Where-Object { $_.pr -eq $Pr -and ("$($_.prefix)" -eq $Prefix -or "$($_.head)".StartsWith($Prefix, [StringComparison]::OrdinalIgnoreCase)) }) | Select-Object -Last 1 }

# One item per PR and queue prefix: the head is updated when the branch moved (update-branch) so the item stays findable.
function Set-MergeItem {
    param($Ctx, [int]$Pr, [string]$Head, [string]$State, [string]$Prefix = '', [string]$MergeSha = '')
    $item = if ($Prefix) { Find-MergeItem $Ctx $Pr $Prefix } else { @($Ctx.State.items | Where-Object { $_.pr -eq $Pr -and $_.head -eq $Head }) | Select-Object -First 1 }
    if (-not $item) { $item = [pscustomobject]@{ pr = $Pr; head = $Head; prefix = $Prefix; state = $State; atUtc = $null }; [void]$Ctx.State.items.Add($item) }
    $item.head = $Head; $item.state = $State; $item.atUtc = (& $Ctx.Now).ToString('o')
    if ($MergeSha) { $item | Add-Member -NotePropertyName mergeSha -NotePropertyValue $MergeSha -Force }
    Save-MergeState $Ctx
}

# merged, closed and skipped never repeat; stopped stays stopped unless the caller asks to retry it.
function Test-ItemFinished {
    param($Ctx, [int]$Pr, [string]$Prefix, [switch]$RetryStopped)
    $i = Find-MergeItem $Ctx $Pr $Prefix
    if (-not $i) { return $false }
    if ($i.state -in 'merged', 'closed', 'skipped') { return $true }
    if ($i.state -eq 'queued') { return $Ctx.WhatIf }  # only a dry run records queued: one evaluation per item
    return ($i.state -eq 'stopped' -and -not $RetryStopped)
}

# Sleeps in slices of at most 30 seconds so the heartbeat is written at least every minute while waiting.
function Wait-Merge {
    param($Ctx, [int]$Seconds)
    for ($left = $Seconds; $left -gt 0; $left -= 30) { & $Ctx.Sleep ([Math]::Min(30, $left)); Save-MergeState $Ctx }
}

function Get-MergeStatus {
    param([string]$StateFile, [scriptblock]$Now = { [DateTime]::UtcNow })
    if (-not $StateFile -or -not (Test-Path $StateFile)) { return [pscustomobject]@{ Status = 'no state'; HeartbeatAgeMinutes = $null; Items = @() } }
    $s = Read-MergeStateFile $StateFile
    $age = ((& $Now) - (ConvertTo-UtcDate $s.heartbeatUtc)).TotalMinutes
    $status = if ($s.endedUtc -and $s.endReason -eq 'timed out') { 'timed out' } elseif ($s.endedUtc) { 'finished' } elseif ($age -gt $script:StaleHeartbeatMinutes) { 'dead run' } else { 'running' }
    [pscustomobject]@{ Status = $status; HeartbeatAgeMinutes = [int]$age; Items = @($s.items) }
}

# ---- The decision --------------------------------------------------------------------------------------------

function New-Decision { param([string]$Action, [string]$Reason, [switch]$Unknown) [pscustomobject]@{ Action = $Action; Reason = $Reason; Unknown = [bool]$Unknown } }

# One evaluation of one PR at the reviewed head $Sha: Merge, Wait, Update, Closed or Stop. It performs no write.
#   Pr:    every check green on the head, not behind main (or behind only in AllowedOnMain), no unresolved thread.
#   Plans: as Pr but only files under docs/plans/, Analyze green or skipped, and never updated with main.
#   Train: as Pr without the behind-main handling (the train's own CI covered the combination).
function Get-MergeDecision {
    param($Ctx, [int]$Pr, [string]$Sha, [ValidateSet('Pr', 'Plans', 'Train')][string]$Mode = 'Pr')
    $p = Get-PullRequest $Ctx $Pr
    if (-not $p) { return New-Decision Wait "pull request $Pr answer failed" -Unknown }
    if ($p.state -ne 'open') { return New-Decision Closed $(if ($p.merged -eq $true) { 'merged' } else { 'closed' }) }
    if ($p.draft -eq $true) { return New-Decision Stop 'draft pull request' }
    if (-not $p.head.repo -or "$($p.head.repo.full_name)" -ne $Ctx.Repository) { return New-Decision Stop 'external fork pull request (the maintainer merges those)' }
    if ("$($p.base.ref)" -ne $Ctx.BaseBranch) { return New-Decision Stop "base is '$($p.base.ref)', not '$($Ctx.BaseBranch)'" }
    if ($p.head.sha -ne $Sha) { return New-Decision Stop "head moved to $($p.head.sha)" }

    $runs = Get-CheckRuns $Ctx $Sha
    if ($null -eq $runs) { return New-Decision Wait 'check-runs answer failed' -Unknown }
    $bad = @($runs | Where-Object { $_.status -eq 'completed' -and $_.conclusion -notin 'success', 'neutral', 'skipped' })
    if ($bad.Count -gt 0) { return New-Decision Stop "failing checks: $(($bad.name) -join ', ')" }
    if ($runs.Count -eq 0) { return New-Decision Wait 'no check runs on the head yet' }
    if (@($runs | Where-Object { $_.status -ne 'completed' }).Count -gt 0) { return New-Decision Wait 'checks pending' }
    $ci = @($runs | Where-Object { $_.name -eq 'ci-result' })
    if ($ci.Count -eq 0) { return New-Decision Wait 'ci-result not present on the head' }
    if (@($ci | Where-Object { $_.conclusion -ne 'success' }).Count -gt 0) { return New-Decision Stop 'ci-result is not successful' }

    if ($Mode -eq 'Train' -and "$($p.mergeable_state)" -in 'blocked', 'dirty') { return New-Decision Stop "mergeable_state is $($p.mergeable_state)" }

    if ($Mode -eq 'Plans') {
        if (@($runs | Where-Object { $_.name -eq 'Analyze' -and $_.conclusion -in 'success', 'skipped' }).Count -eq 0) { return New-Decision Wait 'Analyze not green yet' }
        $files = Get-PullFiles $Ctx $Pr
        if ($null -eq $files -or $files.Count -eq 0) { return New-Decision Wait 'files answer failed or empty' -Unknown }
        if (@($files | Where-Object { $_ -notlike 'docs/plans/*' }).Count -gt 0) { return New-Decision Stop 'touches files outside docs/plans' }
    }
    elseif ($Mode -eq 'Pr') {
        $cmp = Invoke-GhRead $Ctx @('api', "repos/$($Ctx.Repository)/compare/$($Ctx.BaseBranch)...$Sha")
        $behind = 0
        if (-not $cmp -or -not [int]::TryParse("$($cmp.Data.behind_by)", [ref]$behind)) { return New-Decision Wait 'compare answer failed (not read as "not behind")' -Unknown }
        if ($behind -gt 0) {
            # The compare endpoint lists at most 300 files; an empty, full or failed answer counts as "not only AllowedOnMain".
            $d = Invoke-GhRead $Ctx @('api', "repos/$($Ctx.Repository)/compare/$Sha...$($Ctx.BaseBranch)")
            $delta = if ($d) { @($d.Data.files | ForEach-Object { $_.filename }) } else { @() }
            if ($delta.Count -gt 0 -and $delta.Count -lt 300 -and @($delta | Where-Object { -not (Test-PathAllowed $_ $Ctx.AllowedOnMain) }).Count -eq 0) {
                Write-MergeLog $Ctx "PR $Pr is $behind behind $($Ctx.BaseBranch) in allowed paths only; no update"
            }
            else {
                # Never push an update commit to a branch that threads would block anyway.
                $pending = Get-UnresolvedThreadCount $Ctx $Pr
                if ($null -eq $pending) { return New-Decision Wait 'review thread query failed' -Unknown }
                if ($pending -gt 0) { return New-Decision Stop "$pending unresolved review thread(s)" }
                return New-Decision Update "$behind behind $($Ctx.BaseBranch)"
            }
        }
    }

    $open = Get-UnresolvedThreadCount $Ctx $Pr
    if ($null -eq $open) { return New-Decision Wait 'review thread query failed' -Unknown }
    if ($open -gt 0) { return New-Decision Stop "$open unresolved review thread(s)" }
    return New-Decision Merge 'all conditions hold'
}

# The squash merge, pinned to the reviewed head; success only when the answer says merged:true.
function Invoke-MergePut {
    param($Ctx, [int]$Pr, [string]$Sha)
    $w = Invoke-GhWrite $Ctx @('api', '-X', 'PUT', "repos/$($Ctx.Repository)/pulls/$Pr/merge", '-f', "sha=$Sha", '-f', 'merge_method=squash')
    $merged = $false
    if ($w.Ok) { $merged = ($w.Text -match '"merged"\s*:\s*true') }  # text, not JSON: stderr may be mixed into the answer
    $ms = if ($merged -and $w.Text -match '"sha"\s*:\s*"([0-9a-f]{40})"') { $Matches[1] } else { $null }
    [pscustomobject]@{ Merged = $merged; Dry = $w.Dry; Text = $w.Text; MergeSha = $ms }
}

# update-branch, accepted only when the new head is a merge commit whose first parent is the reviewed head and whose
# second parent is on the base branch (the delta is main only, so the review still applies).
function Invoke-BranchUpdate {
    param($Ctx, [int]$Pr, [string]$Sha)
    $w = Invoke-GhWrite $Ctx @('api', '-X', 'PUT', "repos/$($Ctx.Repository)/pulls/$Pr/update-branch", '-f', "expected_head_sha=$Sha")
    if (-not $w.Ok) { return [pscustomobject]@{ Ok = $false; Sha = $null; Reason = 'update-branch call failed' } }
    $new = $null
    for ($i = 0; $i -lt 20 -and -not $new; $i++) {
        & $Ctx.Sleep $Ctx.UpdateWaitSeconds
        $p = Get-PullRequest $Ctx $Pr
        if ($p -and $p.head.sha -ne $Sha) { $new = $p.head.sha }
    }
    if (-not $new) { return [pscustomobject]@{ Ok = $false; Sha = $null; Reason = 'update-branch produced no new head' } }
    $c = Invoke-GhRead $Ctx @('api', "repos/$($Ctx.Repository)/commits/$new")
    $parents = if ($c) { @($c.Data.parents | ForEach-Object { $_.sha }) } else { @() }
    $onMain = $false
    if ($parents.Count -eq 2 -and $parents[0] -eq $Sha) {
        $m = Invoke-GhRead $Ctx @('api', "repos/$($Ctx.Repository)/compare/$($parents[1])...$($Ctx.BaseBranch)")
        $onMain = [bool]($m -and "$($m.Data.behind_by)" -eq '0')
    }
    if (-not $onMain) { return [pscustomobject]@{ Ok = $false; Sha = $new; Reason = "new head $new is not a clean merge of $($Ctx.BaseBranch) onto $Sha" } }
    [pscustomobject]@{ Ok = $true; Sha = $new; Reason = 'updated' }
}

# Waits for one PR to be green and merges it. Outcome: Merged, Closed, Stopped, TimedOut, WouldMerge, WouldWait, WouldUpdate.
function Invoke-MergeWhenGreen {
    param($Ctx, [int]$Pr, [string]$Sha, [int]$MaxMinutes = 120, [int]$PollSeconds = 60, [ValidateSet('Pr', 'Plans', 'Train')][string]$Mode = 'Pr', [switch]$NoWait)
    $deadline = (& $Ctx.Now).AddMinutes($MaxMinutes)
    $updates = 0; $unknown = 0
    while ((& $Ctx.Now) -lt $deadline) {
        $d = Get-MergeDecision $Ctx $Pr $Sha $Mode
        $unknown = if ($d.Unknown) { $unknown + 1 } else { 0 }
        switch ($d.Action) {
            'Closed' { return [pscustomobject]@{ Outcome = $(if ($d.Reason -eq 'merged') { 'Merged' } else { 'Closed' }); Reason = $d.Reason; Sha = $Sha } }
            'Stop' { return [pscustomobject]@{ Outcome = 'Stopped'; Reason = $d.Reason; Sha = $Sha } }
            'Wait' {
                if ($NoWait -or $unknown -ge $Ctx.MaxUnknown) { return [pscustomobject]@{ Outcome = 'Stopped'; Reason = "not ready: $($d.Reason)"; Sha = $Sha } }
                if ($Ctx.WhatIf) { return [pscustomobject]@{ Outcome = 'WouldWait'; Reason = $d.Reason; Sha = $Sha } }
                Wait-Merge $Ctx $PollSeconds
            }
            'Update' {
                if ($Ctx.WhatIf) { return [pscustomobject]@{ Outcome = 'WouldUpdate'; Reason = $d.Reason; Sha = $Sha } }
                if ($updates -ge 5) { return [pscustomobject]@{ Outcome = 'Stopped'; Reason = 'fell behind main 5 times'; Sha = $Sha } }
                $u = Invoke-BranchUpdate $Ctx $Pr $Sha
                if (-not $u.Ok) { return [pscustomobject]@{ Outcome = 'Stopped'; Reason = $u.Reason; Sha = $Sha } }
                Write-MergeLog $Ctx "PR $Pr updated with $($Ctx.BaseBranch): $Sha -> $($u.Sha)"
                $Sha = $u.Sha; $updates++
            }
            'Merge' {
                if ($Ctx.WhatIf) { return [pscustomobject]@{ Outcome = 'WouldMerge'; Reason = $d.Reason; Sha = $Sha } }
                $m = Invoke-MergePut $Ctx $Pr $Sha
                if ($m.Merged) { return [pscustomobject]@{ Outcome = 'Merged'; Reason = 'merged'; Sha = $Sha } }
                return [pscustomobject]@{ Outcome = 'Stopped'; Reason = "merge call did not report merged: $($m.Text)"; Sha = $Sha }
            }
        }
    }
    [pscustomobject]@{ Outcome = 'TimedOut'; Reason = 'timed out waiting for checks'; Sha = $Sha }
}

# ---- Queues, chain, plans ------------------------------------------------------------------------------------

function Read-QueueFile {
    param($Ctx, [string]$Queue)
    $lines = $null
    try { $lines = @(Get-Content -Path $Queue -ErrorAction Stop) } catch { Write-MergeLog $Ctx "QUEUE unreadable: $Queue"; return @() }
    foreach ($l in $lines) {
        $t = "$l".Trim()
        if (-not $t -or $t.StartsWith('#')) { continue }
        if ($t -match $script:QueueLine) { [pscustomobject]@{ Pr = [int]$Matches.pr; Prefix = $Matches.pre.ToLowerInvariant() } }
        elseif ($Ctx.Warned.Add($t)) { Write-MergeLog $Ctx "QUEUE ignored invalid line '$t'" }
    }
}

# One pass over the plans-only queue: merges what is ready, records what can never merge, leaves the rest for the next pass.
function Invoke-PlansQueuePass {
    param($Ctx, [string]$Queue, [switch]$RetryStopped)
    if (-not $Ctx.State) { Initialize-MergeState $Ctx -Context 'plans' }
    foreach ($it in @(Read-QueueFile $Ctx $Queue)) {
        if (Test-ItemFinished $Ctx $it.Pr $it.Prefix -RetryStopped:$RetryStopped) { continue }
        $p = Get-PullRequest $Ctx $it.Pr
        if (-not $p) { continue }
        if ($p.state -ne 'open') { Set-MergeItem $Ctx $it.Pr $p.head.sha 'closed' -Prefix $it.Prefix; continue }
        if (-not "$($p.head.sha)".StartsWith($it.Prefix, [StringComparison]::OrdinalIgnoreCase)) { Write-MergeLog $Ctx "SKIP $($it.Pr) head $($p.head.sha) expected $($it.Prefix)"; Set-MergeItem $Ctx $it.Pr $it.Prefix 'skipped' -Prefix $it.Prefix; continue }
        $d = Get-MergeDecision $Ctx $it.Pr $p.head.sha 'Plans'
        switch ($d.Action) {
            'Stop' { Write-MergeLog $Ctx "SKIP $($it.Pr) $($d.Reason)"; Set-MergeItem $Ctx $it.Pr $p.head.sha 'stopped' -Prefix $it.Prefix }
            'Closed' { Set-MergeItem $Ctx $it.Pr $p.head.sha $(if ($d.Reason -eq 'merged') { 'merged' } else { 'closed' }) -Prefix $it.Prefix }
            'Merge' {
                $m = Invoke-MergePut $Ctx $it.Pr $p.head.sha
                Write-MergeLog $Ctx "RESULT $($it.Pr) merged=$($m.Merged) $($m.Text)"
                Set-MergeItem $Ctx $it.Pr $p.head.sha $(if ($m.Merged) { 'merged' } elseif ($m.Dry) { 'queued' } else { 'stopped' }) -Prefix $it.Prefix
            }
        }
    }
}

# The live chain: the first unfinished "pr:headPrefix" line of $Queue (re-read on every pass) goes through
# Invoke-MergeWhenGreen; the plans-only queue gets a pass after each PR and whenever the queue is empty.
function Invoke-MergeChain {
    param($Ctx, [string]$Queue, [string]$PlansQueue, [int]$MaxMinutes = 840, [int]$PollSeconds = 120, [int]$ItemMaxMinutes = 360, [switch]$ExitWhenEmpty, [switch]$RetryStopped)
    Initialize-MergeState $Ctx -Context 'chain'
    $end = (& $Ctx.Now).AddMinutes($MaxMinutes)
    $failures = 0
    while ((& $Ctx.Now) -lt $end) {
        $next = @(Read-QueueFile $Ctx $Queue | Where-Object { -not (Test-ItemFinished $Ctx $_.Pr $_.Prefix -RetryStopped:$RetryStopped) }) | Select-Object -First 1
        if (-not $next) {
            if ($PlansQueue) { Invoke-PlansQueuePass $Ctx $PlansQueue -RetryStopped:$RetryStopped }
            if ($ExitWhenEmpty -or $Ctx.WhatIf) { break }
            Wait-Merge $Ctx $PollSeconds
            continue
        }
        $p = Get-PullRequest $Ctx $next.Pr
        if (-not $p) {
            $failures++
            if ($failures -ge $Ctx.MaxUnknown) { Write-MergeLog $Ctx "STOP $($next.Pr) pull request unreadable $failures times"; Set-MergeItem $Ctx $next.Pr $next.Prefix 'stopped' -Prefix $next.Prefix; $failures = 0 }
            elseif (-not $Ctx.WhatIf) { Wait-Merge $Ctx 60 } else { break }
            continue
        }
        $failures = 0
        if ($p.state -ne 'open') { Set-MergeItem $Ctx $next.Pr $p.head.sha $(if ($p.merged -eq $true) { 'merged' } else { 'closed' }) -Prefix $next.Prefix; continue }
        if (-not "$($p.head.sha)".StartsWith($next.Prefix, [StringComparison]::OrdinalIgnoreCase)) {
            Write-MergeLog $Ctx "SKIP $($next.Pr) head $($p.head.sha) expected $($next.Prefix)"
            Set-MergeItem $Ctx $next.Pr $next.Prefix 'skipped' -Prefix $next.Prefix
            continue
        }
        Write-MergeLog $Ctx "START $($next.Pr)"
        Set-MergeItem $Ctx $next.Pr $p.head.sha 'running' -Prefix $next.Prefix
        $r = Invoke-MergeWhenGreen $Ctx $next.Pr $p.head.sha -MaxMinutes $ItemMaxMinutes
        Write-MergeLog $Ctx "RESULT $($next.Pr) $($r.Outcome): $($r.Reason)"
        $state = switch ($r.Outcome) { 'Merged' { 'merged' } 'Closed' { 'closed' } 'Stopped' { 'stopped' } 'TimedOut' { 'stopped' } default { 'queued' } }
        Set-MergeItem $Ctx $next.Pr $r.Sha $state -Prefix $next.Prefix
        if ($PlansQueue) { Invoke-PlansQueuePass $Ctx $PlansQueue -RetryStopped:$RetryStopped }
    }
    Close-MergeState $Ctx -TimedOut:((& $Ctx.Now) -ge $end)
}

# ---- Merge train ---------------------------------------------------------------------------------------------

function Read-ItemList {
    param([string]$Items)
    foreach ($it in ($Items -split ',' | Where-Object { $_.Trim() })) {
        if ($it.Trim() -notmatch $script:QueueLine) { throw "Invalid item '$it'; expected pr:headPrefix with 9 to 40 hex characters." }
        [pscustomobject]@{ Pr = [int]$Matches.pr; Prefix = $Matches.pre.ToLowerInvariant() }
    }
}

# Runs git; $null when it exits non-zero, otherwise the output lines (possibly none).
function Invoke-GitRead { param([string[]]$GitArgs) $global:LASTEXITCODE = 0; $o = & git @GitArgs 2>$null; if ($LASTEXITCODE -ne 0) { return $null }; , @($o | ForEach-Object { "$_" }) }

# Builds ci/<Name>: origin/main plus every reviewed PR head, in order, in its own worktree. A PR that is a fork, whose
# head is not the reviewed one or that does not merge cleanly is left out. Pushes nothing.
function Invoke-BuildTrain {
    param($Ctx, [string]$Name, [string]$Items, [string]$WorktreeRoot)
    if ($Name -notmatch '^[\w.-]+$') { throw "Invalid train name '$Name'." }
    $list = @(Read-ItemList $Items)
    if ($null -eq (Invoke-GitRead @('fetch', '-q', 'origin', $Ctx.BaseBranch))) { throw 'git fetch failed.' }
    $base = Invoke-GitRead @('rev-parse', "origin/$($Ctx.BaseBranch)")
    if (-not $base) { throw 'cannot resolve the base.' }
    if (-not $WorktreeRoot) {
        $top = Invoke-GitRead @('rev-parse', '--show-toplevel')
        if (-not $top) { throw 'not inside a git repository.' }
        $WorktreeRoot = Join-Path $top[0] '.claude/worktrees'
    }
    $wt = Join-Path $WorktreeRoot $Name
    Write-MergeLog $Ctx "base $($base[0].Substring(0, 9))"
    if ($Ctx.WhatIf) { Write-MergeLog $Ctx "WHATIF would create worktree $wt on branch ci/$Name" }
    elseif ($null -eq (Invoke-GitRead @('worktree', 'add', '-q', '-b', "ci/$Name", $wt, "origin/$($Ctx.BaseBranch)"))) { throw 'worktree add failed.' }
    $in = @(); $out = @()
    foreach ($it in $list) {
        $p = Get-PullRequest $Ctx $it.Pr
        $why = if (-not $p) { 'pull request unreadable' }
        elseif ($p.state -ne 'open') { 'not open' }
        elseif (-not $p.head.repo -or "$($p.head.repo.full_name)" -ne $Ctx.Repository) { 'external fork pull request' }
        elseif (-not "$($p.head.sha)".StartsWith($it.Prefix, [StringComparison]::OrdinalIgnoreCase)) { "head $($p.head.sha) expected $($it.Prefix)" }
        if ($why) { Write-MergeLog $Ctx "OUT $($it.Pr) $why"; $out += $it.Pr; continue }
        if ($Ctx.WhatIf) { Write-MergeLog $Ctx "WHATIF would merge $($it.Pr) $($p.head.sha.Substring(0, 9))"; $in += $it.Pr; continue }
        if ($null -eq (Invoke-GitRead @('fetch', '-q', 'origin', "pull/$($it.Pr)/head"))) { Write-MergeLog $Ctx "OUT $($it.Pr) fetch failed"; $out += $it.Pr; continue }
        $sha = Invoke-GitRead @('rev-parse', 'FETCH_HEAD')
        if (-not $sha -or $sha[0] -ne $p.head.sha) { Write-MergeLog $Ctx "OUT $($it.Pr) fetched head differs from the API head"; $out += $it.Pr; continue }
        if ($null -eq (Invoke-GitRead @('-C', $wt, 'merge', '--no-ff', '--no-edit', '-m', "Merge PR $($it.Pr) into the train", $sha[0]))) {
            Write-MergeLog $Ctx "OUT $($it.Pr) conflict"; [void](Invoke-GitRead @('-C', $wt, 'merge', '--abort')); $out += $it.Pr; continue
        }
        Write-MergeLog $Ctx "IN $($it.Pr) $($sha[0].Substring(0, 9))"; $in += $it.Pr
    }
    [pscustomobject]@{ In = $in; Out = $out; Worktree = $wt }
}

# Lands a train: merges its PRs one after another without repeating their CI, only if the train's CI run succeeded on
# the train head, main moved only in AllowedOnMain since Base, and every PR still has the reviewed head, is in the
# train, is green and has no unresolved thread. At the end main's tree must equal the train's apart from AllowedOnMain.
# $null when main holds, since Base, only the squash commits this train's PRs produced (recorded in the state file) and
# commits that touch AllowedOnMain paths only; otherwise the reason. Fetches first, so it is run before every merge call.
function Test-MainAsExpected {
    param($Ctx, [string]$Base)
    if ($null -eq (Invoke-GitRead @('fetch', '-q', 'origin', $Ctx.BaseBranch))) { return 'git fetch failed' }
    $revs = Invoke-GitRead @('rev-list', '--parents', "$Base..origin/$($Ctx.BaseBranch)")
    if ($null -eq $revs) { return 'cannot list the commits of main' }
    $known = @($Ctx.State.items | Where-Object { $_.mergeSha } | ForEach-Object { $_.mergeSha })
    foreach ($line in $revs) {
        $parts = @("$line".Trim() -split '\s+' | Where-Object { $_ })
        if ($parts.Count -eq 0 -or $parts[0] -in $known) { continue }
        if ($parts.Count -gt 2) { return "main holds the merge commit $($parts[0]) that is not from this train" }
        $files = Invoke-GitRead @('diff-tree', '--no-commit-id', '--name-only', '-r', $parts[0])
        if ($null -eq $files) { return "cannot read the files of $($parts[0])" }
        $foreign = @($files | Where-Object { $_ -and -not (Test-PathAllowed $_ $Ctx.AllowedOnMain) })
        if ($foreign.Count -gt 0) { return "main moved: $($parts[0]) changed $($foreign -join ', ')" }
    }
    return $null
}

function Invoke-LandTrain {
    param($Ctx, [string]$Name, [long]$RunId, [string]$Base, [string]$Items, [int]$MergeRetries = 6, [int]$RetrySeconds = 15)
    if ($Name -notmatch '^[\w.-]+$') { throw "Invalid train name '$Name'." }
    if ($Base -notmatch '^[0-9a-f]{7,40}$') { throw "Base must be a commit sha (7 to 40 lowercase hex characters), got '$Base'." }
    $list = @(Read-ItemList $Items)
    Initialize-MergeState $Ctx -Context "land:$Name`:$RunId`:$Base"
    $stop = { param($m) Write-MergeLog $Ctx "TRAIN not landed: $m"; Close-MergeState $Ctx; return $false }
    $origin = Invoke-GitRead @('remote', 'get-url', 'origin')
    if (-not $origin -or "$($origin[0])" -notmatch "(?i)(^|[@/])$([regex]::Escape($script:GitHost))[:/]$([regex]::Escape($Ctx.Repository))(\.git)?/?$") { return (& $stop "origin is not $($script:GitHost)/$($Ctx.Repository)") }
    if ($null -eq (Invoke-GitRead @('fetch', '-q', 'origin', $Ctx.BaseBranch, "ci/$Name"))) { return (& $stop 'git fetch failed') }
    $t = Invoke-GitRead @('rev-parse', "origin/ci/$Name")
    if (-not $t) { return (& $stop 'train branch unreadable') }
    $train = $t[0]
    # Base is where the train was built: an ancestor of both the train and main, otherwise "main moved since Base" means nothing.
    foreach ($tip in $train, "origin/$($Ctx.BaseBranch)") {
        $global:LASTEXITCODE = 0; & git merge-base --is-ancestor $Base $tip 2>$null
        if ($LASTEXITCODE -ne 0) { return (& $stop "base $Base is not an ancestor of $tip") }
    }
    $run = Invoke-GhRead $Ctx @('api', "repos/$($Ctx.Repository)/actions/runs/$RunId")
    if (-not $run -or $run.Data.status -ne 'completed' -or $run.Data.conclusion -ne 'success' -or $run.Data.head_sha -ne $train) { return (& $stop "CI run $RunId is not a success on the train head $train") }
    # Any green workflow run on that sha is not enough: the train head itself needs a successful ci-result and no failed check.
    $tr = Get-CheckRuns $Ctx $train
    $owner = @($tr | Where-Object { $_.name -eq 'ci-result' -and "$($_.details_url)" -match "/actions/runs/$RunId(/|$)" })
    if ($null -ne $tr -and $owner.Count -eq 0) { return (& $stop "run $RunId does not own the ci-result of the train head $train") }
    if ($null -eq $tr -or @($owner | Where-Object { $_.status -ne 'completed' -or $_.conclusion -ne 'success' }).Count -gt 0 -or @($tr | Where-Object { $_.status -eq 'completed' -and $_.conclusion -notin 'success', 'neutral', 'skipped' }).Count -gt 0) { return (& $stop "no successful ci-result (or a failed check) on the train head $train") }
    $todo = @(); $heads = @()
    foreach ($it in $list) {
        $fin = Find-MergeItem $Ctx $it.Pr $it.Prefix
        if ($fin -and (Test-ItemFinished $Ctx $it.Pr $it.Prefix -RetryStopped)) { $heads += $fin.head; continue }
        $p = Get-PullRequest $Ctx $it.Pr
        if (-not $p -or -not "$($p.head.sha)".StartsWith($it.Prefix, [StringComparison]::OrdinalIgnoreCase)) { return (& $stop "$($it.Pr) unreadable or head is not the reviewed one") }
        $heads += $p.head.sha
        if ($p.state -ne 'open') {
            # A crash between the merge call and the state write: the PR is merged with the reviewed head, go on.
            $own = $p.head.repo -and "$($p.head.repo.full_name)" -eq $Ctx.Repository -and "$($p.base.ref)" -eq $Ctx.BaseBranch
            if ($own -and $p.merged -eq $true -and "$($p.merge_commit_sha)" -match '^[0-9a-f]{40}$') { Set-MergeItem $Ctx $it.Pr $p.head.sha 'merged' -Prefix $it.Prefix -MergeSha $p.merge_commit_sha; Write-MergeLog $Ctx "PR $($it.Pr) was already merged as $($p.merge_commit_sha); recorded"; continue }
            return (& $stop "$($it.Pr) is closed and was not merged with the reviewed head")
        }
        $global:LASTEXITCODE = 0; & git merge-base --is-ancestor $p.head.sha $train 2>$null
        if ($LASTEXITCODE -ne 0) { return (& $stop "$($it.Pr) head $($p.head.sha) is not in the train") }
        $d = Get-MergeDecision $Ctx $it.Pr $p.head.sha 'Train'
        if ($d.Action -ne 'Merge') { return (& $stop "$($it.Pr) $($d.Action): $($d.Reason)") }
        $todo += [pscustomobject]@{ Pr = $it.Pr; Sha = $p.head.sha; Prefix = $it.Prefix }
    }
    # The train holds nothing but the listed PR heads and the merge commits that joined them.
    # Each of those merge commits must have exactly the tree a plain merge of its two parents gives: no hand-made content.
    $only = Invoke-GitRead (@('log', '--format=%H|%P|%s', "$Base..$train") + @($heads | ForEach-Object { "^$_" }))
    if ($null -eq $only) { return (& $stop 'cannot list the commits of the train') }
    $nums = @($list | ForEach-Object { $_.Pr })
    foreach ($line in $only) {
        if (-not $line) { continue }
        if ($line -notmatch '^([0-9a-f]{40})\|([0-9a-f]{40}) ([0-9a-f]{40})\|Merge PR (\d+) into the train$' -or [int]$Matches[4] -notin $nums) { return (& $stop "the train holds a commit that is not the merge of a listed PR: $line") }
        $h, $p1, $p2 = $Matches[1], $Matches[2], $Matches[3]
        $plain = Invoke-GitRead @('merge-tree', '--write-tree', $p1, $p2)
        $tree = Invoke-GitRead @('rev-parse', "$h^{tree}")
        if (-not $plain -or -not $tree -or $plain[0] -ne $tree[0]) { return (& $stop "the train commit $h differs from a plain merge of its parents (or that could not be verified)") }
    }
    foreach ($x in $todo) {
        $m = $null
        for ($i = 0; $i -lt $MergeRetries -and -not ($m -and ($m.Merged -or $m.Dry)); $i++) {  # GitHub recomputes mergeability after each merge
            if ($i -gt 0) { Wait-Merge $Ctx $RetrySeconds }
            # Before EVERY merge call, a retry included: a failed call may mean main moved under us.
            $why = Test-MainAsExpected $Ctx $Base
            if ($why) { return (& $stop "before $($x.Pr): $why") }
            $m = Invoke-MergePut $Ctx $x.Pr $x.Sha
        }
        Write-MergeLog $Ctx "RESULT $($x.Pr) merged=$($m.Merged) $($m.Text)"
        if (-not $m.Merged) { if ($m.Dry) { continue }; Set-MergeItem $Ctx $x.Pr $x.Sha 'stopped' -Prefix $x.Prefix; return (& $stop "stopped at $($x.Pr)") }
        $ms = $m.MergeSha
        if (-not $ms) { $after = Get-PullRequest $Ctx $x.Pr; $ms = "$($after.merge_commit_sha)" }
        Set-MergeItem $Ctx $x.Pr $x.Sha 'merged' -Prefix $x.Prefix -MergeSha $ms
        if ($ms -notmatch '^[0-9a-f]{40}$') { return (& $stop "the merge commit of $($x.Pr) is unknown, so main cannot be checked against it") }
    }
    if ($Ctx.WhatIf) { Write-MergeLog $Ctx "WHATIF train $train would land $($todo.Count) PR(s)"; return $true }
    if ($null -eq (Invoke-GitRead @('fetch', '-q', 'origin', $Ctx.BaseBranch))) { return (& $stop 'final fetch failed') }
    $diff = Invoke-GitRead @('diff', '--name-only', $train, "origin/$($Ctx.BaseBranch)")
    if ($null -eq $diff) { return (& $stop 'cannot compare main with the train') }
    $differs = @($diff | Where-Object { $_ -and -not (Test-PathAllowed $_ $Ctx.AllowedOnMain) })
    if ($differs.Count -gt 0) { return (& $stop "LANDED but main differs from the tested tree in: $($differs -join ', ')") }
    Write-MergeLog $Ctx "TRAIN LANDED: main equals the tested tree $train"
    Close-MergeState $Ctx
    return $true
}
