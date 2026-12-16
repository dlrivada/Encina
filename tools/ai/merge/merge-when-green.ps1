<#
.SYNOPSIS
    Merges one pull request when every check on its reviewed head is green (orchestrator only).
.DESCRIPTION
    Waits for checks, updates the branch with main only when that keeps the review valid, never merges over an
    unresolved review thread, an external fork, a moved head or an unreadable GitHub answer. The squash merge is
    pinned to -Sha. -WhatIf evaluates once and prints the decision; it performs no write. See README.md.
.EXAMPLE
    pwsh -NoProfile -File tools/ai/merge/merge-when-green.ps1 -Pr 5177 -Sha <40 hex> -WhatIf
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][int]$Pr,
    [Parameter(Mandatory)][ValidatePattern('^[0-9a-f]{40}$')][string]$Sha,
    [int]$MaxMinutes = 120,
    [int]$PollSeconds = 60,
    [string]$Repository,
    [string]$StateFile,
    [string]$Log,
    [string]$BaseBranch = 'main',
    [string[]]$AllowedOnMain = @('docs/plans/*'),
    [switch]$WhatIf
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '_merge-lib.ps1')
$ctx = New-MergeContext -Repository $Repository -StateFile $StateFile -Log $Log -BaseBranch $BaseBranch -AllowedOnMain $AllowedOnMain -WhatIf:$WhatIf
Assert-MergeAllowed $ctx $PSScriptRoot
Initialize-MergeState $ctx -Context 'wg'
Set-MergeItem $ctx $Pr $Sha 'running'
$r = Invoke-MergeWhenGreen $ctx $Pr $Sha -MaxMinutes $MaxMinutes -PollSeconds $PollSeconds
Write-MergeLog $ctx "RESULT $Pr $($r.Outcome): $($r.Reason)"
$state = switch ($r.Outcome) { 'Merged' { 'merged' } 'Closed' { 'closed' } 'Stopped' { 'stopped' } 'TimedOut' { 'stopped' } default { 'queued' } }
Set-MergeItem $ctx $Pr $r.Sha $state
Close-MergeState $ctx
exit $(if ($r.Outcome -in 'Merged', 'WouldMerge') { 0 } else { 1 })
