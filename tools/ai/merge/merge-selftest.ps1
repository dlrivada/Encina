<#
.SYNOPSIS
    Offline self-test of the merge tooling: a fake gh and a fake git drive the real library; no network call is made.
.DESCRIPTION
    Covers the invariants of #5163, including the two fail-open holes of the old scripts (an empty check list, a failed
    compare call) and the fork refusal. Exit code 0 when every case passes. Safe to run inside .claude/worktrees: the
    fake gh is the only gh there is, and the library accepts that case explicitly (Assert-MergeAllowed).
.EXAMPLE
    pwsh -NoProfile -File tools/ai/merge/merge-selftest.ps1
#>
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '_merge-lib.ps1')
$env:GH_HOST = 'selftest.invalid'   # a stray real gh could not reach GitHub, and the library's fake-gh guard checks it
$tmp = Join-Path ([IO.Path]::GetTempPath()) "merge-selftest-$PID"
New-Item -ItemType Directory -Force -Path $tmp | Out-Null
$repo = $script:DefaultRepository
$S = 'a' * 40; $S2 = 'b' * 40; $P2 = 'c' * 40; $TRAIN = 'd' * 40

# ---- fake gh ----------------------------------------------------------------------------------------------------
$script:GhCalls = [System.Collections.Generic.List[string]]::new()
$script:Mutations = [System.Collections.Generic.List[string]]::new()
$script:GitCalls = [System.Collections.Generic.List[string]]::new()

function New-Pr([int]$N, [string]$Sha) { @{ number = $N; state = 'open'; merged = $false; draft = $false; head = @{ sha = $Sha; repo = @{ full_name = $repo } }; base = @{ ref = 'main' } } }
function New-Checks([string[]]$Names = @('build', 'ci-result')) { , @($Names | ForEach-Object { @{ name = $_; status = 'completed'; conclusion = 'success'; details_url = "https://ci.invalid/actions/runs/77/job/$_" } }) }
function New-World {
    @{
        Pulls = @{ 100 = (New-Pr 100 $S) }; Checks = @{ $S = (New-Checks) }; Behind = @{ $S = 0 }; Delta = @{}; ParentBehind = @{}; Commits = @{}
        Files = @{}; Pages = @(, @($false, $false)); TotalOverride = $null; ThreadsFail = $false; Merge = 'ok'; UpdateTo = $null; Run = $null; DeltaFail = $false
    }
}
function gh {
    $a = @($args); $script:GhCalls.Add(($a -join ' ')); $global:LASTEXITCODE = 0
    $method = 'GET'; $path = $null; $f = @{}
    for ($i = 1; $i -lt $a.Count; $i++) {
        if ($a[$i] -eq '-X') { $method = $a[++$i] }
        elseif ($a[$i] -in '-f', '-F') { $k, $v = $a[++$i] -split '=', 2; $f[$k] = $v }
        elseif (-not $path) { $path = $a[$i] }
    }
    $w = $script:World
    $fail = { $global:LASTEXITCODE = 1 }
    if ($a[0] -ne 'api' -or -not $path) { & $fail; return }
    if ($path -eq 'graphql') {
        if ($w.ThreadsFail) { & $fail; return }
        $idx = if ($f.after) { [int]($f.after.Substring(1)) } else { 0 }
        $pages = if ($w.PagesByPr -and $w.PagesByPr.ContainsKey([int]$f.n)) { $w.PagesByPr[[int]$f.n] } else { $w.Pages }; $total = ($pages | ForEach-Object { @($_).Count } | Measure-Object -Sum).Sum
        if ($null -ne $w.TotalOverride) { $total = $w.TotalOverride }
        $nodes = @($pages[$idx] | ForEach-Object { @{ isResolved = -not [bool]$_ } })   # a page lists "unresolved?" flags
        @{ data = @{ repository = @{ pullRequest = @{ reviewThreads = @{ totalCount = $total; pageInfo = @{ hasNextPage = ($idx + 1 -lt $pages.Count); endCursor = "c$($idx + 1)" }; nodes = $nodes } } } } } | ConvertTo-Json -Depth 9
        return
    }
    $p = $path -replace "^repos/$([regex]::Escape($repo))/", ''
    if ($method -ne 'GET') { $script:Mutations.Add("$method $p $($f.sha)$($f.expected_head_sha)") }
    switch -Regex ($p) {
        '^pulls/(\d+)/merge$' {
            $mode = if ($w.MergeFailPr -eq [int]$Matches[1]) { 'notmerged' } else { $w.Merge }
            if ($mode -eq 'ok') {
                $script:MergeCounter++; $ms = ('{0:x}' -f $script:MergeCounter).PadLeft(40, '0'); $script:Git.MainCommits += $ms
                if ($w.ForeignAfterMerge) { $fc = 'ee' * 20; $script:Git.MainCommits += $fc; $script:Git.CommitFiles[$fc] = @('src/evil.cs') }
                if ($w.NoSha) { '{"merged":true}' } else { "{`"merged`":true,`"sha`":`"$ms`"}" }
            }
            elseif ($mode -eq 'fail') { & $fail }
            else {
                if ($w.ForeignAfterFail) { $fc = 'dd' * 20; $script:Git.MainCommits += $fc; $script:Git.CommitFiles[$fc] = @('src/evil.cs') }
                '{"merged":false,"message":"nope"}'
            }
            return
        }
        '^pulls/(\d+)/update-branch$' { if ($w.UpdateTo) { $w.Pulls[[int]$Matches[1]].head.sha = $w.UpdateTo }; '{"message":"queued"}'; return }
        '^pulls/(\d+)/files' { $n = [int]$Matches[1]; if ($null -eq $w.Files[$n]) { & $fail } else { ConvertTo-Json -InputObject @($w.Files[$n] | ForEach-Object { @{ filename = $_ } }) }; return }
        '^pulls/(\d+)$' { $x = $w.Pulls[[int]$Matches[1]]; if ($null -eq $x) { & $fail } else { $x | ConvertTo-Json -Depth 6 }; return }
        '^commits/(\w+)/check-runs' {
            $key = $Matches[1]; $c = $w.Checks[$key]; $page = if ($p -match '&page=(\d+)') { [int]$Matches[1] } else { 1 }
            if ($null -eq $c -and -not $w.Checks.ContainsKey($key)) { & $fail; return }
            $c = @($c); $tc = if ($w.CheckTotal) { $w.CheckTotal } else { $c.Count }
            @{ total_count = $tc; check_runs = @($c | Select-Object -Skip (($page - 1) * 100) -First 100) } | ConvertTo-Json -Depth 6; return
        }
        '^commits/(\w+)$' { $x = $w.Commits[$Matches[1]]; if ($null -eq $x) { & $fail } else { @{ parents = @($x | ForEach-Object { @{ sha = $_ } }) } | ConvertTo-Json -Depth 4 }; return }
        '^compare/(\w+)\.\.\.(\w+)$' {
            $first = $Matches[1]; $second = $Matches[2]
            if ($first -eq 'main') { $b = $w.Behind[$second]; if ($null -eq $b -or $b -eq 'fail') { & $fail } else { @{ behind_by = $b } | ConvertTo-Json }; return }
            if ($w.DeltaFail) { & $fail; return }
            @{ behind_by = [int]$w.ParentBehind[$first]; files = @($w.Delta[$first] | ForEach-Object { @{ filename = $_ } }) } | ConvertTo-Json -Depth 4; return
        }
        '^actions/runs/(\d+)$' { if ($null -eq $w.Run) { & $fail } else { $w.Run | ConvertTo-Json }; return }
        default { & $fail }
    }
}

# ---- fake git ---------------------------------------------------------------------------------------------------
function New-GitWorld { @{ Train = $TRAIN; Base = '1234567'; MainCommits = @(); CommitFiles = @{}; TrainLog = @("$('1' * 40)|$('2' * 40) $S|Merge PR 100 into the train", "$('3' * 40)|$('1' * 40) $S2|Merge PR 101 into the train"); TreeOf = @{}; MergeTreeFail = $false; Origin = "https://github.com/$repo.git"; Final = @(); InTrain = @($S, $S2, '1234567'); Conflicts = @(); Fetched = @{}; DiffFail = $false; LastFetch = 0 } }
function git {
    $a = @($args); $script:GitCalls.Add(($a -join ' ')); $global:LASTEXITCODE = 0
    if ($a[0] -eq '-C') { $a = $a[2..($a.Count - 1)] }
    $g = $script:Git
    switch ($a[0]) {
        'fetch' { if ($a[-1] -match 'pull/(\d+)/head') { $g.LastFetch = [int]$Matches[1] }; return }
        'merge-tree' { if ($g.MergeTreeFail) { $global:LASTEXITCODE = 1 } else { 'tree1' }; return }
        'rev-parse' { if ($a[1] -like '*^{tree}') { $sha = $a[1] -replace '\^\{tree\}$', ''; if ($g.TreeOf[$sha]) { $g.TreeOf[$sha] } else { 'tree1' }; return }; switch ($a[1]) { 'origin/main' { 'mainsha0000000000' } '--show-toplevel' { 'C:/fake' } 'FETCH_HEAD' { $g.Fetched[$g.LastFetch] } default { $g.Train } }; return }
        'diff' { if ($g.DiffFail) { $global:LASTEXITCODE = 1; return }; $g.Final; return }
        'rev-list' { if ($g.DiffFail) { $global:LASTEXITCODE = 1; return }; $g.MainCommits; return }
        'diff-tree' { if ($g.DiffFail) { $global:LASTEXITCODE = 1; return }; $g.CommitFiles[$a[-1]]; return }
        'log' { $g.TrainLog; return }
        'remote' { $g.Origin; return }
        'merge-base' { if ($g.InTrain -notcontains $a[2]) { $global:LASTEXITCODE = 1 }; return }
        'merge' { if ($a[1] -ne '--abort' -and $g.Conflicts -contains $a[-1]) { $global:LASTEXITCODE = 1 }; return }
        default { return }
    }
}

# ---- harness ----------------------------------------------------------------------------------------------------
$script:Results = [System.Collections.Generic.List[object]]::new()
$script:Diagnostics = [System.Collections.Generic.List[string]]::new(); $script:LastCtx = $null
$script:Clock = [DateTime]::new(2030, 1, 1, 10, 0, 0, [DateTimeKind]::Utc)
$script:OnSleep = $null; $script:Sleeps = 0
function New-Case {
    param([switch]$State, [switch]$WhatIf)
    $script:World = New-World; $script:Git = New-GitWorld; $script:GhCalls.Clear(); $script:Mutations.Clear(); $script:GitCalls.Clear()
    $script:Clock = [DateTime]::new(2030, 1, 1, 10, 0, 0, [DateTimeKind]::Utc); $script:OnSleep = $null; $script:Sleeps = 0
    $sf = if ($State) { Join-Path $tmp "state-$([guid]::NewGuid().ToString('N')).json" }
    $c = New-MergeContext -StateFile $sf -WhatIf:$WhatIf -FakeGhOnly
    $c.Now = { $script:Clock }
    $c.Sleep = { param($secs) $script:Sleeps++; $script:Clock = $script:Clock.AddSeconds($secs); if ($script:OnSleep) { & $script:OnSleep } }
    $c.UpdateWaitSeconds = 1
    $script:LastCtx = $c
    $c
}
function Merges { @($script:Mutations | Where-Object { $_ -like 'PUT pulls/*/merge *' }).Count }
function Updates { @($script:Mutations | Where-Object { $_ -like '*update-branch*' }).Count }
function Test {
    param([string]$Name, [scriptblock]$Body)
    $ok = $false; $err = ''
    try { $r = & $Body 6>$null; $ok = ($r -is [bool] -and $r) } catch { $err = $_.Exception.Message }   # a body that leaks output fails
    $script:Results.Add([pscustomobject]@{ Name = $Name; Ok = $ok; Error = $err })
    if (-not $ok) { $script:Diagnostics.Add("--- $Name`n$(($script:LastCtx.Lines | Select-Object -Last 12) -join "`n")`n$(($script:Mutations | Select-Object -Last 8) -join "`n")") }
}
function Run-Wg($c, [int]$Max = 10) { Invoke-MergeWhenGreen $c 100 $S -MaxMinutes $Max -PollSeconds 60 6>$null }
function Add-UpdatedHead($w) {
    $w.Behind[$S] = 2; $w.Delta[$S] = @('src/x.cs'); $w.UpdateTo = $S2
    $w.Commits[$S2] = @($S, $P2); $w.ParentBehind[$P2] = 0; $w.Checks[$S2] = (New-Checks); $w.Behind[$S2] = 0
}

# ---- cases: merge-when-green -------------------------------------------------------------------------------------
Test 'green PR merges, pinned to the reviewed head' { $c = New-Case; $r = Run-Wg $c; $r.Outcome -eq 'Merged' -and (Merges) -eq 1 -and ($script:Mutations -contains "PUT pulls/100/merge $S") }
Test 'failing check stops' { $c = New-Case; $script:World.Checks[$S] = (New-Checks) + @(@{ name = 'tests'; status = 'completed'; conclusion = 'failure' }); (Run-Wg $c).Outcome -eq 'Stopped' -and (Merges) -eq 0 }
Test 'pending check waits, then merges' {
    $c = New-Case; $script:World.Checks[$S] = @(@{ name = 'ci-result'; status = 'in_progress'; conclusion = $null })
    $script:OnSleep = { if ($script:Sleeps -ge 2) { $script:World.Checks[$S] = (New-Checks) } }
    (Run-Wg $c).Outcome -eq 'Merged' -and $script:Sleeps -ge 2 -and (Merges) -eq 1
}
Test 'checks pending forever time out without merging' { $c = New-Case; $script:World.Checks[$S] = @(@{ name = 'ci-result'; status = 'queued'; conclusion = $null }); (Run-Wg $c 5).Outcome -eq 'TimedOut' -and (Merges) -eq 0 }
Test 'head moved stops' { $c = New-Case; $script:World.Pulls[100].head.sha = $S2; (Run-Wg $c).Outcome -eq 'Stopped' -and (Merges) -eq 0 }
Test 'unresolved thread blocks' { $c = New-Case; $script:World.Pages = @(, @($true, $false)); $r = Run-Wg $c; $r.Outcome -eq 'Stopped' -and $r.Reason -like '*unresolved*' -and (Merges) -eq 0 }
Test 'thread-query failure waits and never merges' { $c = New-Case; $script:World.ThreadsFail = $true; $r = Run-Wg $c; $r.Outcome -eq 'Stopped' -and $script:Sleeps -ge 1 -and (Merges) -eq 0 }
Test 'thread-query failure that heals merges after waiting' { $c = New-Case; $script:World.ThreadsFail = $true; $script:OnSleep = { $script:World.ThreadsFail = $false }; (Run-Wg $c).Outcome -eq 'Merged' -and $script:Sleeps -ge 1 }
Test 'more than 100 threads are paged: an unresolved one on page 3 blocks' {
    $c = New-Case; $script:World.Pages = @((, $false * 100), (, $false * 100), @($false, $true)); $r = Run-Wg $c
    $r.Outcome -eq 'Stopped' -and (Merges) -eq 0 -and @($script:GhCalls | Where-Object { $_ -like '*graphql*' }).Count -ge 3
}
Test 'more than 100 threads all resolved merges' { $c = New-Case; $script:World.Pages = @((, $false * 100), (, $false * 100), @($false)); (Run-Wg $c).Outcome -eq 'Merged' }
Test 'fewer threads read than totalCount fails closed' { $c = New-Case; $script:World.TotalOverride = 150; (Run-Wg $c).Outcome -eq 'Stopped' -and (Merges) -eq 0 }
Test 'behind main with a clean main-only merge head continues on the new head' {
    $c = New-Case; Add-UpdatedHead $script:World; $r = Run-Wg $c
    $r.Outcome -eq 'Merged' -and $r.Sha -eq $S2 -and (Updates) -eq 1 -and ($script:Mutations -contains "PUT pulls/100/merge $S2")
}
Test 'behind main with a foreign head stops' { $c = New-Case; Add-UpdatedHead $script:World; $script:World.Commits[$S2] = @($P2, $P2); (Run-Wg $c).Outcome -eq 'Stopped' -and (Merges) -eq 0 }
Test 'behind main whose second parent is not on main stops' { $c = New-Case; Add-UpdatedHead $script:World; $script:World.ParentBehind[$P2] = 4; (Run-Wg $c).Outcome -eq 'Stopped' -and (Merges) -eq 0 }
Test 'docs-only delta skips the update' { $c = New-Case; $script:World.Behind[$S] = 3; $script:World.Delta[$S] = @('docs/plans/a.md'); (Run-Wg $c).Outcome -eq 'Merged' -and (Updates) -eq 0 }
Test 'an empty delta counts as not only plans (update is attempted, no merge)' { $c = New-Case; $script:World.Behind[$S] = 3; $script:World.Delta[$S] = @(); $r = Run-Wg $c; (Updates) -eq 1 -and (Merges) -eq 0 -and $r.Outcome -eq 'Stopped' }
Test 'a failed delta call counts as not only plans' { $c = New-Case; $script:World.Behind[$S] = 3; $script:World.DeltaFail = $true; $r = Run-Wg $c; (Updates) -eq 1 -and (Merges) -eq 0 }
Test 'fork PR is refused' { $c = New-Case; $script:World.Pulls[100].head.repo.full_name = 'someone/else'; $r = Run-Wg $c; $r.Outcome -eq 'Stopped' -and $r.Reason -like '*fork*' -and (Merges) -eq 0 }
Test 'PR whose fork repository was deleted is refused' { $c = New-Case; $script:World.Pulls[100].head.repo = $null; (Run-Wg $c).Outcome -eq 'Stopped' -and (Merges) -eq 0 }
Test 'HOLE 1: an empty check_runs list never merges' { $c = New-Case; $script:World.Checks[$S] = @(); (Run-Wg $c 5).Outcome -eq 'TimedOut' -and (Merges) -eq 0 }
Test 'HOLE 1: green checks without ci-result never merge' { $c = New-Case; $script:World.Checks[$S] = (New-Checks @('build', 'lint')); (Run-Wg $c 5).Outcome -eq 'TimedOut' -and (Merges) -eq 0 }
Test 'HOLE 1: ci-result skipped is not success' { $c = New-Case; $script:World.Checks[$S] = @(@{ name = 'ci-result'; status = 'completed'; conclusion = 'skipped' }); (Run-Wg $c).Outcome -eq 'Stopped' -and (Merges) -eq 0 }
Test 'HOLE 1: a failed check-runs answer waits and never merges' { $c = New-Case; $script:World.Checks.Remove($S); $r = Run-Wg $c; $r.Outcome -eq 'Stopped' -and $script:Sleeps -ge 1 -and (Merges) -eq 0 }
Test 'check runs are paged: a failure on page 2 stops' {
    $c = New-Case; $script:World.Checks[$S] = (New-Checks) + @(1..120 | ForEach-Object { @{ name = "j$_"; status = 'completed'; conclusion = 'success' } }) + @(@{ name = 'late'; status = 'completed'; conclusion = 'failure' })
    $r = Run-Wg $c; $r.Outcome -eq 'Stopped' -and $r.Reason -like '*late*' -and (Merges) -eq 0
}
Test 'check runs fewer than total_count fail closed' { $c = New-Case; $script:World.CheckTotal = 300; $r = Run-Wg $c; $r.Outcome -eq 'Stopped' -and (Merges) -eq 0 }
Test 'HOLE 2: a failed compare call is not read as "not behind": wait, then stop' { $c = New-Case; $script:World.Behind[$S] = 'fail'; $r = Run-Wg $c; $r.Outcome -eq 'Stopped' -and $script:Sleeps -ge 4 -and (Merges) -eq 0 }
Test 'a merge answer without merged:true is a stop, not a success' { $c = New-Case; $script:World.Merge = 'notmerged'; $r = Run-Wg $c; $r.Outcome -eq 'Stopped' -and (Merges) -eq 1 }
Test 'a failed merge call is a stop' { $c = New-Case; $script:World.Merge = 'fail'; (Run-Wg $c).Outcome -eq 'Stopped' }
Test 'a PR whose base is not main is refused' { $c = New-Case; $script:World.Pulls[100].base.ref = 'release'; (Run-Wg $c).Outcome -eq 'Stopped' -and (Merges) -eq 0 }
Test 'a draft PR is refused' { $c = New-Case; $script:World.Pulls[100].draft = $true; (Run-Wg $c).Outcome -eq 'Stopped' -and (Merges) -eq 0 }
Test 'a PR merged by someone else ends as Merged without a call' { $c = New-Case; $script:World.Pulls[100].state = 'closed'; $script:World.Pulls[100].merged = $true; (Run-Wg $c).Outcome -eq 'Merged' -and (Merges) -eq 0 }
Test '-WhatIf evaluates, prints and writes nothing (no GitHub write, no state file, no log file)' {
    $c = New-Case -State -WhatIf; $c.Log = Join-Path $tmp 'whatif.log'; $r = Run-Wg $c
    $r.Outcome -eq 'WouldMerge' -and $script:Mutations.Count -eq 0 -and -not (Test-Path $c.StateFile) -and -not (Test-Path $c.Log)
}
Test 'a PR behind main with an unresolved thread is not updated' { $c = New-Case; Add-UpdatedHead $script:World; $script:World.Pages = @(, @($true)); $r = Run-Wg $c; $r.Outcome -eq 'Stopped' -and (Updates) -eq 0 -and (Merges) -eq 0 }
Test 'a PR behind main whose thread query fails is not updated' { $c = New-Case; Add-UpdatedHead $script:World; $script:World.ThreadsFail = $true; [void](Run-Wg $c); (Updates) -eq 0 -and (Merges) -eq 0 }
Test 'update-branch is pinned to the reviewed head' { $c = New-Case; Add-UpdatedHead $script:World; [void](Run-Wg $c); $script:Mutations -contains "PUT pulls/100/update-branch $S" }
Test '-WhatIf of a behind PR reports the update without running it' { $c = New-Case -WhatIf; Add-UpdatedHead $script:World; (Run-Wg $c).Outcome -eq 'WouldUpdate' -and $script:Mutations.Count -eq 0 }

# ---- cases: chain, state, resume ---------------------------------------------------------------------------------
function Add-Pr($n, $sha) { $w = $script:World; $w.Pulls[$n] = (New-Pr $n $sha); $w.Checks[$sha] = (New-Checks); $w.Behind[$sha] = 0 }
function Write-Queue($lines) { $q = Join-Path $tmp "q-$([guid]::NewGuid().ToString('N')).txt"; [IO.File]::WriteAllLines($q, [string[]]$lines); $q }
function Run-Chain($c, $q, $plans) { Invoke-MergeChain $c -Queue $q -PlansQueue $plans -MaxMinutes 60 -PollSeconds 60 -ItemMaxMinutes 10 -ExitWhenEmpty 6>$null }
Test 'chain merges lines in order, ignoring comments and invalid lines; state file records them' {
    $c = New-Case -State; Add-Pr 101 ('e' * 40); $q = Write-Queue @('# comment', '100:aaaaaaaaa', 'junk', '101:eeeeeeeee'); Run-Chain $c $q $null
    $m = @($script:Mutations | Where-Object { $_ -like 'PUT pulls/*/merge *' })
    $st = Get-Content -Raw $c.StateFile | ConvertFrom-Json
    $m.Count -eq 2 -and $m[0] -like '*pulls/100/*' -and $m[1] -like '*pulls/101/*' -and $st.version -eq 1 -and @($st.items | Where-Object state -eq 'merged').Count -eq 2 -and $st.endedUtc
}
Test 'chain: a PR updated with main is merged once and the chain moves on (no livelock)' {
    $c = New-Case -State; Add-UpdatedHead $script:World; Add-Pr 101 ('e' * 40); $q = Write-Queue @('100:aaaaaaaaa', '101:eeeeeeeee'); Run-Chain $c $q $null
    $m = @($script:Mutations | Where-Object { $_ -like 'PUT pulls/*/merge *' })
    $m.Count -eq 2 -and $script:GhCalls.Count -lt 200 -and @((Get-Content -Raw $c.StateFile | ConvertFrom-Json).items | Where-Object pr -eq 100).Count -eq 1
}
Test 'chain: a PR closed after its head moved past the prefix is finished, not retried forever' {
    $c = New-Case -State; $script:World.Pulls[100].state = 'closed'; $script:World.Pulls[100].head.sha = $S2; $q = Write-Queue @('100:aaaaaaaaa'); Run-Chain $c $q $null
    $script:GhCalls.Count -lt 20 -and (Merges) -eq 0
}
Test 'the chain never merges a line whose head prefix no longer matches' {
    $c = New-Case -State; $q = Write-Queue @('100:bbbbbbbbb'); Run-Chain $c $q $null
    (Merges) -eq 0 -and @((Get-Content -Raw $c.StateFile | ConvertFrom-Json).items | Where-Object state -eq 'skipped').Count -eq 1
}
Test 'resume after a simulated death skips merged items and repeats nothing' {
    $c = New-Case -State; Add-Pr 101 ('e' * 40); $script:World.Checks[('e' * 40)] = @(@{ name = 'ci-result'; status = 'in_progress'; conclusion = $null })
    $q = Write-Queue @('100:aaaaaaaaa', '101:eeeeeeeee')
    $script:OnSleep = { throw 'session died' }
    try { Run-Chain $c $q $null } catch { }
    $firstMerges = Merges; $sf = $c.StateFile
    $c2 = New-Case; $c2.StateFile = $sf; $script:World = New-World; Add-Pr 101 ('e' * 40); $script:GhCalls.Clear(); $script:Mutations.Clear()
    $c2.Now = { $script:Clock }; Run-Chain $c2 $q $null
    $firstMerges -eq 1 -and (Merges) -eq 1 -and ($script:Mutations -like '*pulls/101/*').Count -eq 1 -and @($script:GhCalls | Where-Object { $_ -like '*pulls/100*' }).Count -eq 0
}
Test 'an unreadable state file stops the run and is not overwritten' {
    $c = New-Case -State; [IO.File]::WriteAllText($c.StateFile, '{ not json'); $q = Write-Queue @('100:aaaaaaaaa')
    $threw = $false; try { Run-Chain $c $q $null } catch { $threw = $true }
    $threw -and (Get-Content -Raw $c.StateFile) -eq '{ not json' -and (Merges) -eq 0
}
Test 'a chain that hits its time limit is recorded as timed out, not finished' {
    $c = New-Case -State; $script:World.Checks[$S] = @(@{ name = 'ci-result'; status = 'queued'; conclusion = $null }); $q = Write-Queue @('100:aaaaaaaaa')
    Invoke-MergeChain $c -Queue $q -MaxMinutes 3 -PollSeconds 60 -ItemMaxMinutes 1 6>$null
    $t = $script:Clock; (Get-MergeStatus $c.StateFile ({ $t }.GetNewClosure())).Status -eq 'timed out'
}
Test 'the heartbeat is written at least every minute while waiting' {
    $c = New-Case -State; $script:World.Checks[$S] = @(@{ name = 'ci-result'; status = 'queued'; conclusion = $null })
    Initialize-MergeState $c; $seen = [System.Collections.Generic.HashSet[string]]::new()
    $script:OnSleep = { [void]$seen.Add("$((Get-Content -Raw $c.StateFile | ConvertFrom-Json).heartbeatUtc.ToUniversalTime().ToString('o'))") }
    [void](Invoke-MergeWhenGreen $c 100 $S -MaxMinutes 5 -PollSeconds 60 6>$null)
    $seen.Count -ge 8
}
Test 'Status reports a dead run, a running one and a finished one' {
    $c = New-Case -State; Initialize-MergeState $c; $t0 = $script:Clock
    $dead = Get-MergeStatus $c.StateFile ({ $t0.AddMinutes(11) }.GetNewClosure()); $live = Get-MergeStatus $c.StateFile ({ $t0.AddMinutes(2) }.GetNewClosure())
    Close-MergeState $c; $done = Get-MergeStatus $c.StateFile ({ $t0.AddMinutes(30) }.GetNewClosure())
    $dead.Status -eq 'dead run' -and $live.Status -eq 'running' -and $done.Status -eq 'finished' -and (Get-MergeStatus (Join-Path $tmp 'none.json')).Status -eq 'no state'
}

# ---- cases: plans queue ------------------------------------------------------------------------------------------
function Run-Plans($c, $q) { Invoke-PlansQueuePass $c $q 6>$null }
function Add-PlanPr($n, $sha, $files) { Add-Pr $n $sha; $script:World.Files[$n] = $files; $script:World.Checks[$sha] = (New-Checks @('ci-result', 'Analyze')) }
Test 'plans queue merges a green plans-only PR without updating it' {
    $c = New-Case -State; Add-PlanPr 200 ('f' * 40) @('docs/plans/x.md'); $script:World.Behind[('f' * 40)] = 9; Run-Plans $c (Write-Queue @('200:fffffffff')); (Merges) -eq 1 -and (Updates) -eq 0
}
Test 'plans queue refuses a PR that touches files outside docs/plans' { $c = New-Case -State; Add-PlanPr 200 ('f' * 40) @('docs/plans/x.md', 'src/a.cs'); Run-Plans $c (Write-Queue @('200:fffffffff')); (Merges) -eq 0 }
Test 'plans queue waits while Analyze is missing' { $c = New-Case -State; Add-PlanPr 200 ('f' * 40) @('docs/plans/x.md'); $script:World.Checks[('f' * 40)] = (New-Checks @('ci-result')); Run-Plans $c (Write-Queue @('200:fffffffff')); (Merges) -eq 0 }
Test 'plans queue accepts Analyze skipped' { $c = New-Case -State; Add-PlanPr 200 ('f' * 40) @('docs/plans/x.md'); $script:World.Checks[('f' * 40)] = (New-Checks @('ci-result')) + @(@{ name = 'Analyze'; status = 'completed'; conclusion = 'skipped' }); Run-Plans $c (Write-Queue @('200:fffffffff')); (Merges) -eq 1 }
Test 'plans queue refuses a fork PR' { $c = New-Case -State; Add-PlanPr 200 ('f' * 40) @('docs/plans/x.md'); $script:World.Pulls[200].head.repo.full_name = 'x/y'; Run-Plans $c (Write-Queue @('200:fffffffff')); (Merges) -eq 0 }
Test 'plans queue refuses an unresolved thread' { $c = New-Case -State; Add-PlanPr 200 ('f' * 40) @('docs/plans/x.md'); $script:World.Pages = @(, @($true)); Run-Plans $c (Write-Queue @('200:fffffffff')); (Merges) -eq 0 }
Test 'plans queue does not merge on an unreadable or empty file list' {
    $c = New-Case -State; Add-PlanPr 200 ('f' * 40) @('docs/plans/x.md'); $script:World.Files.Remove(200); Run-Plans $c (Write-Queue @('200:fffffffff')); $a = (Merges) -eq 0
    $script:World.Files[200] = @(); Run-Plans $c (Write-Queue @('200:fffffffff')); $a -and (Merges) -eq 0
}
Test 'plans queue refuses a PR that mixes docs/plans with another path' {
    $c = New-Case -State; Add-PlanPr 200 ('f' * 40) @('docs/plans/x.md', 'src/x.cs'); Run-Plans $c (Write-Queue @('200:fffffffff')); (Merges) -eq 0
}

# ---- cases: merge train ------------------------------------------------------------------------------------------
$script:RunOk = @{ status = 'completed'; conclusion = 'success'; head_sha = $TRAIN }
function Run-Land($c) { Invoke-LandTrain $c -Name 'train-1' -RunId 77 -Base '1234567' -Items '100:aaaaaaaaa,101:bbbbbbbbb' -RetrySeconds 1 6>$null }
function New-TrainCase { param([switch]$WhatIf) $c = New-Case -State -WhatIf:$WhatIf; Add-Pr 101 $S2; $script:World.Run = $script:RunOk; $script:World.Checks[$TRAIN] = (New-Checks); $c }
function New-ResumeCase($first) {
    $mc = $script:Git.MainCommits; $cf = $script:Git.CommitFiles
    $c2 = New-Case; $c2.StateFile = $first.StateFile; $script:World = New-World; Add-Pr 101 $S2; $script:World.Run = $script:RunOk; $script:World.Checks[$TRAIN] = (New-Checks)
    $script:Git.MainCommits = $mc; $script:Git.CommitFiles = $cf; $script:Mutations.Clear(); $c2
}
Test 'train lands both PRs in order and the final tree check passes' {
    $c = New-TrainCase; $ok = Run-Land $c; $m = @($script:Mutations | Where-Object { $_ -like 'PUT pulls/*/merge *' })
    $ok -eq $true -and $m.Count -eq 2 -and $m[0] -like '*pulls/100/*' -and $m[1] -like '*pulls/101/*'
}
Test 'train: a failed CI run on the train head lands nothing' { $c = New-TrainCase; $script:World.Run = @{ status = 'completed'; conclusion = 'failure'; head_sha = $TRAIN }; (Run-Land $c) -ne $true -and (Merges) -eq 0 }
Test 'train: a CI run for another head lands nothing' { $c = New-TrainCase; $script:World.Run = @{ status = 'completed'; conclusion = 'success'; head_sha = ('9' * 40) }; (Run-Land $c) -ne $true -and (Merges) -eq 0 }
Test 'train: main moved outside the allowed paths lands nothing' { $c = New-TrainCase; $fc = '88' * 20; $script:Git.MainCommits += $fc; $script:Git.CommitFiles[$fc] = @('src/other.cs'); (Run-Land $c) -ne $true -and (Merges) -eq 0 }
Test 'train: main moved only in docs/plans still lands' { $c = New-TrainCase; $fc = '88' * 20; $script:Git.MainCommits += $fc; $script:Git.CommitFiles[$fc] = @('docs/plans/p.md'); (Run-Land $c) -eq $true }
Test 'train: an unknown merge commit on main stops it' { $c = New-TrainCase; $fc = '77' * 20; $script:Git.MainCommits += "$fc p1 p2"; (Run-Land $c) -ne $true -and (Merges) -eq 0 }
Test 'train: a failed git diff is not read as "main did not move"' { $c = New-TrainCase; $script:Git.DiffFail = $true; (Run-Land $c) -ne $true -and (Merges) -eq 0 }
Test 'train: a PR head that is not in the train lands nothing (even the PRs before it)' { $c = New-TrainCase; $script:Git.InTrain = @($S); (Run-Land $c) -ne $true -and (Merges) -eq 0 }
Test 'train: HOLE 1: a PR with an empty check list lands nothing' { $c = New-TrainCase; $script:World.Checks[$S2] = @(); (Run-Land $c) -ne $true -and (Merges) -eq 0 }
Test 'train: an unresolved thread lands nothing' { $c = New-TrainCase; $script:World.Pages = @(, @($true)); (Run-Land $c) -ne $true -and (Merges) -eq 0 }
Test 'train: a fork PR lands nothing' { $c = New-TrainCase; $script:World.Pulls[101].head.repo.full_name = 'x/y'; (Run-Land $c) -ne $true -and (Merges) -eq 0 }
Test 'train: the final tree differing from the train is reported, not hidden' { $c = New-TrainCase; $script:Git.Final = @('src/surprise.cs'); (Run-Land $c) -ne $true -and ($c.Lines -join "`n") -like '*main differs*' }
Test 'train: a merge that stops midway is resumed without repeating the merged PR' {
    $c = New-TrainCase; $script:World.MergeFailPr = 101; $first = Run-Land $c; $firstMerged = ($script:Mutations -like 'PUT pulls/100/merge *').Count
    $c2 = New-ResumeCase $c; $second = Run-Land $c2
    $first -ne $true -and $firstMerged -eq 1 -and $second -eq $true -and (Merges) -eq 1 -and ($script:Mutations -like 'PUT pulls/101/merge *').Count -eq 1
}
Test 'train: on resume a foreign edit to a file of the train stops it' {
    $c = New-TrainCase; $script:World.MergeFailPr = 101; [void](Run-Land $c)
    $c2 = New-ResumeCase $c; $fc = '99' * 20; $script:Git.MainCommits += $fc; $script:Git.CommitFiles[$fc] = @('src/a.cs')
    (Run-Land $c2) -ne $true -and (Merges) -eq 0
}
Test 'train: main moving between two merges stops before the second' { $c = New-TrainCase; $script:World.ForeignAfterMerge = $true; (Run-Land $c) -ne $true -and (Merges) -eq 1 }
Test 'train: a commit on ci/<name> that belongs to no PR refuses before the first merge' { $c = New-TrainCase; $script:Git.TrainLog += 'p1|sneaky commit'; (Run-Land $c) -ne $true -and (Merges) -eq 0 }
Test 'train: a merge commit of a PR outside the list refuses before the first merge' { $c = New-TrainCase; $script:Git.TrainLog += "$('5' * 40)|$('2' * 40) $S|Merge PR 999 into the train"; (Run-Land $c) -ne $true -and (Merges) -eq 0 }
Test 'train: a crash between the merge call and the state write is recognised on resume' {
    $c = New-TrainCase; $mc = 'c' * 40; $script:World.Pulls[100].state = 'closed'; $script:World.Pulls[100].merged = $true; $script:World.Pulls[100].merge_commit_sha = $mc
    $script:Git.MainCommits += $mc; $script:Git.CommitFiles[$mc] = @('src/a.cs')
    (Run-Land $c) -eq $true -and (Merges) -eq 1 -and ($script:Mutations -like 'PUT pulls/101/merge *').Count -eq 1
}
Test 'train: main moving after a failed merge call is caught before the retry (no second PUT)' {
    $c = New-TrainCase; $script:World.MergeFailPr = 100; $script:World.ForeignAfterFail = $true; (Run-Land $c) -ne $true -and (Merges) -eq 1
}
Test 'train: a single-parent commit with a merge subject is not a train merge' { $c = New-TrainCase; $script:Git.TrainLog += "$('4' * 40)|$('2' * 40)|Merge PR 100 into the train"; (Run-Land $c) -ne $true -and (Merges) -eq 0 }
Test 'train: a merge commit whose tree differs from a plain merge of its parents is refused' { $c = New-TrainCase; $script:Git.TreeOf[('1' * 40)] = 'handmade'; (Run-Land $c) -ne $true -and (Merges) -eq 0 }
Test 'train: a train merge that cannot be verified is refused' { $c = New-TrainCase; $script:Git.MergeTreeFail = $true; (Run-Land $c) -ne $true -and (Merges) -eq 0 }
Test 'train: only the ci-result of the given run counts' {
    $c = New-TrainCase; $script:World.Checks[$TRAIN] = @(@{ name = 'ci-result'; status = 'in_progress'; conclusion = $null; details_url = 'https://ci.invalid/actions/runs/77/job/x' },@{ name = 'ci-result'; status = 'completed'; conclusion = 'success'; details_url = 'https://ci.invalid/actions/runs/5/job/x' })
    (Run-Land $c) -ne $true -and (Merges) -eq 0
}
Test 'train: a PR recognised as already merged must be on main and not from a fork' {
    $r = @(); foreach ($edit in { $script:World.Pulls[100].base.ref = 'release' }, { $script:World.Pulls[100].head.repo.full_name = 'x/y' }) {
        $c = New-TrainCase; $mc = 'c' * 40; $script:World.Pulls[100].state = 'closed'; $script:World.Pulls[100].merged = $true; $script:World.Pulls[100].merge_commit_sha = $mc; & $edit
        $r += (((Run-Land $c) -ne $true) -and (Merges) -eq 0)
    }
    ($r -notcontains $false)
}
Test 'train: the origin must be the repository on github.com' {
    $r = @()
    foreach ($o in "https://example.invalid/$repo.git", "https://evilgithub.com/$repo") { $c = New-TrainCase; $script:Git.Origin = $o; $r += (((Run-Land $c) -ne $true) -and (Merges) -eq 0) }
    $c = New-TrainCase; $script:Git.Origin = "git@github.com:$repo.git"; $r += ((Run-Land $c) -eq $true)
    ($r -notcontains $false)
}
Test 'train: a closed, unmerged PR stops the landing' { $c = New-TrainCase; $script:World.Pulls[100].state = 'closed'; (Run-Land $c) -ne $true -and (Merges) -eq 0 }
Test 'train: an origin that is not the repository stops it' { $c = New-TrainCase; $script:Git.Origin = 'https://example.invalid/other/repo.git'; (Run-Land $c) -ne $true -and (Merges) -eq 0 }
Test 'train: a run that does not own the ci-result of the train head stops it' { $c = New-TrainCase; $script:World.Run = $script:RunOk; [void](New-Checks); $script:World.Checks[$TRAIN] = @(@{ name = 'ci-result'; status = 'completed'; conclusion = 'success'; details_url = 'https://ci.invalid/actions/runs/5/job/x' }); (Run-Land $c) -ne $true -and (Merges) -eq 0 }
Test 'train: a PR whose mergeable_state is blocked or dirty stops it' {
    $c = New-TrainCase; $script:World.Pulls[101].mergeable_state = 'dirty'; $a = (Run-Land $c) -ne $true -and (Merges) -eq 0
    $c = New-TrainCase; $script:World.Pulls[100].mergeable_state = 'blocked'; $a -and (Run-Land $c) -ne $true -and (Merges) -eq 0
}
Test 'train: a merge answer without the merge commit stops it' { $c = New-TrainCase; $script:World.NoSha = $true; (Run-Land $c) -ne $true -and (Merges) -eq 1 }
Test 'train: a base that is not an ancestor of the train lands nothing' { $c = New-TrainCase; $script:Git.InTrain = @($S, $S2); (Run-Land $c) -ne $true -and (Merges) -eq 0 }
Test 'train: a base that is not a commit sha is refused' { $c = New-TrainCase; $threw = $false; try { [void](Invoke-LandTrain $c -Name 'train-1' -RunId 77 -Base 'main' -Items '100:aaaaaaaaa') } catch { $threw = $true }; $threw -and (Merges) -eq 0 }
Test 'train: a green run without a successful ci-result on the train head lands nothing' { $c = New-TrainCase; $script:World.Checks[$TRAIN] = (New-Checks @('build')); (Run-Land $c) -ne $true -and (Merges) -eq 0 }
Test 'a state file of another job is refused, not resumed' {
    $c = New-TrainCase; $q = Write-Queue @('100:aaaaaaaaa'); Run-Chain $c $q $null
    $c2 = New-Case; $c2.StateFile = $c.StateFile; $threw = $false; try { [void](Run-Land $c2) } catch { $threw = $true }; $threw -and @($script:Mutations | Where-Object { $_ -like '*pulls/101/*' }).Count -eq 0
}
Test 'a live run of another process owns the state file: refused' {
    $parent = (Get-Process -Id $PID).Parent
    if (-not $parent) { return $true }
    $c = New-Case -State; Initialize-MergeState $c; $c.State.pid = $parent.Id; Save-MergeState $c
    $c2 = New-Case; $c2.StateFile = $c.StateFile; $threw = $false; try { Initialize-MergeState $c2 } catch { $threw = $true }; $threw
}
Test 'train: -WhatIf checks everything and merges nothing' { $c = New-TrainCase -WhatIf; (Run-Land $c) -eq $true -and $script:Mutations.Count -eq 0 }
Test 'build: fork, wrong head and conflicting PRs are left out; clean ones go in' {
    $c = New-Case; foreach ($n in 101, 102, 103) { Add-Pr $n ("$n".PadLeft(40, '1')) }; $script:World.Pulls[101].head.repo.full_name = 'x/y'
    $script:Git.Fetched = @{ 100 = $S; 102 = ('2' * 40); 103 = ("103".PadLeft(40, '1')) }; $script:Git.Conflicts = @("103".PadLeft(40, '1'))
    $r = Invoke-BuildTrain $c -Name 'train-1' -Items '100:aaaaaaaaa,101:111111111,102:fffffffff,103:111111111' -WorktreeRoot 'C:/fake/wt' 6>$null
    ($r.In -join ',') -eq '100' -and ($r.Out -join ',') -eq '101,102,103' -and (@($script:GitCalls | Where-Object { $_ -like '*merge --abort*' }).Count -eq 1)
}
Test 'build: -WhatIf creates no worktree and merges nothing' { $c = New-Case -WhatIf; $r = Invoke-BuildTrain $c -Name 'train-1' -Items '100:aaaaaaaaa' -WorktreeRoot 'C:/fake/wt' 6>$null; @($script:GitCalls | Where-Object { $_ -like 'worktree*' -or $_ -like '*merge*' }).Count -eq 0 -and $r.In.Count -eq 1 }

# ---- cases: guards and hygiene -----------------------------------------------------------------------------------
Test 'scripts inside .claude/worktrees refuse unless -WhatIf or the self-test fake gh' {
    $wt = 'D:/x/.claude/worktrees/w-1/tools/ai/merge'; $c = New-MergeContext; $d = New-MergeContext -WhatIf; $f = New-MergeContext -FakeGhOnly
    $refused = $false; try { Assert-MergeAllowed $c $wt } catch { $refused = $true }
    $env:GH_HOST = ''; $noHost = $false; try { Assert-MergeAllowed $f $wt } catch { $noHost = $true }; $env:GH_HOST = 'selftest.invalid'
    Assert-MergeAllowed $d $wt; Assert-MergeAllowed $f $wt
    Push-Location $tmp; $outside = $true; try { Assert-MergeAllowed $c 'D:/x/tools/ai/merge' } catch { $outside = $false } finally { Pop-Location }
    $deep = Join-Path $tmp '.claude/worktrees/t'; New-Item -ItemType Directory -Force -Path $deep | Out-Null
    Push-Location $deep; $inCwd = $false; try { Assert-MergeAllowed $c 'D:/x/tools/ai/merge' } catch { $inCwd = $true } finally { Pop-Location }
    $refused -and $noHost -and $outside -and $inCwd
}
Test 'the self-test made no network call: every gh call went to the fake' {
    [void](New-Case); $r = Run-Wg (New-Case)
    (Get-Command gh).CommandType -eq 'Function' -and $script:GhCalls.Count -gt 0 -and @($script:GhCalls | Where-Object { $_ -match 'github\.com' -or -not $_.StartsWith('api ') }).Count -eq 0 -and $env:GH_HOST -eq 'selftest.invalid'
}
Test 'no script has a fixed id, date or repository except the single default in the library' {
    $pat = '2026' + '-12|dlrivada' + '/Encina'
    $hits = @(Select-String -Path (Join-Path $PSScriptRoot '*.ps1') -Pattern $pat)
    $hits.Count -eq 1 -and $hits[0].Path -like '*_merge-lib.ps1' -and $hits[0].Line -like '*DefaultRepository*'
}
Test 'every script parses' {
    $bad = 0; foreach ($f in Get-ChildItem (Join-Path $PSScriptRoot '*.ps1')) { $e = $null; [void][Management.Automation.Language.Parser]::ParseFile($f.FullName, [ref]$null, [ref]$e); $bad += @($e).Count }; $bad -eq 0
}

Remove-Item -Recurse -Force $tmp -ErrorAction SilentlyContinue
$failed = @($script:Results | Where-Object { -not $_.Ok })
foreach ($r in $script:Results) { "{0} {1}{2}" -f $(if ($r.Ok) { 'PASS' } else { 'FAIL' }), $r.Name, $(if ($r.Error) { " ($($r.Error))" }) }
if ($failed.Count -gt 0) { $script:Diagnostics }
"$($script:Results.Count - $failed.Count)/$($script:Results.Count) passed"
exit $(if ($failed.Count -eq 0) { 0 } else { 1 })
