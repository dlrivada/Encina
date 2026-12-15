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
    [switch]$CaseSensitivePaths,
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
    $allowed = 'schema', 'date', 'budget', 'openPrs', 'fronts', 'pendingDecisions', 'fragments', 'fragmentMaxAgeDays', 'stateLine', 'lanes'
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
    if ($S.budget.capPercent -lt $S.budget.stopPercent) { throw "state: budget.capPercent ($($S.budget.capPercent)) is below budget.stopPercent ($($S.budget.stopPercent)); the stop order lies below the cap" }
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
    if ($null -ne $S.PSObject.Properties['stateLine'] -and -not (Test-IsText $S.stateLine)) { throw "state: stateLine must be one line of text" }
    if ($null -ne $S.PSObject.Properties['lanes']) {
        foreach ($l in @($S.lanes)) {
            if (-not (Test-IsText $l.name) -or -not (Test-IsText $l.status) -or -not (Test-IsText $l.next) -or
                "$($l.name)$($l.status)$($l.next)".Contains('|')) {
                throw "state: every lanes entry needs name, status and next (one line of text each, without a pipe)"
            }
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

# Conservative: only Windows ignores case; every other system (a macOS volume can be case-sensitive) compares case-sensitively.
# On a case-insensitive macOS volume the effect is at most a refusal of a path typed with other capitals.
# -CaseSensitivePaths forces the case-sensitive comparison on any system (self-test).
function Get-PathComparison {
    if ($CaseSensitivePaths -or -not $IsWindows) { return [StringComparison]::Ordinal }
    return [StringComparison]::OrdinalIgnoreCase
}

function Test-UnderPath([string]$Path, [string]$Folder) {
    $sep = [IO.Path]::DirectorySeparatorChar
    $f = [IO.Path]::GetFullPath($Folder).TrimEnd('\', '/') + $sep
    $p = [IO.Path]::GetFullPath($Path).TrimEnd('\', '/') + $sep
    return $p.StartsWith($f, (Get-PathComparison))
}

# Private means outside the repository, or inside it but git-ignored and not tracked (decided by git, not by a folder name).
function Test-IsPrivatePath([string]$Path) {
    if (-not (Test-UnderPath $Path $root)) { return $true }
    & git -C $root check-ignore -q -- $Path 2>$null
    if ($LASTEXITCODE -ne 0) { return $false }
    & git -C $root ls-files --error-unmatch -- $Path 2>$null | Out-Null
    return ($LASTEXITCODE -ne 0)
}

try {
    $root =[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../..'))
    if ($root -match '[\\/]\.claude[\\/]worktrees[\\/]') { throw "run the generator from the main checkout, not from a worktree: the reaper deletes worktrees together with their artifacts folder" }
    $allowedOut = Join-Path (Join-Path $root 'artifacts') 'handoff'
    if (-not $OutDir) { $OutDir = $allowedOut }
    $outFull = [IO.Path]::GetFullPath($OutDir)
    if (-not (Test-UnderPath $outFull $allowedOut)) { throw "output folder '$outFull' is outside artifacts/handoff/ of this repository" }

    if (-not (Test-Path -LiteralPath $State -PathType Leaf)) { throw "state file not found: $State" }
    $stateFull = (Resolve-Path -LiteralPath $State).ProviderPath
    $stateDir = Split-Path -Parent $stateFull
    if (-not (Test-IsPrivatePath $stateFull)) { throw "state file '$stateFull' lies inside the repository and is tracked or not git-ignored; keep it outside tracked folders" }
    $s =Get-Content -LiteralPath $stateFull -Raw | ConvertFrom-Json
    Test-StateSchema $s

    if ($s.date -is [datetime] -and $s.date.TimeOfDay.Ticks -ne 0) { throw "state: date must be a plain yyyy-MM-dd day, not a date with a time" }
    $day = if ($Date) { $Date } elseif ($s.date -is [datetime]) { $s.date.ToString('yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture) } else { [string]$s.date }
    if ($day -notmatch '^\d{4}-\d{2}-\d{2}$') { throw "date '$day' is not yyyy-MM-dd" }
    $stateDay = if ($s.date -is [datetime]) { $s.date.ToString('yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture) } else { [string]$s.date }
    if ($stateDay -ne $day) { Write-Warning "-Date $day differs from the date in the state file ($stateDay); check the state is for this day" }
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
        state_line        = $(if ($null -ne $s.PSObject.Properties['stateLine']) { [string]$s.stateLine } else { '' })
        lanes             = $(if ($null -eq $s.PSObject.Properties['lanes'] -or @($s.lanes).Count -eq 0) { '- none' } else { ((@('| Lane | Status | Next |', '| --- | --- | --- |') + @($s.lanes | ForEach-Object { "| $($_.name) | $($_.status) | $($_.next) |" })) -join "`n") })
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
        if (-not (Test-IsPrivatePath $path)) {
            throw "include '$Key': fragment '$path' lies inside the repository and is tracked or not git-ignored; private text must stay outside tracked folders"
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

    # One lock for the publication of the pair: a second run for the same date stops instead of sharing files.
    New-Item -ItemType Directory -Force -Path $outFull | Out-Null
    $lockPath = Join-Path $outFull ".handoff-$day.lock"
    $lock = $null

    # Test hooks (used only by the self-test, never set in normal use):
    #   NEW_HANDOFF_TEST_BEFORE_LOCK_STATE  a state path: a full run (no -Force) completes before this run takes the lock,
    #                                       reproducing two runs that both passed the existence check.
    #   NEW_HANDOFF_TEST_NESTED_STATE       a state path: a second run starts while this one holds the lock.
    if ($env:NEW_HANDOFF_TEST_BEFORE_LOCK_STATE) {
        $raceState = $env:NEW_HANDOFF_TEST_BEFORE_LOCK_STATE
        $env:NEW_HANDOFF_TEST_BEFORE_LOCK_STATE = ''
        $null = & pwsh -NoProfile -File $PSCommandPath -State $raceState -Date $day -OutDir $outFull 2>&1
    }

    try {
        $lock = [IO.File]::Open($lockPath, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::None)
    }
    catch [IO.IOException] {
        if (Test-Path -LiteralPath $lockPath) {
            throw "another run is publishing the handoff for $day (lock file $lockPath). If no run is active, the lock is stale: delete that file and run again."
        }
        throw
    }
    $runId = [guid]::NewGuid().ToString('N').Substring(0, 12)
    $staged = @{}
    try {
        $writer = New-Object IO.StreamWriter($lock, (New-Object System.Text.UTF8Encoding($false)))
        $writer.WriteLine("run $runId pid $PID")
        $writer.Flush()

        # Repeat the existence check under the lock: another run may have published since the first check.
        $existingNow = @($targets.Keys | Where-Object { Test-Path -LiteralPath $_ })
        if ($existingNow.Count -gt 0 -and -not $Force) {
            throw "refusing to overwrite existing file(s) without -Force (published by another run meanwhile): $($existingNow -join ', ')"
        }

        if ($env:NEW_HANDOFF_TEST_NESTED_STATE) {
            $nestedState = $env:NEW_HANDOFF_TEST_NESTED_STATE
            $env:NEW_HANDOFF_TEST_NESTED_STATE = ''
            $nested = & pwsh -NoProfile -File $PSCommandPath -State $nestedState -Date $day -OutDir $outFull -Force 2>&1
            Write-Host "nested run exit $LASTEXITCODE : $(($nested | ForEach-Object { "$_" }) -join ' ')"
        }

        # Stage both files under names unique to this run, created exclusively.
        foreach ($path in $targets.Keys) {
            $tmpPath = "$path.$runId.tmp"
            $fs = [IO.File]::Open($tmpPath, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::None)
            try {
                $bytes = (New-Object System.Text.UTF8Encoding($false)).GetBytes($targets[$path])
                $fs.Write($bytes, 0, $bytes.Length)
            }
            finally { $fs.Dispose() }
            $staged[$path] = $tmpPath
        }

        $done = @()
        try {
            foreach ($path in $targets.Keys) {
                $bak = $null
                if (Test-Path -LiteralPath $path) {
                    # Never overwrite an earlier backup: use the first free .bak, .bak1, .bak2, ...
                    $bak = "$path.bak"; $i = 0
                    while (Test-Path -LiteralPath $bak) { $i++; $bak = "$path.bak$i" }
                    Copy-Item -LiteralPath $path -Destination $bak
                }
                Move-Item -LiteralPath $staged[$path] -Destination $path -Force
                $staged.Remove($path)
                $done += , @($path, $bak)
            }
        }
        catch {
            # Roll back: restore the files already replaced.
            foreach ($d in $done) {
                if ($d[1]) { Move-Item -LiteralPath $d[1] -Destination $d[0] -Force } else { Remove-Item -LiteralPath $d[0] -Force }
            }
            throw
        }
    }
    finally {
        # Clean up only this run's own files.
        foreach ($t in $staged.Values) { Remove-Item -LiteralPath $t -Force -ErrorAction SilentlyContinue }
        $lock.Dispose()
        # Delete the lock only when it still holds this run's id (never another run's lock).
        $mine = $false
        try { $mine = ([IO.File]::ReadAllText($lockPath) -match "run $runId ") } catch { $mine = $false }
        if ($mine) { Remove-Item -LiteralPath $lockPath -Force -ErrorAction SilentlyContinue }
    }
    foreach ($path in $targets.Keys) { Write-Host "wrote $path" }
    exit 0
}
catch {
    [Console]::Error.WriteLine("new-handoff: $($_.Exception.Message)")
    exit 1
}
