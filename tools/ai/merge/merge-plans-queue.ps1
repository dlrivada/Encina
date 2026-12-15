<#
.SYNOPSIS
    Merges the reviewed plans-only pull requests of a queue file without updating them with main (orchestrator only).
.DESCRIPTION
    A line is "pr:headPrefix". A PR merges only when its head still matches, every file is under docs/plans/, no
    check failed or is pending, ci-result is green and Analyze is green or skipped, it is not an external fork and
    it has no unresolved review thread. The queue is re-read on every pass. -Once makes one pass and exits.
.EXAMPLE
    pwsh -NoProfile -File tools/ai/merge/merge-plans-queue.ps1 -Queue artifacts/merge/plans.txt -StateFile artifacts/merge/plans-state.json -Once -WhatIf
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Queue,
    [Parameter(Mandatory)][string]$StateFile,
    [string]$Log,
    [string]$Repository,
    [string]$BaseBranch = 'main',
    [int]$MaxMinutes = 600,
    [int]$PollSeconds = 120,
    [switch]$Once,
    [switch]$RetryStopped,
    [switch]$WhatIf
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '_merge-lib.ps1')
$ctx = New-MergeContext -Repository $Repository -StateFile $StateFile -Log $Log -BaseBranch $BaseBranch -WhatIf:$WhatIf
Assert-MergeAllowed $ctx $PSScriptRoot
Initialize-MergeState $ctx -Context 'plans'
$end = (& $ctx.Now).AddMinutes($MaxMinutes)
do {
    Invoke-PlansQueuePass $ctx $Queue -RetryStopped:$RetryStopped
    if ($Once -or $WhatIf) { break }
    Wait-Merge $ctx $PollSeconds
} while ((& $ctx.Now) -lt $end)
Close-MergeState $ctx -TimedOut:(-not $Once -and -not $WhatIf -and (& $ctx.Now) -ge $end)
