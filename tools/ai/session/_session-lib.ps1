# Shared helpers of the session-cycle scripts (#5168). Dot-source it: . "$PSScriptRoot\_session-lib.ps1".
# Read-only helpers: git state parsing and the pull request lookup (REST only, never GraphQL).

function Invoke-GitText {
    # Runs git in $Path and returns @{ Exit; Out } where Out is the trimmed text of stdout and stderr.
    param([Parameter(Mandatory)][string]$Path, [Parameter(Mandatory)][string[]]$GitArgs)
    $out = & git -C $Path @GitArgs 2>&1
    $code = $LASTEXITCODE
    [pscustomobject]@{ Exit = $code; Out = (($out | ForEach-Object { "$_" }) -join "`n").Trim() }
}

function ConvertTo-NormalPath {
    param([Parameter(Mandatory)][string]$Path)
    return [System.IO.Path]::GetFullPath($Path).TrimEnd('\', '/')
}

function Test-InsideClaudeWorktrees {
    # True when $Path is, or is below, a ".claude/worktrees" folder (any depth of prefix).
    param([Parameter(Mandatory)][string]$Path)
    $p = (ConvertTo-NormalPath $Path) -replace '\\', '/'
    return ($p -match '(?i)/\.claude/worktrees(/|$)')
}

function Get-GitWorktrees {
    # Parses "git worktree list --porcelain". Returns one object per worktree; the first is the main checkout.
    param([Parameter(Mandatory)][string]$Root)
    $r = Invoke-GitText -Path $Root -GitArgs @('worktree', 'list', '--porcelain')
    if ($r.Exit -ne 0) { throw "git worktree list failed: $($r.Out)" }
    $items = @()
    $cur = $null
    foreach ($line in ($r.Out -split "`n")) {
        $line = $line.TrimEnd("`r")
        if ($line -like 'worktree *') {
            if ($cur) { $items += $cur }
            $cur = [pscustomobject]@{
                Path = ConvertTo-NormalPath ($line.Substring(9))
                Head = ''; Branch = $null; Detached = $false; Locked = $false; Bare = $false; Main = ($items.Count -eq 0)
            }
        }
        elseif ($null -eq $cur) { continue }
        elseif ($line -like 'HEAD *') { $cur.Head = $line.Substring(5) }
        elseif ($line -like 'branch refs/heads/*') { $cur.Branch = $line.Substring('branch refs/heads/'.Length) }
        elseif ($line -eq 'detached') { $cur.Detached = $true }
        elseif ($line -eq 'bare') { $cur.Bare = $true }
        elseif ($line -eq 'locked' -or $line -like 'locked *') { $cur.Locked = $true }
    }
    if ($cur) { $items += $cur }
    return $items
}

function Get-PullRequestsOfBranch {
    # REST lookup: GET repos/<repo>/pulls?head=<owner>:<branch>&state=all. Returns @{ Ok; Prs; Error }.
    # With -FixtureFile (self-test) the answer comes from a JSON map branch -> [pulls] or the string "error".
    param(
        [Parameter(Mandatory)][string]$Repo,
        [Parameter(Mandatory)][string]$Branch,
        [string]$FixtureFile
    )
    if ($FixtureFile) {
        $map = Get-Content -LiteralPath $FixtureFile -Raw | ConvertFrom-Json -AsHashtable
        if (-not $map.ContainsKey($Branch)) { return [pscustomobject]@{ Ok = $true; Prs = @(); Error = '' } }
        $v = $map[$Branch]
        if ($v -is [string]) { return [pscustomobject]@{ Ok = $false; Prs = @(); Error = "fixture: $v" } }
        return [pscustomobject]@{ Ok = $true; Prs = @($v); Error = '' }
    }
    $owner = ($Repo -split '/')[0]
    $json = & gh api -X GET "repos/$Repo/pulls" -f "head=${owner}:$Branch" -f state=all -f per_page=100 2>&1
    if ($LASTEXITCODE -ne 0) {
        return [pscustomobject]@{ Ok = $false; Prs = @(); Error = (($json | ForEach-Object { "$_" }) -join ' ') }
    }
    try {
        $prs = @(($json -join "`n") | ConvertFrom-Json -AsHashtable)
        return [pscustomobject]@{ Ok = $true; Prs = $prs; Error = '' }
    }
    catch {
        return [pscustomobject]@{ Ok = $false; Prs = @(); Error = "unparsable response: $($_.Exception.GetType().Name)" }
    }
}
