# Self-test of the hook corpus runner (#5164): a stub hook and small corpora prove that the runner reports PASS,
# FAIL, XFAIL, XPASS and malformed rows and sets its exit code the way its header says. It never reads the real
# corpus or the real hooks.
#
# Usage: pwsh -NoProfile -File <repo>/.claude/hooks/tests/corpus/Test-HookCorpus.selftest.ps1   (exit 1 on a failed check)

$ErrorActionPreference = 'Stop'
$runner = Join-Path (Split-Path -Parent $PSScriptRoot) 'Test-HookCorpus.ps1'
$work = Join-Path ([IO.Path]::GetTempPath()) "encina-hook-corpus-selftest-$PID"
$stubHooks = Join-Path $work 'hooks'
New-Item -ItemType Directory -Force $stubHooks | Out-Null

# The stub denies (exit 2) a payload that contains DENYME and says so on stderr; anything else is allowed.
Set-Content -LiteralPath (Join-Path $stubHooks 'stub.ps1') -Value @'
$text = [Console]::In.ReadToEnd()
if ($text -match 'STDERRME') { [Console]::Error.WriteLine('internal error'); exit 0 }
if ($text -match 'BUDGETME') { [Console]::Error.WriteLine('Blocked: stub analysis budget exceeded'); exit 2 }
if ($text -match 'DENYME') { [Console]::Error.WriteLine('Blocked: use tools/ai/gh-post.ps1 instead'); exit 2 }
exit 0
'@

function New-Row([string]$Id, [string]$Command, [string]$Expect, $Pending = $null, [string[]]$Contains = $null, [string[]]$Excludes = $null) {
    $row = [ordered]@{ id = $Id; hook = 'stub.ps1'; agent = 'orchestrator'; tool = 'PowerShell'; command = $Command; expect = $Expect; source = '#1'; pending = $Pending; note = 'self-test row' }
    if (-not $Contains -and $Expect -eq 'deny' -and -not $Pending) { $Contains = @('Blocked') }
    if ($Contains) { $row.messageContains = $Contains }
    if ($Excludes) { $row.messageExcludes = $Excludes }
    return [pscustomobject]$row
}

$script:failures = 0
function Assert-Run([string]$Name, $Rows, [int]$ExpectedExit, [string[]]$Patterns) {
    $path = Join-Path $work (($Name -replace '\W', '-') + '.json')
    [IO.File]::WriteAllText($path, (@{ version = 1; rows = @($Rows) } | ConvertTo-Json -Depth 6), [Text.UTF8Encoding]::new($false))
    $output = (& pwsh -NoProfile -File $runner -CorpusPath $path -HooksPath $stubHooks 2>&1 | Out-String)
    $exit = $LASTEXITCODE
    $problems = @()
    if ($exit -ne $ExpectedExit) { $problems += "exit $exit, expected $ExpectedExit" }
    foreach ($pattern in $Patterns) { if ($output -notmatch $pattern) { $problems += "output lacks /$pattern/" } }
    if ($problems) { $script:failures++; "FAIL $Name`: $($problems -join '; ')`n$output" } else { "PASS $Name" }
}

try {
Assert-Run 'allow, deny and a still-failing pending row exit 0' @(
    (New-Row 'allow-row' 'ok' 'allow'),
    (New-Row 'deny-row' 'DENYME' 'deny'),
    (New-Row 'pending-failing' 'ok' 'deny' '#42')
) 0 @('PASS\s+allow-row', 'PASS\s+deny-row', 'XFAIL\s+pending-failing', '2 PASS, 0 FAIL, 1 XFAIL, 0 XPASS, 0 malformed')

Assert-Run 'a pending row that now passes is XPASS and fails the run' @(
    (New-Row 'allow-row' 'ok' 'allow'),
    (New-Row 'pending-fixed' 'DENYME' 'deny' '#42')
) 1 @('XPASS\s+pending-fixed', 'delete pending')

Assert-Run 'a wrong expectation without pending is FAIL' @(
    (New-Row 'wrong-expectation' 'ok' 'deny')
) 1 @('FAIL\s+wrong-expectation', 'exit 0, expected 2')

Assert-Run 'messageContains is checked' @(
    (New-Row 'message-present' 'DENYME' 'deny' $null @('gh-post.ps1') @('Haiku')),
    (New-Row 'message-missing' 'DENYME' 'deny' $null @('no-such-text')),
    (New-Row 'message-excluded' 'DENYME' 'deny' $null $null @('gh-post'))
) 1 @('PASS\s+message-present', "FAIL\s+message-missing: message lacks 'no-such-text'", "FAIL\s+message-excluded: message contains 'gh-post'")

Assert-Run 'a malformed row is reported with its id and fails the run' @(
    (New-Row 'good-row' 'ok' 'allow'),
    (New-Row 'bad-expect' 'ok' 'maybe'),
    (New-Row 'bad-pending' 'ok' 'allow' 'soon'),
    (New-Row 'follow-up-pending' 'ok' 'allow' 'follow-up'),
    (New-Row 'good-row' 'ok' 'allow')
) 1 @('MALFORMED bad-expect', "'expect' must be", 'MALFORMED bad-pending', "'pending' must be", 'MALFORMED follow-up-pending', "MALFORMED good-row.*duplicate id", '1 PASS')

Assert-Run 'a row that crashes in the runner is a FAIL, not a lost row' @(
    (New-Row 'good-row' 'ok' 'allow'),
    ([pscustomobject]@{ id = 'crash-row'; hook = 'stub.ps1'; agent = 'orchestrator'; tool = 'PowerShell'; command = 'ok'; files = [pscustomobject]@{ '{work}\a|b?.txt' = 'x' }; expect = 'allow'; source = '#1'; pending = $null; note = 'self-test row' })
) 1 @('FAIL\s+crash-row: runner error', 'PASS\s+good-row')

Assert-Run 'stderr on an allow fails the row' @(
    (New-Row 'alive' 'DENYME' 'deny'),
    (New-Row 'crashed-allow' 'STDERRME' 'allow')
) 1 @('FAIL\s+crashed-allow: stderr output on an allow', 'PASS\s+alive')

Assert-Run 'a budget denial is not an accepted reason' @(
    (New-Row 'alive' 'DENYME' 'deny'),
    (New-Row 'budget-deny' 'BUDGETME' 'deny' $null @('Blocked'))
) 1 @('FAIL\s+budget-deny: denied by the analysis budget')

Assert-Run 'a non-pending deny row without messageContains is malformed' @(
    ([pscustomobject][ordered]@{ id = 'no-reason'; hook = 'stub.ps1'; agent = 'orchestrator'; tool = 'PowerShell'; command = 'DENYME'; expect = 'deny'; source = '#1'; pending = $null; note = 'self-test row' })
) 1 @('MALFORMED no-reason', 'needs .messageContains')

Assert-Run 'a files key outside {work} is malformed' @(
    (New-Row 'alive' 'DENYME' 'deny'),
    ([pscustomobject][ordered]@{ id = 'escape'; hook = 'stub.ps1'; agent = 'orchestrator'; tool = 'PowerShell'; command = 'ok'; files = [pscustomobject]@{ 'C:\Windows\Temp\x.txt' = 'x' }; expect = 'allow'; source = '#1'; pending = $null; note = 'self-test row' })
) 1 @('MALFORMED escape', 'must start with \{work\}')

Assert-Run 'a hook with no passing non-pending deny row fails the liveness check' @(
    (New-Row 'allow-only' 'ok' 'allow')
) 1 @('FAIL\s+\(liveness stub\.ps1\)')

$measurePath = Join-Path $work 'measure.json'
[IO.File]::WriteAllText($measurePath, (@{ version = 1; rows = @((New-Row 'alive' 'DENYME' 'deny')) } | ConvertTo-Json -Depth 6), [Text.UTF8Encoding]::new($false))
$measureOutput = (& pwsh -NoProfile -File $runner -CorpusPath $measurePath -HooksPath $stubHooks -MeasurePending 2>&1 | Out-String)
if ($LASTEXITCODE -eq 1 -and $measureOutput -match 'NOT FOR CI') { 'PASS -MeasurePending always exits 1 and says it is not for CI' } else { $script:failures++; "FAIL -MeasurePending: exit $LASTEXITCODE`n$measureOutput" }

Assert-Run 'an empty corpus fails the run' @() 1 @('no row was run')

}
finally {
    Remove-Item -Recurse -Force $work -ErrorAction SilentlyContinue
}
if ($script:failures -gt 0) { "$script:failures self-test check(s) failed"; exit 1 }
'All hook corpus runner self-test checks passed'
exit 0
