# Replays the hook regression corpus (#5164): every real false positive and evasion recorded in an issue is one
# row of corpus/hook-corpus.json, fed to the real hook as a child pwsh process the way Claude Code does (the hook
# input JSON on stdin, `-Agent <agent>` for the hooks that take it; exit 0 = allowed, exit 2 = denied).
#
# Per row the result is one of:
#   PASS   the hook decided as the row expects (exit code, and the message text when messageContains is set)
#   FAIL   it did not, and the row is not pending: a regression or a wrong row
#   XFAIL  it did not, and the row is `pending`: the defect of the source issue is still there (expected)
#   XPASS  it did, but the row is `pending`: the defect is fixed, so the fix PR must delete `pending` (a failure)
# The run exits 1 on any FAIL, XPASS or malformed row, 0 otherwise. Rows are independent; they run in parallel.
#
# Usage: pwsh -NoProfile -File <repo>/.claude/hooks/tests/Test-HookCorpus.ps1 [-Id <row id> ...] [-Quiet]
#        -CorpusPath and -HooksPath point the runner at another corpus or hook folder (the self-test uses both).
# Row format and the one-line rule for a hook fix PR: corpus/README.md.

param(
    [string]$CorpusPath = (Join-Path $PSScriptRoot 'corpus\hook-corpus.json'),
    [string]$HooksPath = (Split-Path -Parent $PSScriptRoot),
    [string[]]$Id,
    [int]$ThrottleLimit = 6,
    [switch]$Quiet,
    # Judges every row as if it were not pending (PASS or FAIL only): how an author measures a new row on a base.
    [switch]$MeasurePending,
    # Also prints the hook message of every passing row: where an author finds the fragment for messageContains.
    [switch]$ShowMessage
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))
$watch = [System.Diagnostics.Stopwatch]::StartNew()

# Hooks that declare `param([string]$Agent)`; passing -Agent to any other hook is a parameter error.
$agentParameterHooks = @('block-worker-spawn.ps1', 'enforce-path-ownership.ps1', 'no-background-specialists.ps1', 'require-specialists.ps1')
$knownKeys = @('id', 'hook', 'agent', 'tool', 'command', 'cwd', 'files', 'repeat', 'expect', 'source', 'pending', 'note', 'messageContains', 'messageExcludes')
$orchestratorSession = 'corpus-orchestrator'

function Test-CorpusRow($Row) {
    # Returns the list of problems of one row (empty = well formed).
    $problems = [System.Collections.Generic.List[string]]::new()
    $names = @($Row.PSObject.Properties.Name)
    foreach ($unknown in ($names | Where-Object { $_ -notin $knownKeys })) { $problems.Add("unknown key '$unknown'") }
    foreach ($key in 'id', 'hook', 'tool', 'expect', 'source', 'note') {
        if ($key -notin $names -or $Row.$key -isnot [string] -or [string]::IsNullOrWhiteSpace($Row.$key)) { $problems.Add("'$key' must be a non-empty string") }
    }
    if ('command' -notin $names -or $Row.command -isnot [string]) { $problems.Add("'command' must be a string") }
    if ('expect' -in $names -and $Row.expect -is [string] -and $Row.expect -cnotin 'allow', 'deny') { $problems.Add("'expect' must be 'allow' or 'deny'") }
    if ('id' -in $names -and $Row.id -is [string] -and $Row.id -notmatch '^[A-Za-z0-9._-]+$') { $problems.Add("'id' must match [A-Za-z0-9._-]+ (it names a scratch folder)") }
    if ('hook' -in $names -and $Row.hook -is [string] -and ($Row.hook -notmatch '^[A-Za-z0-9._-]+\.ps1$' -or -not (Test-Path -LiteralPath (Join-Path $HooksPath $Row.hook) -PathType Leaf))) { $problems.Add("hook '$($Row.hook)' is not a .ps1 file name that exists in $HooksPath") }
    if ('agent' -in $names -and $null -ne $Row.agent -and $Row.agent -isnot [string]) { $problems.Add("'agent' must be null or a string") }
    if ('pending' -in $names -and $null -ne $Row.pending -and ($Row.pending -isnot [string] -or $Row.pending -notmatch '^#\d+$')) { $problems.Add("'pending' must be null or '#<issue>'") }
    if ('source' -in $names -and $Row.source -is [string] -and $Row.source -notmatch '^(#\d+|PR \d+)( .+)?$') { $problems.Add("'source' must start with '#<issue>' or 'PR <n>'") }
    foreach ($key in 'messageContains', 'messageExcludes') {
        if ($key -in $names -and $null -ne $Row.$key -and @($Row.$key | Where-Object { $_ -isnot [string] -or [string]::IsNullOrEmpty($_) }).Count -gt 0) { $problems.Add("'$key' must be a string or a list of non-empty strings") }
    }
    if ('files' -in $names -and $null -ne $Row.files -and $Row.files -isnot [System.Management.Automation.PSCustomObject]) { $problems.Add("'files' must be an object of file name to content") }
    elseif ('files' -in $names -and $null -ne $Row.files) {
        foreach ($name in @($Row.files.PSObject.Properties.Name)) { if ($name -notmatch '^\{work\}[\\/]' -or $name -match '\.\.') { $problems.Add("'files' key '$name' must start with {work}\ and contain no '..'") } }
    }
    # A deny row that is not pending must name the rule that denies it (a fragment of the real message).
    if ('expect' -in $names -and $Row.expect -eq 'deny' -and ('pending' -notin $names -or $null -eq $Row.pending) -and ('messageContains' -notin $names -or @($Row.messageContains).Count -eq 0)) { $problems.Add("a deny row without pending needs 'messageContains' (a fragment of the rule's message)") }
    if ('repeat' -in $names -and $null -ne $Row.repeat -and ($Row.repeat -isnot [System.Management.Automation.PSCustomObject] -or $Row.repeat.text -isnot [string] -or ($Row.repeat.count -isnot [int] -and $Row.repeat.count -isnot [long]))) { $problems.Add("'repeat' must be { text, count }") }
    return , $problems
}

# Runs one row; returns an object { Id; Status; Detail }. Self-contained (it runs in a parallel runspace).
$runRow = {
    param($Row, [string]$Repo, [string]$HooksPath, [string]$WorkRoot, [string]$StateRoot, [string]$Session, [string[]]$AgentParameterHooks, [bool]$MeasurePending, [bool]$ShowMessage)

    $rowWork = Join-Path $WorkRoot $Row.id
    New-Item -ItemType Directory -Force $rowWork | Out-Null
    $expand = { param([string]$Text) $Text.Replace('{repo}', $Repo).Replace('{work}', $rowWork).Replace('{hooks}', $HooksPath) }

    if ($Row.PSObject.Properties.Name -contains 'files' -and $null -ne $Row.files) {
        foreach ($file in $Row.files.PSObject.Properties) {
            $target = [IO.Path]::GetFullPath((& $expand $file.Name))
            if (-not $target.StartsWith($rowWork + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw [System.InvalidOperationException]::new('a files target is outside {work}') }
            New-Item -ItemType Directory -Force (Split-Path -Parent $target) | Out-Null
            [IO.File]::WriteAllText($target, (& $expand ([string]$file.Value)), [Text.UTF8Encoding]::new($false))
        }
    }

    $command = & $expand $Row.command
    if ($Row.PSObject.Properties.Name -contains 'repeat' -and $null -ne $Row.repeat) { $command += ($Row.repeat.text * $Row.repeat.count) }
    $agent = if ($Row.PSObject.Properties.Name -contains 'agent') { [string]$Row.agent } else { '' }
    $cwd = if ($Row.PSObject.Properties.Name -contains 'cwd' -and $Row.cwd) { & $expand ([string]$Row.cwd) } else { $Repo }
    $payload = [ordered]@{ session_id = $Session; tool_name = $Row.tool; cwd = $cwd; tool_input = @{ command = $command } }
    # A subagent's call carries agent_id and agent_type; the orchestrator's (agent "orchestrator" or none) carries neither.
    if ($agent -and $agent -ne 'orchestrator') { $payload.agent_id = "corpus-$($Row.id)"; $payload.agent_type = $agent }
    $json = $payload | ConvertTo-Json -Compress -Depth 5

    $hookPath = Join-Path $HooksPath $Row.hook
    $startInfo = [System.Diagnostics.ProcessStartInfo]::new('pwsh')
    foreach ($argument in @('-NoProfile', '-NonInteractive', '-File', $hookPath)) { $startInfo.ArgumentList.Add($argument) }
    if ($agent -and $agent -ne 'orchestrator' -and $Row.hook -in $AgentParameterHooks) { $startInfo.ArgumentList.Add('-Agent'); $startInfo.ArgumentList.Add($agent) }
    $startInfo.RedirectStandardInput = $true
    $startInfo.RedirectStandardOutput = $true
    $startInfo.RedirectStandardError = $true
    $startInfo.UseShellExecute = $false
    $startInfo.WorkingDirectory = $Repo
    $startInfo.Environment['CLAUDE_PROJECT_DIR'] = $Repo
    $startInfo.Environment['ENCINA_ORCHESTRATOR_STATE_ROOT'] = $StateRoot
    $process = [System.Diagnostics.Process]::Start($startInfo)
    $stdoutTask = $process.StandardOutput.ReadToEndAsync()
    $stderrTask = $process.StandardError.ReadToEndAsync()
    $stdin = [IO.StreamWriter]::new($process.StandardInput.BaseStream, [Text.UTF8Encoding]::new($false))
    try { $stdin.Write($json); $stdin.Flush() } catch { } finally { try { $stdin.Dispose() } catch { } }
    if (-not $process.WaitForExit(120000)) { $process.Kill($true); return [pscustomobject]@{ Id = $Row.id; Status = 'FAIL'; Detail = 'the hook did not finish in 120 s' } }
    $process.WaitForExit()
    $code = $process.ExitCode
    $message = ($stdoutTask.Result + "`n" + $stderrTask.Result)

    $wanted = if ($Row.expect -eq 'deny') { 2 } else { 0 }
    $problems = [System.Collections.Generic.List[string]]::new()
    if ($code -ne $wanted) { $problems.Add("exit $code, expected $wanted ($($Row.expect))") }
    # A hook that crashes before or outside its try block writes to stderr and exits non-zero or 0; one that fails
    # inside it exits 0 silently (no hook is changed here, see the liveness check). Any stderr on an allow is a failure.
    if ($Row.expect -eq 'allow' -and -not [string]::IsNullOrWhiteSpace($stderrTask.Result)) { $problems.Add('stderr output on an allow (an internal error of the hook?)') }
    # Any deny must name its rule: the budget and internal-error denials are never the expected reason.
    if ($Row.expect -eq 'deny' -and $message.IndexOf('analysis budget exceeded', [StringComparison]::OrdinalIgnoreCase) -ge 0) { $problems.Add('denied by the analysis budget, not by a rule') }
    if ($Row.PSObject.Properties.Name -contains 'messageContains') {
        foreach ($text in @($Row.messageContains)) { if ($message.IndexOf($text, [StringComparison]::OrdinalIgnoreCase) -lt 0) { $problems.Add("message lacks '$text'") } }
    }
    if ($Row.PSObject.Properties.Name -contains 'messageExcludes') {
        foreach ($text in @($Row.messageExcludes)) { if ($message.IndexOf($text, [StringComparison]::OrdinalIgnoreCase) -ge 0) { $problems.Add("message contains '$text'") } }
    }
    $met = $problems.Count -eq 0
    $pending = $Row.PSObject.Properties.Name -contains 'pending' -and $null -ne $Row.pending -and -not $MeasurePending
    $status = if ($pending) { if ($met) { 'XPASS' } else { 'XFAIL' } } else { if ($met) { 'PASS' } else { 'FAIL' } }
    $detail = if ($status -eq 'XPASS') { "the hook now decides as expected: delete pending '$($Row.pending)' from the row" } elseif ($met) { if ($ShowMessage) { 'message: ' + ($message.Trim() -replace '\s+', ' ') } else { '' } } else { ($problems -join '; ') + " | output: " + ($message.Trim() -replace '\s+', ' ').Substring(0, [Math]::Min(300, ($message.Trim() -replace '\s+', ' ').Length)) }
    return [pscustomobject]@{ Id = $Row.id; Status = $status; Detail = $detail }
}

$results = [System.Collections.Generic.List[object]]::new()
$malformed = 0
try {
    $corpus = Get-Content -LiteralPath $CorpusPath -Raw | ConvertFrom-Json
}
catch {
    "MALFORMED corpus ${CorpusPath}: $($_.Exception.GetType().Name)"
    exit 1
}
$rows = @($corpus.rows)
$valid = [System.Collections.Generic.List[object]]::new()
$seen = @{}
for ($i = 0; $i -lt $rows.Count; $i++) {
    $row = $rows[$i]
    $label = if ($row -is [System.Management.Automation.PSCustomObject] -and $row.PSObject.Properties.Name -contains 'id' -and $row.id -is [string]) { $row.id } else { "row[$i]" }
    $problems = [System.Collections.Generic.List[string]]::new()
    if ($row -is [System.Management.Automation.PSCustomObject]) { $problems.AddRange([string[]](Test-CorpusRow $row)) } else { $problems.Add('a row must be an object') }
    if ($problems.Count -eq 0 -and $seen.ContainsKey($row.id)) { $problems.Add("duplicate id '$($row.id)'") }
    if ($problems.Count -gt 0) {
        $malformed++
        "MALFORMED $label`: $($problems -join '; ')"
        continue
    }
    $seen[$row.id] = $true
    if (-not $Id -or $row.id -in $Id) { $valid.Add($row) }
}

$work = Join-Path ([IO.Path]::GetTempPath()) "encina-hook-corpus-$PID"
$state = Join-Path $work 'orchestrator-state'
New-Item -ItemType Directory -Force $state | Out-Null
try {
    # Marks one session as the orchestrator in an isolated state folder, for orchestrator-delegation-guard.ps1.
    $orchestratorMode = Join-Path $repo 'tools\ai\orchestrator-mode.ps1'
    $needsMark = @($valid | Where-Object { $_.hook -eq 'orchestrator-delegation-guard.ps1' }).Count -gt 0
    if ($needsMark -and -not (Test-Path -LiteralPath $orchestratorMode)) {
        $results.Add([pscustomobject]@{ Id = '(orchestrator mark)'; Status = 'FAIL'; Detail = "tools/ai/orchestrator-mode.ps1 is missing, so no session can be marked as the orchestrator" })
    }
    if (Test-Path -LiteralPath $orchestratorMode) {
        & pwsh -NoProfile -File $orchestratorMode -On -StartPercent 50 -CapPercent 76 -NowUtc 2026-11-04T15:00:00Z -SessionId $orchestratorSession -StateRoot $state *> $null
        # A session that was not marked would make every orchestrator-delegation-guard row pass vacuously.
        if (@($valid | Where-Object { $_.hook -eq 'orchestrator-delegation-guard.ps1' }).Count -gt 0 -and -not (Test-Path -LiteralPath (Join-Path $state "$orchestratorSession.json"))) {
            $results.Add([pscustomobject]@{ Id = '(orchestrator mark)'; Status = 'FAIL'; Detail = 'orchestrator-mode.ps1 -On did not write the session state' })
        }
    }
    # A scriptblock cannot cross into a parallel runspace, so its text does and is rebuilt there.
    $runRowText = $runRow.ToString()
    $outcomes = $valid | ForEach-Object -ThrottleLimit $ThrottleLimit -Parallel {
        $current = $_
        try { & ([scriptblock]::Create($using:runRowText)) $current $using:repo $using:HooksPath $using:work $using:state $using:orchestratorSession $using:agentParameterHooks ([bool]$using:MeasurePending) ([bool]$using:ShowMessage) }
        catch { [pscustomobject]@{ Id = $current.id; Status = 'FAIL'; Detail = "runner error: $($_.Exception.GetType().Name)" } }
    }
    foreach ($outcome in @($outcomes)) { $results.Add($outcome) }
    # A row without a result (a lost runspace) must not shrink the run silently.
    foreach ($lost in @($valid | Where-Object { $_.id -notin @($results | ForEach-Object Id) })) { $results.Add([pscustomobject]@{ Id = $lost.id; Status = 'FAIL'; Detail = 'the row produced no result' }) }
    # Liveness: a hook that fails inside its try block exits 0 and writes nothing, so every allow row would pass.
    # Each hook of the run must also deny at least one non-pending row in the same run, proving it is alive.
    if (-not $Id) {
        foreach ($hookName in @($valid | ForEach-Object hook | Select-Object -Unique)) {
            $alive = @($valid | Where-Object { $_.hook -eq $hookName -and $_.expect -eq 'deny' -and $null -eq $_.pending } | Where-Object { $rid = $_.id; @($results | Where-Object { $_.Id -eq $rid -and $_.Status -eq 'PASS' }).Count -gt 0 })
            if ($alive.Count -eq 0) { $results.Add([pscustomobject]@{ Id = "(liveness $hookName)"; Status = 'FAIL'; Detail = 'no non-pending deny row of this hook passed in this run, so its allow rows prove nothing' }) }
        }
    }
    if ($valid.Count -eq 0 -and $malformed -eq 0) { $results.Add([pscustomobject]@{ Id = '(corpus)'; Status = 'FAIL'; Detail = 'no row was run (an empty corpus or an -Id that matches nothing)' }) }
}
finally {
    Remove-Item -Recurse -Force $work -ErrorAction SilentlyContinue
}

foreach ($outcome in ($results | Sort-Object Id)) {
    if ($Quiet -and $outcome.Status -in 'PASS', 'XFAIL') { continue }
    # An expected failure shows only why the expectation was not met; the hook output stays for -MeasurePending runs.
    if ($outcome.Status -eq 'XFAIL') { $outcome.Detail = ($outcome.Detail -split ' \| output: ')[0] }
    if ($outcome.Detail) { "{0,-5} {1}: {2}" -f $outcome.Status, $outcome.Id, $outcome.Detail } else { "{0,-5} {1}" -f $outcome.Status, $outcome.Id }
}
$count = { param($s) @($results | Where-Object Status -eq $s).Count }
$pass = & $count 'PASS'; $fail = & $count 'FAIL'; $xfail = & $count 'XFAIL'; $xpass = & $count 'XPASS'
"{0} rows: {1} PASS, {2} FAIL, {3} XFAIL, {4} XPASS, {5} malformed, {6:N1} s" -f ($pass + $fail + $xfail + $xpass + $malformed), $pass, $fail, $xfail, $xpass, $malformed, $watch.Elapsed.TotalSeconds
if ($MeasurePending) { 'NOT FOR CI: -MeasurePending judges pending rows as if they were not pending, so this run always exits 1.'; exit 1 }
exit ([int](($fail + $xpass + $malformed) -gt 0))
