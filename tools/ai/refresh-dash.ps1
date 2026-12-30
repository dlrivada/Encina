# Rebuilds the control board's dash/* snapshots (coverage.json, mutations.json, benchmarks.json and
# loadtests.json) from the JSON published on the project's GitHub Pages site (#4614).
#
# Usage: pwsh -NoProfile -File tools/ai/refresh-dash.ps1 -Sp <folder>
#
# -Sp is the only output location. It must resolve below the repository's artifacts/ folder or below the
# temp root (a scratch folder), with no link or junction on the way; anything else is refused before any
# download, and the script writes nothing anywhere else. Default: <repository>/artifacts/board.
#
# Keep this text free of call operators and of the two guarded folder names as words, so the write guards
# can also read it as an ordinary script.
param([string]$Sp)

$ErrorActionPreference = 'Stop'

$repoRoot = [IO.Path]::GetFullPath((Split-Path -Parent (Split-Path -Parent $PSScriptRoot)))
$separator = [IO.Path]::DirectorySeparatorChar
$comparison = if ($IsWindows) { [StringComparison]::OrdinalIgnoreCase } else { [StringComparison]::Ordinal }
$base = 'https://dlrivada.github.io/Encina'
$flags = 'unit', 'guard', 'contract', 'property', 'integration'

# Whether $Path is strictly inside $Root (both already full paths).
function Test-Below([string]$Path, [string]$Root) {
    return $Path.StartsWith($Root.TrimEnd($separator) + $separator, $comparison)
}

# A link or junction (artifacts/ itself included) or a hard-linked file would carry a write elsewhere.
function Assert-NoLink([string]$Path) {
    $item = Get-Item -LiteralPath $Path -Force -ErrorAction Ignore
    if ($null -ne $item -and (($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -or $item.LinkType -eq 'HardLink')) {
        throw "refresh-dash: '$Path' is a link or junction; nothing was written."
    }
}

# The full path of -Sp, after every check.
function Resolve-OutputFolder([string]$Folder) {
    if ([string]::IsNullOrWhiteSpace($Folder)) { $Folder = Join-Path $repoRoot 'artifacts' 'board' }
    $full = [IO.Path]::GetFullPath($Folder, (Get-Location).ProviderPath).TrimEnd($separator)
    $artifacts = Join-Path $repoRoot 'artifacts'
    # Inside the repository only artifacts/ counts, even when the repository itself lives under the temp root.
    $allowedRoot = if (Test-Below $full $artifacts) { $artifacts }
    elseif (Test-Below $full $repoRoot) { $null }
    else {
        $temp = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
        if (Test-Below $full $temp) { $temp.TrimEnd($separator) } else { $null }
    }
    if ($null -eq $allowedRoot) {
        throw "refresh-dash: -Sp '$full' is not below '$artifacts' or the temp root; nothing was written."
    }
    if ($allowedRoot -eq $artifacts) { Assert-NoLink $artifacts }
    $current = $full
    while (Test-Below $current $allowedRoot) {
        Assert-NoLink $current
        $current = Split-Path -Parent $current
    }
    foreach ($name in 'coverage.json', 'mutations.json', 'benchmarks.json', 'loadtests.json') {
        Assert-NoLink (Join-Path $full $name)
    }
    return $full
}

function Get-PublishedJson([string]$Uri) { Invoke-RestMethod -Uri $Uri -TimeoutSec 30 }

function ConvertTo-IsoUtc($Value) { ([datetime]$Value).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ') }

$out = Resolve-OutputFolder $Sp
[IO.Directory]::CreateDirectory($out) | Out-Null

# coverage
$cov = Get-PublishedJson "$base/coverage/data/latest.json"
$covH = Get-PublishedJson "$base/coverage/data/history.json"
$pk = foreach ($p in $cov.packages) {
    $f = [ordered]@{}
    foreach ($k in $flags) { if ($p.perFlag.$k) { $f[$k] = @([math]::Round($p.perFlag.$k.coverage, 1), $(if ($null -ne $p.perFlagTarget.$k) { $p.perFlagTarget.$k } else { $null })) } }
    $below = @($f.Keys | Where-Object { $null -ne $f[$_][1] -and $f[$_][0] -lt $f[$_][1] }).Count
    [ordered]@{ n = $p.name; cov = [math]::Round($p.coverage, 1); lines = $p.lines; flags = $f; below = $below }
}
$of = [ordered]@{}
foreach ($k in $flags) { if ($cov.overall.perFlag.$k) { $of[$k] = [ordered]@{ cov = $cov.overall.perFlag.$k.coverage; total = $cov.overall.perFlag.$k.total; covered = $cov.overall.perFlag.$k.covered } } }
# target attainment (#2542): absent until the first coverage run after PR #2618; fields may be absent (WhenWritingNull)
$att = $null
if ($cov.overall.PSObject.Properties['attainment'] -and $cov.overall.attainment) {
    $a = $cov.overall.attainment
    $att = [ordered]@{}
    foreach ($k in 'pairs', 'met', 'ratio', 'lineWeighted', 'meanGap', 'linesToCover', 'noData', 'unweighted', 'zeroTarget') { $att[$k] = if ($a.PSObject.Properties[$k]) { $a.$k } else { $null } }
}
$hist = foreach ($h in $covH) {
    $e = [ordered]@{ t = (ConvertTo-IsoUtc $h.timestamp); cov = $h.coverage }
    foreach ($k in $flags) { $v = $h.perFlag.$k; if ($v -is [pscustomobject]) { $v = $v.coverage }; if ($null -ne $v) { $e[$k] = $v } }
    $e
}
[ordered]@{ asOf = (ConvertTo-IsoUtc $cov.timestamp); runId = "$($cov.runId)"; url = "$base/coverage/"; overall = [ordered]@{ cov = $cov.overall.coverage; obligations = $cov.overall.obligations; met = $cov.overall.met; lines = $cov.overall.lines; flags = $of; attainment = $att }; history = @($hist); packages = @($pk) } |
    ConvertTo-Json -Depth 8 -Compress | Set-Content -Encoding utf8 -LiteralPath (Join-Path $out 'coverage.json')

# mutations
$mut = Get-PublishedJson "$base/mutations/data/latest.json"
$mp = @($mut.packages | Where-Object total -gt 0 | ForEach-Object { [ordered]@{ n = $_.name; score = $_.score; total = $_.total; killed = $_.killed; survived = $_.survived; files = @($_.files | ForEach-Object { [ordered]@{ path = $_.path; score = $_.score; total = $_.total; survived = $_.survived } }) } })
[ordered]@{ asOf = (ConvertTo-IsoUtc $mut.timestamp); runId = "$($mut.runId)"; url = "$base/mutations/"; scope = "$($mut.scope)"; thresholds = $mut.thresholds; overall = $mut.overall; gaps = $mut.gaps; packages = $mp } |
    ConvertTo-Json -Depth 8 -Compress | Set-Content -Encoding utf8 -LiteralPath (Join-Path $out 'mutations.json')

# benchmarks
$ben = Get-PublishedJson "$base/benchmarks/data/latest.json"
$mods = @($ben.modules | ForEach-Object { [ordered]@{ n = $_.name; methods = @($_.benchmarks).Count; stable = $_.stableMethods; unstable = $_.unstableMethods; expectedUnstable = $_.expectedUnstableMethods; carried = [bool]$_.carriedForward } })
[ordered]@{ asOf = (ConvertTo-IsoUtc $ben.timestamp); runId = "$($ben.runId)"; sha = "$($ben.sha)"; url = "$base/benchmarks/dashboard/"; overall = $ben.overall; modules = $mods } |
    ConvertTo-Json -Depth 6 -Compress | Set-Content -Encoding utf8 -LiteralPath (Join-Path $out 'benchmarks.json')

# load-test runs
$load = Get-PublishedJson "$base/load-tests/data/latest.json"
# A freshly measured module can still hold carried-forward scenarios (the flag is on the scenario; old entries do not have it).
$sc = foreach ($m in $load.modules) {
    $modCarried = [bool]$m.carriedForward -or [bool](@($m.scenarios | Where-Object { [bool]$_.PSObject.Properties['carriedForward']?.Value }).Count)
    foreach ($s in $m.scenarios) { [ordered]@{ module = $m.name; n = $s.name; rps = $s.rps; p95 = $s.p95Ms; p99 = $s.p99Ms; err = $s.errorRate; carried = $modCarried } }
}
[ordered]@{ asOf = (ConvertTo-IsoUtc $load.timestamp); runId = "$($load.runId)"; sha = "$($load.sha)"; url = "$base/load-tests/dashboard/"; overall = $load.overall; scenarios = @($sc) } |
    ConvertTo-Json -Depth 6 -Compress | Set-Content -Encoding utf8 -LiteralPath (Join-Path $out 'loadtests.json')

"coverage $($cov.timestamp) overall $($cov.overall.coverage)"
"mutations $($mut.timestamp) score $($mut.overall.score)"
"benchmarks $($ben.timestamp) methods $($ben.overall.totalMethods) modules $($ben.overall.totalModules) regressions $($ben.overall.regressionCount) unstable $($ben.overall.unstableMethods) noResults $(@($mods | Where-Object methods -eq 0).Count)"
"loadtests $($load.timestamp) scenarios $($load.overall.totalScenarios) passing $($load.overall.passingScenarios) rps-distinct $((@($sc | ForEach-Object rps) | Sort-Object -Unique) -join ',')"
