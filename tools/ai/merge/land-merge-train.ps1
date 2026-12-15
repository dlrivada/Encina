<#
.SYNOPSIS
    Lands a merge train: merges its PRs one after another without repeating their CI (orchestrator only).
.DESCRIPTION
    Merges only if the train's CI run (-RunId) succeeded on the train head, main moved only in -AllowedOnMain since
    -Base, and every PR still has its reviewed head, is in the train, is green and has no unresolved review thread.
    At the end main's tree must equal the train's tree apart from -AllowedOnMain. Resumable through -StateFile: the
    PRs already merged are skipped. -WhatIf runs every check and prints what it would merge; it merges nothing.
.EXAMPLE
    pwsh -NoProfile -File tools/ai/merge/land-merge-train.ps1 -Name train-1 -RunId 123 -Base <sha> -Items '5159:a1b2c3d4e' -StateFile artifacts/merge/land-state.json -WhatIf
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Name,
    [Parameter(Mandatory)][long]$RunId,
    [Parameter(Mandatory)][string]$Base,
    [Parameter(Mandatory)][string]$Items,
    [Parameter(Mandatory)][string]$StateFile,
    [string]$Log,
    [string]$Repository,
    [string]$BaseBranch = 'main',
    [string[]]$AllowedOnMain = @('docs/plans/*'),
    [switch]$WhatIf
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '_merge-lib.ps1')
$ctx = New-MergeContext -Repository $Repository -StateFile $StateFile -Log $Log -BaseBranch $BaseBranch -AllowedOnMain $AllowedOnMain -WhatIf:$WhatIf
Assert-MergeAllowed $ctx $PSScriptRoot
$ok = Invoke-LandTrain $ctx -Name $Name -RunId $RunId -Base $Base -Items $Items
exit $(if ($ok -eq $true) { 0 } else { 1 })
