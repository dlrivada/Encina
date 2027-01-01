# Self-test of check-board.ps1 (#5477): the example export is written to a temp folder at run time (Write-OkExport),
# one defect per case is applied to a copy, and the check must name that tab as STALE. The reconciler is
# replaced by a stub written to the temp folder (no gh, no git). The folder is removed at the end. Exits 1 on any failure.
# Usage: pwsh -NoProfile -File tools/ai/board/check-board.ps1 -SelfTest

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'check-board.ps1')

$script:failed = 0
$script:total = 0
function Assert-That([bool]$Condition, [string]$Label) {
    $script:total++
    if (-not $Condition) { $script:failed++ }
    "{0} {1}" -f $(if ($Condition) { 'PASS' } else { 'FAIL' }), $Label
}

$work = Join-Path ([IO.Path]::GetTempPath()) ("check-board-selftest-" + [guid]::NewGuid().ToString('N'))
$stub = Join-Path $work 'reconcile-stub.ps1'
$start = [datetime]::Parse('2026-01-10T08:00:00Z', [cultureinfo]::InvariantCulture, [Globalization.DateTimeStyles]::AdjustToUniversal)
$script:NowUtc = [datetime]::Parse('2026-01-10T12:00:00Z', [cultureinfo]::InvariantCulture, [Globalization.DateTimeStyles]::AdjustToUniversal)   # the fixed clock of the check

# The sample export (invented data, session start 2026-01-10T08:00:00Z): every tab fresh, every action with one destination.
function Write-OkExport([string]$Dir) {
    $fresh = '2026-01-10T09:00:00Z'
    $files = [ordered]@{
        'meta/board.json'                = @{ status = 'No audit open. Cards: 1 running.'; updatedUtc = $fresh; current = $null; openAudits = @() }
        'assess/week.json'               = @{ updatedUtc = $fresh; actions = @(
                @{ key = 'a1'; text = 'Raise the threshold of the example gate'; issue = 101; wait = 'waits for the sample release' },
                @{ key = 'a2'; text = 'Keep the sample lane running'; issue = 104; front = '100' },
                @{ key = 'a3'; text = 'Decide the sample option'; issue = 102; gate = 'g1' },
                @{ key = 'a4'; text = 'Not worth doing now'; discarded = 'out of scope for the sample' }) }
        'assess/quality.json'            = @{ updatedUtc = $fresh; actions = @(@{ key = 'q1'; text = 'Add the missing sample test'; issue = 104; wait = 'needs the sample review first' }) }
        'assess-history/week/h1.json'    = @{ updatedUtc = '2026-01-08T09:00:00Z'; actions = @(@{ key = 'a1'; text = 'Raise the threshold of the example gate'; issue = 101 }) }
        # The real shapes: a dash snapshot has asOf and runId but no updatedUtc; the priorities are the file prio.json.
        'dash/coverage.json'             = @{ asOf = '2025-11-01'; history = @(); overall = @{ lines = 1 }; packages = @(); runId = 5001; url = 'https://example.invalid/coverage' }
        'stats/week.json'                = @{ updatedUtc = $fresh }
        'gates/g1.json'                  = @{ updatedUtc = $fresh; issue = 102; status = 'open'; title = 'Sample decision' }
        'prio.json'                      = @{ updatedUtc = $fresh; scores = @() }
        'lanes.json'                     = @('urgent', 'pilot')
        'tabs.json'                      = @{ assess = @('week', 'quality'); dash = @('coverage'); stats = @('week') }
        'work/100.json'                  = @{ agent = 'issue-worker'; endedUtc = $null; issues = @(100); kind = 'worker'; note = 'sample'; pr = $null; startedUtc = '2026-01-10T08:30:00Z'; status = 'running'; title = 'Sample card'; worktree = 'w100' }
        'flow/200.json'                  = @{ issue = 200; lane = 'urgent'; note = 'sample'; pr = $null; stage = 'implementation'; status = 'in-progress'; title = 'Sample front'; updatedUtc = $fresh }
        'audits/5.json'                  = @{ issue = 5; note = ''; opened = @(); outcome = 'delivered'; pipeline = 'v2'; status = 'closed'; stage = 'done'; title = 'Sample audit' }
        'published.json'                 = @{ 'dash/coverage' = 5001 }
        'issues.json'                    = @{
            '101' = @{ state = 'open'; labels = @(); updatedUtc = '2026-01-05T09:00:00Z' }
            '102' = @{ state = 'open'; labels = @('needs-decision'); updatedUtc = '2026-01-09T09:00:00Z' }
            '103' = @{ state = 'closed'; labels = @(); updatedUtc = '2026-01-09T10:00:00Z' }
            '104' = @{ state = 'open'; labels = @(); updatedUtc = '2026-01-09T09:00:00Z' } }
        'versions.json'                  = @{ 'work/100' = 1; 'flow/200' = 1; 'audits/5' = 1; 'meta/board' = 1 }
    }
    foreach ($rel in $files.Keys) { Save-Doc $Dir $rel $files[$rel] }
    New-Item -ItemType Directory -Force -Path (Join-Path $Dir 'dash'), (Join-Path $Dir 'stats') | Out-Null
    Save-Doc $Dir 'needs-decision.json' @(102)
}

# A fresh copy of the good export; $Edit receives the folder and applies the defect.
function New-Export([string]$Name, [scriptblock]$Edit) {
    $dir = Join-Path $work $Name
    Write-OkExport $dir
    if ($Edit) { & $Edit $dir }
    return $dir
}
function Edit-Doc([string]$Dir, [string]$Rel, [scriptblock]$Change) {
    $path = Join-Path $Dir $Rel
    $doc = Get-Content -LiteralPath $path -Raw | ConvertFrom-Json -AsHashtable
    & $Change $doc
    [IO.File]::WriteAllText($path, (ConvertTo-Json $doc -Depth 10), [Text.UTF8Encoding]::new($false))
}
function Save-Doc([string]$Dir, [string]$Rel, $Data) {
    $path = Join-Path $Dir $Rel
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $path) | Out-Null
    [IO.File]::WriteAllText($path, (ConvertTo-Json $Data -Depth 10), [Text.UTF8Encoding]::new($false))
}
function Get-Stale([string]$Dir) {
    $r = Invoke-BoardCheck $Dir $start (Join-Path $Dir 'versions.json') $stub 'o/r'
    return @($r | Where-Object { -not $_.Ok })
}
function Test-StaleTab($Stale, [string]$Tab, [string]$Pattern) {
    $hit = @($Stale | Where-Object { $_.Tab -eq $Tab -and (($_.Reasons -join ' ') -match $Pattern) })
    return ($hit.Count -eq 1)
}

try {
    New-Item -ItemType Directory -Force -Path $work | Out-Null
    # Stand-in for reconcile-board.ps1 -DryRun: prints the lines of <CurrentDir>/drift.txt and the real summary line.
    [IO.File]::WriteAllText($stub, @'
param([string]$CurrentDir, [string]$Versions, [string]$Repo, [switch]$DryRun)
$drift = @()
$file = Join-Path $CurrentDir 'drift.txt'
if (Test-Path -LiteralPath $file) { $drift = @(Get-Content -LiteralPath $file | Where-Object { $_ }) }
$drift
"DRY-RUN: $($drift.Count) documents drift (0 would be skipped), nothing written"
'@, [Text.UTF8Encoding]::new($false))

    # ---- the good export
    $good = New-Export 'good' $null
    $r = Invoke-BoardCheck $good $start (Join-Path $good 'versions.json') $stub 'o/r'
    Assert-That (@($r | Where-Object { -not $_.Ok }).Count -eq 0) "the example export is OK on every tab ($((@($r | ForEach-Object Tab)) -join ', '))"
    $lines = @(Format-BoardCheck $r)
    Assert-That ($lines.Count -eq @($r).Count + 1 -and $lines[-1] -eq "check-board: $(@($r).Count) tabs, 0 STALE" -and @($lines | Where-Object { $_ -match ' OK( |$)' }).Count -eq @($r).Count) 'one OK line per tab and a summary line'
    Assert-That (@($lines | Where-Object { $_ -match '^decisions\s+OK 1 open issues with needs-decision: 0 of active work, 1 of work with no running front' }).Count -eq 1) 'the decisions line carries the informational total'

    # ---- case 1: freshness
    $d = New-Export 'c1-assess' { param($x) Edit-Doc $x 'assess/quality.json' { param($doc) $doc.updatedUtc = '2026-01-09T09:00:00Z' } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'assess/quality' 'older than the session start') 'case 1: an assessment older than the session start is STALE'
    $d = New-Export 'c1-status' { param($x) Edit-Doc $x 'meta/board.json' { param($doc) $doc.updatedUtc = '2026-01-09T09:00:00Z' } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'status' 'older than the session start') 'case 1: a status line older than the session start is STALE'
    $d = New-Export 'c1-stats' { param($x) Edit-Doc $x 'stats/week.json' { param($doc) $doc.updatedUtc = '2026-01-09T09:00:00Z' } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'stats/week' 'older than the session start') 'case 1: a statistic older than the session start is STALE'
    $d = New-Export 'c1-prio' { param($x) Edit-Doc $x 'prio.json' { param($doc) $doc.updatedUtc = '2026-01-09T09:00:00Z' } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'prio' 'older than the session start') 'case 1: prio.json older than the session start is STALE'
    # Point 4: prio is a file, not a collection; a missing one is STALE (an empty prio/ folder used to print no line at all).
    $d = New-Export 'c1-prio-missing' { param($x) Remove-Item (Join-Path $x 'prio.json'); New-Item -ItemType Directory -Force -Path (Join-Path $x 'prio') | Out-Null }
    Assert-That (Test-StaleTab (Get-Stale $d) 'prio' 'prio.json not found') 'prio: a missing prio.json is STALE even with an empty prio folder'
    $r = Invoke-BoardCheck $d $start (Join-Path $d 'versions.json') $stub 'o/r' (Join-Path $good 'prio.json')
    Assert-That (@($r | Where-Object { -not $_.Ok }).Count -eq 0) 'prio: -PrioFile points at a prio.json outside the export'
    # Point 2 (checker side): a statistic without updatedUtc, as stats/github and stats/session-stats were published.
    $d = New-Export 'c1-stats-noupdated' { param($x) Save-Doc $x 'stats/github.json' @{ prs = @(); issuesOpened = @(); issuesClosed = @() } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'stats/github' 'no readable updatedUtc') 'stats: a statistic without updatedUtc is STALE'
    # Point 1: a dash snapshot has no updatedUtc and is weekly: only its runId against the published one counts.
    $d = New-Export 'c1-dash-old' { param($x) Save-Doc $x 'dash/loadtests.json' @{ asOf = '2020-01-01'; overall = @{}; runId = 77; sha = 'abc'; url = 'https://example.invalid' }; Edit-Doc $x 'published.json' { param($doc) $doc['dash/loadtests'] = 77 } }
    Assert-That ((Get-Stale $d).Count -eq 0) 'dash: an old snapshot with no updatedUtc is OK when its runId is the published one'
    $d = New-Export 'c1-dash-unpublished' { param($x) Edit-Doc $x 'published.json' { param($doc) $doc.Remove('dash/coverage') } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'dash/coverage' 'no published runId') 'dash: a snapshot with no published runId to compare with is STALE'
    $d = New-Export 'c1-gate' { param($x) Edit-Doc $x 'gates/g1.json' { param($doc) $doc.updatedUtc = '2026-01-09T09:00:00Z' } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'gates' 'gates/g1 updatedUtc') 'case 1: a gate list entry older than the session start is STALE and names the gate'
    $d = New-Export 'c1-run' { param($x) Edit-Doc $x 'published.json' { param($doc) $doc['dash/coverage'] = 5002 } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'dash/coverage' 'runId 5001 differs from the published runId 5002') 'case 1: a snapshot whose runId differs from the published one is STALE even when fresh'
    $d = New-Export 'c1-noassess' { param($x) Remove-Item -Recurse -Force (Join-Path $x 'assess') }
    Assert-That (Test-StaleTab (Get-Stale $d) 'assess/week' 'expected but missing') 'case 1: an export without assessments cannot attest anything'
    $d = New-Export 'c1-noassess-notabs' { param($x) Remove-Item -Recurse -Force (Join-Path $x 'assess'); Remove-Item (Join-Path $x 'tabs.json') }
    Assert-That (Test-StaleTab (Get-Stale $d) 'assess' 'no assessment') 'case 1: no assessment and no tabs.json: still STALE'
    # Expected tabs: a missing document is a STALE line, never a missing line.
    $d = New-Export 'x-missing-assess' { param($x) Remove-Item (Join-Path $x 'assess' 'quality.json') }
    Assert-That (Test-StaleTab (Get-Stale $d) 'assess/quality' 'expected but missing') 'expected tabs: one assessment of the expected list is absent: STALE'
    $d = New-Export 'x-empty-dash' { param($x) Remove-Item (Join-Path $x 'dash' 'coverage.json') }
    Assert-That (Test-StaleTab (Get-Stale $d) 'dash/coverage' 'expected but missing') 'expected tabs: an empty dash folder with the snapshot published is STALE'
    $d = New-Export 'x-published-key' { param($x) Edit-Doc $x 'published.json' { param($doc) $doc['dash/loadtests'] = 9 } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'dash/loadtests' 'expected but missing') 'expected tabs: a published.json dash key with no file is STALE'
    $d = New-Export 'x-missing-stats' { param($x) Remove-Item (Join-Path $x 'stats' 'week.json') }
    Assert-That (Test-StaleTab (Get-Stale $d) 'stats/week' 'expected but missing') 'expected tabs: a stats file of the expected list is absent: STALE'
    $d = New-Export 'x-no-tabs' { param($x) Remove-Item (Join-Path $x 'tabs.json') }
    Assert-That (Test-StaleTab (Get-Stale $d) 'export' 'tabs.json is missing') 'expected tabs: without tabs.json the expected tabs are unknown: STALE'
    $d = New-Export 'x-no-gates' { param($x) Remove-Item (Join-Path $x 'gates' 'g1.json'); Edit-Doc $x 'assess/week.json' { param($doc) $doc.actions[2] = @{ key = 'a3'; text = 'Done'; discarded = 'decided' } }; Edit-Doc $x 'issues.json' { param($doc) $doc['102'].labels = @() }; Save-Doc $x 'needs-decision.json' @() }
    $rNoGates = Invoke-BoardCheck $d $start (Join-Path $d 'versions.json') $stub 'o/r'
    Assert-That (@($rNoGates | Where-Object { $_.Tab -eq 'gates' -and $_.Ok }).Count -eq 1 -and @($rNoGates | Where-Object { -not $_.Ok }).Count -eq 0) 'expected tabs: with no open gates the gates line is still printed (OK)'
    $d = New-Export 'x-no-history' { param($x) Remove-Item -Recurse -Force (Join-Path $x 'assess-history') }
    Assert-That (Test-StaleTab (Get-Stale $d) 'export' 'assess-history') 'case 4: without assess-history/ the repetition check cannot run: STALE'
    # Timestamps: a date in the future, and one without an offset, are unusable.
    $d = New-Export 'x-future' { param($x) Edit-Doc $x 'assess/quality.json' { param($doc) $doc.updatedUtc = '2099-01-01T00:00:00Z' } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'assess/quality' 'is in the future') 'timestamps: a date in the future is STALE'
    $d = New-Export 'x-nooffset' { param($x) Edit-Doc $x 'assess/quality.json' { param($doc) $doc.updatedUtc = '2026-01-10T09:00:00' } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'assess/quality' 'no readable updatedUtc') 'timestamps: a time without an offset is not read as UTC: STALE'
    $d = New-Export 'x-prio-future' { param($x) Edit-Doc $x 'prio.json' { param($doc) $doc.updatedUtc = '2099-01-01T00:00:00Z' } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'prio' 'is in the future') 'timestamps: prio.json dated in the future is STALE'
    $d = New-Export 'x-offset' { param($x) Edit-Doc $x 'assess/quality.json' { param($doc) $doc.updatedUtc = '2026-01-10T10:00:00+01:00' } }
    Assert-That ((Get-Stale $d).Count -eq 0) 'timestamps: an explicit offset (+01:00) is read correctly'
    $d = New-Export 'x-empty-nd' { param($x) [IO.File]::WriteAllText((Join-Path $x 'needs-decision.json'), '', [Text.UTF8Encoding]::new($false)) }
    Assert-That (Test-StaleTab (Get-Stale $d) 'decisions' 'needs-decision.json is missing or unreadable') 'case 5: an empty (0-byte) needs-decision.json is unreadable, not an empty list'
    $d = New-Export 'x-tabs-empty' { param($x) [IO.File]::WriteAllText((Join-Path $x 'tabs.json'), '{}', [Text.UTF8Encoding]::new($false)) }
    Assert-That (Test-StaleTab (Get-Stale $d) 'export' 'exactly the keys assess, dash and stats') 'expected tabs: tabs.json as {} is STALE'
    $d = New-Export 'x-tabs-typo' { param($x) Save-Doc $x 'tabs.json' @{ assess = @('week', 'quality'); dahs = @('coverage'); stats = @('week') } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'export' 'exactly the keys assess, dash and stats') 'expected tabs: a misspelled key in tabs.json is STALE'
    $d = New-Export 'x-tabs-notlist' { param($x) Save-Doc $x 'tabs.json' @{ assess = 'week'; dash = @('coverage'); stats = @('week') } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'export' 'exactly the keys assess, dash and stats') 'expected tabs: a key that is not a list is STALE'
    # Privacy: a failed reconciler's output and an unknown card status are never printed.
    $failStub = Join-Path $work 'reconcile-fail-stub.ps1'
    [IO.File]::WriteAllText($failStub, "param([string]`$CurrentDir, [string]`$Versions, [string]`$Repo, [switch]`$DryRun)`n'PRIVATEFAIL value quoted by the reconciler'`nexit 1`n", [Text.UTF8Encoding]::new($false))
    $rFail = Invoke-BoardCheck $good $start (Join-Path $good 'versions.json') $failStub 'o/r'
    $failOut = (Format-BoardCheck $rFail) -join "`n"
    Assert-That ($failOut -match 'reconcile\s+STALE reconcile-board.ps1 -DryRun failed \(exit 1\)' -and $failOut -notmatch 'PRIVATE') 'privacy: a failed reconciler reports its exit code only, never its output'
    $d = New-Export 'x-status-marker' { param($x) Edit-Doc $x 'work/100.json' { param($doc) $doc.status = 'PRIVATESTATUS' } }
    $rSt = Invoke-BoardCheck $d $start (Join-Path $d 'versions.json') $stub 'o/r'
    $stOut = (Format-BoardCheck $rSt) -join "`n"
    Assert-That ($stOut -match "work 'unknown status'" -and $stOut -notmatch 'PRIVATE') 'privacy: a status that is not a known one is printed as "unknown status"'
    # Privacy: no value of an assessment (text, issue, front, gate) is ever printed.
    $d = New-Export 'x-private-values' {
        param($x)
        Save-Doc $x 'assess/quality.json' @{ updatedUtc = '2026-01-10T09:00:00Z'; actions = @(
                @{ key = 'p1'; text = 'PRIVATETEXT'; issue = 'PRIVATEISSUE'; wait = 'PRIVATEWAIT' },
                @{ key = 'p2'; text = 'PRIVATETEXT'; issue = 103; front = 'PRIVATEFRONT' },
                @{ key = 'p3'; text = 'PRIVATETEXT'; issue = 104; gate = 'PRIVATEGATE' },
                @{ key = 'p4'; text = 'PRIVATETEXT'; issue = 'PRIVATEISSUE'; discarded = 'PRIVATEREASON' },
                @{ key = 'p5'; text = 'PRIVATETEXT'; issue = 103; wait = 'PRIVATEWAIT' }) }
    }
    $rPriv2 = Invoke-BoardCheck $d $start (Join-Path $d 'versions.json') $stub 'o/r'
    $privOut = (Format-BoardCheck $rPriv2) -join "`n"
    Assert-That (@($rPriv2 | Where-Object { $_.Tab -eq 'assess/quality' -and -not $_.Ok }).Count -eq 1 -and $privOut -notmatch 'PRIVATE' -and $privOut -match 'action 1 \[p1\]' -and $privOut -match 'action 5 \[p5\]') 'privacy: the issue, front, gate, discard and wait values of an action never appear in the output'
    # Privacy: the text of an assessment is never printed.
    $d = New-Export 'x-private' { param($x) Edit-Doc $x 'assess/quality.json' { param($doc) $doc.actions[0].Remove('wait'); $doc.actions[0].text = 'PRIVATEMARKER text of the assessment' } }
    $rPriv = Invoke-BoardCheck $d $start (Join-Path $d 'versions.json') $stub 'o/r'
    Assert-That (@($rPriv | Where-Object { -not $_.Ok }).Count -eq 1 -and ((Format-BoardCheck $rPriv) -join "`n") -notmatch 'PRIVATEMARKER' -and ((Format-BoardCheck $rPriv) -join "`n") -match 'action 1 \[q1\]') 'privacy: a STALE action is named by position and key, its text is never printed'

    # ---- case 2: destinations
    $d = New-Export 'c2-none' { param($x) Edit-Doc $x 'assess/week.json' { param($doc) $doc.actions += @{ key = 'a9'; text = 'A recommendation with nowhere to go' } } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'assess/week' 'no destination at all') 'case 2: a recommendation without a destination is STALE'
    $d = New-Export 'c2-two' { param($x) Edit-Doc $x 'assess/week.json' { param($doc) $doc.actions[0].front = '100' } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'assess/week' 'several of front, wait') 'case 2: an issue with two of front, gate, wait is STALE'
    $d = New-Export 'c2-blank' { param($x) Edit-Doc $x 'assess/week.json' { param($doc) $doc.actions[3].discarded = '  ' } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'assess/week' 'no destination at all') 'case 2: a discarded recommendation without a reason is STALE'
    $d = New-Export 'c2-issue-alone' { param($x) Edit-Doc $x 'assess/quality.json' { param($doc) $doc.actions[0].Remove('wait') } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'assess/quality' 'an issue alone is not attended') 'case 2: an issue without a lane, gate or reason to wait is STALE'
    $d = New-Export 'c2-blank-wait' { param($x) Edit-Doc $x 'assess/quality.json' { param($doc) $doc.actions[0].wait = ' ' } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'assess/quality' 'an issue alone is not attended') 'case 2: a blank reason to wait does not count'
    $d = New-Export 'c2-no-issue' { param($x) Edit-Doc $x 'assess/quality.json' { param($doc) $doc.actions[0].Remove('issue') } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'assess/quality' 'has no issue \(wait\)') 'case 2: a reason to wait without an issue is STALE'
    $d = New-Export 'c2-discard-issue' { param($x) Edit-Doc $x 'assess/week.json' { param($doc) $doc.actions[3].issue = 101 } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'assess/week' 'discarded but also has issue') 'case 2: a discarded recommendation that also names an issue is STALE'
    $d = New-Export 'c2-ok-front' { param($x) Edit-Doc $x 'assess/quality.json' { param($doc) $doc.actions[0].Remove('wait'); $doc.actions[0].front = '200' } }
    Assert-That ((Get-Stale $d).Count -eq 0) 'case 2: an issue with a running front (a flow front here) is attended'
    $d = New-Export 'c2-front' { param($x) Edit-Doc $x 'work/100.json' { param($doc) $doc.status = 'merged' } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'assess/week' 'a front whose status is.*not a running lane') 'case 2: a front that is no longer running is STALE'
    $d = New-Export 'c2-blocked' { param($x) Edit-Doc $x 'work/100.json' { param($doc) $doc.status = 'blocked' } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'assess/week' 'a front whose status is.*not a running lane') 'case 2: a blocked card is not a running front (an allowlist of running statuses, not a denylist)'
    $d = New-Export 'c2-nostatus' { param($x) Edit-Doc $x 'work/100.json' { param($doc) $doc.Remove('status') } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'assess/week' 'a front whose status is.*not a running lane') 'case 2: a front with no status is STALE'
    $d = New-Export 'c2-same-id' { param($x) Edit-Doc $x 'work/100.json' { param($doc) $doc.status = 'merged' }; Save-Doc $x 'flow/100.json' @{ issue = 100; lane = 'urgent'; status = 'in-progress'; updatedUtc = '2026-01-10T09:00:00Z' } }
    Assert-That ((Get-Stale $d).Count -eq 0) 'case 2: a merged work card does not hide a running flow front with the same id'
    $d = New-Export 'c2-gate' { param($x) Edit-Doc $x 'gates/g1.json' { param($doc) $doc.status = 'decided' } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'assess/week' 'a gate that is not an open or paused decision') 'case 2: a gate that is neither open nor paused is STALE'
    $d = New-Export 'c2-paused' { param($x) Edit-Doc $x 'gates/g1.json' { param($doc) $doc.status = 'paused' } }
    Assert-That (@((Get-Stale $d) | Where-Object { $_.Tab -eq 'assess/week' }).Count -eq 0) 'case 2: a paused gate is a pending decision an action may point at'
    # Point 5: an owner is usually a lane, and two things may go without an issue: the front main-session and a gate.
    $d = New-Export 'c2-lane' { param($x) Edit-Doc $x 'assess/quality.json' { param($doc) $doc.actions[0].Remove('wait'); $doc.actions[0].front = 'pilot' } }
    Assert-That ((Get-Stale $d).Count -eq 0) 'case 2: an issue with a running lane as its front is attended'
    $d = New-Export 'c2-lane-unknown' { param($x) Edit-Doc $x 'assess/quality.json' { param($doc) $doc.actions[0].Remove('wait'); $doc.actions[0].front = 'nowhere' } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'assess/quality' 'a front that is no work card') 'case 2: a front that is no card, no lane and not main-session is STALE'
    $d = New-Export 'c2-main-session' { param($x) Edit-Doc $x 'assess/quality.json' { param($doc) $doc.actions[0].Remove('wait'); $doc.actions[0].Remove('issue'); $doc.actions[0].front = 'main-session' } }
    Assert-That ((Get-Stale $d).Count -eq 0) 'case 2: the front main-session needs no issue'
    $d = New-Export 'c2-gate-no-issue' { param($x) Edit-Doc $x 'assess/quality.json' { param($doc) $doc.actions[0].Remove('wait'); $doc.actions[0].Remove('issue'); $doc.actions[0].gate = 'g1' } }
    Assert-That ((Get-Stale $d).Count -eq 0) 'case 2: a gate needs no issue'
    $d = New-Export 'c2-lane-no-issue' { param($x) Edit-Doc $x 'assess/quality.json' { param($doc) $doc.actions[0].Remove('wait'); $doc.actions[0].Remove('issue'); $doc.actions[0].front = 'pilot' } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'assess/quality' 'only a gate or the front main-session may go without an issue') 'case 2: a lane without an issue is STALE'
    # The real shape of today's actions: only issue and text. Not attended.
    $d = New-Export 'c2-real-shape' { param($x) Save-Doc $x 'assess/quality.json' @{ updatedUtc = '2026-01-10T09:00:00Z'; generatedUtc = '2026-01-10T09:00:00Z'; paragraphs = @(); tone = 'ok'; verdict = 'ok'; actions = @(@{ issue = 104; text = 'Add the missing sample test' }) } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'assess/quality' 'an issue alone is not attended') 'case 2: an action with only issue and text (the real shape so far) is STALE'

    # ---- case 3: closed issue
    $d = New-Export 'c3' { param($x) Edit-Doc $x 'assess/quality.json' { param($doc) $doc.actions[0].issue = 103 } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'assess/quality' 'an issue that is closed') 'case 3: a recommendation whose issue is closed is STALE'

    # ---- case 4: repeated three times with no change in the issue
    $d = New-Export 'c4' { param($x) Save-Doc $x 'assess-history/week/h0.json' @{ updatedUtc = '2026-01-07T09:00:00Z'; actions = @(@{ key = 'a1'; text = 'Raise the threshold of the example gate'; issue = 101 }) } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'assess/week' 'in 3 assessments and its issue has not changed') 'case 4: a recommendation in three assessments with an unchanged issue is STALE'
    $d = New-Export 'c4-moved' {
        param($x)
        Save-Doc $x 'assess-history/week/h0.json' @{ updatedUtc = '2026-01-07T09:00:00Z'; actions = @(@{ key = 'a1'; text = 'Raise the threshold of the example gate'; issue = 101 }) }
        Edit-Doc $x 'issues.json' { param($doc) $doc['101'].updatedUtc = '2026-01-09T12:00:00Z' }
    }
    Assert-That ((Get-Stale $d).Count -eq 0) 'case 4: the same recommendation is fine when its issue changed since the oldest of the three'
    $d = New-Export 'c4-unreadable' { param($x) [IO.File]::WriteAllText((Join-Path $x 'assess-history' 'week' 'h0.json'), '{ not json', [Text.UTF8Encoding]::new($false)) }
    Assert-That (Test-StaleTab (Get-Stale $d) 'assess/week' 'assess-history/week/h0 is unreadable') 'case 4: an unreadable earlier assessment makes the tab STALE, it is not silently dropped'
    $d = New-Export 'c4-undated' { param($x) Save-Doc $x 'assess-history/week/h0.json' @{ actions = @() } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'assess/week' 'assess-history/week/h0 has no readable updatedUtc') 'case 4: an earlier assessment without a date makes the tab STALE'

    # ---- case 5: decisions and the label
    $d = New-Export 'c5-label' { param($x) Edit-Doc $x 'issues.json' { param($doc) $doc['102'].labels = @() } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'decisions' 'gate g1 is open but issue #102 lacks the label needs-decision') 'case 5: an open decision whose issue lacks needs-decision is STALE'
    # Point 3: only the decisions of ACTIVE work (a running card or front) are brought to the board.
    $d = New-Export 'c5-gate' { param($x) Edit-Doc $x 'gates/g1.json' { param($doc) $doc.status = 'decided' }; Save-Doc $x 'work/102.json' @{ issues = @(102); status = 'running'; lane = 'pilot' } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'decisions' 'issue #102 has the label needs-decision and a running front, but no open or paused gate') 'case 5: an issue with needs-decision, a running front and no open or paused gate is STALE'
    $d = New-Export 'c5-paused' { param($x) Edit-Doc $x 'gates/g1.json' { param($doc) $doc.status = 'paused' }; Save-Doc $x 'work/102.json' @{ issues = @(102); status = 'running'; lane = 'pilot' } }
    Assert-That (@((Get-Stale $d) | Where-Object { $_.Tab -eq 'decisions' }).Count -eq 0) 'case 5: a paused gate covers an active issue with needs-decision'
    $d = New-Export 'c5-inactive' { param($x) Edit-Doc $x 'gates/g1.json' { param($doc) $doc.status = 'decided' }; Save-Doc $x 'work/102.json' @{ issues = @(102); status = 'merged'; lane = 'pilot' } }
    Assert-That (@((Get-Stale $d) | Where-Object { $_.Tab -eq 'decisions' }).Count -eq 0) 'case 5: a needs-decision issue with no running front is not brought to the board'

    $d = New-Export 'c5-list' { param($x) Save-Doc $x 'needs-decision.json' @(102, 105); Save-Doc $x 'flow/105.json' @{ issue = 105; lane = 'urgent'; status = 'in-progress' } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'decisions' 'issue #105 has the label needs-decision and a running front') 'case 5: an active issue with needs-decision that the board does not name is found through needs-decision.json'
    $d = New-Export 'c5-gh-shape' { param($x) Save-Doc $x 'needs-decision.json' @(@{ number = 102 }, @{ number = 105 }); Save-Doc $x 'flow/105.json' @{ issue = 105; lane = 'urgent'; status = 'in-progress' } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'decisions' 'issue #105 has the label needs-decision and a running front') 'case 5: the shape gh --json number prints ([{"number":105}]) is read'
    $d = New-Export 'c5-bad-shape' { param($x) Save-Doc $x 'needs-decision.json' @(@{ foo = 1 }, 'text') }
    Assert-That (Test-StaleTab (Get-Stale $d) 'decisions' '2 entries of an unknown shape') 'case 5: an unknown shape in needs-decision.json is STALE, never silently passed'
    $d = New-Export 'c5-nolist' { param($x) Remove-Item (Join-Path $x 'needs-decision.json') }
    Assert-That (Test-StaleTab (Get-Stale $d) 'decisions' 'needs-decision.json is missing') 'case 5: without needs-decision.json the reverse check cannot run, so STALE'
    $d = New-Export 'c1-decided' { param($x) Edit-Doc $x 'gates/g1.json' { param($doc) $doc.status = 'decided'; $doc.updatedUtc = '2025-12-01T09:00:00Z' }; Edit-Doc $x 'assess/week.json' { param($doc) $doc.actions[2] = @{ key = 'a3'; text = 'Done'; discarded = 'decided' } }; Edit-Doc $x 'issues.json' { param($doc) $doc['102'].labels = @() }; Save-Doc $x 'needs-decision.json' @() }
    Assert-That ((Get-Stale $d).Count -eq 0) 'a decided gate that keeps its old date does not make the gates tab STALE'
    $d = New-Export 'c1-incomplete' { param($x) Remove-Item -Recurse -Force (Join-Path $x 'dash'), (Join-Path $x 'gates') }
    Assert-That (Test-StaleTab (Get-Stale $d) 'export' 'lacks the folder\(s\) dash, gates') 'an incomplete export is STALE, never OK'
    $d = New-Export 'odd-actions' { param($x) Edit-Doc $x 'assess/quality.json' { param($doc) $doc.actions = $null } }
    Assert-That ((Get-Stale $d).Count -eq 0) 'an assessment with no actions is a valid empty assessment'
    $d = New-Export 'odd-action' { param($x) Edit-Doc $x 'assess/quality.json' { param($doc) $doc.actions = @('just text') } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'assess/quality' 'not an object') 'an action that is not an object is STALE, not a crash'

    # ---- case 6: reconciler drift
    $d = New-Export 'c6' { param($x) [IO.File]::WriteAllText((Join-Path $x 'drift.txt'), "DRIFT work/100: status, endedUtc`n", [Text.UTF8Encoding]::new($false)) }
    Assert-That (Test-StaleTab (Get-Stale $d) 'reconcile' '1 document\(s\) drift: DRIFT work/100') 'case 6: drift reported by reconcile-board.ps1 -DryRun is STALE'
    $d6 = $d
    $d = New-Export 'c6-skipped' { param($x) [IO.File]::WriteAllText((Join-Path $x 'drift.txt'), "reconcile-board: skipped work/120: its pr field is text, not a PR number ('#1 (merged)').`n", [Text.UTF8Encoding]::new($false)) }
    Assert-That (Test-StaleTab (Get-Stale $d) 'reconcile' '1 document\(s\) skipped') 'case 6: a card the reconciler skipped is unverified, so STALE'
    $d = New-Export 'c6-skipped-audit' { param($x) [IO.File]::WriteAllText((Join-Path $x 'drift.txt'), "reconcile-board: skipped audits/audit-x: its id is not an issue number.`n", [Text.UTF8Encoding]::new($false)) }
    Assert-That (Test-StaleTab (Get-Stale $d) 'reconcile' '1 document\(s\) skipped.*audits/audit-x') 'case 6: an audit the reconciler skipped is unverified too'
    $d = New-Export 'c6-skipped-state' { param($x) [IO.File]::WriteAllText((Join-Path $x 'drift.txt'), "reconcile-board: skipped the open-audit state file C:\x\7.json (unreadable JSON or no positive issue number).`n", [Text.UTF8Encoding]::new($false)) }
    Assert-That (Test-StaleTab (Get-Stale $d) 'reconcile' '1 document\(s\) skipped.*open-audit state file') 'case 6: a skipped open-audit state file is unverified too'
    $d = $d6
    $r = Invoke-BoardCheck $good $start $null $stub 'o/r'
    Assert-That (Test-StaleTab @($r | Where-Object { -not $_.Ok }) 'reconcile' 'not run: -Versions') 'case 6: a reconcile that could not run is STALE, never OK'

    # ---- the script end to end: output lines and exit codes
    $script = Join-Path $PSScriptRoot 'check-board.ps1'
    $okOut = @(& pwsh -NoProfile -File $script -ExportDir $good -SessionStartUtc '2026-01-10T08:00:00Z' -ReconcileScript $stub)
    Assert-That ($LASTEXITCODE -eq 0 -and $okOut[-1] -match '0 STALE$') "end to end: a good export exits 0 ($($okOut[-1]))"
    $badOut = @(& pwsh -NoProfile -File $script -ExportDir $d -SessionStartUtc '2026-01-10T08:00:00Z' -ReconcileScript $stub)
    Assert-That ($LASTEXITCODE -eq 1 -and @($badOut | Where-Object { $_ -match '^reconcile\s+STALE ' }).Count -eq 1) 'end to end: a STALE tab exits 1 and prints its line'
    $null = & pwsh -NoProfile -File $script -ExportDir $good
    Assert-That ($LASTEXITCODE -eq 2) 'end to end: a missing -SessionStartUtc exits 2'
    $null = & pwsh -NoProfile -File $script -ExportDir (Join-Path $work 'nowhere') -SessionStartUtc '2026-01-10T08:00:00Z'
    Assert-That ($LASTEXITCODE -eq 2) 'end to end: a missing export folder exits 2'
    $broken = New-Export 'broken' { param($x) [IO.File]::WriteAllText((Join-Path $x 'assess' 'week.json'), '{ not json', [Text.UTF8Encoding]::new($false)) }
    Assert-That (Test-StaleTab (Get-Stale $broken) 'assess/week' 'unreadable JSON') 'an unreadable document is STALE, not a crash'
}
finally {
    Remove-Item -Recurse -Force $work -ErrorAction SilentlyContinue
}

"{0} checks, {1} failed" -f $script:total, $script:failed
exit ([int]($script:failed -gt 0))
