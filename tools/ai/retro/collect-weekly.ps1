# tools/ai/retro/collect-weekly.ps1 -Week <yyyy>-W<ww> [-OutDir <dir>] (#5171)
#
# Read-only collector for the weekly retrospective (.claude/skills/weekly-retro). It counts the repeated problems of ONE
# closed ISO week and lists every pattern seen at least twice with `outcome: pending`; the skill then forces exactly one
# outcome per pattern (automate, rule or discard with a reason).
#
# Design choices (Trivial, this tooling's own; not a cited repository rule):
#   - Closed ISO weeks only: a week that has not ended (relative to -Now) is refused with exit 2.
#   - Read-only: only GET requests through `gh api`, no repository file is changed; the only output is
#     <OutDir>/<week>.json (default <RepoRoot>/artifacts/reports/retro, git-ignored) and a table on the console.
#
# Sources and their limits (the output repeats the limits in its "notes" member):
#   - Hook denials: no hook logs a denial, so they are read from the Claude Code transcripts (TranscriptRoot). Only the hook
#     name and its own denial message (digits and quoted fragments normalised, cut at 140 characters) are kept; no other
#     transcript text is copied. A tool result that mentions "hook error:" but is not a "Blocked:" denial is counted as unparsed.
#   - Review findings: artifacts/pr-review/*.md written in the week (finding lines "N. **severity** - text"); the topic buckets
#     are keyword heuristics.
#   - Multi-row ids: the agent-usage ledger has no id column; ids are parsed from the notes ("hook-recorded agent-<id>"), so a
#     multi-row id is an id with two or more ledger rows in the week (a resumed or respawned agent), not proof of a respawn.
#   - Fix chains: three or more `fix(` commits of the ref in the week that name the same issue (Fixes/Closes/Resolves #n in the
#     body, else the first #n of the subject: a squash subject "fix(x): text (#issue) (#pr)" names the issue first). A second
#     view, fixSameFile, lists files touched by two or more fix commits of the week whatever issue they name.
#   - Red main: failed runs of the default branch, per workflow, until the next successful run of the same workflow.
#   - Flaky: job granularity only (runs/{id}/attempts/{n}/jobs): a job that failed in one attempt and succeeded in a later
#     attempt of the same run. Per-test flakiness is out of scope: it needs downloaded logs.
#
# Exit codes: 0 done; 2 bad week, running week or a source that could not be read (nothing written).

param(
    [Parameter(Mandatory)][string]$Week,
    [string]$RepoRoot,
    [string]$DataRoot,
    [string]$TranscriptRoot,
    [string]$OutDir,
    [string]$Ref = 'origin/main',
    [string]$Repo = 'dlrivada/Encina',
    [string]$Branch = 'main',
    [string]$GhFixtureDir,
    [datetime]$Now = [datetime]::UtcNow
)

$ErrorActionPreference = 'Stop'
$inv = [cultureinfo]::InvariantCulture

if (-not $RepoRoot) { $RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path }
if (-not $DataRoot) {
    # Ledgers and review files live in the main checkout's artifacts/, shared by every worktree.
    $common = & git -C $RepoRoot rev-parse --path-format=absolute --git-common-dir 2>$null
    $DataRoot = if ($LASTEXITCODE -eq 0 -and $common) { Split-Path -Parent ("$common".Trim()) } else { $RepoRoot }
}
if (-not $TranscriptRoot) {
    $mangled = ($DataRoot -replace '[:\\/]', '-')
    $TranscriptRoot = Join-Path (Join-Path $HOME '.claude/projects') $mangled
}
if (-not $OutDir) { $OutDir = Join-Path $RepoRoot 'artifacts/reports/retro' }

function ConvertTo-Utc($v) {
    if ($v -is [datetime]) {
        if ($v.Kind -eq [System.DateTimeKind]::Unspecified) { return [datetime]::SpecifyKind($v, [System.DateTimeKind]::Utc) }
        return $v.ToUniversalTime()
    }
    return [datetimeoffset]::Parse("$v", $inv, [System.Globalization.DateTimeStyles]::AssumeUniversal).UtcDateTime
}

# --- the week -------------------------------------------------------------------------------------------------------
function Stop-Retro([string]$Message) { [Console]::Error.WriteLine("collect-weekly: $Message"); exit 2 }
if ($Week -notmatch '^(\d{4})-W(\d{2})$') { Stop-Retro '-Week must look like 2026-W50' }
$year = [int]$Matches[1]; $wk = [int]$Matches[2]
if ($wk -lt 1 -or $wk -gt [System.Globalization.ISOWeek]::GetWeeksInYear($year)) { Stop-Retro "$Week is not an ISO week" }
$from = [datetime]::SpecifyKind([System.Globalization.ISOWeek]::ToDateTime($year, $wk, [DayOfWeek]::Monday), [System.DateTimeKind]::Utc)
$to = $from.AddDays(7)   # exclusive
$nowUtc = ConvertTo-Utc $Now
if ($nowUtc -lt $to) { Stop-Retro "$Week ends $($to.ToString('u')); only closed ISO weeks are collected (now $($nowUtc.ToString('u')))" }
function Test-InWeek($t) { $u = ConvertTo-Utc $t; return ($u -ge $from -and $u -lt $to) }

# --- GitHub (GET only; fixtures for the self-test) ---------------------------------------------------------------------
# GET with up to 3 tries: the Actions API answers an occasional 502 on a long listing.
function Invoke-GhGet([string]$Path) {
    for ($try = 1; $try -le 3; $try++) {
        $out = & gh api $Path --paginate --slurp 2>$null
        if ($LASTEXITCODE -eq 0) { return $out }
        Start-Sleep -Seconds (2 * $try)
    }
    throw "gh api $Path failed after 3 tries (exit $LASTEXITCODE)"
}
# The runs endpoint returns at most 1000 results per query, so a range whose total_count is above 1000 is split in halves
# until every part fits; the fetched count is compared with total_count and a shortfall stops the run (exit 2).
$script:runsFetched = 0
$script:runsTotal = 0
function Get-GhRunsRange([datetime]$A, [datetime]$B) {
    $range = "$($A.ToString('yyyy-MM-ddTHH:mm:ssZ'))..$($B.AddSeconds(-1).ToString('yyyy-MM-ddTHH:mm:ssZ'))"
    $pages = @(("$((Invoke-GhGet "repos/$Repo/actions/runs?branch=$Branch&created=$range&per_page=100") -join "`n")" | ConvertFrom-Json))
    $total = [int]$pages[0].total_count
    if ($total -gt 1000 -and ($B - $A).TotalMinutes -gt 2) {
        $mid = $A.AddSeconds([math]::Floor(($B - $A).TotalSeconds / 2))
        return @(Get-GhRunsRange $A $mid) + @(Get-GhRunsRange $mid $B)
    }
    $script:runsTotal += $total
    $got = @($pages | ForEach-Object { $_.workflow_runs } | ForEach-Object { $_ })
    if ($got.Count -lt $total) { throw "read $($got.Count) of $total runs for $range; the Actions API cannot return more" }
    return $got
}
function Get-GhRuns {
    if ($GhFixtureDir) {
        $fixture = @(Get-Content -LiteralPath (Join-Path $GhFixtureDir 'runs.json') -Raw | ConvertFrom-Json)
        $totalFile = Join-Path $GhFixtureDir 'runs-total.txt'
        $script:runsTotal = if (Test-Path -LiteralPath $totalFile) { [int](Get-Content -LiteralPath $totalFile -Raw) } else { $fixture.Count }
        $script:runsFetched = $fixture.Count
        if ($script:runsFetched -lt $script:runsTotal) { throw "read $($script:runsFetched) of $($script:runsTotal) runs" }
        return $fixture
    }
    $all = @(Get-GhRunsRange $from $to | Sort-Object { [long]$_.id } -Unique)
    $script:runsFetched = $all.Count
    return $all
}
function Get-GhJobs([long]$RunId, [int]$Attempt) {
    if ($GhFixtureDir) {
        $f = Join-Path $GhFixtureDir "jobs-$RunId-$Attempt.json"
        if (-not (Test-Path -LiteralPath $f)) { return @() }
        return @((Get-Content -LiteralPath $f -Raw | ConvertFrom-Json).jobs)
    }
    $out = Invoke-GhGet "repos/$Repo/actions/runs/$RunId/attempts/$Attempt/jobs?per_page=100"
    return @(("$($out -join "`n")" | ConvertFrom-Json) | ForEach-Object { $_.jobs } | ForEach-Object { $_ })
}

function Group-Count($items, [string]$prop) {
    @($items | Group-Object $prop | Sort-Object @{ Expression = 'Count'; Descending = $true }, Name |
            ForEach-Object { [pscustomobject]@{ key = $_.Name; count = $_.Count } })
}

try {
    # --- 1. hook denials from transcripts ---------------------------------------------------------------------------------
    $denials = [System.Collections.Generic.Dictionary[string, object]]::new()
    $unparsed = 0
    $transcriptFiles = 0
    $transcriptLinesUnparsed = 0
    # A missing source is never read as zero: the run stops (exit 2) so the week is not reported as clean by accident.
    if (-not (Test-Path -LiteralPath $TranscriptRoot)) { Stop-Retro "the transcript folder was not found ($TranscriptRoot); pass -TranscriptRoot" }
    if (-not (Test-Path -LiteralPath (Join-Path $DataRoot 'artifacts/agent-usage/ledger.csv'))) { Stop-Retro 'the agent-usage ledger was not found under -DataRoot' }
    if (-not (Test-Path -LiteralPath (Join-Path $DataRoot 'artifacts/pr-review'))) { Stop-Retro 'the artifacts/pr-review folder was not found under -DataRoot' }
    $refSha = (& git -C $RepoRoot rev-parse --verify "$Ref^{commit}" 2>$null)
    if ($LASTEXITCODE -ne 0 -or -not $refSha) { Stop-Retro "-Ref $Ref does not resolve; run 'git fetch origin' first" }
    $refSha = "$refSha".Trim()
    $refDate = (ConvertTo-Utc ((& git -C $RepoRoot log -1 --format=%cI $refSha) | Select-Object -First 1)).ToString('u')
    if ($true) {
        foreach ($file in Get-ChildItem -LiteralPath $TranscriptRoot -Recurse -Filter *.jsonl -File | Where-Object { $_.LastWriteTimeUtc -ge $from }) {
            $transcriptFiles++
            foreach ($hit in Select-String -LiteralPath $file.FullName -Pattern 'hook error:' -SimpleMatch) {
                try { $line = $hit.Line | ConvertFrom-Json -ErrorAction Stop } catch { $transcriptLinesUnparsed++; continue }
                if ($line.type -ne 'user' -or -not $line.timestamp -or -not (Test-InWeek $line.timestamp)) { continue }
                foreach ($item in @($line.message.content)) {
                    if ($item.type -ne 'tool_result' -or $item.is_error -ne $true) { continue }
                    $text = if ($item.content -is [string]) { $item.content } else { (@($item.content) | ForEach-Object { $_.text }) -join "`n" }
                    if ($text -notmatch 'hook error:') { continue }
                    $id = if ($item.tool_use_id) { "$($item.tool_use_id)" } else { [guid]::NewGuid().ToString() }
                    if ($denials.ContainsKey($id) -or $denials.ContainsKey("u-$id")) { continue }
                    if ($text -match '(?s)^\w+:\S+ hook error: \[(?<cmd>.*?)\]: Blocked: (?<msg>.*)$') {
                        $hookNames = [regex]::Matches($Matches['cmd'], '([\w\-\.]+)\.ps1')
                        $hook = if ($hookNames.Count -gt 0) { $hookNames[$hookNames.Count - 1].Groups[1].Value } else { 'unknown' }
                        # Local absolute paths (drive, UNC, home, a $variable\path) never reach the output.
                        $m = $Matches['msg'] -replace '[A-Za-z]:[\\/][^\s''")]*', '<path>' -replace '\\\\[^\s''")]+', '<path>' -replace '\$\w+[\\/][^\s''")]*', '<path>' -replace '(?<![\w.])~/[^\s''")]*', '<path>' -replace '(?<=^|[\s''"(])/(?:home|Users|mnt|tmp|var|c|d)/[^\s''")]*', '<path>'
                        $m = $m -replace "'[^']*'", "'<x>'" -replace '"[^"]*"', '"<x>"' -replace '\d+', 'N' -replace '\s+', ' '
                        $m = $m.Trim()
                        if ($m.Length -gt 140) { $m = $m.Substring(0, 140) }
                        $denials[$id] = [pscustomobject]@{ hook = $hook; message = $m }
                    }
                    else { $denials["u-$id"] = $null; $unparsed++ }
                }
            }
        }
    }
    $denialList = @($denials.Values | Where-Object { $_ })
    $hookDenials = [ordered]@{
        total     = $denialList.Count
        unparsed  = $unparsed
        byHook    = @(Group-Count $denialList 'hook')
        byMessage = @($denialList | Group-Object hook, message | Sort-Object @{ Expression = 'Count'; Descending = $true }, Name |
                ForEach-Object { [pscustomobject]@{ hook = $_.Group[0].hook; message = $_.Group[0].message; count = $_.Count } })
    }

    # --- 2. review findings -----------------------------------------------------------------------------------------------
    $topics = [ordered]@{
        'coverage-and-guard-targets' = 'guard|coverage|target|CRAP'
        'registration-and-di'        = 'regist|ServiceCollection|TryAdd|ValidateOnBuild|resolv'
        'size-and-scope-limits'      = '15 files|1500|size limit|over the limit|scope'
        'logging-and-eventids'       = 'EventId|logg'
        'errors-and-rop'             = 'swallow|Either|\bLeft\b|error'
        'security-and-tenancy'       = 'secur|tenan|personal|secret|password|privacy'
        'tests'                      = 'test'
        'docs-and-format'            = 'link|header|template|heading|\bdoc|table|wording'
    }
    $findings = [System.Collections.Generic.List[object]]::new()
    $reviewDir = Join-Path $DataRoot 'artifacts/pr-review'
    $reviewFiles = 0
    if (Test-Path -LiteralPath $reviewDir) {
        foreach ($f in Get-ChildItem -LiteralPath $reviewDir -Filter *.md -File | Where-Object { Test-InWeek $_.LastWriteTimeUtc }) {
            $reviewFiles++
            foreach ($l in Get-Content -LiteralPath $f.FullName) {
                if ($l -match '^\s*\d+\.\s+\*\*(blocker|major|minor|nit)\*\*\s*[-–—]\s*(.*)$') {
                    $topic = 'other'
                    foreach ($k in $topics.Keys) { if ($Matches[2] -match $topics[$k]) { $topic = $k; break } }
                    $findings.Add([pscustomobject]@{ severity = $Matches[1]; topic = $topic })
                }
            }
        }
    }
    $reviewFindings = [ordered]@{
        files      = $reviewFiles
        total      = $findings.Count
        bySeverity = @(Group-Count $findings 'severity')
        byTopic    = @(Group-Count $findings 'topic')
    }

    # --- 3. multi-row ids and respawned task/agent pairs -----------------------------------------------------------------
    $ledgerPath = Join-Path $DataRoot 'artifacts/agent-usage/ledger.csv'
    $rows = @()
    $ledgerRowsTotal = 0
    $ledgerBadTimestamps = 0
    if (Test-Path -LiteralPath $ledgerPath) {
        $rows = @(Import-Csv -LiteralPath $ledgerPath | Where-Object {
                    $ledgerRowsTotal++
                    try { $_.timestampUtc -and (Test-InWeek $_.timestampUtc) } catch { $ledgerBadTimestamps++; $false }
                } |
                ForEach-Object {
                    $idMatch = [regex]::Match("$($_.notes)", 'agent-([0-9a-f]{6,})')
                    [pscustomobject]@{ agent = $_.agent; task = $_.task; id = if ($idMatch.Success) { $idMatch.Groups[1].Value } else { $null } }
                })
    }
    $withId = @($rows | Where-Object { $_.id })
    $multi = @($withId | Group-Object id | Where-Object { $_.Count -gt 1 } |
            ForEach-Object { [pscustomobject]@{ id = $_.Name; agent = $_.Group[0].agent; rows = $_.Count } })
    $respawn = @($withId | Group-Object { "$($_.agent)|$($_.task)" } |
            Where-Object { @($_.Group | Select-Object -ExpandProperty id -Unique).Count -gt 1 } |
            ForEach-Object { [pscustomobject]@{ agent = $_.Group[0].agent; ids =@($_.Group | Select-Object -ExpandProperty id -Unique).Count } })
    $multiRow = [ordered]@{
        ledgerRows       = $rows.Count
        rowsWithId       = $withId.Count
        multiRowIds      = $multi.Count
        multiRowByAgent  = @(Group-Count $multi 'agent')
        multiRowList     = $multi
        sameTaskAndAgentUnderSeveralIds = @($respawn)
    }

    # --- 4. fix chains ------------------------------------------------------------------------------------------------------
    $chains = @()
    $gitOut = & git -C $RepoRoot log $Ref --since="$($from.ToString('yyyy-MM-ddTHH:mm:ssZ'))" --until="$($to.ToString('yyyy-MM-ddTHH:mm:ssZ'))" --format='%x1e%h%x1f%s%x1f%b'
    if ($LASTEXITCODE -ne 0) { throw "git log $Ref failed (exit $LASTEXITCODE)" }
    $fixes = foreach ($rec in ("$($gitOut -join "`n")" -split [char]0x1e)) {
        $parts = $rec -split [char]0x1f, 3
        if ($parts.Count -lt 3 -or $parts[1] -notmatch '^fix(\(|!|:)') { continue }
        $issue = $null
        $b = [regex]::Match($parts[2], '(?i)\b(?:fixes|closes|resolves)\s+#(\d+)')
        if ($b.Success) { $issue = $b.Groups[1].Value }
        else { $s = [regex]::Match($parts[1], '#(\d+)'); if ($s.Success) { $issue = $s.Groups[1].Value } }
        if ($issue) { [pscustomobject]@{ issue = $issue; sha = $parts[0].Trim(); subject = $parts[1] } }
    }
    $chains = @($fixes | Group-Object issue | Where-Object { $_.Count -ge 3 } |
            ForEach-Object { [pscustomobject]@{ issue = [int]$_.Name; fixCommits = $_.Count; commits = @($_.Group.sha) } })

    # Files touched by two or more fix commits of the week, whatever issue they name (a second view of the same problem).
    $fixShas = @($fixes | ForEach-Object { $_.sha })
    $nameOut = & git -C $RepoRoot log $Ref --since="$($from.ToString('yyyy-MM-ddTHH:mm:ssZ'))" --until="$($to.ToString('yyyy-MM-ddTHH:mm:ssZ'))" --format='%x1e%h' --name-only
    if ($LASTEXITCODE -ne 0) { throw "git log --name-only $Ref failed (exit $LASTEXITCODE)" }
    $fileHits = foreach ($rec in ("$($nameOut -join "`n")" -split [char]0x1e)) {
        $lines = @($rec -split "`n" | ForEach-Object { $_.Trim() } | Where-Object { $_ })
        if ($lines.Count -lt 2 -or $lines[0] -notin $fixShas) { continue }
        foreach ($file in $lines[1..($lines.Count - 1)]) { [pscustomobject]@{ file = $file; sha = $lines[0] } }
    }
    $fixSameFile = @($fileHits | Group-Object file | Where-Object { $_.Count -ge 2 } | Sort-Object @{ Expression = 'Count'; Descending = $true }, Name |
            ForEach-Object { [pscustomobject]@{ file = $_.Name; fixCommits = $_.Count; commits = @($_.Group.sha) } })

    # --- 5. red main and 6. flaky jobs ---------------------------------------------------------------------------------------
    $runs = @(Get-GhRuns | Where-Object { $_.head_branch -eq $Branch -and (Test-InWeek $_.created_at) })
    $red = [System.Collections.Generic.List[object]]::new()
    foreach ($wf in $runs | Group-Object name) {
        $open = $null
        foreach ($r in $wf.Group | Sort-Object { ConvertTo-Utc $_.created_at }) {
            if ($r.conclusion -eq 'failure' -and -not $open) { $open = $r }
            elseif ($r.conclusion -eq 'success' -and $open) {
                $red.Add([pscustomobject]@{ workflow = $wf.Name; firstRedRun = [long]$open.id; firstRedSha = $open.head_sha
                        startedUtc = (ConvertTo-Utc $open.created_at).ToString('u'); recoveredUtc = (ConvertTo-Utc $r.created_at).ToString('u')
                        durationMinutes = [int][math]::Round(((ConvertTo-Utc $r.created_at) - (ConvertTo-Utc $open.created_at)).TotalMinutes) })
                $open = $null
            }
        }
        if ($open) {
            $red.Add([pscustomobject]@{ workflow = $wf.Name; firstRedRun = [long]$open.id; firstRedSha = $open.head_sha
                    startedUtc = (ConvertTo-Utc $open.created_at).ToString('u'); recoveredUtc = $null; durationMinutes = $null })
        }
    }
    $flaky = [System.Collections.Generic.List[object]]::new()
    $unreadableRuns = [System.Collections.Generic.List[long]]::new()
    foreach ($r in $runs | Where-Object { [int]$_.run_attempt -gt 1 }) {
        $byJob = @{}
        try {
            for ($a = 1; $a -le [int]$r.run_attempt; $a++) {
                foreach ($j in Get-GhJobs ([long]$r.id) $a) {
                    if (-not $byJob.ContainsKey($j.name)) { $byJob[$j.name] = [System.Collections.Generic.List[string]]::new() }
                    $byJob[$j.name].Add("$($j.conclusion)")
                }
            }
        }
        catch { $unreadableRuns.Add([long]$r.id); continue }   # reported, never guessed
        foreach ($name in $byJob.Keys) {
            $seq = $byJob[$name]
            $firstFail = $seq.FindIndex({ param($c) $c -in 'failure', 'timed_out' })
            if ($firstFail -ge 0 -and ($seq.GetRange($firstFail, $seq.Count - $firstFail) -contains 'success')) {
                $flaky.Add([pscustomobject]@{ job = $name; runId = [long]$r.id; attempts = [int]$r.run_attempt })
            }
        }
    }

    # --- patterns seen at least twice -----------------------------------------------------------------------------------------
    $patterns = [System.Collections.Generic.List[object]]::new()
    function Add-Pattern([string]$section, [string]$key, [int]$count) {
        if ($count -ge 2) { $patterns.Add([pscustomobject]@{ section = $section; key = $key; count = $count; outcome = 'pending'; ref = $null }) }
    }
    foreach ($d in $hookDenials.byMessage) { Add-Pattern 'hookDenials' "$($d.hook): $($d.message)" $d.count }
    foreach ($t in $reviewFindings.byTopic) { if ($t.key -ne 'other') { Add-Pattern 'reviewFindings' $t.key $t.count } }
    foreach ($a in $multiRow.multiRowByAgent) { Add-Pattern 'multiRowIds' "agent $($a.key)" $a.count }
    foreach ($g in $respawn | Group-Object agent) { Add-Pattern 'sameTaskUnderSeveralIds' "agent $($g.Name)" $g.Count }
    foreach ($c in $chains) { Add-Pattern 'fixChains' "issue #$($c.issue)" $c.fixCommits }
    foreach ($f in $fixSameFile) { Add-Pattern 'fixSameFile' "file $($f.file)" $f.fixCommits }
    foreach ($g in $red | Group-Object workflow) { Add-Pattern 'redMain' "workflow $($g.Name)" $g.Count }
    foreach ($g in $flaky | Group-Object job) { Add-Pattern 'flakyJobs' "job $($g.Name)" $g.Count }

    $result = [ordered]@{
        week         = $Week
        fromUtc      = $from.ToString('u')
        toUtcExclusive = $to.ToString('u')
        generatedUtc = $nowUtc.ToString('u')
        ref          = [ordered]@{ name = $Ref; sha = $refSha; commitDateUtc = $refDate; note = 'run git fetch origin first so the ref is current' }
        sources      = [ordered]@{
            transcripts = [ordered]@{ found = $true; filesScanned = $transcriptFiles; linesUnparsed = $transcriptLinesUnparsed; denialResultsUnparsed = $unparsed }
            ledger      = [ordered]@{ found = $true; rowsRead = $ledgerRowsTotal; rowsInWeek = $rows.Count; rowsBadTimestamp = $ledgerBadTimestamps }
            reviews     = [ordered]@{ found = $true; filesInWeek = $reviewFiles }
            actionsRuns = [ordered]@{ fetched = $script:runsFetched; totalCount = $script:runsTotal; runsInWeekOnBranch = $runs.Count; flakyRunsUnreadable = $unreadableRuns.Count }
        }
        notes        = @(
            'Hook denials come from the Claude Code transcripts because no hook logs them; only the hook name and its normalised denial message are kept.',
            'Review-finding topics are keyword heuristics over artifacts/pr-review/*.md written in the week.',
            'The ledger has no id column: ids are parsed from the notes, so multi-row ids are resumed or respawned agents, not proven respawns.',
            'Flaky detection is at job granularity through runs/{id}/attempts/{n}/jobs; per-test flakiness is out of scope because it needs downloaded logs.',
            'Fix chains key on the issue named by Fixes/Closes/Resolves in the body, else the first #n of the subject.')
        counts       = [ordered]@{
            hookDenials = $hookDenials.total; hookDenialsUnparsed = $unparsed; reviewFindings = $findings.Count
            multiRowIds = $multi.Count; sameTaskUnderSeveralIds = $respawn.Count; fixChains = $chains.Count; fixSameFileCount = $fixSameFile.Count
            redMainIntervals = $red.Count; flakyJobOccurrences = $flaky.Count; flakyRunsUnreadable = $unreadableRuns.Count; patternsPending = $patterns.Count
        }
        hookDenials    = $hookDenials
        reviewFindings = $reviewFindings
        multiRowIds    = $multiRow
        fixChains      = $chains
        fixSameFile    = @($fixSameFile)
        redMain        = @($red)
        flakyJobs      = @($flaky)
        flakyJobsUnreadableRuns = @($unreadableRuns)
        patterns       = @($patterns)
    }

    New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
    $outFile = Join-Path $OutDir "$Week.json"
    [System.IO.File]::WriteAllText($outFile, ($result | ConvertTo-Json -Depth 10), [System.Text.UTF8Encoding]::new($false))

    Write-Host "weekly retro $Week ($($from.ToString('yyyy-MM-dd')) to $($to.AddDays(-1).ToString('yyyy-MM-dd')), UTC)"
    ([pscustomobject]$result.counts | Format-List | Out-String).TrimEnd() | Write-Host
    if ($patterns.Count -gt 0) { $patterns | Format-Table section, key, count, outcome -AutoSize | Out-String | Write-Host }
    Write-Host "ref: $Ref at $($refSha.Substring(0, 9)) ($refDate); sources: $transcriptFiles transcript file(s) scanned ($transcriptLinesUnparsed unparsed line(s)), $ledgerRowsTotal ledger row(s) read ($ledgerBadTimestamps bad timestamp(s)), $reviewFiles review file(s), $($script:runsFetched) of $($script:runsTotal) Actions runs read"
    Write-Host "notes: flaky detection is job-level only; hook denials are read from transcripts ($unparsed unparsed)."
    Write-Host "written: $outFile"
    exit 0
}
catch {
    Stop-Retro $_.Exception.Message
}
