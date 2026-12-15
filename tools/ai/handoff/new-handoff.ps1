# Generates the next-session prompt and handoff note from one versioned template, a state file (data only) and
# private fragments kept outside the repository (#5170). Output goes only to artifacts/handoff/ (git-ignored).
#
# Usage:
#   pwsh tools/ai/handoff/new-handoff.ps1 -State artifacts/handoff/state.json -Date 2026-12-16
#   pwsh tools/ai/handoff/new-handoff.ps1 -State <state.json> -WhatIf     # prints the paths, writes nothing
#
# Placeholders in handoff-template.md: {{name}} (values computed from the state) and {{include: key}} (the text
# of a private fragment named in the state). Nothing else is evaluated, and included text is never re-scanned.
# An existing output file is never overwritten unless -Force is given; -Force copies it to the first free .bak, .bak1, .bak2, ... name.
[CmdletBinding(SupportsShouldProcess)]
param(
    [Parameter(Mandatory)][string]$State,
    [string]$Date,
    [string]$OutDir,
    [switch]$Force,
    [int]$MaxFragmentAgeDays = -1
)

$ErrorActionPreference = 'Stop'

function Get-Text([string]$Path) {
    return ([IO.File]::ReadAllText($Path)) -replace "`r`n", "`n"
}

function Test-IsText($Value) {
    return ($Value -is [string]) -and ($Value.Trim().Length -gt 0) -and ($Value -notmatch "[\r\n]")
}

function Test-IsInt($Value) {
    return ($Value -is [int]) -or ($Value -is [long])
}

function Test-IsNumber($Value) {
    return (Test-IsInt $Value) -or ($Value -is [double]) -or ($Value -is [decimal])
}

function Test-StateSchema($S) {
    $allowed = 'schema', 'date', 'budget', 'openPrs', 'fronts', 'pendingDecisions', 'fragments', 'fragmentMaxAgeDays'
    foreach ($p in $S.PSObject.Properties.Name) {
        if ($p -notin $allowed) { throw "state: unknown key '$p' (the state file holds only data; allowed: $($allowed -join ', '))" }
    }
    foreach ($p in 'schema', 'date', 'budget', 'openPrs', 'fronts', 'pendingDecisions', 'fragments') {
        if ($null -eq $S.PSObject.Properties[$p]) { throw "state: missing key '$p'" }
    }
    if (-not (Test-IsInt $S.schema) -or $S.schema -ne 1) { throw "state: schema must be the integer 1" }
    foreach ($b in 'weeklyPercentStart', 'capPercent', 'stopPercent') {
        if ($null -eq $S.budget.PSObject.Properties[$b] -or -not (Test-IsNumber $S.budget.$b) -or $S.budget.$b -lt 0 -or $S.budget.$b -gt 100) { throw "state: budget.$b must be a number from 0 to 100" }
    }
    foreach ($pr in @($S.openPrs)) {
        if (-not (Test-IsInt $pr.number) -or $pr.number -lt 1 -or -not (Test-IsText $pr.head) -or $pr.head.Contains([char]96) -or -not (Test-IsText $pr.waitsFor)) {
            throw "state: every openPrs entry needs number (positive integer), head (text without a backtick) and waitsFor (text)"
        }
    }
    foreach ($f in @($S.fronts)) {
        if (-not (Test-IsText $f.name) -or -not (Test-IsInt $f.issue) -or $f.issue -lt 1 -or -not (Test-IsText $f.status)) {
            throw "state: every fronts entry needs name (text), issue (positive integer) and status (text)"
        }
    }
    foreach ($d in @($S.pendingDecisions)) {
        if (-not (Test-IsInt $d) -or $d -lt 1) { throw "state: pendingDecisions holds issue numbers (positive integers)" }
    }
    foreach ($fr in $S.fragments.PSObject.Properties) {
        if ($fr.Name -notmatch '^[a-z_][a-z0-9_]*$') { throw "state: fragment key '$($fr.Name)' must match [a-z_][a-z0-9_]*" }
        if (-not (Test-IsText $fr.Value)) { throw "state: fragment '$($fr.Name)' needs a path" }
    }
    if ($null -ne $S.PSObject.Properties['fragmentMaxAgeDays'] -and (-not (Test-IsInt $S.fragmentMaxAgeDays) -or $S.fragmentMaxAgeDays -lt 0)) {
        throw "state: fragmentMaxAgeDays must be a non-negative integer"
    }
}

function Test-UnderPath([string]$Path, [string]$Folder) {
    $sep = [IO.Path]::DirectorySeparatorChar
    $f = [IO.Path]::GetFullPath($Folder).TrimEnd('\', '/') + $sep
    $p = [IO.Path]::GetFullPath($Path).TrimEnd('\', '/') + $sep
    return $p.StartsWith($f, [StringComparison]::OrdinalIgnoreCase)
}

try {
    $root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../..'))
    $allowedOut = Join-Path (Join-Path $root 'artifacts') 'handoff'
    if (-not $OutDir) { $OutDir = $allowedOut }
    $outFull = [IO.Path]::GetFullPath($OutDir)
    if (-not (Test-UnderPath $outFull $allowedOut)) { throw "output folder '$outFull' is outside artifacts/handoff/ of this repository" }

    if (-not (Test-Path -LiteralPath $State -PathType Leaf)) { throw "state file not found: $State" }
    $stateFull = (Resolve-Path -LiteralPath $State).ProviderPath
    $stateDir = Split-Path -Parent $stateFull
    $s = Get-Content -LiteralPath $stateFull -Raw | ConvertFrom-Json
    Test-StateSchema $s

    if ($s.date -is [datetime] -and $s.date.TimeOfDay.Ticks -ne 0) { throw "state: date must be a plain yyyy-MM-dd day, not a date with a time" }
    $day = if ($Date) { $Date } elseif ($s.date -is [datetime]) { $s.date.ToString('yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture) } else { [string]$s.date }
    if ($day -notmatch '^\d{4}-\d{2}-\d{2}$') { throw "date '$day' is not yyyy-MM-dd" }
    $parsed = [datetime]::MinValue
    if (-not [datetime]::TryParseExact($day, 'yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture, 'None', [ref]$parsed)) { throw "date '$day' is not a real date" }

    $maxAge = if ($MaxFragmentAgeDays -ge 0) { $MaxFragmentAgeDays } elseif ($null -ne $s.PSObject.Properties['fragmentMaxAgeDays']) { [int]$s.fragmentMaxAgeDays } else { 30 }

    # Template: a version line, then two parts.
    $templatePath = Join-Path $PSScriptRoot 'handoff-template.md'
    $lines = (Get-Text $templatePath) -split "`n"
    if ($lines[0] -notmatch '^<!-- template-version: (\d+) -->$') { throw "template: first line must be '<!-- template-version: <n> -->'" }
    $version = $Matches[1]
    $parts = @{}
    $current = $null
    foreach ($line in ($lines | Select-Object -Skip 1)) {
        if ($line -match '^<!-- part: (prompt|note) -->$') { $current = $Matches[1]; $parts[$current] = New-Object System.Collections.Generic.List[string]; continue }
        if ($null -ne $current) { $parts[$current].Add($line) }
    }
    foreach ($k in 'prompt', 'note') { if (-not $parts.ContainsKey($k)) { throw "template: missing part '$k'" } }

    # Computed values.
    $values = @{
        date              = $day
        template_version  = $version
        budget            = "Weekly budget: started at $($s.budget.weeklyPercentStart)%, cap $($s.budget.capPercent)%, stop at $($s.budget.stopPercent)%."
        open_prs          = $(if (@($s.openPrs).Count -eq 0) { '- none' } else { (@($s.openPrs) | ForEach-Object { "- #$($_.number) (head $([char]96)$($_.head)$([char]96)): waits for $($_.waitsFor)" }) -join "`n" })
        fronts            = $(if (@($s.fronts).Count -eq 0) { '- none' } else { (@($s.fronts) | ForEach-Object { "- $($_.name) (#$($_.issue)): $($_.status)" }) -join "`n" })
        pending_decisions = $(if (@($s.pendingDecisions).Count -eq 0) { '- none' } else { (@($s.pendingDecisions) | ForEach-Object { "- #$_" }) -join "`n" })
    }

    # Fragments: loaded lazily, each must exist, live outside tracked folders and is checked for age.
    $fragCache = @{}
    function Get-Fragment([string]$Key) {
        if ($fragCache.ContainsKey($Key)) { return $fragCache[$Key] }
        if ($null -eq $s.fragments.PSObject.Properties[$Key]) { throw "include '$Key': no fragment of that name in the state file" }
        $raw = [string]$s.fragments.$Key
        $path = if ([IO.Path]::IsPathRooted($raw)) { $raw } else { Join-Path $stateDir $raw }
        $path = [IO.Path]::GetFullPath($path)
        if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "include '$Key': fragment file not found: $path" }
        if ((Test-UnderPath $path $root) -and -not (Test-UnderPath $path (Join-Path $root 'artifacts'))) {
            throw "include '$Key': fragment '$path' lies inside the repository outside the artifacts folder; private text must stay outside tracked folders"
        }
        $ageDays = [int][math]::Floor(([datetime]::UtcNow - (Get-Item -LiteralPath $path).LastWriteTimeUtc).TotalDays)
        if ($ageDays -gt $maxAge) { Write-Warning "fragment '$Key' ($path) was last written $ageDays days ago (limit $maxAge); check it is not stale" }
        $text = (Get-Text $path).TrimEnd("`n")
        $fragCache[$Key] = $text
        return $text
    }

    $pattern = '\{\{\s*(include:\s*)?([A-Za-z_][A-Za-z0-9_]*)\s*\}\}'
    $rendered = @{}
    foreach ($k in 'prompt', 'note') {
        $body = ($parts[$k] -join "`n").Trim("`n")
        # Validate every placeholder before any text is inserted, so fragment text is never scanned.
        $stripped = [regex]::Replace($body, $pattern, '')
        if ($stripped -match '\{\{|\}\}') { throw "template part '$k': malformed placeholder left in the text" }
        foreach ($m in [regex]::Matches($body, $pattern)) {
            if (-not $m.Groups[1].Success -and -not $values.ContainsKey($m.Groups[2].Value)) { throw "template part '$k': unfilled placeholder {{$($m.Groups[2].Value)}}" }
        }
        $out = [regex]::Replace($body, $pattern, {
            param($m)
            if ($m.Groups[1].Success) { return (Get-Fragment $m.Groups[2].Value) }
            return [string]$values[$m.Groups[2].Value]
        })
        $rendered[$k] = "<!-- template: handoff-template v$version -->`n$out`n"
    }

    $targets = [ordered]@{
        (Join-Path $outFull "prompt-$day.md")       = $rendered['prompt']
        (Join-Path $outFull "next-session-$day.md") = $rendered['note']
    }
    foreach ($path in $targets.Keys) {
        if (Test-Path -LiteralPath $path -PathType Container) { throw "output path is a folder: $path" }
    }
    $existing = @($targets.Keys | Where-Object { Test-Path -LiteralPath $_ })
    if ($existing.Count -gt 0 -and -not $Force) {
        if ($WhatIfPreference) {
            foreach ($path in $targets.Keys) { Write-Host "would write $path" }
            Write-Host "note: without -Force the run would be refused, existing file(s): $($existing -join ', ')"
            exit 0
        }
        throw "refusing to overwrite existing file(s) without -Force: $($existing -join ', ')"
    }

    if ($WhatIfPreference) {
        foreach ($path in $targets.Keys) { Write-Host "would write $path" }
        exit 0
    }

    # Stage both files first, then move them into place, so a failed write leaves the previous state intact.
    New-Item -ItemType Directory -Force -Path $outFull | Out-Null
    $staged = @()
    try {
        foreach ($path in $targets.Keys) {
            $tmpPath = "$path.tmp"
            [IO.File]::WriteAllText($tmpPath, $targets[$path], (New-Object System.Text.UTF8Encoding($false)))
            $staged += $tmpPath
        }
    }
    catch {
        foreach ($t in $staged) { Remove-Item -LiteralPath $t -Force -ErrorAction SilentlyContinue }
        Remove-Item -LiteralPath ($targets.Keys | Select-Object -First 2 | ForEach-Object { "$_.tmp" }) -Force -ErrorAction SilentlyContinue
        throw
    }
    foreach ($path in $targets.Keys) {
        if (Test-Path -LiteralPath $path) {
            # Never overwrite an earlier backup: use the first free .bak, .bak1, .bak2, ...
            $bak = "$path.bak"; $i = 0
            while (Test-Path -LiteralPath $bak) { $i++; $bak = "$path.bak$i" }
            Copy-Item -LiteralPath $path -Destination $bak
        }
        Move-Item -LiteralPath "$path.tmp" -Destination $path -Force
        Write-Host "wrote $path"
    }
    exit 0
}
catch {
    [Console]::Error.WriteLine("new-handoff: $($_.Exception.Message)")
    exit 1
}
