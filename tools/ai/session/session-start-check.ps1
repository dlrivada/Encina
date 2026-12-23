#requires -Version 7.5
param(
    [string]$Repo = 'dlrivada/Encina',
    # Any path inside the repository; defaults to the current directory.
    [string]$Root = (Get-Location).Path,
    [string]$BaseRef = 'origin/main',
    # The watchers that must be running. Any other heartbeat file in the folder (watch-pr-events-<pr>, one per pull
    # request) is checked too, but a dead one is only a WARN.
    [string[]]$ExpectedWatchers = @('watch-open-prs', 'watch-worktrees'),
    [string]$HeartbeatDir,
    # 15, not 10: a gh-quota secondary back-off sleeps up to 10 minutes and a loop turn can be slow.
    [int]$HeartbeatStaleMinutes = 15,
    [string]$PriorityFile,
    [int]$PriorityMaxAgeHours = 24,
    # Folder holding the board-refresh-<date> snapshots of the site-health skill.
    [string]$BoardRefreshDir,
    [int]$BoardMaxAgeHours = 24,
    # An ArtifactData export of the board and its versions sidecar (tools/ai/board/README.md); without both the drift check is UNKNOWN.
    [string]$BoardCurrentDir,
    [string]$BoardVersions,
    [string]$ReconcileScript,
    # tools/ai/board/check-board.ps1 (#5477): freshness and destinations of the same export. At the start of a session it
    # lists what the session must still refresh; the session start is -NowUtc unless -BoardSessionStartUtc says otherwise.
    [string]$BoardCheckScript,
    [string]$BoardSessionStartUtc,
    [string]$ReapScript,
    # Self-test only: JSON map branch -> pull requests (or "error") instead of the GitHub REST lookup; a fixed clock; no ls-remote.
    [string]$PrFixture,
    [string]$NowUtc,
    [switch]$NoRemote,
    # Self-test only: passed to the reaper as -QuietMinutes (its default of 60 applies when this is negative).
    [int]$QuietMinutes = -1,
    # Seconds before git ls-remote is abandoned (the main-checkout row then says the remote was not read).
    [int]$RemoteTimeoutSeconds = 20,
    # Unpushed branches are listed (and decide the status) only when checked out in a worktree or when their last commit is newer than this.
    [int]$UnpushedDays = 14,
    # Writes the rows as JSON (self-test and tooling).
    [string]$OutJson
)

# Session-start check (#5169). One READ-ONLY command that says what is dead, stale or behind, as one table
# (check, status, detail, next command). It changes nothing: no fetch, no fix, no file under the repository.
#
# Status: OK, WARN, FAIL, or UNKNOWN when the check cannot read its source (never reported as OK).
# Exit code: 1 when any check is FAIL, otherwise 0 (WARN and UNKNOWN are for you to read).
#
# Checks: watcher:<name> (heartbeat files of the watch scripts), main-checkout, priority-data, board-snapshots,
# board-drift, board-check, unpushed-branches, merged-worktrees (the last two reuse the dry run of reap-merged.ps1).

$ErrorActionPreference = 'Stop'
$env:GIT_OPTIONAL_LOCKS = '0'   # git status must not even refresh the index
$env:GIT_TERMINAL_PROMPT = '0'  # a credential prompt must fail, never hang the check

function Invoke-GitWithTimeout {
    # Runs git in $Path and kills it after $TimeoutSeconds; returns @{ Exit; Out } (Exit -1 on a timeout).
    param([string]$Path, [string[]]$GitArgs, [int]$TimeoutSeconds)
    $psi = [System.Diagnostics.ProcessStartInfo]::new('git')
    $psi.ArgumentList.Add('-C'); $psi.ArgumentList.Add($Path)
    foreach ($a in $GitArgs) { $psi.ArgumentList.Add($a) }
    $psi.RedirectStandardOutput = $true; $psi.RedirectStandardError = $true; $psi.UseShellExecute = $false
    $p = [System.Diagnostics.Process]::Start($psi)
    $stdout = $p.StandardOutput.ReadToEndAsync()
    $null = $p.StandardError.ReadToEndAsync()
    if (-not $p.WaitForExit($TimeoutSeconds * 1000)) {
        try { $p.Kill($true) } catch { }
        return [pscustomobject]@{ Exit = -1; Out = 'timeout' }
    }
    $p.WaitForExit()
    [pscustomobject]@{ Exit = $p.ExitCode; Out = $stdout.Result.Trim() }
}
. (Join-Path $PSScriptRoot '_session-lib.ps1')
. (Join-Path $PSScriptRoot '_heartbeat.ps1')

try { $worktrees = @(Get-GitWorktrees -Root $Root) }
catch { Write-Host "ERROR: $($_.Exception.Message)"; exit 2 }
$mainPath = $worktrees[0].Path
if (-not $HeartbeatDir) { $HeartbeatDir = Get-HeartbeatDirectory -Root $mainPath }
if (-not $PriorityFile) { $PriorityFile = Join-Path $mainPath 'artifacts/priority/scores.json' }
if (-not $BoardRefreshDir) { $BoardRefreshDir = Join-Path $mainPath 'artifacts/site-health' }
if (-not $ReconcileScript) { $ReconcileScript = Join-Path $PSScriptRoot '..\board\reconcile-board.ps1' }
if (-not $BoardCheckScript) { $BoardCheckScript = Join-Path $PSScriptRoot '..\board\check-board.ps1' }
if (-not $ReapScript) { $ReapScript = Join-Path $PSScriptRoot 'reap-merged.ps1' }
$now = if ($NowUtc) { [datetime]::Parse($NowUtc, [cultureinfo]::InvariantCulture, [Globalization.DateTimeStyles]::AdjustToUniversal -bor [Globalization.DateTimeStyles]::AssumeUniversal) } else { [DateTime]::UtcNow }
$baseRemote, $baseName = if ($BaseRef -match '^([^/]+)/(.+)$') { $Matches[1], $Matches[2] } else { 'origin', $BaseRef }

$ExpectedWatchers = @($ExpectedWatchers | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })   # "-File" passes a comma list as one string

$rows = New-Object System.Collections.Generic.List[object]
$rank = @{ OK = 0; UNKNOWN = 1; WARN = 2; FAIL = 3 }
function Add-Row([string]$Check, [string]$Status, [string]$Detail, [string]$Next = '') {
    $rows.Add([pscustomobject]@{ Check = $Check; Status = $Status; Detail = $Detail; Next = $Next })
}
function Get-Worst($Findings) {
    # $Findings: list of @{ Status; Text }. Returns the worst status and the joined texts.
    $worst = 'OK'
    foreach ($f in $Findings) { if ($rank[$f.Status] -gt $rank[$worst]) { $worst = $f.Status } }
    [pscustomobject]@{ Status = $worst; Detail = (@($Findings | ForEach-Object { $_.Text }) -join '; ') }
}
function ConvertTo-Utc([string]$Text) {
    [datetime]::Parse($Text, [cultureinfo]::InvariantCulture, [Globalization.DateTimeStyles]::AdjustToUniversal -bor [Globalization.DateTimeStyles]::AssumeUniversal)
}
function Format-Age([timespan]$Span) {
    if ($Span.TotalMinutes -lt 1) { return "$([int]$Span.TotalSeconds) s" }
    if ($Span.TotalHours -lt 1) { return "$([int]$Span.TotalMinutes) min" }
    if ($Span.TotalDays -lt 2) { return ('{0:N1} h' -f $Span.TotalHours) }
    return ('{0:N1} days' -f $Span.TotalDays)
}
function Invoke-Guarded([string]$Check, [scriptblock]$Body) {
    # An unexpected failure of one check becomes an UNKNOWN row; it never ends the run or turns into exit 1.
    $before = $rows.Count
    try { & $Body }
    catch {
        while ($rows.Count -gt $before) { $rows.RemoveAt($rows.Count - 1) }
        Add-Row $Check 'UNKNOWN' "check failed unexpectedly ($($_.Exception.GetType().Name))" ''
    }
}
function Get-RearmCommand([string]$Name) {
    if ($Name -match '^watch-pr-events-(\d+)$') { return "pwsh -NoProfile -File tools/ai/watch-pr-events.ps1 -Pr $($Matches[1])" }
    return "pwsh -NoProfile -File tools/ai/$Name.ps1"
}

# ---------------------------------------------------------------- watchers
function Test-ProcessAlive([int]$ProcessId, [datetime]$StartedUtc) {
    $p = Get-Process -Id $ProcessId -ErrorAction SilentlyContinue
    if (-not $p) { return $false }
    # A process id can be reused by an unrelated process: one that started after the watcher did is not it.
    # A start time that cannot be read does not prove the watcher is alive.
    try { return ($p.StartTime.ToUniversalTime() -le $StartedUtc.AddMinutes(2)) } catch { return $false }
}

function Test-Watcher([string]$Name, [bool]$Expected) {
    $check = "watcher:$Name"
    $rearm = Get-RearmCommand $Name
    $bad = if ($Expected) { 'FAIL' } else { 'WARN' }
    $path = Join-Path $HeartbeatDir "$Name.json"
    if (-not (Test-Path -LiteralPath $path)) {
        Add-Row $check $bad 'not running: no heartbeat file (never started in this checkout, or it stopped normally)' $rearm
        return
    }
    try {
        $doc = Get-Content -LiteralPath $path -Raw -ErrorAction Stop | ConvertFrom-Json -AsHashtable -DateKind String
        $beat = ConvertTo-Utc ([string]$doc['heartbeatUtc'])
        $started = ConvertTo-Utc ([string]$doc['startedUtc'])
        $procId = [int]$doc['pid']
        if ($procId -le 0) { throw [System.FormatException]::new('pid missing') }
        $success = if ($doc.ContainsKey('lastSuccessUtc') -and $doc['lastSuccessUtc']) { ConvertTo-Utc ([string]$doc['lastSuccessUtc']) } else { $null }
    }
    catch {
        Add-Row $check 'UNKNOWN' "heartbeat file unreadable ($($_.Exception.GetType().Name)): $path" "Remove-Item '$path' ; $rearm"
        return
    }
    # A time in the future (beyond 2 minutes of clock skew) cannot be trusted: UNKNOWN, never OK.
    $limit = $now.AddMinutes(2)
    if ($beat -gt $limit -or $started -gt $limit -or ($success -and $success -gt $limit)) {
        Add-Row $check 'UNKNOWN' "heartbeat time is in the future (heartbeatUtc $($beat.ToString('u')), now $($now.ToString('u'))): clock or file is wrong" "Remove-Item '$path' ; $rearm"
        return
    }
    $age = $now - $beat
    if (-not (Test-ProcessAlive $procId $started)) {
        Add-Row $check $bad "dead: process $procId is gone, last heartbeat $(Format-Age $age) ago (killed with its session; the file is left behind)" $rearm
    }
    elseif ($age.TotalMinutes -gt $HeartbeatStaleMinutes) {
        # A gh-quota back-off can sleep longer than the limit (up to an hour after a primary rate limit): look before killing.
        Add-Row $check $bad "stale: last heartbeat $(Format-Age $age) ago (limit $HeartbeatStaleMinutes min), process $procId still exists" "check whether process $procId is in a gh-quota back-off (its output says 'gh-quota: ... backs off N s'); if it is hung, Stop-Process -Id $procId ; $rearm"
    }
    else {
        # The loop turns, but did a poll ever succeed lately? A watcher whose polls always fail must not look alive.
        $since = if ($success) { $success } else { $started }
        $pollAge = $now - $since
        if ($pollAge.TotalMinutes -gt $HeartbeatStaleMinutes) {
            $what = if ($success) { "its last successful poll is $(Format-Age $pollAge) old" } else { "no poll has succeeded since it started $(Format-Age $pollAge) ago" }
            Add-Row $check 'WARN' "running but ${what} (limit $HeartbeatStaleMinutes min); last heartbeat $(Format-Age $age) ago, process $procId" "read the watcher's WARN output (GitHub quota or network?), then re-arm if needed: $rearm"
        }
        else {
            Add-Row $check 'OK' "alive: process $procId, last heartbeat $(Format-Age $age) ago, last successful poll $(if ($success) { "$(Format-Age ($now - $success)) ago" } else { 'not yet (it started ' + (Format-Age ($now - $started)) + ' ago)' })" ''
        }
    }
}

$names = New-Object System.Collections.Generic.List[string]
foreach ($n in $ExpectedWatchers) { if ($n -and -not $names.Contains($n)) { $names.Add($n) } }
$extra = @()
if (Test-Path -LiteralPath $HeartbeatDir) {
    $extra = @(Get-ChildItem -LiteralPath $HeartbeatDir -Filter '*.json' -File -ErrorAction SilentlyContinue | ForEach-Object { $_.BaseName } | Sort-Object)
}
foreach ($n in $extra) { if (-not $names.Contains($n)) { $names.Add($n) } }
foreach ($n in $names) { $nn = $n; Invoke-Guarded "watcher:$nn" { Test-Watcher $nn ($ExpectedWatchers -contains $nn) } }

# ---------------------------------------------------------------- main checkout
function Test-MainCheckout {
    $check = 'main-checkout'
    $next = "git -C $mainPath fetch origin ; git -C $mainPath merge --ff-only $BaseRef"
    $findings = New-Object System.Collections.Generic.List[object]
    # The main checkout works on a detached HEAD by design: compare its HEAD, not the local branch main, with the remote.
    $localSha = (Invoke-GitText -Path $mainPath -GitArgs @('rev-parse', '--verify', '-q', 'HEAD')).Out
    $trackSha = Invoke-GitText -Path $mainPath -GitArgs @('rev-parse', '--verify', '-q', $BaseRef)
    if (-not $localSha -or $trackSha.Exit -ne 0) {
        Add-Row $check 'UNKNOWN' "cannot read HEAD or $BaseRef of the main checkout" $next
        return
    }
    $remoteSha = $null
    if (-not $NoRemote) {
        $ls = Invoke-GitWithTimeout -Path $mainPath -GitArgs @('ls-remote', $baseRemote, "refs/heads/$baseName") -TimeoutSeconds $RemoteTimeoutSeconds
        if ($ls.Exit -eq 0 -and $ls.Out) { $remoteSha = ($ls.Out -split '\s+')[0] }
    }
    $target = $trackSha.Out
    if ($remoteSha -and $remoteSha -ne $trackSha.Out) {
        $have = Invoke-GitText -Path $mainPath -GitArgs @('cat-file', '-e', "$remoteSha^{commit}")
        if ($have.Exit -eq 0) { $target = $remoteSha }
        else { $findings.Add(@{ Status = 'WARN'; Text = "$BaseRef is itself behind the remote ($($remoteSha.Substring(0, 9)) vs $($trackSha.Out.Substring(0, 9))): fetch to see the real lag" }) }
    }
    $b = Invoke-GitText -Path $mainPath -GitArgs @('rev-list', '--count', "$localSha..$target")
    $a = Invoke-GitText -Path $mainPath -GitArgs @('rev-list', '--count', "$target..$localSha")
    if ($a.Exit -ne 0 -or $b.Exit -ne 0) { Add-Row $check 'UNKNOWN' "git rev-list failed between HEAD and $BaseRef" $next; return }
    $behind = [int]$b.Out
    $ahead = [int]$a.Out
    $head = Invoke-GitText -Path $mainPath -GitArgs @('symbolic-ref', '--short', '-q', 'HEAD')
    $where = if ($head.Out) { "branch $($head.Out)" } else { 'detached HEAD' }
    # Commits of the main checkout that the remote does not have: a FAIL on the branch main, a WARN anywhere else.
    if ($ahead -gt 0) { $findings.Add(@{ Status = $(if ($head.Out -eq $baseName) { 'FAIL' } else { 'WARN' }); Text = "HEAD ($where) has $ahead commit(s) that are not on $BaseRef" }) }
    if ($behind -gt 0) { $findings.Add(@{ Status = 'WARN'; Text = "HEAD ($where) is $behind commit(s) behind $BaseRef" }) }
    if (-not $remoteSha) {
        $findings.Add(@{ Status = 'UNKNOWN'; Text = "remote $baseRemote not read (unreachable or skipped): lag measured against the local $BaseRef only" })
    }
    if ($head.Out -and $head.Out -ne $baseName) { $findings.Add(@{ Status = 'WARN'; Text = "the main checkout is on branch $($head.Out); it normally works on a detached HEAD" }) }
    $st = Invoke-GitText -Path $mainPath -GitArgs @('status', '--porcelain')
    if ($st.Exit -ne 0) { $findings.Add(@{ Status = 'UNKNOWN'; Text = 'git status failed in the main checkout' }) }
    elseif ($st.Out) {
        # Modified tracked files under .claude/agents/lessons/ are expected (the audit pipeline appends lessons): only mentioned.
        $lines = @($st.Out -split "`n" | Where-Object { $_ })
        $expected = @($lines | Where-Object { $_ -notmatch '^\?\?' -and $_ -match '\.claude/agents/lessons/' })
        $others = @($lines | Where-Object { $_ -notin $expected })
        if ($expected.Count -gt 0) { $findings.Add(@{ Status = 'OK'; Text = "$($expected.Count) lessons file(s) under .claude/agents/lessons/ modified (expected)" }) }
        if ($others.Count -gt 0) { $findings.Add(@{ Status = 'WARN'; Text = "$($others.Count) other modified or untracked file(s) in the main checkout" }) }
    }
    $actionable = @($findings | Where-Object { $_.Status -ne 'OK' }).Count
    if ($actionable -eq 0) {
        $extra = if ($findings.Count -gt 0) { '; ' + ((@($findings | ForEach-Object { $_.Text })) -join '; ') } else { '' }
        Add-Row $check 'OK' "HEAD ($where) is at $BaseRef$extra" ''
        return
    }
    $w = Get-Worst $findings
    Add-Row $check $w.Status $w.Detail $next
}
Invoke-Guarded 'main-checkout' { Test-MainCheckout }

# ---------------------------------------------------------------- priority data
function Test-PriorityData {
    $check = 'priority-data'
    $next = 'pwsh -NoProfile -File tools/ai/priority/score-issues.ps1 -All'
    if (-not (Test-Path -LiteralPath $PriorityFile)) { Add-Row $check 'UNKNOWN' "no $PriorityFile" $next; return }
    try {
        $doc = Get-Content -LiteralPath $PriorityFile -Raw -ErrorAction Stop | ConvertFrom-Json -AsHashtable -DateKind String
        $at = ConvertTo-Utc ([string]$doc['generatedAtUtc'])
    }
    catch { Add-Row $check 'UNKNOWN' "cannot read generatedAtUtc of $PriorityFile ($($_.Exception.GetType().Name))" $next; return }
    $age = $now - $at
    if ($age.TotalMinutes -lt -2) { Add-Row $check 'UNKNOWN' "generatedAtUtc $($at.ToString('u')) is in the future: the file or the clock is wrong" $next; return }
    if ($age.TotalHours -gt $PriorityMaxAgeHours) { Add-Row $check 'WARN' "scores.json is $(Format-Age $age) old (generatedAtUtc $($at.ToString('u'))), limit $PriorityMaxAgeHours h" $next }
    else { Add-Row $check 'OK' "scores.json is $(Format-Age $age) old" '' }
}
Invoke-Guarded 'priority-data' { Test-PriorityData }

# ---------------------------------------------------------------- board snapshots (local files of the site-health skill)
function Test-BoardSnapshots {
    $check = 'board-snapshots'
    $next = 'run the site-health skill (board refresh: dash/* and stats/* snapshots)'
    if (-not (Test-Path -LiteralPath $BoardRefreshDir)) { Add-Row $check 'UNKNOWN' "no folder $BoardRefreshDir" $next; return }
    $dirs = @(Get-ChildItem -LiteralPath $BoardRefreshDir -Directory -Filter 'board-refresh-*' -ErrorAction SilentlyContinue)
    $newest = $null
    foreach ($d in $dirs) {
        $f = Get-ChildItem -LiteralPath $d.FullName -Recurse -File -ErrorAction SilentlyContinue | Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 1
        if ($f -and (-not $newest -or $f.LastWriteTimeUtc -gt $newest.At)) { $newest = [pscustomobject]@{ Name = $d.Name; At = $f.LastWriteTimeUtc } }
    }
    if (-not $newest) { Add-Row $check 'UNKNOWN' "no board-refresh-* snapshot under $BoardRefreshDir (the live board is a claude.ai artifact; a script cannot read it)" $next; return }
    $age = $now - $newest.At
    if ($age.TotalMinutes -lt -2) { Add-Row $check 'UNKNOWN' "newest snapshot $($newest.Name) is dated in the future: the file or the clock is wrong" $next; return }
    if ($age.TotalHours -gt $BoardMaxAgeHours) { Add-Row $check 'WARN' "newest snapshot $($newest.Name) is $(Format-Age $age) old, limit $BoardMaxAgeHours h" $next }
    else { Add-Row $check 'OK' "newest snapshot $($newest.Name) is $(Format-Age $age) old" '' }
}
Invoke-Guarded 'board-snapshots' { Test-BoardSnapshots }

# ---------------------------------------------------------------- board drift (reconcile-board.ps1 -DryRun)
function Test-BoardDrift {
    $check = 'board-drift'
    $next = 'ArtifactData list work/flow/audits/meta with out_dir, write the versions sidecar, then run this script with -BoardCurrentDir and -BoardVersions (tools/ai/board/README.md)'
    if (-not $BoardCurrentDir -or -not $BoardVersions) {
        Add-Row $check 'UNKNOWN' 'not checked: the drift check needs an ArtifactData export of the board, which a script cannot make' $next
        return
    }
    if (-not (Test-Path -LiteralPath $ReconcileScript)) { Add-Row $check 'UNKNOWN' "reconcile script not found: $ReconcileScript" $next; return }
    $out = & pwsh -NoProfile -File $ReconcileScript -CurrentDir $BoardCurrentDir -Versions $BoardVersions -DryRun -Repo $Repo 2>&1
    $code = $LASTEXITCODE
    $lines = @($out | ForEach-Object { "$_" })
    $summary = $lines | Where-Object { $_ -like 'DRY-RUN:*' } | Select-Object -First 1
    if ($code -ne 0 -or -not $summary) {
        Add-Row $check 'UNKNOWN' "reconcile-board.ps1 -DryRun failed (exit $code); its output is not printed because it can quote board data" $next
        return
    }
    $drift = @($lines | Where-Object { $_ -like 'DRIFT *' })
    $detail = "$($drift.Count) DRIFT line(s); $summary"
    if ($drift.Count -gt 0) { Add-Row $check 'WARN' $detail "pwsh -NoProfile -File tools/ai/board/reconcile-board.ps1 -CurrentDir $BoardCurrentDir -Versions $BoardVersions -Out <batch.json>, then apply the batch" }
    else { Add-Row $check 'OK' $detail '' }
}
Invoke-Guarded 'board-drift' { Test-BoardDrift }

# ---------------------------------------------------------------- board check (check-board.ps1)
function Test-BoardCheck {
    $check = 'board-check'
    $startText = if ($BoardSessionStartUtc) { $BoardSessionStartUtc } else { $now.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'") }
    $next = "pwsh -NoProfile -File tools/ai/board/check-board.ps1 -ExportDir <export> -SessionStartUtc $startText ; refresh every STALE tab, export again and rerun until it exits 0 (tools/ai/board/README.md)"
    if (-not $BoardCurrentDir) {
        Add-Row $check 'UNKNOWN' 'not checked: the board check needs an ArtifactData export of the board, which a script cannot make' $next
        return
    }
    if (-not (Test-Path -LiteralPath $BoardCheckScript)) { Add-Row $check 'UNKNOWN' "check script not found: $BoardCheckScript" $next; return }
    $checkArgs = @('-NoProfile', '-File', $BoardCheckScript, '-ExportDir', $BoardCurrentDir, '-SessionStartUtc', $startText, '-ReconcileScript', $ReconcileScript, '-Repo', $Repo)
    if ($BoardVersions -and (Test-Path -LiteralPath $BoardVersions -PathType Leaf)) { $checkArgs += @('-Versions', $BoardVersions) }
    $out = & pwsh @checkArgs 2>&1
    $code = $LASTEXITCODE
    $lines = @($out | ForEach-Object { "$_" })
    # A tab name may hold spaces (assess/site health); a note line under a tab starts with spaces and is not a tab.
    $stale = @($lines | Where-Object { $_ -match '^\S.*?\s+STALE ' })
    if ($code -eq 0) { Add-Row $check 'OK' "$((@($lines | Select-Object -Last 1) -join ' ').Trim())" ''; return }
    if ($code -eq 1 -and $stale.Count -gt 0) {
        $shown = @($stale | Select-Object -First 3 | ForEach-Object { ($_ -replace '\s+', ' ').Trim() }) -join ' | '
        $more = if ($stale.Count -gt 3) { " | (+$($stale.Count - 3) more)" } else { '' }
        Add-Row $check 'WARN' "$($stale.Count) tab(s) STALE: $shown$more" $next
        return
    }
    Add-Row $check 'UNKNOWN' "check-board.ps1 failed (exit $code); its output is not printed because it can quote board data" $next
}
Invoke-Guarded 'board-check' { Test-BoardCheck }

# ---------------------------------------------------------------- unpushed branches and merged worktrees (reaper dry run)
$reap = $null
$reapError = ''
$reapCalls = ''
$tmpJson = Join-Path ([IO.Path]::GetTempPath()) ("session-start-reap-" + [guid]::NewGuid().ToString('N').Substring(0, 8) + '.json')
try {
    if (-not (Test-Path -LiteralPath $ReapScript)) { throw "reaper not found: $ReapScript" }
    $reapArgs = @('-NoProfile', '-File', $ReapScript, '-Root', $Root, '-Repo', $Repo, '-BaseRef', $BaseRef, '-OutJson', $tmpJson)
    if ($PrFixture) { $reapArgs += @('-PrFixture', $PrFixture) }
    if ($QuietMinutes -ge 0) { $reapArgs += @('-QuietMinutes', "$QuietMinutes") }
    $o = & pwsh @reapArgs 2>&1
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $tmpJson)) { throw "reaper dry run failed (exit $LASTEXITCODE): $((@($o | ForEach-Object { "$_" }) | Select-Object -Last 1))" }
    $reap = @(Get-Content -LiteralPath $tmpJson -Raw | ConvertFrom-Json)
    # The reaper's last line is "API calls: N" (one bulk GraphQL read of the pull requests).
    $callsLine = @($o | ForEach-Object { "$_" } | Where-Object { $_ -match '^API calls: \d+' }) | Select-Object -Last 1
    if ($callsLine) { $reapCalls = $callsLine }
}
catch { $reapError = $_.Exception.Message }
finally { Remove-Item -LiteralPath $tmpJson -Force -ErrorAction SilentlyContinue }

function Test-UnpushedBranches {
    $check = 'unpushed-branches'
    $next = 'git push -u origin <branch> (orchestrator only), or open the pull request'
    if (-not $reap) { Add-Row $check 'UNKNOWN' "needs the reaper dry run, which failed: $reapError" $next; return }
    $mergedNames = @($reap | Where-Object { $_.Decision -like 'reap*' } | ForEach-Object { $_.Branch })
    # Newest commit first. Only branches checked out in a worktree, or with a last commit newer than $UnpushedDays days,
    # are listed and decide the status; older ones are only counted.
    $br = Invoke-GitText -Path $mainPath -GitArgs @('for-each-ref', 'refs/heads', '--no-merged', $BaseRef, '--sort=-committerdate', '--format=%(refname:short) %(objectname) %(committerdate:unix)')
    $rm = Invoke-GitText -Path $mainPath -GitArgs @('for-each-ref', "refs/remotes/$baseRemote", '--format=%(refname:short) %(objectname)')
    if ($br.Exit -ne 0 -or $rm.Exit -ne 0) { Add-Row $check 'UNKNOWN' 'git for-each-ref failed' $next; return }
    $remote = @{}
    foreach ($l in ($rm.Out -split "`n" | Where-Object { $_ })) { $a, $b = $l -split ' ', 2; $remote[$a] = $b }
    $checkedOut = @($worktrees | Where-Object { $_.Branch } | ForEach-Object { $_.Branch })
    $cutoff = ([DateTimeOffset]$now).AddDays(-$UnpushedDays).ToUnixTimeSeconds()
    # The reaper rows say whether a merged pull request sits at the branch tip: MergedPrAtTip true (merged, skip), false,
    # or null (unknown: the pull request read failed). A recent branch with null cannot be judged.
    $byBranch = @{}
    foreach ($row in $reap) { if ($row.Branch) { $byBranch[[string]$row.Branch] = $row } }
    $unjudged = 0
    $older = 0
    $bad = New-Object System.Collections.Generic.List[string]
    foreach ($l in ($br.Out -split "`n" | Where-Object { $_ })) {
        $name, $sha, $when = $l -split ' ', 3
        if ($name -in 'main', 'master' -or $name -in $mergedNames) { continue }
        $inScope = ($name -in $checkedOut) -or ([long]$when -ge $cutoff)
        $rsha = $remote["$baseRemote/$name"]
        if ($inScope) {
            # Exact test: commits reachable from no remote ref at all (a branch pushed under another name is pushed).
            $un = Invoke-GitText -Path $mainPath -GitArgs @('rev-list', '--count', $sha, '--not', "--remotes=$baseRemote")
            if ($un.Exit -eq 0 -and $un.Out -eq '0') { continue }
            if ($un.Exit -ne 0) { $unjudged++; continue }
            $row = $byBranch[$name]
            if ($row -and $row.MergedPrAtTip -eq $true) { continue }
            if (-not $row -or $null -eq $row.MergedPrAtTip) { $unjudged++; continue }
            if (-not $rsha) { $bad.Add("$name (not on $baseRemote)"); continue }
            $anc = Invoke-GitText -Path $mainPath -GitArgs @('merge-base', '--is-ancestor', $rsha, $sha)
            $bad.Add("$name ($(if ($anc.Exit -eq 0) { 'ahead of' } else { 'diverged from' }) $baseRemote)")
        }
        else {
            # Cheap name-based test for the old ones, which are only counted.
            if ($rsha -eq $sha) { continue }
            $older++
        }
    }
    $olderNote = if ($older -gt 0) { "; $older older branch(es) (last commit more than $UnpushedDays days ago, not in a worktree) not listed" } else { '' }
    if ($bad.Count -eq 0) {
        if ($unjudged -gt 0) { Add-Row $check 'UNKNOWN' "cannot tell: $unjudged recent local-only branch(es) could not be judged (the pull request read failed or git failed)$olderNote" $next; return }
        Add-Row $check 'OK' "no recent or checked-out branch has commits that are on no remote ref$olderNote" ''; return
    }
    $shown = @($bad | Select-Object -First 8) -join ', '
    $more = if ($bad.Count -gt 8) { " (+$($bad.Count - 8) more)" } else { '' }
    $note = if ($unjudged -gt 0) { "; $unjudged more not judged because the pull request read failed" } else { '' }
    Add-Row $check 'WARN' "$($bad.Count) recent or checked-out branch(es) with unpushed commits, newest first: $shown$more$note$olderNote" $next
}
Invoke-Guarded 'unpushed-branches' { Test-UnpushedBranches }

function Test-MergedWorktrees {
    $check = 'merged-worktrees'
    $next = 'pwsh -NoProfile -File tools/ai/session/reap-merged.ps1 (dry run; then -Execute from the main checkout)'
    if (-not $reap) { Add-Row $check 'UNKNOWN' "reaper dry run failed: $reapError" $next; return }
    $wt = @($reap | Where-Object { $_.Decision -like 'reap*' -and $_.Kind -eq 'worktree' })
    $bb = @($reap | Where-Object { $_.Decision -like 'reap*' -and $_.Kind -eq 'branch' })
    $failed = @($reap | Where-Object { $_.Decision -eq 'keep: lookup failed' }).Count
    # Merged (MergedPrAtTip true) but kept by the reaper: they still wait for somebody (dirty, stash, issue files, ledger rows...).
    # A quiet-period keep is only mentioned; the current session, the main checkout, base branches and audit worktrees are never waiting.
    $notWaiting = 'keep: recent activity', 'keep: current session', 'keep: main checkout', 'keep: base branch', 'keep: audit worktree'
    $keptMerged = @($reap | Where-Object { $_.MergedPrAtTip -eq $true -and $_.Decision -notlike 'reap*' -and $_.Decision -notin $notWaiting })
    $byReason = @($keptMerged | Group-Object { $_.Decision -replace ' \(.*\)$', '' } | Sort-Object Name | ForEach-Object { "$($_.Name) $($_.Count)" })
    $recent = @($reap | Where-Object { $_.MergedPrAtTip -eq $true -and $_.Decision -eq 'keep: recent activity' }).Count
    $recentNote = if ($recent -gt 0) { "; $recent merged worktree(s) recently active (reaper quiet period), not counted" } else { '' }
    $calls = if ($reapCalls) { "; reaper $reapCalls" } else { '' }
    $note = $(if ($failed -gt 0) { "; $failed branch(es) not judged because the pull request read failed" } else { '' }) + $recentNote + $calls
    $keptText = if ($keptMerged.Count -gt 0) { "; $($keptMerged.Count) merged but kept: $($byReason -join ', ')" } else { '' }
    if ($wt.Count + $bb.Count + $keptMerged.Count -eq 0) {
        if ($failed -gt 0) { Add-Row $check 'UNKNOWN' "cannot tell: the pull request read failed or was incomplete$note" $next; return }
        Add-Row $check 'OK' "no worktree or branch of a merged pull request waits$note" ''; return
    }
    Add-Row $check 'WARN' "$($wt.Count) worktree(s) and $($bb.Count) branch(es) of merged pull requests can be reaped$keptText$note" $next
}
Invoke-Guarded 'merged-worktrees' { Test-MergedWorktrees }

# ---------------------------------------------------------------- output
# One block per row: the next command goes on its own line so a long detail can never push it out of the table.
Write-Host ("{0,-26} {1,-8} {2}" -f 'Check', 'Status', 'Detail / next command')
Write-Host ('-' * 100)
foreach ($row in $rows) {
    Write-Host ("{0,-26} {1,-8} {2}" -f $row.Check, $row.Status, $row.Detail)
    if ($row.Next) { Write-Host ("{0,-26} {1,-8} next: {2}" -f '', '', $row.Next) }
}
Write-Host ''
$counts = @('OK', 'WARN', 'FAIL', 'UNKNOWN') | ForEach-Object { $s = $_; "$(@($rows | Where-Object { $_.Status -eq $s }).Count) $s" }
Write-Host ("Summary: {0}. Read-only: nothing was changed." -f ($counts -join ', '))
if ($OutJson) { $rows | ConvertTo-Json -Depth 3 -AsArray | Set-Content -LiteralPath $OutJson -Encoding utf8 }
exit $(if (@($rows | Where-Object { $_.Status -eq 'FAIL' }).Count -gt 0) { 1 } else { 0 })
