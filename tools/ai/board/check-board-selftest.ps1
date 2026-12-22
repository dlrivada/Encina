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
        'dash/coverage.json'             = @{ updatedUtc = $fresh; runId = 5001 }
        'stats/week.json'                = @{ updatedUtc = $fresh }
        'gates/g1.json'                  = @{ updatedUtc = $fresh; issue = 102; status = 'open'; title = 'Sample decision' }
        'prio/scores.json'               = @{ updatedUtc = $fresh }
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
    Assert-That ($lines.Count -eq @($r).Count + 1 -and $lines[-1] -eq "check-board: $(@($r).Count) tabs, 0 STALE" -and @($lines | Where-Object { $_ -match ' OK$' }).Count -eq @($r).Count) 'one OK line per tab and a summary line'

    # ---- case 1: freshness
    $d = New-Export 'c1-assess' { param($x) Edit-Doc $x 'assess/quality.json' { param($doc) $doc.updatedUtc = '2026-01-09T09:00:00Z' } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'assess/quality' 'older than the session start') 'case 1: an assessment older than the session start is STALE'
    $d = New-Export 'c1-status' { param($x) Edit-Doc $x 'meta/board.json' { param($doc) $doc.updatedUtc = '2026-01-09T09:00:00Z' } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'status' 'older than the session start') 'case 1: a status line older than the session start is STALE'
    $d = New-Export 'c1-stats' { param($x) Edit-Doc $x 'stats/week.json' { param($doc) $doc.updatedUtc = '2026-01-09T09:00:00Z' } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'stats/week' 'older than the session start') 'case 1: a statistic older than the session start is STALE'
    $d = New-Export 'c1-prio' { param($x) Edit-Doc $x 'prio/scores.json' { param($doc) $doc.updatedUtc = '2026-01-09T09:00:00Z' } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'prio/scores' 'older than the session start') 'case 1: a priority list older than the session start is STALE'
    $d = New-Export 'c1-gate' { param($x) Edit-Doc $x 'gates/g1.json' { param($doc) $doc.updatedUtc = '2026-01-09T09:00:00Z' } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'gates' 'gates/g1 updatedUtc') 'case 1: a gate list entry older than the session start is STALE and names the gate'
    $d = New-Export 'c1-run' { param($x) Edit-Doc $x 'published.json' { param($doc) $doc['dash/coverage'] = 5002 } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'dash/coverage' 'runId 5001 differs from the published runId 5002') 'case 1: a snapshot whose runId differs from the published one is STALE even when fresh'
    $d = New-Export 'c1-noassess' { param($x) Remove-Item -Recurse -Force (Join-Path $x 'assess') }
    Assert-That (Test-StaleTab (Get-Stale $d) 'assess' 'no assessment') 'case 1: an export without assessments cannot attest anything'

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
    Assert-That (Test-StaleTab (Get-Stale $d) 'assess/week' "front '100'.*not a running lane") 'case 2: a front that is no longer running is STALE'
    $d = New-Export 'c2-gate' { param($x) Edit-Doc $x 'gates/g1.json' { param($doc) $doc.status = 'decided' } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'assess/week' "gate 'g1'.*not an open decision") 'case 2: a gate that is not open is STALE'

    # ---- case 3: closed issue
    $d = New-Export 'c3' { param($x) Edit-Doc $x 'assess/quality.json' { param($doc) $doc.actions[0].issue = 103 } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'assess/quality' 'issue #103, which is closed') 'case 3: a recommendation whose issue is closed is STALE'

    # ---- case 4: repeated three times with no change in the issue
    $d = New-Export 'c4' { param($x) Save-Doc $x 'assess-history/week/h0.json' @{ updatedUtc = '2026-01-07T09:00:00Z'; actions = @(@{ key = 'a1'; text = 'Raise the threshold of the example gate'; issue = 101 }) } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'assess/week' 'in 3 assessments and issue #101 has not changed') 'case 4: a recommendation in three assessments with an unchanged issue is STALE'
    $d = New-Export 'c4-moved' {
        param($x)
        Save-Doc $x 'assess-history/week/h0.json' @{ updatedUtc = '2026-01-07T09:00:00Z'; actions = @(@{ key = 'a1'; text = 'Raise the threshold of the example gate'; issue = 101 }) }
        Edit-Doc $x 'issues.json' { param($doc) $doc['101'].updatedUtc = '2026-01-09T12:00:00Z' }
    }
    Assert-That ((Get-Stale $d).Count -eq 0) 'case 4: the same recommendation is fine when its issue changed since the oldest of the three'

    # ---- case 5: decisions and the label
    $d = New-Export 'c5-label' { param($x) Edit-Doc $x 'issues.json' { param($doc) $doc['102'].labels = @() } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'decisions' 'gate g1 is open but issue #102 lacks the label needs-decision') 'case 5: an open decision whose issue lacks needs-decision is STALE'
    $d = New-Export 'c5-gate' { param($x) Edit-Doc $x 'gates/g1.json' { param($doc) $doc.status = 'decided' } }
    Assert-That (Test-StaleTab (Get-Stale $d) 'decisions' 'issue #102 has the label needs-decision but no open gate') 'case 5: an open issue with needs-decision and no open decision is STALE'

    $d = New-Export 'c5-list' { param($x) Save-Doc $x 'needs-decision.json' @(102, 105) }
    Assert-That (Test-StaleTab (Get-Stale $d) 'decisions' 'issue #105 has the label needs-decision but no open gate') 'case 5: an issue with needs-decision that the board does not name is found through needs-decision.json'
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
    Assert-That (Test-StaleTab (Get-Stale $d) 'reconcile' '1 card\(s\) or front\(s\) skipped') 'case 6: a card the reconciler skipped is unverified, so STALE'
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
