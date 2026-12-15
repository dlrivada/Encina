# Self-test of collect-weekly.ps1 (#5171). Offline: fixture transcripts, ledger, review files, a throwaway git history and a
# fake `gh` run list live in a temp folder; the real artifacts, transcripts and network are never touched.
#   pwsh -NoProfile -File tools/ai/retro/collect-weekly-selftest.ps1
$ErrorActionPreference = 'Stop'
$script = Join-Path $PSScriptRoot 'collect-weekly.ps1'
$work = Join-Path ([IO.Path]::GetTempPath()) ('collect-weekly-selftest-' + [guid]::NewGuid().ToString('N'))
$tr = Join-Path $work 'transcripts'; $data = Join-Path $work 'data'; $gh = Join-Path $work 'gh'; $repo = Join-Path $work 'repo'; $out = Join-Path $work 'out'
foreach ($d in @("$tr\sub", "$data\artifacts\agent-usage", "$data\artifacts\pr-review", $gh, $repo)) { New-Item -ItemType Directory -Force -Path $d | Out-Null }

function ConvertTo-Line($o) { $o | ConvertTo-Json -Compress -Depth 10 }
function New-ResultLine([string]$Stamp, [string]$ToolUseId, [string]$Text, [bool]$IsError = $true) {
    ConvertTo-Line @{ type = 'user'; timestamp = $Stamp; message = @{ role = 'user'; content = @(@{ type = 'tool_result'; tool_use_id = $ToolUseId; is_error = $IsError; content = $Text }) } }
}
$hookA = 'PreToolUse:Agent hook error: [pwsh -NoProfile -File "$CLAUDE_PROJECT_DIR/.claude/hooks/check-target-issue-template.ps1"]: Blocked: the brief for issue '
$hookB = 'PreToolUse:PowerShell hook error: [pwsh -NoProfile -File "$CLAUDE_PROJECT_DIR/.claude/hooks/block-prohibited-commands.ps1"]: Blocked: grep is not allowed, use Select-String'

# Transcripts: hook A twice in the week (digits differ), hook B once in a main and once in a subagent transcript, one denial
# outside the week, one "hook error" that is not a Blocked denial (unparsed), one non-error mention (ignored).
Set-Content -LiteralPath "$tr\s1.jsonl" -Encoding utf8 -Value @(
    (New-ResultLine '2026-12-08T09:00:00.000Z' 't1' ($hookA + '123 must state its size.'))
    (New-ResultLine '2026-12-09T09:00:00.000Z' 't2' ($hookA + '456 must state its size.'))
    (New-ResultLine '2026-12-10T09:00:00.000Z' 't3' $hookB)
    (New-ResultLine '2026-12-05T09:00:00.000Z' 't4' ($hookA + '789 must state its size.'))
    (New-ResultLine '2026-12-11T09:00:00.000Z' 't5' 'PreToolUse:Bash hook error: [pwsh x.ps1]: crashed with a stack trace')
    (New-ResultLine '2026-12-11T10:00:00.000Z' 't7' ($hookA + '1 mentioned in output.') $false)
    (New-ResultLine '2026-12-11T11:00:00.000Z' 't8' 'PreToolUse:Write hook error: [pwsh -File "$CLAUDE_PROJECT_DIR/.claude/hooks/path-hook.ps1"]: Blocked: cannot write C:\Users\someone\repo\a.cs or /home/someone/b.cs or $w\tools\c.ps1 or ~/d.txt here')
    '{this is not json, hook error: truncated')
Set-Content -LiteralPath "$tr\sub\agent-x.jsonl" -Encoding utf8 -Value @((New-ResultLine '2026-12-12T09:00:00.000Z' 't6' $hookB))

# Ledger: ids live in notes. aaaaaa1 and cccccc3 have two rows in the week (multi-row, both issue-worker); issue-worker/issue-1
# runs under two ids; one row of aaaaaa1 is outside the week.
$ledger = @('timestampUtc,agent,task,model,subagentTokens,notes',
    '2026-12-08T08:00:00Z,issue-worker,issue-1,m,1,"hook-recorded agent-aaaaaa1"',
    '2026-12-08T09:00:00Z,issue-worker,issue-1,m,1,"hook-recorded agent-aaaaaa1"',
    '2026-12-09T09:00:00Z,mechanical-fixer,issue-1,m,1,"hook-recorded agent-bbbbbb2"',
    '2026-12-09T10:00:00Z,issue-worker,issue-2,m,1,"hook-recorded agent-cccccc3"',
    '2026-12-09T11:00:00Z,issue-worker,issue-2,m,1,"hook-recorded agent-cccccc3"',
    '2026-12-10T10:00:00Z,issue-worker,issue-1,m,1,"hook-recorded agent-dddddd4"',
    '2026-12-02T10:00:00Z,issue-worker,issue-0,m,1,"hook-recorded agent-aaaaaa1"',
    '2026-12-10T12:00:00Z,orchestrator,issue-3,m,1,"no id here"')
Set-Content -LiteralPath "$data\artifacts\agent-usage\ledger.csv" -Encoding utf8 -Value $ledger

# Review files: a and b in the week (two findings on coverage/guard targets), c outside the week.
Set-Content -LiteralPath "$data\artifacts\pr-review\a.md" -Encoding utf8 -Value @('1. **major** - guard targets not reachable with argument checks.', '2. **minor** - the table link is wrong.')
Set-Content -LiteralPath "$data\artifacts\pr-review\b.md" -Encoding utf8 -Value @('1. **major** - purge coverage is missing.')
Set-Content -LiteralPath "$data\artifacts\pr-review\c.md" -Encoding utf8 -Value @('1. **major** - coverage of the old file.')
(Get-Item "$data\artifacts\pr-review\a.md").LastWriteTimeUtc = [datetime]'2026-12-09T10:00:00Z'
(Get-Item "$data\artifacts\pr-review\b.md").LastWriteTimeUtc = [datetime]'2026-12-10T10:00:00Z'
(Get-Item "$data\artifacts\pr-review\c.md").LastWriteTimeUtc = [datetime]'2026-12-02T10:00:00Z'

# Git history: three fix( commits naming #100 in the week, one for #200, one for #100 before the week.
$git = @('-C', $repo, '-c', 'user.name=t', '-c', 'user.email=t@example.invalid', '-c', 'commit.gpgsign=false')
& git -C $repo init -q -b main
function New-Commit([string]$Subject, [string]$Date, [string]$File = $null) {
    $env:GIT_COMMITTER_DATE = $Date
    if ($File) { Set-Content -LiteralPath (Join-Path $repo $File) -Value $Date; & git -C $repo add -- $File }
    & git @git commit -q --allow-empty -m $Subject --date $Date
    Remove-Item Env:GIT_COMMITTER_DATE
}
New-Commit 'fix(core): before the week (#100)' '2026-12-01T10:00:00Z'
New-Commit 'fix(core): first (#100)' '2026-12-08T10:00:00Z' 'a.txt'
New-Commit 'fix(core): second (#100)' '2026-12-09T10:00:00Z'
New-Commit 'fix(core): third (#100)' '2026-12-10T10:00:00Z'
New-Commit 'fix(core): other issue (#200)' '2026-12-10T11:00:00Z' 'a.txt'
New-Commit 'feat(core): not a fix (#100)' '2026-12-10T12:00:00Z' 'a.txt'
# Squash subjects "(#issue) (#pr)": the first number is the issue, so three of them are one chain even though every PR differs.
New-Commit 'fix(core): squash one (#300) (#901)' '2026-12-11T10:00:00Z'
New-Commit 'fix(core): squash two (#300) (#902)' '2026-12-11T11:00:00Z'
New-Commit 'fix(core): squash three (#300) (#903)' '2026-12-11T12:00:00Z'

# Fake gh: CI fails and recovers twice, Deploy fails and never recovers, two reruns each with a job that failed then passed,
# one run of another branch and one outside the week (both ignored).
function New-Run($Id, $Name, $Conclusion, $Created, $Attempt = 1, $Branch = 'main') {
    @{ id = $Id; name = $Name; conclusion = $Conclusion; created_at = $Created; run_attempt = $Attempt; head_branch = $Branch; head_sha = "sha$Id" }
}
ConvertTo-Json -Depth 5 -InputObject @(
    (New-Run 1 'CI' 'failure' '2026-12-08T10:00:00Z'), (New-Run 2 'CI' 'success' '2026-12-08T11:30:00Z'),
    (New-Run 3 'CI' 'failure' '2026-12-10T10:00:00Z'), (New-Run 4 'CI' 'success' '2026-12-10T10:20:00Z'),
    (New-Run 5 'Deploy' 'failure' '2026-12-12T10:00:00Z'),
    (New-Run 6 'CI' 'success' '2026-12-11T10:00:00Z' 2), (New-Run 7 'CI' 'success' '2026-12-11T12:00:00Z' 2),
    (New-Run 8 'CI' 'failure' '2026-12-09T10:00:00Z' 1 'feature'), (New-Run 9 'CI' 'failure' '2026-12-05T10:00:00Z')) |
    Set-Content -LiteralPath "$gh\runs.json" -Encoding utf8
function New-Jobs($RunId, $Attempt, $Build, $Test) {
    ConvertTo-Json -Depth 5 -InputObject @{ jobs = @(@{ name = 'build'; conclusion = $Build }, @{ name = 'test'; conclusion = $Test }) } |
        Set-Content -LiteralPath "$gh\jobs-$RunId-$Attempt.json" -Encoding utf8
}
New-Jobs 6 1 'failure' 'success'; New-Jobs 6 2 'success' 'success'
New-Jobs 7 1 'failure' 'success'; New-Jobs 7 2 'success' 'success'

$script:failed = 0
function Test-Case([string]$Name, [scriptblock]$Check) {
    try { & $Check; Write-Host "PASS $Name" }
    catch { Write-Host "FAIL $Name -- $($_.Exception.Message)"; $script:failed++ }
}
function Assert-Equal($Expected, $Actual, [string]$What) { if ("$Expected" -ne "$Actual") { throw "$What : expected '$Expected', got '$Actual'" } }

function Invoke-Collector([string[]]$Extra, [hashtable]$Override = @{}) {
    $p = @{ RepoRoot = $repo; DataRoot = $data; TranscriptRoot = $tr; OutDir = $out; Ref = 'HEAD'; GhFixtureDir = $gh }
    foreach ($k in $Override.Keys) { $p[$k] = $Override[$k] }
    $a = foreach ($k in $p.Keys) { "-$k"; $p[$k] }
    & pwsh -NoProfile -File $script @a @Extra *> $null
    return $LASTEXITCODE
}

$code = Invoke-Collector @('-Week', '2026-W50', '-Now', '2026-12-15T00:00:00Z')
$r = if (Test-Path "$out\2026-W50.json") { Get-Content "$out\2026-W50.json" -Raw | ConvertFrom-Json } else { $null }

Test-Case 'closed week exits 0 and writes only the week file' {
    Assert-Equal 0 $code 'exit code'
    Assert-Equal '2026-W50.json' ((Get-ChildItem $out -File | Select-Object -ExpandProperty Name) -join ',') 'output files'
    Assert-Equal '2026-12-07 00:00:00Z' $r.fromUtc 'week start'
}
Test-Case 'hook denials counted by hook and normalised message, unparsed reported' {
    Assert-Equal 5 $r.counts.hookDenials 'denials'
    Assert-Equal 1 $r.counts.hookDenialsUnparsed 'unparsed'
    Assert-Equal 3 @($r.hookDenials.byMessage).Count 'message groups'
    Assert-Equal 2 (@($r.hookDenials.byHook | Where-Object key -eq 'check-target-issue-template')[0].count) 'hook A'
}
Test-Case 'review findings counted inside the week only' {
    Assert-Equal 2 $r.reviewFindings.files 'files'
    Assert-Equal 3 $r.counts.reviewFindings 'findings'
    Assert-Equal 2 (@($r.reviewFindings.byTopic | Where-Object key -eq 'coverage-and-guard-targets')[0].count) 'coverage topic'
}
Test-Case 'multi-row ids parsed from notes' {
    Assert-Equal 2 $r.counts.multiRowIds 'multi-row ids'
    Assert-Equal 1 $r.counts.sameTaskUnderSeveralIds 'same task under several ids'
}
Test-Case 'fix chain needs three fix commits of one issue' {
    Assert-Equal 2 $r.counts.fixChains 'chains'
    Assert-Equal '100,300' ((@($r.fixChains | Sort-Object issue).issue) -join ',') 'issues'
    Assert-Equal 3 (@($r.fixChains | Where-Object issue -eq 300)[0].fixCommits) 'squash-subject commits'
}
Test-Case 'a file touched by two fix commits is reported' {
    Assert-Equal 1 @($r.fixSameFile).Count 'files'
    Assert-Equal 'a.txt' $r.fixSameFile[0].file 'file'
    Assert-Equal 2 $r.fixSameFile[0].fixCommits 'fix commits on the file (the feat commit is not counted)'
}
Test-Case 'red main intervals with durations and one still open' {
    Assert-Equal 3 $r.counts.redMainIntervals 'intervals'
    Assert-Equal 90 (@($r.redMain | Where-Object { $_.workflow -eq 'CI' } | Sort-Object startedUtc)[0].durationMinutes) 'first CI interval minutes'
    Assert-Equal 1 @($r.redMain | Where-Object { $null -eq $_.recoveredUtc }).Count 'open intervals'
}
Test-Case 'flaky jobs found at job granularity' {
    Assert-Equal 2 $r.counts.flakyJobOccurrences 'flaky occurrences'
    Assert-Equal 'build' (@($r.flakyJobs.job | Select-Object -Unique) -join ',') 'flaky job'
}
Test-Case 'every pattern seen twice is listed as pending' {
    Assert-Equal 9 $r.counts.patternsPending 'patterns'
    Assert-Equal 0 @($r.patterns | Where-Object { $_.outcome -ne 'pending' -or $_.count -lt 2 }).Count 'non-pending or single patterns'
}
Test-Case 'a running week is refused' {
    Assert-Equal 2 (Invoke-Collector @('-Week', '2026-W51', '-Now', '2026-12-15T00:00:00Z')) 'exit code'
    Assert-Equal 1 @(Get-ChildItem $out -File).Count 'no new output file'
}
Test-Case 'a malformed week is refused' {
    Assert-Equal 2 (Invoke-Collector @('-Week', '2026-50', '-Now', '2026-12-15T00:00:00Z')) 'exit code'
}

$week = @('-Week', '2026-W50', '-Now', '2026-12-15T00:00:00Z')
Test-Case 'sources report what was read' {
    Assert-Equal 2 $r.sources.transcripts.filesScanned 'transcript files'
    Assert-Equal 1 $r.sources.transcripts.linesUnparsed 'unparsable transcript lines'
    Assert-Equal 8 $r.sources.ledger.rowsRead 'ledger rows read'
    Assert-Equal 2 $r.sources.reviews.filesInWeek 'review files'
    Assert-Equal 9 $r.sources.actionsRuns.fetched 'runs fetched'
    Assert-Equal 9 $r.sources.actionsRuns.totalCount 'runs total'
}
Test-Case 'the ref sha and date are recorded' {
    Assert-Equal ((& git -C $repo rev-parse HEAD).Trim()) $r.ref.sha 'ref sha'
    if (-not $r.ref.commitDateUtc) { throw 'no commit date' }
}
Test-Case 'local absolute paths never reach a message and the ledger task text is dropped' {
    $msg = (@($r.hookDenials.byMessage | Where-Object hook -eq 'path-hook')[0]).message
    foreach ($bad in 'Users', 'someone', ':\', '/home', '$w', '~/') { if ($msg.Contains($bad)) { throw "message still contains '$bad': $msg" } }
    if ((Get-Content "$out\2026-W50.json" -Raw) -match 'issue-1|issue-2') { throw 'a ledger task text reached the output' }
}
Test-Case 'a missing transcript folder is exit 2, not zero' { Assert-Equal 2 (Invoke-Collector $week @{ TranscriptRoot = "$work\nope" }) 'exit code' }
Test-Case 'a missing ledger is exit 2, not zero' { Assert-Equal 2 (Invoke-Collector $week @{ DataRoot = "$work\emptydata" }) 'exit code' }
Test-Case 'a missing review folder is exit 2, not zero' {
    $d = Join-Path $work 'noreview'; New-Item -ItemType Directory -Force -Path "$d\artifacts\agent-usage" | Out-Null
    Copy-Item "$data\artifacts\agent-usage\ledger.csv" "$d\artifacts\agent-usage\ledger.csv"
    Assert-Equal 2 (Invoke-Collector $week @{ DataRoot = $d }) 'exit code'
}
Test-Case 'fewer runs read than total_count is exit 2' {
    $g = Join-Path $work 'gh-short'; Copy-Item $gh $g -Recurse
    Set-Content -LiteralPath "$g\runs-total.txt" -Value '3000'
    Assert-Equal 2 (Invoke-Collector $week @{ GhFixtureDir = $g }) 'exit code'
}

Remove-Item -LiteralPath $work -Recurse -Force
if ($script:failed -gt 0) { Write-Host "$($script:failed) test(s) failed"; exit 1 }
Write-Host 'collect-weekly-selftest: all tests passed'
