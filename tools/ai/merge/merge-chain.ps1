<#
.SYNOPSIS
    The live merge chain: merges the "pr:headPrefix" lines of a queue file one after another (orchestrator only).
.DESCRIPTION
    The queue file is re-read on every pass, so lines can be added or reordered while it runs; '#' starts a comment.
    A line whose PR head no longer starts with the prefix is skipped, never merged. Progress is kept in -StateFile;
    starting again with the same file resumes and repeats nothing. -Status reports whether a run is alive.
    -PlansQueue is a second queue of plans-only PRs that is processed after each PR and while the main queue is empty.
.EXAMPLE
    pwsh -NoProfile -File tools/ai/merge/merge-chain.ps1 -Queue artifacts/merge/queue.txt -StateFile artifacts/merge/chain-state.json -Log artifacts/merge/chain.log
.EXAMPLE
    pwsh -NoProfile -File tools/ai/merge/merge-chain.ps1 -StateFile artifacts/merge/chain-state.json -Status
#>
[CmdletBinding()]
param(
    [string]$Queue,
    [string]$PlansQueue,
    [Parameter(Mandatory)][string]$StateFile,
    [string]$Log,
    [string]$Repository,
    [string]$BaseBranch = 'main',
    [string[]]$AllowedOnMain = @('docs/plans/*'),
    [int]$MaxMinutes = 840,
    [int]$PollSeconds = 120,
    [switch]$ExitWhenEmpty,
    [switch]$RetryStopped,
    [switch]$Status,
    [switch]$WhatIf
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '_merge-lib.ps1')
if ($Status) {
    $s = Get-MergeStatus $StateFile
    "$($s.Status) (heartbeat age: $($s.HeartbeatAgeMinutes) min)"
    $s.Items | Format-Table pr, head, state, atUtc | Out-String
    exit $(if ($s.Status -eq 'dead run') { 2 } else { 0 })
}
if (-not $Queue) { throw '-Queue is required unless -Status is given.' }
$ctx = New-MergeContext -Repository $Repository -StateFile $StateFile -Log $Log -BaseBranch $BaseBranch -AllowedOnMain $AllowedOnMain -WhatIf:$WhatIf
Assert-MergeAllowed $ctx $PSScriptRoot
Invoke-MergeChain $ctx -Queue $Queue -PlansQueue $PlansQueue -MaxMinutes $MaxMinutes -PollSeconds $PollSeconds -ExitWhenEmpty:$ExitWhenEmpty -RetryStopped:$RetryStopped
