# tools/ai/issues/check-feature-plans-selftest.ps1 [-Script <path>] (#5004)
#
# Runs check-feature-plans.ps1 (or the script named by -Script) in a child session with gh replaced by a stub, so nothing
# touches GitHub. Asserts: a [FEATURE] whose direct parent has a plan on main or an open plan PR is accepted and reported
# "via parent"; a child of an unplanned parent, a child whose parent lookup fails and an issue without a parent stay
# MISSING (the failure with its reason); an issue with its own plan is accepted without a parent lookup; the parent of
# one parent is looked up once.
# Exit code: 0 when every assertion passes, 1 otherwise.

param([string]$Script = (Join-Path $PSScriptRoot 'check-feature-plans.ps1'))

$ErrorActionPreference = 'Stop'
$tmp = Join-Path ([IO.Path]::GetTempPath()) ("cfp-selftest-" + [guid]::NewGuid().ToString('N').Substring(0, 8))
New-Item -ItemType Directory -Force $tmp | Out-Null
$log = Join-Path $tmp 'gh.log'
$failures = [System.Collections.Generic.List[string]]::new()
function Assert-That([string]$Name, [bool]$Condition, [string]$Detail = '') {
    if ($Condition) { Write-Host "PASS  $Name" } else { Write-Host "FAIL  $Name $Detail"; $failures.Add($Name) }
}

# Issues: 101 and 107 children of 90 (plan on main); 102 child of 91 (no plan); 103 parent lookup fails; 104 no parent;
# 105 has its own plan on main; 106 child of 92 (open plan PR); 108 child of 91 whose parent is not a [FEATURE] (plan on 93).
Set-Content -LiteralPath (Join-Path $tmp 'gh-stub.ps1') -Encoding utf8 @'
Add-Content -LiteralPath $env:CFP_LOG -Value ('gh ' + ($args -join ' '))
$path = $args[1]
function Emit-Json($o) { ConvertTo-Json -InputObject $o -Depth 6; exit 0 }
if ($path -like '*issues?state=open*') {
    $all = foreach ($n in 101..108) { @{ number = $n; title = "[FEATURE] Feature $n"; created_at = '2026-12-01T00:00:00Z' } }
    $all += @{ number = 200; title = 'A pull request'; created_at = '2026-12-01T00:00:00Z'; pull_request = @{ url = 'x' } }
    Emit-Json @(, $all)
}
if ($path -like '*pulls?state=open*') { Emit-Json @(, @(@{ number = 900 })) }
if ($path -like '*pulls/900/files*') { Emit-Json @(, @(@{ filename = 'docs/plans/x-implementation-plan-92.md' })) }
if ($path -like '*git/trees/*') {
    Emit-Json @{ truncated = $false; tree = @(
        @{ path = 'docs/plans/a-implementation-plan-90.md' }, @{ path = 'docs/plans/b-implementation-plan-105.md' },
        @{ path = 'docs/plans/c-implementation-plan-93.md' }) }
}
if ($path -match 'issues/(\d+)/parent$') {
    $map = @{ 101 = 90; 107 = 90; 102 = 91; 106 = 92; 108 = 93 }
    $n = [int]$Matches[1]
    if ($n -eq 103) { 'gh: Internal Server Error (HTTP 500)'; $global:LASTEXITCODE = 1; exit 1 }
    if ($map.ContainsKey($n)) { Emit-Json @{ number = $map[$n]; title = 'Parent' } }
    'gh: Not Found (HTTP 404)'; $global:LASTEXITCODE = 1; exit 1
}
exit 0
'@

function Invoke-Check {
    if (Test-Path $log) { Remove-Item $log -Force }
    $env:CFP_LOG = $log
    $cmd = "function gh { & '$tmp\gh-stub.ps1' @args }; & '$Script' -Since 2026-11-24; exit `$LASTEXITCODE"
    $out = & pwsh -NoProfile -Command $cmd 2>&1 | ForEach-Object { "$_" }
    $code = $LASTEXITCODE
    $calls = @(if (Test-Path $log) { Get-Content $log })
    return @{ Exit = $code; Text = ($out -join "`n"); Lines = @($out); Calls = $calls }
}
function Get-Row($r, [int]$Issue) { @($r.Lines | Where-Object { $_ -match "^\s*$Issue\s" }) -join ' ' }

try {
    $r = Invoke-Check
    $t = $r.Text
    $row101 = Get-Row $r 101; $row102 = Get-Row $r 102; $row103 = Get-Row $r 103; $row104 = Get-Row $r 104
    $row105 = Get-Row $r 105; $row106 = Get-Row $r 106; $row107 = Get-Row $r 107; $row108 = Get-Row $r 108

    Assert-That 'child of a parent with a plan on main is accepted via the parent' ($row101 -match 'via parent #90' -and $row101 -notmatch 'MISSING') $t
    Assert-That 'child of a parent with an open plan PR is accepted via the parent' ($row106 -match 'via parent #92' -and $row106 -match 'plan PR #900') $t
    Assert-That 'the parent is looked up by its number whatever its type (#108 -> #93)' ($row108 -match 'via parent #93') $t
    Assert-That 'child of an unplanned parent is MISSING and names the parent' ($row102 -match 'MISSING' -and $row102 -match 'parent #91 has no plan') $t
    Assert-That 'a failed parent lookup is MISSING with the reason (fail closed)' ($row103 -match 'MISSING' -and $row103 -match 'parent lookup failed') $t
    Assert-That 'an issue without a parent is MISSING' ($row104 -match 'MISSING' -and $row104 -match 'no parent') $t
    Assert-That 'an issue with its own plan is accepted' ($row105 -match 'plan on main' -and $row105 -notmatch 'via parent') $t
    Assert-That 'an issue with its own plan makes no parent lookup' (@($r.Calls | Where-Object { $_ -like '*issues/105/parent*' }).Count -eq 0) ($r.Calls -join ' | ')
    Assert-That 'a parent lookup is made once per issue' (@($r.Calls | Where-Object { $_ -like '*issues/101/parent*' }).Count -eq 1) ($r.Calls -join ' | ')
    Assert-That 'every parent lookup is a REST GET' (@($r.Calls | Where-Object { $_ -like '*issues/*/parent*' -and $_ -notlike 'gh api repos/*' }).Count -eq 0 -and @($r.Calls | Where-Object { $_ -match 'graphql' }).Count -eq 0) ($r.Calls -join ' | ')
    Assert-That 'exit 1 while a missing plan is older than the grace period' ($r.Exit -eq 1 -and $t -match 'FAIL - no plan' -and $t -match '#102' -and $t -match '#103' -and $t -match '#104' -and $t -notmatch 'FAIL[^\n]*#101') $t
    Assert-That 'the summary counts exactly three issues without a plan' ($t -match '3 without plan') $t
}
finally {
    $env:CFP_LOG = $null
    Remove-Item -LiteralPath $tmp -Recurse -Force -ErrorAction SilentlyContinue
}

if ($failures.Count -gt 0) { Write-Host "`n$($failures.Count) assertion(s) failed."; exit 1 }
Write-Host "`nAll check-feature-plans assertions passed."
exit 0
