# tools/ai/priority/_priority-lib.ps1 — model-free functions for the #1552 priority pipeline.
# Dot-source this file from collect-issues.ps1, score-issues.ps1 and Test-Priority.ps1 so the
# deterministic rules are defined exactly once and unit-testable without a network call. Since #5040
# it also holds the fingerprint, the UTF-8 gh helper (Invoke-PriorityGh, the one gh entry point), the
# adjustments reader and the judgement store (judgements.json, saved under a named mutex).

# Weights are exactly #1552's table: Unblocking, Importance, Regulatory, Transversality, Method,
# Effort (inverse), Fit with 1.0, Age.
$script:PriorityWeights = [ordered]@{
    unblocking     = 18
    importance     = 18
    regulatory     = 10
    transversality = 12
    method         = 12
    effort         = 14
    fit            = 10
    age            = 6
}

# Milestone title -> Fit-with-1.0 score (#1552 decision 3). Matched on the leading token so a
# milestone title with a trailing description ("v0.14.0 — Hardening") still matches.
$script:PriorityMilestoneFit = [ordered]@{
    'v0.14.0'     = 100
    'v0.15.0'     = 90
    'v0.16.0'     = 85
    'v0.17.0'     = 80
    'v0.18.0'     = 75
    'v0.19.0'     = 70
    'v0.20.0'     = 65
    'v0.21.0'     = 60
    'v0.22.0'     = 55
    'v1.0.0-rc.1' = 50
}
$script:PriorityMilestoneFitDefault = 40

# Keywords that mark a dependency reference (#1552 decision 1 and its Proposed Solution table,
# which names "blocked by, depends on, part of epic"); "see #n" is deliberately not one of these,
# so a mere mention is never counted. "part of" also covers "part of #n" (not only "part of epic").
$script:PriorityDependencyKeywords = @('blocked by', 'depends on', 'requires', 'after', 'needs', 'part of')

function Get-PriorityAgeScore {
    <#
        .SYNOPSIS
        Age score: days open / 180 * 100, capped at 100 (#1552 decision 3).
    #>
    param(
        [Parameter(Mandatory)][datetime]$CreatedAtUtc,
        [datetime]$NowUtc = (Get-Date).ToUniversalTime()
    )
    $days = ($NowUtc - $CreatedAtUtc).TotalDays
    if ($days -lt 0) { $days = 0 }
    return [Math]::Round([Math]::Min(100.0, ($days / 180.0) * 100.0), 4)
}

function Get-PriorityMilestoneFitScore {
    <#
        .SYNOPSIS
        Fit-with-1.0 score from a milestone title, per #1552 decision 3's fixed table.
    #>
    param([string]$MilestoneTitle)
    if ([string]::IsNullOrWhiteSpace($MilestoneTitle)) { return $script:PriorityMilestoneFitDefault }
    $token = ($MilestoneTitle.Trim() -split '\s+')[0]
    if ($script:PriorityMilestoneFit.Contains($token)) { return $script:PriorityMilestoneFit[$token] }
    return $script:PriorityMilestoneFitDefault
}

function Get-PriorityUnblockingScore {
    <#
        .SYNOPSIS
        Unblocking score: min(100, 25 x number of distinct open issues that depend on it).
    #>
    param([int]$DependentCount)
    if ($DependentCount -lt 0) { $DependentCount = 0 }
    return [Math]::Min(100, 25 * $DependentCount)
}

function Get-PriorityIssueClass {
    <#
        .SYNOPSIS
        Classifies one issue into epics / post-1.0 / ranked (#1552 decision 2).
    #>
    param(
        [Parameter(Mandatory)][string]$Title,
        [string]$MilestoneTitle
    )
    if ($Title -match '^\s*\[EPIC\]') { return 'epics' }
    if ($MilestoneTitle -and $MilestoneTitle.Trim() -match '^Post-1\.0:') { return 'post-1.0' }
    return 'ranked'
}

function Get-PriorityTemplateSection {
    <#
        .SYNOPSIS
        Returns the body text of one '## Header' section (up to the next '## ' header or the end
        of the body), or $null when the header is not present.
    #>
    param(
        [Parameter(Mandatory)][AllowEmptyString()][string]$Body,
        [Parameter(Mandatory)][string]$Header
    )
    if ([string]::IsNullOrEmpty($Body)) { return $null }
    $pattern = '(?ism)^##\s+' + [regex]::Escape($Header) + '\s*(.*?)(?=^##\s+|\z)'
    # The line above intentionally does NOT use PowerShell string interpolation for the capture
    # group: '(.*?)' is regex syntax, not a PowerShell subexpression, so this must stay single-quoted.
    $m = [regex]::Match($Body, $pattern)
    if ($m.Success) { return $m.Groups[1].Value }
    return $null
}

function Get-PriorityEffortCheckboxScore {
    <#
        .SYNOPSIS
        Reads the technical_debt.md "## Effort Estimate" checkbox (#1552 decision 3/8). Returns a
        hashtable @{ Score = <int-or-$null>; Ticked = <bool> }: Score is $null and Ticked is
        $false when the section is missing or no box is ticked (the caller then falls back to a
        judged score), matching the template's three shapes (ticked Small/Medium, ticked Large,
        no section or nothing ticked).
    #>
    param([AllowEmptyString()][string]$Body)
    $result = @{ Score = $null; Ticked = $false }
    if ([string]::IsNullOrEmpty($Body)) { return $result }
    $section = Get-PriorityTemplateSection -Body $Body -Header 'Effort Estimate'
    if (-not $section) { return $result }
    if ($section -match '(?im)^\s*-\s*\[[xX]\]\s*Small\b') { return @{ Score = 100; Ticked = $true } }
    if ($section -match '(?im)^\s*-\s*\[[xX]\]\s*Medium\b') { return @{ Score = 60; Ticked = $true } }
    if ($section -match '(?im)^\s*-\s*\[[xX]\]\s*Large\b') { return @{ Score = 25; Ticked = $true } }
    return $result
}

function Get-PriorityDependencyTargets {
    <#
        .SYNOPSIS
        Distinct issue numbers that $Body references as a dependency ("blocked by #n", "depends on
        #n", "requires #n", "after #n", "needs #n", "part of #n"), excluding $SelfNumber. A bare
        mention such as "see #n" is never counted because it carries none of the keywords. Every
        '#n' in the same clause after a keyword counts ("Blocked by #100, #101 and #102" -> all
        three); the clause stops at a real sentence break (';', a newline, or a '.' followed by
        whitespace + an uppercase letter/digit, or a '.' at the end of the text), so an unrelated
        later mention such as "... See #200" in the next sentence is never swept in, while a
        decimal or an abbreviation's period ("v2.5", "e.g.") does NOT end the clause early, because
        neither is followed by whitespace-then-capital (a bare mid-clause '.' is not a sentence
        break by itself).
    #>
    param(
        [AllowEmptyString()][string]$Body,
        [int]$SelfNumber = 0
    )
    $targets = New-Object System.Collections.Generic.HashSet[int]
    if ([string]::IsNullOrEmpty($Body)) { return @() }
    $kw = ($script:PriorityDependencyKeywords -join '|')
    # The clause runs until (not including) the first real sentence break: ';', a newline, or a
    # '.' immediately followed by whitespace + an uppercase letter/digit, or a '.' at the very end
    # of the text. '(?-i:[A-Z])' turns OFF the pattern's own case-insensitivity just for that
    # uppercase check: under (?i), a bare [A-Z] would also match a lowercase letter (folded to its
    # uppercase equivalent), which would treat "the" in "e.g. the auth module" as a sentence start.
    $pattern = "(?im)\b($kw)\b((?:(?!;|\n|\.(?:\s+(?:(?-i:[A-Z])|[0-9])|\s*$)).)*)"
    foreach ($m in [regex]::Matches($Body, $pattern)) {
        $clause = $m.Groups[2].Value
        foreach ($nm in [regex]::Matches($clause, '#(\d+)')) {
            $n = [int]$nm.Groups[1].Value
            if ($n -ne $SelfNumber) { [void]$targets.Add($n) }
        }
    }
    return @($targets | Sort-Object)
}

function Get-PriorityTotal {
    <#
        .SYNOPSIS
        Total = sum(weight x score) / 100, rounded to 1 decimal (#1552 decision 5). Missing
        criteria (an unscored issue) score 0.
    #>
    param([Parameter(Mandatory)][hashtable]$Scores)
    $sum = 0.0
    foreach ($k in $script:PriorityWeights.Keys) {
        $s = $Scores[$k]
        if ($null -eq $s) { $s = 0 }
        $sum += $script:PriorityWeights[$k] * [double]$s
    }
    return [Math]::Round($sum / 100.0, 1)
}

$script:PriorityUrgentBonus = 100

function Get-PriorityUrgentBonus {
    <#
        .SYNOPSIS
        Returns the urgent bonus (100) when the GitHub label 'urgent' is among $Labels
        (case-insensitive), else 0 (#2483). Pure; null or empty labels give 0. The label
        'priority-critical' is a product star rating, not urgency, and gives no bonus.
    #>
    param($Labels)
    foreach ($l in @($Labels)) {
        if ($null -ne $l -and ([string]$l).Trim() -ieq 'urgent') { return $script:PriorityUrgentBonus }
    }
    return 0
}

$script:PriorityP0Bonus = 50

function Get-PriorityP0Bonus {
    <#
        .SYNOPSIS
        Returns the p0-mandatory bonus (50) when the GitHub label 'p0-mandatory' is among
        $Labels (case-insensitive), else 0 (#3386). Pure; null or empty labels give 0.
    #>
    param($Labels)
    foreach ($l in @($Labels)) {
        if ($null -ne $l -and ([string]$l).Trim() -ieq 'p0-mandatory') { return $script:PriorityP0Bonus }
    }
    return 0
}

function Get-PriorityLabelBonus {
    <#
        .SYNOPSIS
        The bonus added to the computed total: the larger of the urgent bonus (100) and the
        p0-mandatory bonus (50), never their sum, so an issue with both labels gets 100 (#3386).
    #>
    param($Labels)
    return [Math]::Max((Get-PriorityUrgentBonus -Labels $Labels), (Get-PriorityP0Bonus -Labels $Labels))
}

function Get-PriorityRankedList {
    <#
        .SYNOPSIS
        Sorts a list of hashtables (each with Total and CreatedAtUtc) by Total desc, ties broken
        by CreatedAtUtc asc (older first, #1552 decision 5), and stamps a 1-based Rank on each.
    #>
    param([Parameter(Mandatory)][array]$Items)
    $sorted = @($Items | Sort-Object -Property `
        @{ Expression = { [double]$_.Total }; Descending = $true }, `
        @{ Expression = { [datetime]$_.CreatedAtUtc }; Descending = $false })
    for ($i = 0; $i -lt $sorted.Count; $i++) {
        # Lowercase 'rank', matching every other field name in the scores.json/board.json schema
        # (#1552 decision 6: number/title/milestone/flags/total/scores/why/source are all lowercase).
        $sorted[$i].rank = $i + 1
    }
    # PowerShell unwraps a single-element array on return, which would turn a one-issue ranked list
    # into a bare Hashtable (whose .Count would then count its KEYS, not issues) — Write-Output
    # -NoEnumerate keeps $sorted an array of exactly $sorted.Count items regardless of that count.
    Write-Output -NoEnumerate $sorted
}

function Merge-PriorityOverrides {
    <#
        .SYNOPSIS
        Applies every override in $Overrides whose 'issue' matches $IssueNumber onto $Scores,
        last writer wins, returning the list of applied override records (#1552 decision 1/overrides.json).
    #>
    param(
        [Parameter(Mandatory)][hashtable]$Scores,
        [Parameter(Mandatory)][int]$IssueNumber,
        [array]$Overrides
    )
    $applied = @()
    foreach ($o in @($Overrides)) {
        if ($null -eq $o) { continue }
        if ([int]$o.issue -ne $IssueNumber) { continue }
        $Scores[[string]$o.criterion] = [double]$o.score
        $applied += $o
    }
    return $applied
}

function ConvertFrom-PriorityModelJson {
    <#
        .SYNOPSIS
        Parses the local model's reply into an object, tolerating a Markdown code fence around the
        JSON. Returns $null (never throws) on anything that is not valid JSON, so the caller can
        retry once and then mark the issue "unscored" (#1552 decision 4/8).
    #>
    param([AllowEmptyString()][string]$Text)
    if ([string]::IsNullOrWhiteSpace($Text)) { return $null }
    $t = $Text.Trim()
    $fenced = [regex]::Match($t, '(?s)```(?:json)?\s*(.*?)\s*```')
    if ($fenced.Success) { $t = $fenced.Groups[1].Value }
    try {
        return $t | ConvertFrom-Json -ErrorAction Stop
    }
    catch {
        return $null
    }
}

function Test-PriorityModelScores {
    <#
        .SYNOPSIS
        True when $Parsed (the result of ConvertFrom-PriorityModelJson) has every judged criterion
        with a numeric 0-100 'score' field: importance, regulatory, transversality, method, effort.
    #>
    param($Parsed)
    if ($null -eq $Parsed) { return $false }
    foreach ($k in @('importance', 'regulatory', 'transversality', 'method', 'effort')) {
        $node = $Parsed.$k
        if ($null -eq $node) { return $false }
        $score = $node.score
        if ($null -eq $score) { return $false }
        $d = 0.0
        if (-not [double]::TryParse([string]$score, [ref]$d)) { return $false }
        if ($d -lt 0 -or $d -gt 100) { return $false }
    }
    return $true
}

function Get-PriorityFingerprint {
    <#
        .SYNOPSIS
        The identity of what the model judges for one issue (#5040): uppercase SHA-256 hex of the UTF-8 bytes of
        title + LF + the first 4000 body characters, after NFC normalization and CRLF/CR -> LF (the body is cut
        after normalizing). Labels, milestone, age, dependents and the rubric are not part of it.
    #>
    param([AllowNull()][AllowEmptyString()][string]$Title, [AllowNull()][AllowEmptyString()][string]$Body)
    $normalize = { param([string]$t) $t.Normalize([Text.NormalizationForm]::FormC).Replace("`r`n", "`n").Replace("`r", "`n") }
    $b = & $normalize $Body
    if ($b.Length -gt 4000) { $b = $b.Substring(0, 4000) }
    $bytes = [Text.Encoding]::UTF8.GetBytes((& $normalize $Title) + "`n" + $b)
    return [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes))
}

function Get-PriorityCp850Mojibake {
    <#
        .SYNOPSIS
        The text a console on code page 850 made of UTF-8 output before #5040: the UTF-8 bytes of $Text decoded as
        cp850. Used only by the one-time migration to recognize hashes and titles stored from such output.
    #>
    param([AllowNull()][AllowEmptyString()][string]$Text)
    return [Text.Encoding]::GetEncoding(850).GetString([Text.Encoding]::UTF8.GetBytes([string]$Text))
}

function Invoke-PriorityGh {
    <#
        .SYNOPSIS
        Runs gh (or -FilePath, for tests) with the console output encoding set to UTF-8, so its output is decoded
        the same whatever code page the console has (#5040, #2377), and restores the previous encoding. Returns
        @{ Output = stdout text; Error = stderr text; ExitCode }.
    #>
    param([Parameter(Mandatory)][string[]]$Arguments, [string]$FilePath = 'gh')
    $previous = [Console]::OutputEncoding
    try {
        [Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
        $raw = @(& $FilePath @Arguments 2>&1)
        $code = $LASTEXITCODE
    }
    finally { [Console]::OutputEncoding = $previous }
    $isError = { param($l) $l -is [System.Management.Automation.ErrorRecord] }
    return @{
        Output   = (@($raw | Where-Object { -not (& $isError $_) } | ForEach-Object { [string]$_ }) -join "`n")
        Error    = (@($raw | Where-Object { & $isError $_ } | ForEach-Object { [string]$_ }) -join "`n")
        ExitCode = $code
    }
}

function Write-PriorityJsonFile {
    <# Writes $Json to $Path through a temporary file in the same folder and a rename, so a reader never sees half a file. #>
    param([Parameter(Mandatory)][string]$Path, [Parameter(Mandatory)][string]$Json)
    $dir = Split-Path -Parent $Path
    if (-not (Test-Path $dir)) { New-Item -ItemType Directory -Force -Path $dir | Out-Null }
    $temp = Join-Path $dir ('.' + (Split-Path -Leaf $Path) + '.' + [guid]::NewGuid().ToString('N') + '.tmp')
    Set-Content -Path $temp -Value $Json -Encoding utf8
    Move-Item -Path $temp -Destination $Path -Force
}

function Read-PriorityAdjustments {
    <#
        .SYNOPSIS
        Reads and validates tools/ai/priority/adjustments.json (#5040): a JSON array of
        { issue (positive integer), delta (number), reason (non-empty string), by (string), atUtc (ISO date) }.
        The scripts only read this file. A missing file means no adjustments; any invalid entry throws, naming its
        index, so the run stops before any scoring.
    #>
    param([Parameter(Mandatory)][string]$Path)
    if (-not (Test-Path $Path)) { return @() }
    $raw = Get-Content $Path -Raw
    if ([string]::IsNullOrWhiteSpace($raw)) { return @() }
    try { $parsed = ConvertFrom-Json -InputObject $raw -DateKind String -NoEnumerate -ErrorAction Stop }
    catch { throw "adjustments file '$Path' is not valid JSON: $($_.Exception.Message)" }
    if ($parsed -isnot [array]) { throw "adjustments file '$Path' must hold a JSON array of entries" }
    $numeric = { param($v) $v -is [int] -or $v -is [long] -or $v -is [double] -or $v -is [decimal] }
    $when = [datetimeoffset]::MinValue
    for ($i = 0; $i -lt $parsed.Count; $i++) {
        $e = $parsed[$i]
        $problem = if ($e -isnot [System.Management.Automation.PSCustomObject]) { 'is not an object' }
        elseif (-not ($e.issue -is [int] -or $e.issue -is [long]) -or $e.issue -le 0) { "has no positive integer 'issue'" }
        elseif (-not (& $numeric $e.delta)) { "has no numeric 'delta'" }
        elseif ($e.reason -isnot [string] -or [string]::IsNullOrWhiteSpace($e.reason)) { "has no non-empty 'reason'" }
        elseif ($e.by -isnot [string]) { "has no 'by' string" }
        elseif ($e.atUtc -isnot [string] -or -not [datetimeoffset]::TryParse($e.atUtc, [Globalization.CultureInfo]::InvariantCulture, [Globalization.DateTimeStyles]::AssumeUniversal, [ref]$when)) { "has no ISO date 'atUtc'" }
        if ($problem) { throw "adjustments file '$Path': entry $i $problem; fix the entry (the run made no change)" }
    }
    # No unary comma: callers wrap the call in @(...), which covers zero and one entry; ', $parsed' would wrap the
    # list in one more element and two or more entries would become one (#5130).
    return $parsed
}

function Merge-PriorityAdjustments {
    <#
        .SYNOPSIS
        Returns @{ Delta = sum of the deltas; Applied = the entries } of the adjustments for one issue (#5040).
    #>
    param([Parameter(Mandatory)][int]$IssueNumber, [array]$Adjustments)
    $applied = @(@($Adjustments) | Where-Object { $null -ne $_ -and [int]$_.issue -eq $IssueNumber })
    $sum = 0.0
    foreach ($a in $applied) { $sum += [double]$a.delta }
    return @{ Delta = $sum; Applied = $applied }
}

function Set-PriorityEntryAdjustment {
    <#
        .SYNOPSIS
        Sets 'adjustment', 'adjustments', the flag 'adjusted' and 'total' of one ranked entry (a hashtable) from the
        current adjustments: total = round(baseTotal + label bonus + adjustment, 1), the label bonus taken from the
        entry's urgent/p0Mandatory fields (#5040). An entry without baseTotal keeps its total.
    #>
    param([Parameter(Mandatory)][System.Collections.IDictionary]$Entry, [array]$Adjustments)
    $m = Merge-PriorityAdjustments -IssueNumber ([int]$Entry.number) -Adjustments $Adjustments
    $flags = @(@($Entry.flags) | Where-Object { $null -ne $_ -and $_ -ne 'adjusted' })
    if ($m.Applied.Count -gt 0) { $flags += 'adjusted' }
    $Entry.flags = $flags
    $Entry.adjustment = [Math]::Round($m.Delta, 1)
    $Entry.adjustments = @($m.Applied | ForEach-Object { [ordered]@{ delta = $_.delta; reason = $_.reason; by = $_.by; atUtc = $_.atUtc } })
    if ($null -eq $Entry.baseTotal) { return }
    $urgent = if ($Entry.urgent) { $script:PriorityUrgentBonus } else { 0 }
    $p0 = if ($Entry.p0Mandatory) { $script:PriorityP0Bonus } else { 0 }
    $Entry.total = [Math]::Round([double]$Entry.baseTotal + [Math]::Max($urgent, $p0) + $m.Delta, 1)
}

function ConvertTo-PriorityUtcText {
    <# An ISO-8601 UTC text ('yyyy-MM-ddTHH:mm:ssZ') of a [datetime] or a date string, or $null. #>
    param($Value)
    if ($null -eq $Value -or [string]::IsNullOrWhiteSpace([string]$Value)) { return $null }
    if ($Value -is [datetime]) { return $Value.ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ') }
    $styles = [Globalization.DateTimeStyles]::AssumeUniversal -bor [Globalization.DateTimeStyles]::AdjustToUniversal
    return [datetimeoffset]::Parse([string]$Value, [Globalization.CultureInfo]::InvariantCulture, $styles).UtcDateTime.ToString('yyyy-MM-ddTHH:mm:ssZ')
}

function Read-PriorityJudgements {
    <#
        .SYNOPSIS
        Reads artifacts/priority/judgements.json (#5040) as @{ schema; rubricHash; issues = @{ '<n>' = record } }.
        Returns $null only when neither the file nor its .bak exists (the one case where the migration may run).
        An unparseable file, or a .bak left without the file, throws: the run stops and nothing is re-judged.
    #>
    param([Parameter(Mandatory)][string]$Path)
    if (-not (Test-Path $Path)) {
        if (Test-Path "$Path.bak") { throw "'$Path' is missing but '$Path.bak' exists; restore it from the .bak before scoring" }
        return $null
    }
    try { $data = Get-Content $Path -Raw | ConvertFrom-Json -AsHashtable -DateKind String -ErrorAction Stop }
    catch { throw "'$Path' cannot be parsed ($($_.Exception.Message)); fix or restore it from '$Path.bak' before scoring" }
    if ($data -isnot [hashtable] -or $data.issues -isnot [hashtable]) { throw "'$Path' has no 'issues' object; fix or restore it from '$Path.bak' before scoring" }
    return $data
}

function Save-PriorityJudgements {
    <#
        .SYNOPSIS
        Saves judgement records (#5040 decision 9, C3, C9). Under the named mutex Global\EncinaPriorityJudgements it
        re-reads the file, merges (union; per issue the later judgedAtUtc wins, a tie keeps $Issues), writes a temp
        file and swaps it in keeping judgements.json.bak. An unparseable file on disk throws and is never
        overwritten. Returns the merged records.
    #>
    param([Parameter(Mandatory)][string]$Path, [Parameter(Mandatory)][hashtable]$Issues, [string]$RubricHash)
    $mutex = [System.Threading.Mutex]::new($false, 'Global\EncinaPriorityJudgements')
    $owned = $false
    try {
        try { $owned = $mutex.WaitOne([TimeSpan]::FromMinutes(2)) } catch [System.Threading.AbandonedMutexException] { $owned = $true }
        if (-not $owned) { throw "timed out waiting for the judgements lock to save '$Path'" }
        $merged = @{}
        $onDisk = Read-PriorityJudgements -Path $Path
        if ($onDisk) { foreach ($k in $onDisk.issues.Keys) { $merged[[string]$k] = $onDisk.issues[$k] } }
        foreach ($k in $Issues.Keys) {
            $mine = $Issues[$k]
            $theirs = $merged[[string]$k]
            if ($null -ne $theirs -and (ConvertTo-PriorityUtcText $theirs.judgedAtUtc) -gt (ConvertTo-PriorityUtcText $mine.judgedAtUtc)) { continue }
            $merged[[string]$k] = $mine
        }
        $ordered = [ordered]@{}
        foreach ($k in @($merged.Keys | Sort-Object { [int]$_ })) { $ordered[$k] = $merged[$k] }
        $json = [ordered]@{ schema = 1; rubricHash = $RubricHash; issues = $ordered } | ConvertTo-Json -Depth 8
        $dir = Split-Path -Parent $Path
        if (-not (Test-Path $dir)) { New-Item -ItemType Directory -Force -Path $dir | Out-Null }
        $temp = "$Path.$([guid]::NewGuid().ToString('N')).tmp"
        Set-Content -Path $temp -Value $json -Encoding utf8
        if (Test-Path $Path) { [IO.File]::Replace($temp, $Path, "$Path.bak") } else { [IO.File]::Move($temp, $Path) }
        return $merged
    }
    finally {
        if ($owned) { $mutex.ReleaseMutex() }
        $mutex.Dispose()
    }
}
