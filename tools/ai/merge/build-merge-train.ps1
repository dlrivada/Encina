<#
.SYNOPSIS
    Builds a merge-train branch: origin/main plus every reviewed PR head, in order, in its own worktree.
.DESCRIPTION
    -Items is "pr:headPrefix,pr:headPrefix". A PR that is an external fork, whose head is not the reviewed one or
    that does not merge cleanly is left out. Pushes nothing; main and the PR branches are not touched. -WhatIf
    creates no worktree and merges nothing; it prints what would be built.
.EXAMPLE
    pwsh -NoProfile -File tools/ai/merge/build-merge-train.ps1 -Name train-1 -Items '5159:a1b2c3d4e,5177:f6e5d4c3b' -WhatIf
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Name,
    [Parameter(Mandatory)][string]$Items,
    [string]$WorktreeRoot,
    [string]$Repository,
    [string]$BaseBranch = 'main',
    [string]$Log,
    [switch]$WhatIf
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '_merge-lib.ps1')
$ctx = New-MergeContext -Repository $Repository -Log $Log -BaseBranch $BaseBranch -WhatIf:$WhatIf
Assert-MergeAllowed $ctx $PSScriptRoot
$r = Invoke-BuildTrain $ctx -Name $Name -Items $Items -WorktreeRoot $WorktreeRoot
Write-MergeLog $ctx "train worktree $($r.Worktree): in [$($r.In -join ', ')] out [$($r.Out -join ', ')]"
exit $(if ($r.Out.Count -gt 0) { 1 } else { 0 })
