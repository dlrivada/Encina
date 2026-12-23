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
#   dash/<name>.json                { asOf, runId, ... }                            a weekly dashboard snapshot: up to date when
#                                                                               its runId is the published one (no updatedUtc)
#   stats/<name>.json               { updatedUtc, runId? }                          a statistic
#   gates/<id>.json                 { updatedUtc, issue, status }                   a decision; status "open" is pending
#   prio.json (export root, or -PrioFile)  { updatedUtc | generatedUtc }           the priorities (not a collection)
#   lanes.json                      [ "<lane>", ... ]                               lanes a recommendation may name as its front
#   needs-decision.json             [ <n>, ... ]                                    open issues that carry needs-decision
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
    # The priorities file of the artifact (prio.json); default <ExportDir>/prio.json.
    [string]$PrioFile,
    [switch]$SelfTest
)

#requires -Version 7.5
$ErrorActionPreference = 'Stop'
$PSDefaultParameterValues['ConvertFrom-Json:DateKind'] = 'String'

# ---------------------------------------------------------------- helpers

# A timestamp needs an offset (Z or +hh:mm): one without it is unusable, never read as UTC by guess.
function ConvertTo-UtcOrNull($Value) {
    if ($null -eq $Value -or [string]::IsNullOrWhiteSpace([string]$Value)) { return $null }
    if ([string]$Value -notmatch '(?i)(Z|[+-]\d{2}:?\d{2})$') { return $null }
    try { return [datetime]::Parse([string]$Value, [cultureinfo]::InvariantCulture, [Globalization.DateTimeStyles]::AdjustToUniversal) }
    catch { return $null }
}

# The clock the check compares with: a date after it (beyond 10 minutes of skew) is in the future and cannot be trusted.
$script:NowUtc = $null
function Get-NowUtc { if ($script:NowUtc) { $script:NowUtc } else { [datetime]::UtcNow } }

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
    if ($null -eq $at) { Add-Reason $Tab 'no readable updatedUtc (a timestamp needs an offset such as Z)'; return }
    if ($at -gt (Get-NowUtc).AddMinutes(10)) { Add-Reason $Tab "updatedUtc $(Format-Utc $at) is in the future: the document or the clock is wrong"; return }
    if ($at -lt $SessionStart) { Add-Reason $Tab "updatedUtc $(Format-Utc $at) is older than the session start $(Format-Utc $SessionStart)" }
}

function Invoke-BoardCheck([string]$Dir, [datetime]$SessionStart, [string]$VersionsPath, [string]$ReconcileScript, [string]$Repo, [string]$PrioFile) {
    $script:Tabs = [ordered]@{}
    $script:Notes = @{}
    $meta = Read-Collection $Dir 'meta'
    $assess = Read-Collection $Dir 'assess'
    $dash = Read-Collection $Dir 'dash'
    $stats = Read-Collection $Dir 'stats'
    $gates = Read-Collection $Dir 'gates'
    $work = Read-Collection $Dir 'work'
    $flow = Read-Collection $Dir 'flow'
    $published = Read-JsonFile (Join-Path $Dir 'published.json')
    $issuesFile = Read-JsonFile (Join-Path $Dir 'issues.json')
    $issues = if ($issuesFile) { $issuesFile } else { @{} }

    # ---- case 1: freshness of status line, assessments, snapshots, statistics and lists
    if ($meta.Contains('board')) { Test-Fresh 'status' $meta['board'] $SessionStart } else { Add-Reason 'status' 'meta/board.json is missing from the export' }
    # The expected tabs: tabs.json (the orchestrator writes it: { assess: [...], dash: [...], stats: [...] }), plus every
    # document exported and every dash/stats key of published.json. An expected tab with no document is STALE, so a partial
    # export never reads as OK. The gates and prio tabs are always expected.
    $tabsDoc = Read-JsonFile (Join-Path $Dir 'tabs.json')
    $expect = @{ assess = [System.Collections.Generic.SortedSet[string]]::new(); dash = [System.Collections.Generic.SortedSet[string]]::new(); stats = [System.Collections.Generic.SortedSet[string]]::new() }
    $tabsShapeOk = $tabsDoc -is [System.Collections.IDictionary] -and $tabsDoc.Count -eq 3 -and @('assess', 'dash', 'stats' | Where-Object { $tabsDoc.Contains($_) -and $tabsDoc[$_] -is [System.Collections.IList] }).Count -eq 3
    if ($tabsDoc -isnot [System.Collections.IDictionary]) { Add-Reason 'export' 'tabs.json is missing or unreadable: the expected tabs are unknown (the orchestrator writes it: assess, dash, stats name lists)' }
    elseif (-not $tabsShapeOk) { Add-Reason 'export' 'tabs.json must have exactly the keys assess, dash and stats, each a list of names: the expected tabs are unknown' }
    else { foreach ($kind in $expect.Keys) { foreach ($n in @($tabsDoc[$kind])) { if ($n) { [void]$expect[$kind].Add([string]$n) } } } }
    foreach ($n in $assess.Keys) { [void]$expect['assess'].Add($n) }
    foreach ($n in $dash.Keys) { [void]$expect['dash'].Add($n) }
    foreach ($n in $stats.Keys) { [void]$expect['stats'].Add($n) }
    if ($published) { foreach ($k in @($published.Keys)) { if ($k -match '^(dash|stats)/(.+)$') { [void]$expect[$Matches[1]].Add($Matches[2]) } } }
    foreach ($n in $expect['assess']) { if (-not $assess.Contains($n)) { Add-Reason "assess/$n" 'expected but missing from the export' } }
    foreach ($n in $expect['dash']) { if (-not $dash.Contains($n)) { Add-Reason "dash/$n" 'expected but missing from the export' } }
    foreach ($n in $expect['stats']) { if (-not $stats.Contains($n)) { Add-Reason "stats/$n" 'expected but missing from the export' } }
    Add-Reason 'gates' ''
    if ($assess.Count -eq 0 -and $expect['assess'].Count -eq 0) { Add-Reason 'assess' 'no assessment in the export (assess/*.json)' }
    foreach ($id in $assess.Keys) { Test-Fresh "assess/$id" $assess[$id] $SessionStart }
    foreach ($id in $dash.Keys) {
        # A dash snapshot is a weekly document with no updatedUtc (asOf, runId, url, ...): it is up to date when its runId is
        # the published one, whatever its age.
        $tab = "dash/$id"
        Add-Reason $tab ''
        if ($dash[$id].Error) { Add-Reason $tab $dash[$id].Error; continue }
        $pub = if ($published) { $published[$tab] } else { $null }
        if ($null -eq $pub) { Add-Reason $tab 'no published runId in published.json to compare with' }
        elseif ([string]$pub -ne [string]$dash[$id].Data.runId) { Add-Reason $tab "snapshot runId $($dash[$id].Data.runId) differs from the published runId $pub" }
    }
    foreach ($id in $stats.Keys) {
        $tab = "stats/$id"
        Test-Fresh $tab $stats[$id] $SessionStart
        $pub = if ($published) { $published[$tab] } else { $null }
        if ($stats[$id].Data -and $null -ne $pub -and [string]$pub -ne [string]$stats[$id].Data.runId) { Add-Reason $tab "statistic runId $($stats[$id].Data.runId) differs from the published runId $pub" }
    }
    # The priorities are not a collection but the file prio.json of the artifact: read from -PrioFile, else from the export root.
    if (-not $PrioFile) { $PrioFile = Join-Path $Dir 'prio.json' }
    Add-Reason 'prio' ''
    if (-not (Test-Path -LiteralPath $PrioFile -PathType Leaf)) { Add-Reason 'prio' "prio.json not found ($PrioFile): the priorities cannot be attested" }
    else {
        $prioDoc = Read-JsonFile $PrioFile
        $prioAt = $null
        if ($prioDoc -is [System.Collections.IDictionary]) { foreach ($k in 'updatedUtc', 'generatedUtc', 'generatedAtUtc') { if (-not $prioAt) { $prioAt = ConvertTo-UtcOrNull $prioDoc[$k] } } }
        if ($null -eq $prioDoc) { Add-Reason 'prio' 'prio.json is unreadable' }
        elseif ($null -eq $prioAt) { Add-Reason 'prio' 'prio.json has no readable updatedUtc, generatedUtc or generatedAtUtc' }
        elseif ($prioAt -gt (Get-NowUtc).AddMinutes(10)) { Add-Reason 'prio' "updatedUtc $(Format-Utc $prioAt) is in the future: the file or the clock is wrong" }
        elseif ($prioAt -lt $SessionStart) { Add-Reason 'prio' "updatedUtc $(Format-Utc $prioAt) is older than the session start $(Format-Utc $SessionStart)" }
    }
    # An incomplete export must never read as OK: every collection folder has to be there (it may be empty).
    # assess-history/ is written by the orchestrator when it publishes each assessment (a copy of the assessment it replaces,
    # in assess-history/<tab>/<utc>.json); without it the three-assessment check (case 4) cannot run.
    $missing = @('meta', 'assess', 'assess-history', 'dash', 'stats', 'gates', 'work', 'flow', 'audits' | Where-Object { -not (Test-Path -LiteralPath (Join-Path $Dir $_) -PathType Container) })
    if ($missing.Count -gt 0) { Add-Reason 'export' "the export lacks the folder(s) $($missing -join ', '): list every collection before checking (assess-history is written by the orchestrator with each published assessment)" } else { Add-Reason 'export' '' }
    foreach ($id in @($gates.Keys | Where-Object { $gates[$_].Error -or [string]$gates[$_].Data.status -eq 'open' })) {
        # Gates are one list: a stale open gate makes the list STALE, naming the gate (a decided gate may keep its date).
        $before = if ($script:Tabs.Contains('gates')) { $script:Tabs['gates'].Count } else { 0 }
        Test-Fresh 'gates' $gates[$id] $SessionStart
        $now = $script:Tabs['gates'].Count
        if ($now -gt $before) { $script:Tabs['gates'][$now - 1] = "gates/$id " + $script:Tabs['gates'][$now - 1] }
    }

    # ---- cases 2, 3, 4: every recommendation of every assessment
    $openGateIds = @($gates.Keys | Where-Object { $gates[$_].Data -and [string]$gates[$_].Data.status -eq 'open' })
    # A gate an action may point at is a pending decision: open or paused.
    $liveGateIds = @($gates.Keys | Where-Object { $gates[$_].Data -and [string]$gates[$_].Data.status -in 'open', 'paused' })
    # A running card or front has one of these statuses (an allowlist: blocked, stopped, missing or unknown ones do not count).
    # Only these statuses are ever printed; any other value (it is board data) is shown as "unknown status".
    $knownStatuses = 'running', 'pr-open', 'queued', 'blocked', 'stopped', 'merged', 'done', 'closed', 'in-progress', 'ready', 'waiting'
    $runningStatus = @{ work =@('running', 'pr-open', 'queued'); flow = @('in-progress', 'ready', 'waiting') }
    $running = @(@(@($work.Values) | Where-Object { $_.Data -and [string]$_.Data.status -in $runningStatus['work'] }) + @(@($flow.Values) | Where-Object { $_.Data -and [string]$_.Data.status -in $runningStatus['flow'] }))
    # The lanes that can own a recommendation: lanes.json (an array of names) and the lane of every running card or front.
    $lanes = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $lanesFile = Join-Path $Dir 'lanes.json'
    if (Test-Path -LiteralPath $lanesFile) { try { foreach ($l in @(Get-Content -LiteralPath $lanesFile -Raw | ConvertFrom-Json -AsHashtable)) { [void]$lanes.Add([string]$l) } } catch { } }
    foreach ($r in $running) { if ($r.Data.lane) { [void]$lanes.Add([string]$r.Data.lane) } }
    foreach ($id in $assess.Keys) {
        $tab = "assess/$id"
        if ($assess[$id].Error) { continue }
        $history = Read-Collection $Dir (Join-Path 'assess-history' $id)
        $seen = [System.Collections.Generic.List[object]]::new()
        $actionsOf = { param($doc) @(@($doc.actions) | Where-Object { $_ -is [System.Collections.IDictionary] }) }
        $seen.Add(@{ At = (ConvertTo-UtcOrNull $assess[$id].Data.updatedUtc); Keys = @(& $actionsOf $assess[$id].Data | ForEach-Object { Get-ActionKey $_ }) })
        # An unreadable or undated earlier assessment would shrink the three-assessment check: it makes the tab STALE.
        foreach ($hid in $history.Keys) {
            $h = $history[$hid]
            $hAt = if ($h.Data) { ConvertTo-UtcOrNull $h.Data.updatedUtc } else { $null }
            if ($h.Error -or -not $h.Data) { Add-Reason $tab "assess-history/$id/$hid is unreadable: the repeated-recommendation check is incomplete"; continue }
            if ($null -eq $hAt) { Add-Reason $tab "assess-history/$id/$hid has no readable updatedUtc: the repeated-recommendation check is incomplete"; continue }
            $seen.Add(@{ At = $hAt; Keys = @(& $actionsOf $h.Data | ForEach-Object { Get-ActionKey $_ }) })
        }
        $n = 0
        $rawActions = @($assess[$id].Data.actions)
        if (@($rawActions | Where-Object { $_ -isnot [System.Collections.IDictionary] }).Count -gt 0 -and $rawActions.Count -gt 0 -and $null -ne $assess[$id].Data.actions) { Add-Reason $tab 'actions holds an entry that is not an object' }
        foreach ($a in (& $actionsOf $assess[$id].Data)) {
            $n++
            # The label is the position and the key only: the text of an assessment is private and never printed.
            $label = if ($a.key) { "action $n [$(([string]$a.key) -replace '[^\w.\-]', '?')]" } else { "action $n" }
            # Attended means: discarded with a reason (alone), or an issue AND exactly one of front (a running lane), gate
            # (an open decision) or wait (a stated reason to wait). An issue alone is not attended.
            $present = @('issue', 'front', 'gate', 'wait', 'discarded' | Where-Object { $a.ContainsKey($_) -and -not [string]::IsNullOrWhiteSpace([string]$a[$_]) })
            $companions = @($present | Where-Object { $_ -in 'front', 'gate', 'wait' })
            if ($present -contains 'discarded') {
                if ($present.Count -ne 1) { Add-Reason $tab "$label is discarded but also has $(($present | Where-Object { $_ -ne 'discarded' }) -join ', '): a discarded recommendation carries only its reason"; continue }
                continue
            }
            # Without an issue only two things are attended: a gate, and the front "main-session".
            $noIssueOk = $companions.Count -eq 1 -and ($present -contains 'gate' -or ($present -contains 'front' -and [string]$a.front -eq 'main-session'))
            if ($present -notcontains 'issue' -and -not $noIssueOk) {
                Add-Reason $tab "$label has no issue ($(if ($present) { $present -join ', ' } else { 'no destination at all' })); it needs an issue and a front, a gate or a reason to wait, or discarded with a reason (only a gate or the front main-session may go without an issue)"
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
                    # The values of an action (issue, front, gate) are never printed: the label (position and key) is enough.
                    if (-not $fact) { Add-Reason $tab "$label points at an issue that is not in issues.json (unverified)"; break }
                    if ([string]$fact.state -ne 'open') { Add-Reason $tab "$label points at an issue that is $($fact.state): done and off the board, or closed too early"; break }
                    # case 4
                    $key = Get-ActionKey $a
                    $times = @($seen | Where-Object { $_.At -and ($_.Keys -contains $key) } | Sort-Object { $_.At } -Descending)
                    if ($times.Count -ge 3) {
                        $oldest = $times[2].At
                        $changed = ConvertTo-UtcOrNull $fact.updatedUtc
                        if ($null -eq $changed -or $changed -le $oldest) {
                            Add-Reason $tab "$label is in $($times.Count) assessments and its issue has not changed since $(Format-Utc $oldest): raise it to the maintainer or change its priority"
                        }
                    }
                }
                'front' {
                    # A front names a card (work/<id>, flow/<id>), a running lane, or the main session.
                    $f = [string]$a.front
                    # Work cards and flow fronts can share an id: either one with a permitted running status is a valid front.
                    $cards = @(@(if ($work.Contains($f)) { @{ Coll = 'work'; Doc = $work[$f] } }) + @(if ($flow.Contains($f)) { @{ Coll = 'flow'; Doc = $flow[$f] } }) | Where-Object { $_.Doc.Data })
                    if ($f -eq 'main-session' -or ($cards.Count -eq 0 -and $lanes.Contains($f))) { break }
                    if ($cards.Count -eq 0) { Add-Reason $tab "$label points at a front that is no work card, no flow front, no running lane and not main-session" }
                    elseif (@($cards | Where-Object { [string]$_.Doc.Data.status -in $runningStatus[$_.Coll] }).Count -eq 0) {
                        Add-Reason $tab "$label points at a front whose status is $(($cards | ForEach-Object { $st = [string]$_.Doc.Data.status; "$($_.Coll) '$(if ($st -in $knownStatuses) { $st } else { 'unknown status' })'" }) -join ', '): not a running lane (permitted: work $($runningStatus['work'] -join '/'), flow $($runningStatus['flow'] -join '/'))"
                    }
                }
                'gate' {
                    $g = [string]$a.gate
                    if ($g -notin $liveGateIds) { Add-Reason $tab "$label points at a gate that is not an open or paused decision" }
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
    # An empty file is unreadable, not an empty list: [] is how "no issue carries the label" is written.
    if (Test-Path -LiteralPath $ndPath) {
        $ndText = Get-Content -LiteralPath $ndPath -Raw
        if (-not [string]::IsNullOrWhiteSpace($ndText)) { try { $labelled = @($ndText | ConvertFrom-Json -AsHashtable) } catch { $labelled = $null } }
    }
    if ($null -eq $labelled) { Add-Reason 'decisions' 'needs-decision.json is missing or unreadable: the open issues with the label are unknown' }
    else {
        # An entry is a number, "#n", or an object with a number member (what gh --json number prints); any other shape
        # is unknown and makes the list unusable: STALE, never silently ignored.
        $labelledNums = @()
        $badEntries = 0
        foreach ($entry in @($labelled)) {
            $text = if ($entry -is [System.Collections.IDictionary] -and $entry.ContainsKey('number')) { [string]$entry['number'] } else { [string]$entry }
            if ($entry -isnot [System.Collections.IDictionary] -or $entry.ContainsKey('number')) { if ($text -match '^#?(\d+)$') { $labelledNums += $Matches[1]; continue } }
            $badEntries++
        }
        if ($badEntries -gt 0) { Add-Reason 'decisions' "needs-decision.json has $badEntries entries of an unknown shape (expected numbers, `"#n`" or objects with a number member): the reverse check cannot be trusted" }
        foreach ($num in $issues.Keys) {
            if ([string]$issues[$num].state -eq 'open' -and @($issues[$num].labels) -contains 'needs-decision' -and $num -notin $labelledNums) { $labelledNums += $num }
        }
        # Only the decisions of ACTIVE work reach the board: an issue with the label is a violation only when it has a running
        # card or front and no gate that is open or paused. Everything else is one informational line with the total.
        $activeIssues = [System.Collections.Generic.HashSet[string]]::new()
        foreach ($r in $running) { foreach ($i in @($r.Data.issues) + @($r.Data.issue)) { if ($null -ne $i -and "$i") { [void]$activeIssues.Add(([string]$i -replace '^#', '')) } } }
        $gatedIssues = @($liveGateIds | ForEach-Object { [string]$gates[$_].Data.issue -replace '^#', '' })
        $labelledNums = @($labelledNums | Select-Object -Unique)
        $active = @($labelledNums | Where-Object { $activeIssues.Contains($_) })
        foreach ($num in $active) {
            if ($num -notin $gatedIssues) { Add-Reason 'decisions' "issue #$num has the label needs-decision and a running front, but no open or paused gate" }
        }
        $script:Notes['decisions'] = "$($labelledNums.Count) open issues with needs-decision: $($active.Count) of active work, $($labelledNums.Count - $active.Count) of work with no running front (informational, not brought to the board); $(@($liveGateIds).Count) gates open or paused"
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
        if ($code -ne 0 -or -not $summary) { Add-Reason 'reconcile' "reconcile-board.ps1 -DryRun failed (exit $code); its output is not printed because it can quote board data" }
        else {
            $drift = @($lines | Where-Object { $_ -like 'DRIFT *' })
            # A card or front the reconciler skipped (text in its pr field) cannot be reconciled: unverified, not OK.
            $skipped = @($lines | Where-Object { $_ -match '^reconcile-board: skipped (the open-audit state file|(work|flow|audits)/)' })
            if ($skipped.Count -gt 0) { Add-Reason 'reconcile' "$($skipped.Count) document(s) skipped by the reconciler: $((@($skipped | Select-Object -First 2) -join ' | '))" }
            if ($drift.Count -gt 0) { Add-Reason 'reconcile' "$($drift.Count) document(s) drift: $((@($drift | Select-Object -First 3) -join ' | '))$(if ($drift.Count -gt 3) { ' | ...' })" }
        }
    }

    $result = foreach ($t in $script:Tabs.Keys) {
        [pscustomobject]@{ Tab = $t; Ok = ($script:Tabs[$t].Count -eq 0); Reasons = @($script:Tabs[$t]); Note = [string]$script:Notes[$t] }
    }
    return @($result)
}

function Format-BoardCheck($Results) {
    foreach ($r in $Results) {
        if ($r.Ok) { ('{0,-26} OK {1}' -f $r.Tab, $r.Note).TrimEnd() } else { '{0,-26} STALE {1}' -f $r.Tab, ($r.Reasons -join '; ') }
        if (-not $r.Ok -and $r.Note) { '{0,-26} note {1}' -f '', $r.Note }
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
    $results = Invoke-BoardCheck $ExportDir $start $Versions $ReconcileScript $Repo $PrioFile
    Format-BoardCheck $results
    exit $(if (@($results | Where-Object { -not $_.Ok }).Count -gt 0) { 1 } else { 0 })
}
