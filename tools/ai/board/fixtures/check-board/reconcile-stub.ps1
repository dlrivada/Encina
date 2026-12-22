# Stand-in for reconcile-board.ps1 -DryRun in the check-board self-test: prints the DRIFT lines found in
# <CurrentDir>/drift.txt (when the file exists) and the same summary line as the real script. No gh, no git.
param([string]$CurrentDir, [string]$Versions, [string]$Repo, [switch]$DryRun)
$drift = @()
$file = Join-Path $CurrentDir 'drift.txt'
if (Test-Path -LiteralPath $file) { $drift = @(Get-Content -LiteralPath $file | Where-Object { $_ }) }
$drift
"DRY-RUN: $($drift.Count) documents drift (0 would be skipped), nothing written"
