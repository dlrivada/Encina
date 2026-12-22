# Control board check (#5477). Deterministic, no model, no network of its own: reads an EXPORT of the board (files, as
# the reconciler does) and prints one line per tab, OK or STALE with the reason. A session may say "the board is up to
# date" only when this exits 0, and then quotes the output.
#
# Exit code: 0 every tab OK; 1 at least one tab STALE; 2 the check could not run (bad arguments, missing export).
#
# The export (a folder; every file is one document's data, the file name without .json is its id):
#   meta/board.json                 { status, updatedUtc }                          the status line
#   assess/<tab>.json               { updatedUtc, actions: [ ... ] }                the current assessment of a tab
#   assess-history/<tab>/*.json     earlier assessments of that tab, same shape
#   dash/<name>.json                { updatedUtc, runId }                           a dashboard snapshot
#   stats/<name>.json               { updatedUtc, runId? }                          a statistic
#   gates/<id>.json                 { updatedUtc, issue, status }                   a decision; status "open" is pending
#   prio/<name>.json                { updatedUtc }                                  a priority list
#   work/*.json, flow/*.json, audits/*.json   what reconcile-board.ps1 reads; flow and work also answer "front"
#   published.json                  { "dash/<name>": <runId>, ... }                 the runId published today per snapshot
#   issues.json                     { "<n>": { state, labels, updatedUtc } }        the issue facts the caller read with gh
#   versions.json                   the reconciler's versions sidecar (-Versions)
# An action of an assessment: { key?, text, issue, front | gate | wait } (attended) or { key?, text, discarded } (a reason).
# "wait" is a stated reason to wait. An issue alone is not attended.
#
# The six cases that make a tab STALE (tools/ai/board/README.md):
#   1 updatedUtc before the session start, or a snapshot runId that differs from the published one;
#   2 an action that is not attended (no issue plus exactly one of front, gate or wait; or discarded with a reason, alone), or one that points at
#     nothing (a front or gate that does not exist or is not running/open);
#   3 an action whose issue is closed;
#   4 an action repeated in three assessments of a tab while its issue did not change since the oldest of the three;
#   5 an open gate whose issue lacks the label needs-decision, and an open issue with the label and no open gate;
#   6 any drift reported by reconcile-board.ps1 -DryRun.
# That an issue is "really about" the recommendation stays a judgement of the session; this script cannot read meaning.

param(
    [string]$ExportDir,
    [string]$SessionStartUtc,
    [string]$Versions,
    [string]$ReconcileScript,
    [string]$Repo = 'dlrivada/Encina',
    [switch]$SelfTest
)

#requires -Version 7.5
$ErrorActionPreference = 'Stop'
$PSDefaultParameterValues['ConvertFrom-Json:DateKind'] = 'String'

# ---------------------------------------------------------------- helpers

function ConvertTo-UtcOrNull($Value) {
    if ($null -eq $Value -or [string]::IsNullOrWhiteSpace([string]$Value)) { return $null }
    try { return [datetime]::Parse([string]$Value, [cultureinfo]::InvariantCulture, [Globalization.DateTimeStyles]::AdjustToUniversal -bor [Globalization.DateTimeStyles]::AssumeUniversal) }
    catch { return $null }
}

function Format-Utc([datetime]$When) { $When.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'") }

# Every document of a collection folder: id -> @{ Data; Error }. A file that cannot be parsed is kept with its Error.
function Read-Collection([string]$Dir, [string]$Collection) {
    $docs = [ordered]@{}
    $d = Join-Path $Dir $Collection
    if (-not (Test-Path -LiteralPath $d -PathType Container)) { return $docs }
    foreach ($f in Get-ChildItem -LiteralPath $d -Filter *.json -File | Sort-Object Name) {
        try { $docs[$f.BaseName] = @{ Data = (Get-Content -LiteralPath $f.FullName -Raw | ConvertFrom-Json -AsHashtable); Error = $null } }
        catch { $docs[$f.BaseName] = @{ Data = $null; Error = 'unreadable JSON' } }
    }
    return $docs
}

function Read-JsonFile([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path)) { return $null }
    try { return (Get-Content -LiteralPath $Path -Raw | ConvertFrom-Json -AsHashtable) } catch { return $null }
}

function Get-ActionKey($Action) {
    if ($Action.key) { return [string]$Action.key }
    return (([string]$Action.text).ToLowerInvariant() -replace '\s+', ' ').Trim()
}

# ---------------------------------------------------------------- the check

function Add-Reason([string]$Tab, [string]$Reason) {
    if (-not $script:Tabs.Contains($Tab)) { $script:Tabs[$Tab] = [System.Collections.Generic.List[string]]::new() }
    if ($Reason) { $script:Tabs[$Tab].Add($Reason) }
}

# Case 1 for one document: its updatedUtc against the session start.
function Test-Fresh([string]$Tab, $Doc, [datetime]$SessionStart) {
    Add-Reason $Tab ''
    if ($Doc.Error) { Add-Reason $Tab $Doc.Error; return }
    $at = ConvertTo-UtcOrNull $Doc.Data.updatedUtc
    if ($null -eq $at) { Add-Reason $Tab 'no readable updatedUtc'; return }
    if ($at -lt $SessionStart) { Add-Reason $Tab "updatedUtc $(Format-Utc $at) is older than the session start $(Format-Utc $SessionStart)" }
}

function Invoke-BoardCheck([string]$Dir, [datetime]$SessionStart, [string]$VersionsPath, [string]$ReconcileScript, [string]$Repo) {
    $script:Tabs = [ordered]@{}
    $meta = Read-Collection $Dir 'meta'
    $assess = Read-Collection $Dir 'assess'
    $dash = Read-Collection $Dir 'dash'
    $stats = Read-Collection $Dir 'stats'
    $gates = Read-Collection $Dir 'gates'
    $prio = Read-Collection $Dir 'prio'
    $work = Read-Collection $Dir 'work'
    $flow = Read-Collection $Dir 'flow'
    $published = Read-JsonFile (Join-Path $Dir 'published.json')
    $issuesFile = Read-JsonFile (Join-Path $Dir 'issues.json')
    $issues = if ($issuesFile) { $issuesFile } else { @{} }

    # ---- case 1: freshness of status line, assessments, snapshots, statistics and lists
    if ($meta.Contains('board')) { Test-Fresh 'status' $meta['board'] $SessionStart } else { Add-Reason 'status' 'meta/board.json is missing from the export' }
    if ($assess.Count -eq 0) { Add-Reason 'assess' 'no assessment in the export (assess/*.json)' }
    foreach ($id in $assess.Keys) { Test-Fresh "assess/$id" $assess[$id] $SessionStart }
    foreach ($id in $dash.Keys) {
        $tab = "dash/$id"
        Test-Fresh $tab $dash[$id] $SessionStart
        if ($dash[$id].Data) {
            $pub = if ($published) { $published[$tab] } else { $null }
            if ($null -eq $pub) { Add-Reason $tab 'no published runId in published.json to compare with' }
            elseif ([string]$pub -ne [string]$dash[$id].Data.runId) { Add-Reason $tab "snapshot runId $($dash[$id].Data.runId) differs from the published runId $pub" }
        }
    }
    foreach ($id in $stats.Keys) {
        $tab = "stats/$id"
        Test-Fresh $tab $stats[$id] $SessionStart
        $pub = if ($published) { $published[$tab] } else { $null }
        if ($stats[$id].Data -and $null -ne $pub -and [string]$pub -ne [string]$stats[$id].Data.runId) { Add-Reason $tab "statistic runId $($stats[$id].Data.runId) differs from the published runId $pub" }
    }
    foreach ($id in $prio.Keys) { Test-Fresh "prio/$id" $prio[$id] $SessionStart }
    # An incomplete export must never read as OK: every collection folder has to be there (it may be empty).
    $missing = @('meta', 'assess', 'dash', 'stats', 'gates', 'prio', 'work', 'flow', 'audits' | Where-Object { -not (Test-Path -LiteralPath (Join-Path $Dir $_) -PathType Container) })
    if ($missing.Count -gt 0) { Add-Reason 'export' "the export lacks the folder(s) $($missing -join ', '): list every collection before checking" } else { Add-Reason 'export' '' }
    foreach ($id in @($gates.Keys | Where-Object { $gates[$_].Error -or [string]$gates[$_].Data.status -eq 'open' })) {
        # Gates are one list: a stale open gate makes the list STALE, naming the gate (a decided gate may keep its date).
        $before = if ($script:Tabs.Contains('gates')) { $script:Tabs['gates'].Count } else { 0 }
        Test-Fresh 'gates' $gates[$id] $SessionStart
        $now = $script:Tabs['gates'].Count
        if ($now -gt $before) { $script:Tabs['gates'][$now - 1] = "gates/$id " + $script:Tabs['gates'][$now - 1] }
    }

    # ---- cases 2, 3, 4: every recommendation of every assessment
    $openGateIds = @($gates.Keys | Where-Object { $gates[$_].Data -and [string]$gates[$_].Data.status -eq 'open' })
    foreach ($id in $assess.Keys) {
        $tab = "assess/$id"
        if ($assess[$id].Error) { continue }
        $history = Read-Collection $Dir (Join-Path 'assess-history' $id)
        $seen = [System.Collections.Generic.List[object]]::new()
        $actionsOf = { param($doc) @(@($doc.actions) | Where-Object { $_ -is [System.Collections.IDictionary] }) }
        $seen.Add(@{ At = (ConvertTo-UtcOrNull $assess[$id].Data.updatedUtc); Keys = @(& $actionsOf $assess[$id].Data | ForEach-Object { Get-ActionKey $_ }) })
        foreach ($h in $history.Values) { if ($h.Data) { $seen.Add(@{ At = (ConvertTo-UtcOrNull $h.Data.updatedUtc); Keys = @(& $actionsOf $h.Data | ForEach-Object { Get-ActionKey $_ }) }) } }
        $n = 0
        $rawActions = @($assess[$id].Data.actions)
        if (@($rawActions | Where-Object { $_ -isnot [System.Collections.IDictionary] }).Count -gt 0 -and $rawActions.Count -gt 0 -and $null -ne $assess[$id].Data.actions) { Add-Reason $tab 'actions holds an entry that is not an object' }
        foreach ($a in (& $actionsOf $assess[$id].Data)) {
            $n++
            $label = if ($a.text) { "action $n ('$(([string]$a.text).Substring(0, [Math]::Min(40, ([string]$a.text).Length)))')" } else { "action $n" }
            # Attended means: discarded with a reason (alone), or an issue AND exactly one of front (a running lane), gate
            # (an open decision) or wait (a stated reason to wait). An issue alone is not attended.
            $present = @('issue', 'front', 'gate', 'wait', 'discarded' | Where-Object { $a.ContainsKey($_) -and -not [string]::IsNullOrWhiteSpace([string]$a[$_]) })
            $companions = @($present | Where-Object { $_ -in 'front', 'gate', 'wait' })
            if ($present -contains 'discarded') {
                if ($present.Count -ne 1) { Add-Reason $tab "$label is discarded but also has $(($present | Where-Object { $_ -ne 'discarded' }) -join ', '): a discarded recommendation carries only its reason"; continue }
                continue
            }
            if ($present -notcontains 'issue') {
                Add-Reason $tab "$label has no issue ($(if ($present) { $present -join ', ' } else { 'no destination at all' })); it needs an issue and a front, a gate or a reason to wait, or discarded with a reason"
                continue
            }
            if ($companions.Count -ne 1) {
                Add-Reason $tab "$label has an issue but $(if ($companions.Count -eq 0) { 'no front, gate or reason to wait' } else { "several of $($companions -join ', ')" }): an issue alone is not attended; it needs exactly one of front, gate, wait"
                continue
            }
            foreach ($kind in $present) {
              switch ($kind) {
                'issue' {
                    $num = [string]$a.issue -replace '^#', ''
                    $fact = $issues[$num]
                    if (-not $fact) { Add-Reason $tab "$label points at issue #$num, which is not in issues.json (unverified)"; break }
                    if ([string]$fact.state -ne 'open') { Add-Reason $tab "$label points at issue #$num, which is $($fact.state): done and off the board, or closed too early"; break }
                    # case 4
                    $key = Get-ActionKey $a
                    $times = @($seen | Where-Object { $_.At -and ($_.Keys -contains $key) } | Sort-Object { $_.At } -Descending)
                    if ($times.Count -ge 3) {
                        $oldest = $times[2].At
                        $changed = ConvertTo-UtcOrNull $fact.updatedUtc
                        if ($null -eq $changed -or $changed -le $oldest) {
                            Add-Reason $tab "$label is in $($times.Count) assessments and issue #$num has not changed since $(Format-Utc $oldest): raise it to the maintainer or change its priority"
                        }
                    }
                }
                'front' {
                    $f = [string]$a.front
                    $card = if ($work.Contains($f)) { $work[$f] } elseif ($flow.Contains($f)) { $flow[$f] } else { $null }
                    if (-not $card -or -not $card.Data) { Add-Reason $tab "$label points at front '$f', which is neither work/$f nor flow/$f" }
                    elseif ([string]$card.Data.status -in 'merged', 'done', 'closed', 'stopped') { Add-Reason $tab "$label points at front '$f', whose status is $($card.Data.status): not a running lane" }
                }
                'gate' {
                    $g = [string]$a.gate
                    if ($g -notin $openGateIds) { Add-Reason $tab "$label points at gate '$g', which is not an open decision" }
                }
              }
            }
        }
    }

    # ---- case 5: open decisions and the needs-decision label agree
    foreach ($g in $openGateIds) {
        $num = [string]$gates[$g].Data.issue -replace '^#', ''
        $fact = $issues[$num]
        if (-not $num -or -not $fact) { Add-Reason 'decisions' "gate $g has no issue in issues.json (unverified)"; continue }
        if ([string]$fact.state -ne 'open') { Add-Reason 'decisions' "gate $g is open but its issue #$num is $($fact.state)"; continue }
        if (@($fact.labels) -notcontains 'needs-decision') { Add-Reason 'decisions' "gate $g is open but issue #$num lacks the label needs-decision" }
    }
    # The reverse needs every open issue with the label, not only those the board names: needs-decision.json lists them
    # (the caller writes it from gh issue list --label needs-decision --state open).
    $gateIssues = @($openGateIds | ForEach-Object { [string]$gates[$_].Data.issue -replace '^#', '' })
    $labelled = $null
    $ndPath = Join-Path $Dir 'needs-decision.json'
    if (Test-Path -LiteralPath $ndPath) { try { $labelled = @(Get-Content -LiteralPath $ndPath -Raw | ConvertFrom-Json -AsHashtable) } catch { $labelled = $null } }
    if ($null -eq $labelled) { Add-Reason 'decisions' 'needs-decision.json is missing or unreadable: the open issues with the label are unknown' }
    else {
        $labelledNums = @(@($labelled) | ForEach-Object { [string]$_ -replace '^#', '' })
        foreach ($num in $issues.Keys) {
            if ([string]$issues[$num].state -eq 'open' -and @($issues[$num].labels) -contains 'needs-decision' -and $num -notin $labelledNums) { $labelledNums += $num }
        }
        foreach ($num in $labelledNums) {
            if ($num -notin $gateIssues) { Add-Reason 'decisions' "issue #$num has the label needs-decision but no open gate" }
        }
    }
    Add-Reason 'decisions' ''

    # ---- case 6: whatever the reconciler's dry run reports
    Add-Reason 'reconcile' ''
    if (-not $VersionsPath -or -not (Test-Path -LiteralPath $VersionsPath)) { Add-Reason 'reconcile' 'not run: -Versions (the versions sidecar) is missing' }
    elseif (-not (Test-Path -LiteralPath $ReconcileScript)) { Add-Reason 'reconcile' "not run: $ReconcileScript not found" }
    else {
        $out = & pwsh -NoProfile -File $ReconcileScript -CurrentDir $Dir -Versions $VersionsPath -DryRun -Repo $Repo 2>&1
        $code = $LASTEXITCODE
        $lines = @($out | ForEach-Object { "$_" })
        $summary = $lines | Where-Object { $_ -like 'DRY-RUN:*' } | Select-Object -First 1
        if ($code -ne 0 -or -not $summary) { Add-Reason 'reconcile' "reconcile-board.ps1 -DryRun failed (exit $code): $((@($lines | Select-Object -Last 1) -join ' ').Trim())" }
        else {
            $drift = @($lines | Where-Object { $_ -like 'DRIFT *' })
            # A card or front the reconciler skipped (text in its pr field) cannot be reconciled: unverified, not OK.
            $skipped = @($lines | Where-Object { $_ -match '^reconcile-board: skipped (work|flow)/' })
            if ($skipped.Count -gt 0) { Add-Reason 'reconcile' "$($skipped.Count) card(s) or front(s) skipped by the reconciler: $((@($skipped | Select-Object -First 2) -join ' | '))" }
            if ($drift.Count -gt 0) { Add-Reason 'reconcile' "$($drift.Count) document(s) drift: $((@($drift | Select-Object -First 3) -join ' | '))$(if ($drift.Count -gt 3) { ' | ...' })" }
        }
    }

    $result = foreach ($t in $script:Tabs.Keys) {
        [pscustomobject]@{ Tab = $t; Ok = ($script:Tabs[$t].Count -eq 0); Reasons = @($script:Tabs[$t]) }
    }
    return @($result)
}

function Format-BoardCheck($Results) {
    foreach ($r in $Results) {
        if ($r.Ok) { '{0,-26} OK' -f $r.Tab } else { '{0,-26} STALE {1}' -f $r.Tab, ($r.Reasons -join '; ') }
    }
    $stale = @($Results | Where-Object { -not $_.Ok }).Count
    "check-board: $(@($Results).Count) tabs, $stale STALE"
}

# ---------------------------------------------------------------- main

if ($MyInvocation.InvocationName -ne '.') {
    if ($SelfTest) {
        & (Join-Path $PSScriptRoot 'check-board-selftest.ps1')
        exit $LASTEXITCODE
    }
    foreach ($p in 'ExportDir', 'SessionStartUtc') {
        if (-not (Get-Variable $p -ValueOnly)) { Write-Host "check-board: -$p is required"; exit 2 }
    }
    if (-not (Test-Path -LiteralPath $ExportDir -PathType Container)) { Write-Host "check-board: export folder not found: $ExportDir"; exit 2 }
    $start = ConvertTo-UtcOrNull $SessionStartUtc
    if ($null -eq $start) { Write-Host "check-board: -SessionStartUtc is not a date: $SessionStartUtc"; exit 2 }
    if (-not $ReconcileScript) { $ReconcileScript = Join-Path $PSScriptRoot 'reconcile-board.ps1' }
    if (-not $Versions) { $candidate = Join-Path $ExportDir 'versions.json'; if (Test-Path -LiteralPath $candidate) { $Versions = $candidate } }
    $results = Invoke-BoardCheck $ExportDir $start $Versions $ReconcileScript $Repo
    Format-BoardCheck $results
    exit $(if (@($results | Where-Object { -not $_.Ok }).Count -gt 0) { 1 } else { 0 })
}
