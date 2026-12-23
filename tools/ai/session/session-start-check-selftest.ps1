# Self-test of session-start-check.ps1 and the heartbeat helper (#5169). Builds throwaway repositories under the temp
# folder, runs copies of the scripts there with a pull request fixture and a stub of the board reconciler, and never
# touches the real repository. No network and no gh call.
# Usage: pwsh tools/ai/session/session-start-check-selftest.ps1   (exit 0 = all checks passed)

$ErrorActionPreference = 'Stop'
$src = $PSScriptRoot
$aiSrc = Split-Path -Parent $PSScriptRoot
$tmp = Join-Path ([IO.Path]::GetTempPath()) ("start-selftest-" + [guid]::NewGuid().ToString('N').Substring(0, 8))
New-Item -ItemType Directory -Force -Path $tmp | Out-Null
$script:fail = 0
$env:ENCINA_HEARTBEAT_DIR = $null

function Assert-That([bool]$Condition, [string]$Message) {
    if ($Condition) { Write-Host "  ok   $Message" } else { Write-Host "  FAIL $Message"; $script:fail++ }
}
function TGit([string]$Dir, [string[]]$GitArgs) {
    $o = & git -C $Dir -c user.name=selftest -c user.email=selftest@example.invalid -c commit.gpgsign=false @GitArgs 2>&1
    if ($LASTEXITCODE -ne 0) { throw "git $($GitArgs -join ' ') failed in ${Dir}: $o" }
    return (($o | ForEach-Object { "$_" }) -join "`n").Trim()
}
function Get-UtcText([datetime]$When) { $When.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'") }

try {
    # Copies of the scripts under test, laid out like the repository (tools/ai/...), outside any worktree folder.
    $bin = Join-Path $tmp 'tools\ai\session'
    New-Item -ItemType Directory -Force -Path $bin | Out-Null
    foreach ($f in '_session-lib.ps1', '_heartbeat.ps1', 'session-start-check.ps1', 'reap-merged.ps1') { Copy-Item (Join-Path $src $f) $bin }
    Copy-Item (Join-Path $aiSrc 'watch-worktrees.ps1') (Join-Path $tmp 'tools\ai')
    $check = Join-Path $bin 'session-start-check.ps1'
    $stub = Join-Path $tmp 'reconcile-stub.ps1'
    Set-Content -LiteralPath $stub -Value @'
param([string]$CurrentDir, [string]$Versions, [string]$Repo, [switch]$DryRun)
$n = [int](Get-Content -LiteralPath (Join-Path $PSScriptRoot 'drift.count'))
if ($n -lt 0) { Write-Host 'PRIVATEBOOM'; exit 1 }
for ($i = 1; $i -le $n; $i++) { Write-Host "DRIFT work/$i`: status" }
Write-Host "DRY-RUN: $n documents drift (0 would be skipped), nothing written"
'@
    function Set-Drift([int]$N) { Set-Content -LiteralPath (Join-Path $tmp 'drift.count') -Value $N }
    Set-Drift 0
    # Stub of tools/ai/board/check-board.ps1 (#5477): <n> STALE lines and exit 1; 0 is a clean exit 0; -1 a crash (exit 2).
    $boardStub = Join-Path $tmp 'check-board-stub.ps1'
    Set-Content -LiteralPath $boardStub -Value @'
param([string]$ExportDir, [string]$SessionStartUtc, [string]$Versions, [string]$ReconcileScript, [string]$Repo)
$n = [int](Get-Content -LiteralPath (Join-Path $PSScriptRoot 'boardcheck.count'))
if ($n -lt 0) { Write-Host 'PRIVATEBOOM'; exit 2 }
for ($i = 1; $i -le $n; $i++) { Write-Host ('{0,-26} STALE updatedUtc is older than the session start {1}' -f "assess/site t$i", $SessionStartUtc) }
if ($n -gt 0) { Write-Host ('{0,-26} note a note line under a tab is not a tab' -f '') }
Write-Host "check-board: 9 tabs, $n STALE"
exit $(if ($n -gt 0) { 1 } else { 0 })
'@
    function Set-BoardCheck([int]$N) { Set-Content -LiteralPath (Join-Path $tmp 'boardcheck.count') -Value $N }
    Set-BoardCheck 0

    # Repository: a bare origin and the main checkout, in sync.
    $origin = Join-Path $tmp 'origin.git'
    $main = Join-Path $tmp 'main'
    $wts = Join-Path $tmp 'wts'
    New-Item -ItemType Directory -Force -Path $wts | Out-Null
    & git init --bare -b main $origin 2>&1 | Out-Null
    & git init -b main $main 2>&1 | Out-Null
    Set-Content -LiteralPath (Join-Path $main 'a.txt') -Value 'a'
    TGit $main @('add', '-A'); TGit $main @('commit', '-m', 'base')
    TGit $main @('remote', 'add', 'origin', $origin); TGit $main @('push', '-u', 'origin', 'main')

    # State files, outside the repository.
    $hb = Join-Path $tmp 'state\heartbeat'
    $prio = Join-Path $tmp 'state\priority\scores.json'
    $brd = Join-Path $tmp 'state\site-health'
    New-Item -ItemType Directory -Force -Path $hb, (Split-Path $prio), (Join-Path $brd 'board-refresh-2026-12-15') | Out-Null
    $snap = Join-Path $brd 'board-refresh-2026-12-15\db.json'
    Set-Content -LiteralPath $snap -Value '{}'
    $fixture = Join-Path $tmp 'prs.json'
    Set-Content -LiteralPath $fixture -Value '{}'
    $json = Join-Path $tmp 'rows.json'
    $myStart = (Get-Process -Id $PID).StartTime.ToUniversalTime()
    $dead = Start-Process pwsh -ArgumentList '-NoProfile', '-Command', 'exit 0' -PassThru -Wait
    $deadPid = $dead.Id

    function Set-Heartbeat([string]$Name, [int]$ProcId = $PID, [double]$AgeMinutes = 0.2, [double]$SuccessAgeMinutes = 0.2, [double]$StartedAgeMinutes = -1) {
        # SuccessAgeMinutes below 0 leaves lastSuccessUtc out (no poll has succeeded); StartedAgeMinutes below 0 uses this process start.
        $started = if ($StartedAgeMinutes -ge 0) { [DateTime]::UtcNow.AddMinutes(-$StartedAgeMinutes) } else { $myStart }
        $o = [ordered]@{ name = $Name; pid = $ProcId; startedUtc = (Get-UtcText $started); heartbeatUtc = (Get-UtcText ([DateTime]::UtcNow.AddMinutes(-$AgeMinutes))) }
        if ($SuccessAgeMinutes -ge 0) { $o['lastSuccessUtc'] = (Get-UtcText ([DateTime]::UtcNow.AddMinutes(-$SuccessAgeMinutes))) }
        Set-Content -LiteralPath (Join-Path $hb "$Name.json") -Value ($o | ConvertTo-Json -Compress)
    }
    function Reset-State {
        Get-ChildItem -LiteralPath $hb -File | Remove-Item -Force
        Set-Heartbeat 'watch-open-prs'; Set-Heartbeat 'watch-worktrees'
        Set-Content -LiteralPath $prio -Value (@{ generatedAtUtc = (Get-UtcText ([DateTime]::UtcNow.AddHours(-2))) } | ConvertTo-Json)
        [IO.File]::SetLastWriteTimeUtc($snap, [DateTime]::UtcNow)
        Set-Drift 0; Set-BoardCheck 0
    }
    function Invoke-Check([string[]]$More = @('-BoardCurrentDir', $tmp, '-BoardVersions', $tmp), [string]$Cwd = $main) {
        Push-Location $Cwd
        try {
            if (Test-Path $json) { Remove-Item $json -Force }
            $out = & pwsh -NoProfile -File $check -Root $main -BaseRef origin/main -HeartbeatDir $hb -PriorityFile $prio -BoardRefreshDir $brd `
                -PrFixture $fixture -QuietMinutes 0 -ReconcileScript $stub -BoardCheckScript $boardStub -OutJson $json @More 2>&1
            $rows = if (Test-Path $json) { @(Get-Content -LiteralPath $json -Raw | ConvertFrom-Json) } else { @() }
            return [pscustomobject]@{ Exit = $LASTEXITCODE; Out = (($out | ForEach-Object { "$_" }) -join "`n"); Rows = $rows }
        }
        finally { Pop-Location }
    }
    function Row($R, [string]$Name) { $R.Rows | Where-Object { $_.Check -eq $Name } | Select-Object -First 1 }
    function Status($R, [string]$Name) { (Row $R $Name).Status }

    Write-Host 'Baseline: everything fine'
    Reset-State
    $r = Invoke-Check
    Assert-That ($r.Exit -eq 0) 'exit 0 when nothing is FAIL'
    $notOk = @($r.Rows | Where-Object { $_.Status -ne 'OK' } | ForEach-Object { "$($_.Check)=$($_.Status): $($_.Detail)" })
    Assert-That ($notOk.Count -eq 0) "every check is OK ($(@($r.Rows).Count) rows) $($notOk -join ' | ')"
    foreach ($c in 'watcher:watch-open-prs', 'watcher:watch-worktrees', 'main-checkout', 'priority-data', 'board-snapshots', 'board-drift', 'board-check', 'unpushed-branches', 'merged-worktrees') {
        Assert-That ($null -ne (Row $r $c)) "row $c exists"
    }
    Assert-That ($r.Out -match 'Check\s+Status\s+Detail') 'prints the table with check, status and detail'
    Remove-Item (Join-Path $hb 'watch-open-prs.json')
    $r = Invoke-Check
    Assert-That ($r.Out -match 'next: pwsh -NoProfile -File tools/ai/watch-open-prs\.ps1') 'the printed output carries the next command of a row'
    Reset-State
    Set-Content -LiteralPath (Join-Path $hb 'watch-worktrees.json') -Value (@{ name = 'watch-worktrees'; startedUtc = (Get-UtcText $myStart); heartbeatUtc = (Get-UtcText ([DateTime]::UtcNow)) } | ConvertTo-Json -Compress)
    $r = Invoke-Check
    Assert-That ((Status $r 'watcher:watch-worktrees') -eq 'UNKNOWN') 'heartbeat file without a pid: UNKNOWN, never alive'
    Reset-State

    Write-Host 'Watchers'
    Remove-Item (Join-Path $hb 'watch-open-prs.json'); $r = Invoke-Check
    Assert-That ((Status $r 'watcher:watch-open-prs') -eq 'FAIL') 'missing heartbeat of an expected watcher: FAIL'
    Assert-That ($r.Exit -eq 1) 'exit 1 when a check is FAIL'
    Assert-That ((Row $r 'watcher:watch-open-prs').Next -match 'watch-open-prs\.ps1') 'names the command that re-arms it'
    Reset-State; Set-Heartbeat 'watch-worktrees' -AgeMinutes 16; $r = Invoke-Check
    Assert-That ((Status $r 'watcher:watch-worktrees') -eq 'FAIL' -and (Row $r 'watcher:watch-worktrees').Detail -match 'stale') 'heartbeat older than 15 minutes: FAIL (stale)'
    Assert-That ((Row $r 'watcher:watch-worktrees').Next -match 'gh-quota back-off') 'stale: the next command says to look for a gh-quota back-off before Stop-Process'
    Reset-State; Set-Heartbeat 'watch-worktrees' -AgeMinutes 14 -SuccessAgeMinutes 14; $r = Invoke-Check
    Assert-That ((Status $r 'watcher:watch-worktrees') -eq 'OK') 'heartbeat of 14 minutes: OK (the threshold is 15)'
    Reset-State; Set-Heartbeat 'watch-worktrees' -SuccessAgeMinutes 20; $r = Invoke-Check
    Assert-That ((Status $r 'watcher:watch-worktrees') -eq 'WARN' -and (Row $r 'watcher:watch-worktrees').Detail -match 'last successful poll is 20 min old') 'loop turns but the last successful poll is old: WARN, not OK'
    Reset-State; Set-Heartbeat 'watch-worktrees' -SuccessAgeMinutes -1; $r = Invoke-Check
    Assert-That ((Status $r 'watcher:watch-worktrees') -eq 'OK') 'no successful poll yet but started recently: OK'
    Reset-State; Set-Heartbeat 'watch-worktrees' -AgeMinutes -30 -SuccessAgeMinutes 0.2; $r = Invoke-Check
    Assert-That ((Status $r 'watcher:watch-worktrees') -eq 'UNKNOWN' -and (Row $r 'watcher:watch-worktrees').Detail -match 'future') 'a heartbeat time in the future: UNKNOWN, never OK'
    Reset-State; Set-Heartbeat 'watch-open-prs' -ProcId $deadPid; $r = Invoke-Check
    Assert-That ((Status $r 'watcher:watch-open-prs') -eq 'FAIL' -and (Row $r 'watcher:watch-open-prs').Detail -match 'dead') 'fresh heartbeat but process gone (killed): FAIL, reported as dead not as an error'
    Assert-That ((Row $r 'watcher:watch-open-prs').Next -match 'watch-open-prs\.ps1') 'dead watcher: names the re-arm command'
    Reset-State; Set-Heartbeat 'watch-pr-events-5178'; $r = Invoke-Check
    Assert-That ((Status $r 'watcher:watch-pr-events-5178') -eq 'OK') 'per-PR watcher (name carries the PR number) is checked when its file exists'
    Reset-State; Set-Heartbeat 'watch-pr-events-5178' -ProcId $deadPid; $r = Invoke-Check
    Assert-That ((Status $r 'watcher:watch-pr-events-5178') -eq 'WARN' -and (Row $r 'watcher:watch-pr-events-5178').Next -match 'watch-pr-events\.ps1 -Pr 5178') 'dead per-PR watcher: WARN with its re-arm command'
    Reset-State; Set-Content -LiteralPath (Join-Path $hb 'watch-worktrees.json') -Value '{not json'; $r = Invoke-Check
    Assert-That ((Status $r 'watcher:watch-worktrees') -eq 'UNKNOWN') 'unreadable heartbeat file: UNKNOWN, never OK'
    Reset-State; $r = Invoke-Check @('-BoardCurrentDir', $tmp, '-BoardVersions', $tmp, '-ExpectedWatchers', 'watch-open-prs,watch-worktrees,watch-contributors')
    Assert-That ((Status $r 'watcher:watch-contributors') -eq 'FAIL') 'the expected list is a parameter'

    Write-Host 'Data files'
    Reset-State; Set-Content -LiteralPath $prio -Value (@{ generatedAtUtc = (Get-UtcText ([DateTime]::UtcNow.AddHours(-25))) } | ConvertTo-Json); $r = Invoke-Check
    Assert-That ((Status $r 'priority-data') -eq 'WARN') 'scores.json older than 24 h: WARN'
    Set-Content -LiteralPath $prio -Value (@{ generatedAtUtc = (Get-UtcText ([DateTime]::UtcNow.AddHours(5))) } | ConvertTo-Json); $r = Invoke-Check
    Assert-That ((Status $r 'priority-data') -eq 'UNKNOWN' -and (Row $r 'priority-data').Detail -match 'future') 'scores.json dated in the future: UNKNOWN'
    Reset-State; [IO.File]::SetLastWriteTimeUtc($snap, [DateTime]::UtcNow.AddHours(5)); $r = Invoke-Check
    Assert-That ((Status $r 'board-snapshots') -eq 'UNKNOWN') 'board snapshot dated in the future: UNKNOWN'
    Reset-State
    Remove-Item $prio; $r = Invoke-Check
    Assert-That ((Status $r 'priority-data') -eq 'UNKNOWN') 'scores.json missing: UNKNOWN'
    Reset-State; Set-Content -LiteralPath $prio -Value '{"other":1}'; $r = Invoke-Check
    Assert-That ((Status $r 'priority-data') -eq 'UNKNOWN') 'scores.json without generatedAtUtc: UNKNOWN'
    Reset-State; [IO.File]::SetLastWriteTimeUtc($snap, [DateTime]::UtcNow.AddHours(-30)); $r = Invoke-Check
    Assert-That ((Status $r 'board-snapshots') -eq 'WARN') 'board snapshots older than 24 h: WARN'
    Reset-State; Remove-Item $snap; $r = Invoke-Check
    Assert-That ((Status $r 'board-snapshots') -eq 'UNKNOWN') 'no board snapshot file: UNKNOWN'
    Set-Content -LiteralPath $snap -Value '{}'
    Reset-State; Set-Drift 3; $r = Invoke-Check
    Assert-That ((Status $r 'board-drift') -eq 'WARN' -and (Row $r 'board-drift').Detail -match '^3 DRIFT') 'board drift: WARN with the number of DRIFT lines'
    Set-Drift -1; $r = Invoke-Check
    Assert-That ((Status $r 'board-drift') -eq 'UNKNOWN' -and (Row $r 'board-drift').Detail -match 'failed \(exit 1\)' -and $r.Out -notmatch 'PRIVATEBOOM') 'reconciler failure: UNKNOWN with the exit code only, its output never printed'
    Reset-State; $r = Invoke-Check @()
    Assert-That ((Status $r 'board-drift') -eq 'UNKNOWN') 'no board export given: UNKNOWN'
    Assert-That ((Status $r 'board-check') -eq 'UNKNOWN') 'board check without an export: UNKNOWN, never OK'
    Reset-State; Set-BoardCheck 4; $r = Invoke-Check
    Assert-That ((Status $r 'board-check') -eq 'WARN' -and (Row $r 'board-check').Detail -match '^4 tab\(s\) STALE: assess/site t1 STALE' -and (Row $r 'board-check').Detail -match '\(\+1 more\)') 'board check with STALE tabs: WARN (not a blocker) naming the first three'
    Assert-That ($r.Exit -eq 0) 'a STALE board check does not turn the exit code to 1'
    Reset-State; Set-BoardCheck -1; $r = Invoke-Check
    Assert-That ((Status $r 'board-check') -eq 'UNKNOWN' -and (Row $r 'board-check').Detail -match 'exit 2' -and $r.Out -notmatch 'PRIVATEBOOM') 'board check that cannot run: UNKNOWN with the exit code only, its output never printed'
    Reset-State; $r = Invoke-Check
    Assert-That ((Status $r 'board-check') -eq 'OK' -and (Row $r 'board-check').Detail -eq 'check-board: 9 tabs, 0 STALE') 'board check exit 0: OK with its summary line'

    Write-Host 'Main checkout'
    Reset-State
    $clone = Join-Path $tmp 'clone'
    & git clone $origin $clone 2>&1 | Out-Null
    Set-Content -LiteralPath (Join-Path $clone 'b.txt') -Value 'b'; TGit $clone @('add', '-A'); TGit $clone @('commit', '-m', 'second'); TGit $clone @('push', 'origin', 'main')
    $r = Invoke-Check
    Assert-That ((Status $r 'main-checkout') -eq 'WARN' -and (Row $r 'main-checkout').Detail -match 'fetch') 'remote ahead of a stale origin/main: WARN, says to fetch'
    TGit $main @('fetch', 'origin'); $r = Invoke-Check
    Assert-That ((Status $r 'main-checkout') -eq 'WARN' -and (Row $r 'main-checkout').Detail -match '1 commit\(s\) behind') 'local main behind: WARN with the count'
    Assert-That ((Row $r 'main-checkout').Next -match 'merge --ff-only') 'behind: names the sync command'
    TGit $main @('merge', '--ff-only', 'origin/main'); $r = Invoke-Check
    Assert-That ((Status $r 'main-checkout') -eq 'OK') 'in sync: OK'
    $r = Invoke-Check @('-BoardCurrentDir', $tmp, '-BoardVersions', $tmp, '-NoRemote')
    Assert-That ((Status $r 'main-checkout') -eq 'UNKNOWN') 'remote not read: UNKNOWN, never OK'
    Set-Content -LiteralPath (Join-Path $main 'c.txt') -Value 'c'; TGit $main @('add', '-A'); TGit $main @('commit', '-m', 'local only'); $r = Invoke-Check
    Assert-That ((Status $r 'main-checkout') -eq 'FAIL') 'main has commits that are not on origin/main: FAIL'
    TGit $main @('reset', '--hard', 'origin/main') | Out-Null
    Set-Content -LiteralPath (Join-Path $main 'dirty.txt') -Value 'x'; $r = Invoke-Check
    Assert-That ((Status $r 'main-checkout') -eq 'WARN' -and (Row $r 'main-checkout').Detail -match 'modified or untracked') 'dirty main checkout: WARN'
    Remove-Item (Join-Path $main 'dirty.txt')

    # The main checkout works on a detached HEAD: its HEAD, not the local branch main, is compared with the remote.
    $lessons = Join-Path $main '.claude\agents\lessons'
    New-Item -ItemType Directory -Force -Path $lessons | Out-Null
    Set-Content -LiteralPath (Join-Path $lessons 'x.md') -Value 'lesson'
    TGit $main @('add', '-A'); TGit $main @('commit', '-m', 'lessons'); TGit $main @('push', 'origin', 'main')
    TGit $main @('checkout', '--detach', 'origin/main'); TGit $main @('branch', '-f', 'main', 'HEAD~1')
    $r = Invoke-Check
    Assert-That ((Status $r 'main-checkout') -eq 'OK' -and (Row $r 'main-checkout').Detail -match 'detached HEAD') 'detached HEAD at origin/main is OK even when the local branch main is behind'
    Add-Content -LiteralPath (Join-Path $lessons 'x.md') -Value 'more'; $r = Invoke-Check
    Assert-That ((Status $r 'main-checkout') -eq 'OK' -and (Row $r 'main-checkout').Detail -match 'lessons file') 'a modified lessons file is expected: OK, only mentioned'
    Set-Content -LiteralPath (Join-Path $main 'other.txt') -Value 'x'; $r = Invoke-Check
    Assert-That ((Status $r 'main-checkout') -eq 'WARN' -and (Row $r 'main-checkout').Detail -match '1 other modified') 'any other modified or untracked file: WARN'
    Remove-Item (Join-Path $main 'other.txt'); TGit $main @('checkout', '--', '.claude/agents/lessons/x.md')
    TGit $main @('checkout', '--detach', 'HEAD~1'); $r = Invoke-Check
    Assert-That ((Status $r 'main-checkout') -eq 'WARN' -and (Row $r 'main-checkout').Detail -match '1 commit\(s\) behind' -and (Row $r 'main-checkout').Next -match 'merge --ff-only') 'detached HEAD behind origin/main: WARN with a next command that works on a detached HEAD'
    TGit $main @('checkout', '-q', '-B', 'main', 'origin/main') | Out-Null

    Write-Host 'Branches and worktrees'
    TGit $main @('branch', 'local-only', 'main'); TGit $main @('worktree', 'add', (Join-Path $wts 'local-only'), 'local-only') | Out-Null
    Set-Content -LiteralPath (Join-Path $wts 'local-only\l.txt') -Value 'l'; TGit (Join-Path $wts 'local-only') @('add', '-A'); TGit (Join-Path $wts 'local-only') @('commit', '-m', 'unpushed')
    $r = Invoke-Check
    Assert-That ((Status $r 'unpushed-branches') -eq 'WARN' -and (Row $r 'unpushed-branches').Detail -match 'local-only') 'branch with unpushed commits: WARN names it'
    Assert-That ((Status $r 'merged-worktrees') -eq 'OK') 'an unmerged worktree is not a merged-PR worktree'
    TGit $main @('push', 'origin', 'local-only'); $r = Invoke-Check
    Assert-That ((Status $r 'unpushed-branches') -eq 'OK') 'pushed branch: OK'
    Set-Content -LiteralPath (Join-Path $wts 'local-only\l2.txt') -Value 'l2'; TGit (Join-Path $wts 'local-only') @('add', '-A'); TGit (Join-Path $wts 'local-only') @('commit', '-m', 'ahead'); $r = Invoke-Check
    Assert-That ((Status $r 'unpushed-branches') -eq 'WARN' -and (Row $r 'unpushed-branches').Detail -match 'ahead of') 'branch ahead of its remote: WARN'
    TGit $main @('worktree', 'remove', '--force', (Join-Path $wts 'local-only')) | Out-Null; TGit $main @('branch', '-D', 'local-only') | Out-Null; TGit $main @('push', 'origin', '--delete', 'local-only') | Out-Null

    # An old branch (last commit 20 days ago, not in a worktree) is only counted; a recent one is listed, newest first.
    $oldDate = [DateTime]::UtcNow.AddDays(-20).ToString('o')
    foreach ($b in 'old-one', 'new-one', 'newer-one') {
        TGit $main @('worktree', 'add', '-b', $b, (Join-Path $wts $b), 'main') | Out-Null
        $d = Join-Path $wts $b; Set-Content -LiteralPath (Join-Path $d "$b.txt") -Value $b; TGit $d @('add', '-A')
        $env:GIT_COMMITTER_DATE = $(if ($b -eq 'old-one') { $oldDate } elseif ($b -eq 'new-one') { [DateTime]::UtcNow.AddDays(-3).ToString('o') } else { [DateTime]::UtcNow.ToString('o') })
        TGit $d @('commit', '-m', $b); $env:GIT_COMMITTER_DATE = $null
        TGit $main @('worktree', 'remove', '--force', $d) | Out-Null
    }
    $r = Invoke-Check
    $dt = (Row $r 'unpushed-branches').Detail
    Assert-That ((Status $r 'unpushed-branches') -eq 'WARN' -and $dt -match 'new-one' -and $dt -notmatch 'old-one \(') 'recent branches decide the status and are listed; the old one is not listed'
    Assert-That ($dt.IndexOf('newer-one') -ge 0 -and $dt.IndexOf('newer-one') -lt $dt.IndexOf('new-one (')) 'listed newest first'
    Assert-That ($dt -match '1 older branch') 'old branches are counted in the detail'
    TGit $main @('branch', '-D', 'new-one', 'newer-one') | Out-Null
    $r = Invoke-Check
    Assert-That ((Status $r 'unpushed-branches') -eq 'OK' -and (Row $r 'unpushed-branches').Detail -match '1 older branch') 'only old branches left: status OK, count shown'
    $r = Invoke-Check @('-BoardCurrentDir', $tmp, '-BoardVersions', $tmp, '-UnpushedDays', '30')
    Assert-That ((Status $r 'unpushed-branches') -eq 'WARN' -and (Row $r 'unpushed-branches').Detail -match 'old-one') 'the age limit is a parameter'
    TGit $main @('branch', '-D', 'old-one') | Out-Null

    TGit $main @('worktree', 'add', '-b', 'merged-one', (Join-Path $wts 'merged-one'), 'main') | Out-Null
    $d = Join-Path $wts 'merged-one'; Set-Content -LiteralPath (Join-Path $d 'm.txt') -Value 'm'; TGit $d @('add', '-A'); TGit $d @('commit', '-m', 'merged'); $sha = TGit $d @('rev-parse', 'HEAD')
    @{ 'merged-one' = @(@{ number = 9; state = 'closed'; merged_at = '2026-12-01T00:00:00Z'; head = @{ sha = $sha }; base = @{ ref = 'main' } }) } | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $fixture
    $r = Invoke-Check
    Assert-That ((Status $r 'merged-worktrees') -eq 'WARN' -and (Row $r 'merged-worktrees').Detail -match '1 worktree') 'worktree of a merged PR: WARN'
    Assert-That ((Status $r 'unpushed-branches') -eq 'OK') 'a merged-PR branch is not reported as unpushed'
    Assert-That ((Row $r 'merged-worktrees').Next -match 'reap-merged\.ps1') 'names the reaper'

    Write-Host 'Merged pull request at the tip, but the worktree is kept'
    TGit $main @('worktree', 'remove', '--force', (Join-Path $wts 'merged-one')) | Out-Null; TGit $main @('branch', '-D', 'merged-one') | Out-Null
    TGit $main @('worktree', 'add', '-b', 'merged-dirty', (Join-Path $wts 'merged-dirty'), 'main') | Out-Null
    $d = Join-Path $wts 'merged-dirty'; Set-Content -LiteralPath (Join-Path $d 'md.txt') -Value 'md'; TGit $d @('add', '-A'); TGit $d @('commit', '-m', 'merged dirty'); $sha = TGit $d @('rev-parse', 'HEAD')
    Set-Content -LiteralPath (Join-Path $d 'untracked.txt') -Value 'u'
    @{ 'merged-dirty' = @(@{ number = 11; state = 'closed'; merged_at = '2026-12-01T00:00:00Z'; head = @{ sha = $sha }; base = @{ ref = 'main' } }) } | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $fixture
    $r = Invoke-Check
    Assert-That ((Status $r 'unpushed-branches') -eq 'OK') "a merged pull request at the tip: not reported as unpushed even when the reaper keeps the worktree ($((Row $r 'unpushed-branches').Detail))"
    Assert-That ((Status $r 'merged-worktrees') -eq 'WARN' -and (Row $r 'merged-worktrees').Detail -match '1 merged but kept: keep: dirty 1') 'a merged worktree kept as dirty still waits: merged-worktrees is WARN with the reason, not OK'
    TGit $main @('worktree', 'remove', '--force', $d) | Out-Null; TGit $main @('branch', '-D', 'merged-dirty') | Out-Null
    Set-Content -LiteralPath $fixture -Value '{}'

    Write-Host 'Pull request lookup failure'
    TGit $main @('worktree', 'add', '-b', 'lookup-err', (Join-Path $wts 'lookup-err'), 'main') | Out-Null
    $d = Join-Path $wts 'lookup-err'; Set-Content -LiteralPath (Join-Path $d 'e.txt') -Value 'e'; TGit $d @('add', '-A'); TGit $d @('commit', '-m', 'err')
    Set-Content -LiteralPath $fixture -Value '{"lookup-err": "error"}'
    $r = Invoke-Check
    Assert-That ((Status $r 'unpushed-branches') -eq 'UNKNOWN') 'lookup failed for a local-only branch: unpushed-branches is UNKNOWN, not OK'
    Assert-That ((Status $r 'merged-worktrees') -eq 'UNKNOWN') 'lookup failed: merged-worktrees is UNKNOWN, not OK'
    TGit $main @('worktree', 'remove', '--force', $d) | Out-Null; TGit $main @('branch', '-D', 'lookup-err') | Out-Null
    Set-Content -LiteralPath $fixture -Value '{}'

    Write-Host 'No successful poll since the start'
    # This process has run for more than a minute by now, so a 1 minute limit makes "started, never succeeded" old.
    Reset-State; Set-Heartbeat 'watch-worktrees' -SuccessAgeMinutes -1
    $r = Invoke-Check @('-BoardCurrentDir', $tmp, '-BoardVersions', $tmp, '-HeartbeatStaleMinutes', '1')
    Assert-That ((Status $r 'watcher:watch-worktrees') -eq 'WARN' -and (Row $r 'watcher:watch-worktrees').Detail -match 'no poll has succeeded') 'no successful poll since the start: WARN, not OK'
    Reset-State

    Write-Host 'Read-only'
    function Get-Snapshot {
        $files = Get-ChildItem -LiteralPath $tmp -Recurse -File -Force -ErrorAction SilentlyContinue |
            Where-Object { $_.FullName -notmatch '\\(rows\.json|reconcile-stub\.ps1)$' -and $_.FullName -notmatch '\\\.git\\(index\.lock|FETCH_HEAD)$' } | Sort-Object FullName
        $hashes = $files | ForEach-Object { "$($_.FullName)|$((Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash)" }
        (@(
            (TGit $main @('status', '--porcelain')), (TGit $main @('for-each-ref')), (TGit $main @('worktree', 'list', '--porcelain')), ($hashes -join "`n")
        ) -join "`n--`n")
    }
    Reset-State; Set-Heartbeat 'watch-open-prs' -ProcId $deadPid; Set-Drift 2
    $before = Get-Snapshot; $r = Invoke-Check; $after = Get-Snapshot
    Assert-That ($before -eq $after) 'git status, refs, worktrees and every file are identical before and after a run with WARN and FAIL rows'
    Assert-That ($r.Exit -eq 1) 'the run did report a FAIL'

    Write-Host 'Heartbeat helper'
    . (Join-Path $src '_heartbeat.ps1')
    $hbt = Join-Path $tmp 'hbt'
    $o = Write-Heartbeat -Name 'unit' -Directory $hbt
    Assert-That ($null -eq $o) 'Write-Heartbeat emits nothing on the output stream'
    $doc = Get-Content (Join-Path $hbt 'unit.json') -Raw | ConvertFrom-Json -DateKind String
    Assert-That ($doc.name -eq 'unit' -and $doc.pid -eq $PID -and $doc.startedUtc -and $doc.heartbeatUtc) 'file holds name, pid, startedUtc and heartbeatUtc'
    Assert-That (@(Get-ChildItem $hbt -Filter '*.tmp').Count -eq 0) 'no temporary file is left'
    Set-Content -LiteralPath (Join-Path $hbt 'foreign.json') -Value (@{ name = 'foreign'; pid = $deadPid } | ConvertTo-Json -Compress)
    Remove-Heartbeat -Name 'foreign' -Directory $hbt
    Assert-That (Test-Path (Join-Path $hbt 'foreign.json')) 'Remove-Heartbeat keeps a file written by another process'
    Remove-Heartbeat -Name 'unit' -Directory $hbt
    Assert-That (-not (Test-Path (Join-Path $hbt 'unit.json'))) 'Remove-Heartbeat removes its own file (clean stop)'
    $blocked = Join-Path $tmp 'blocked-file'; Set-Content -LiteralPath $blocked -Value 'x'
    $threw = $false; try { Write-Heartbeat -Name 'x' -Directory (Join-Path $blocked 'sub') } catch { $threw = $true }
    Assert-That (-not $threw) 'Write-Heartbeat never throws, even when the folder cannot be created'

    Write-Host 'A real watcher writes and abandons its heartbeat'
    $hbw = Join-Path $tmp 'hbw'
    $env:ENCINA_HEARTBEAT_DIR = $hbw
    $onceOut = & pwsh -NoProfile -File (Join-Path $tmp 'tools\ai\watch-worktrees.ps1') -Root $main -Once 2>&1
    Assert-That (-not (Test-Path (Join-Path $hbw 'watch-worktrees.json'))) '-Once leaves no heartbeat file'
    Assert-That ((($onceOut | ForEach-Object { "$_" }) -join "`n") -match '^WATCHING worktrees:') 'the watcher keeps its WATCHING output line'
    $proc = Start-Process pwsh -ArgumentList '-NoProfile', '-File', (Join-Path $tmp 'tools\ai\watch-worktrees.ps1'), '-Root', $main, '-IntervalSeconds', '1' -PassThru -WindowStyle Hidden
    try {
        $file = Join-Path $hbw 'watch-worktrees.json'
        $deadline = [DateTime]::UtcNow.AddSeconds(30)
        while (-not (Test-Path $file) -and [DateTime]::UtcNow -lt $deadline) { Start-Sleep -Milliseconds 200 }
        Assert-That (Test-Path $file) 'the loop writes artifacts/session/heartbeat/<name>.json'
        $first = (Get-Content $file -Raw | ConvertFrom-Json -DateKind String)
        Assert-That ($first.pid -eq $proc.Id) 'the heartbeat carries the watcher process id'
        Start-Sleep -Seconds 3
        $second = (Get-Content $file -Raw | ConvertFrom-Json -DateKind String)
        Assert-That ($second.heartbeatUtc -gt $first.heartbeatUtc -and $second.startedUtc -eq $first.startedUtc) 'heartbeatUtc advances with the loop, startedUtc stays'
        Assert-That ([bool]$second.lastSuccessUtc) 'lastSuccessUtc is written after a successful poll'
    }
    finally { if (-not $proc.HasExited) { Stop-Process -Id $proc.Id -Force; $proc.WaitForExit() } }
    Assert-That (Test-Path (Join-Path $hbw 'watch-worktrees.json')) 'a killed watcher leaves its file behind'
    Copy-Item (Join-Path $hbw 'watch-worktrees.json') (Join-Path $hb 'watch-worktrees.json') -Force
    Reset-State; Copy-Item (Join-Path $hbw 'watch-worktrees.json') (Join-Path $hb 'watch-worktrees.json') -Force
    $r = Invoke-Check
    Assert-That ((Status $r 'watcher:watch-worktrees') -eq 'FAIL' -and (Row $r 'watcher:watch-worktrees').Detail -match 'dead') 'the check reports the killed watcher as dead'
    $env:ENCINA_HEARTBEAT_DIR = $null
}
finally {
    $env:ENCINA_HEARTBEAT_DIR = $null
    Remove-Item -LiteralPath $tmp -Recurse -Force -ErrorAction SilentlyContinue
}

if ($script:fail -eq 0) { Write-Host 'SELFTEST PASSED'; exit 0 }
Write-Host "SELFTEST FAILED ($($script:fail) check(s))"
exit 1
