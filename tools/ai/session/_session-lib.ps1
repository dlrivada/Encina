# Shared helpers of the session-cycle scripts (#5168). Dot-source it: . "$PSScriptRoot\_session-lib.ps1".
# Helpers: git state parsing and the pull request read (the whole repository once through GraphQL, 100 per
# page, plus one fresh GraphQL call per pull request before a removal).

function Clear-GitLocalEnv {
    # Removes the repository-local git environment variables (GIT_DIR, GIT_WORK_TREE, GIT_COMMON_DIR,
    # GIT_INDEX_FILE, ... as listed by "git rev-parse --local-env-vars") so "git -C <dir>" can never be
    # redirected to the invoking repository. Child processes inherit the cleaned environment. Returns the
    # removed variables for Restore-GitLocalEnv.
    $names = @(& git rev-parse --local-env-vars 2>$null | Where-Object { $_ })
    if ($names.Count -eq 0) { $names = @('GIT_DIR', 'GIT_WORK_TREE', 'GIT_COMMON_DIR', 'GIT_INDEX_FILE', 'GIT_OBJECT_DIRECTORY', 'GIT_ALTERNATE_OBJECT_DIRECTORIES', 'GIT_PREFIX', 'GIT_NAMESPACE', 'GIT_CEILING_DIRECTORIES') }
    $saved = @{}
    foreach ($n in $names) {
        $v = [Environment]::GetEnvironmentVariable($n)
        # Remove-Item, not SetEnvironmentVariable($n, $null): PowerShell turns that $null into '' and git then
        # reads GIT_DIR='' instead of an unset variable.
        if (-not [string]::IsNullOrEmpty($v)) { $saved[$n] = $v; Remove-Item -LiteralPath "Env:\$n" -ErrorAction SilentlyContinue }
    }
    return $saved
}

function Restore-GitLocalEnv {
    param([hashtable]$Saved)
    foreach ($n in $Saved.Keys) { [Environment]::SetEnvironmentVariable($n, $Saved[$n]) }
}

function Invoke-GitText {
    # Runs git in $Path and returns @{ Exit; Out } where Out is the trimmed text of stdout and stderr.
    # LC_ALL and LANGUAGE are C for the call and restored after it: git translates its messages with the system
    # language, and the reaper reads some of them (#5168).
    param([Parameter(Mandatory)][string]$Path, [Parameter(Mandatory)][AllowEmptyString()][string[]]$GitArgs)
    # GIT_OPTIONAL_LOCKS=0: a status call never rewrites the index, so the reaper never sees its own writes as
    # activity (the quiet period of the worktree check).
    $saved = @{}
    $set = @{ LC_ALL = 'C'; LANGUAGE = 'C'; GIT_OPTIONAL_LOCKS = '0' }
    foreach ($n in $set.Keys) {
        $saved[$n] = [Environment]::GetEnvironmentVariable($n)
        [Environment]::SetEnvironmentVariable($n, $set[$n])
    }
    try {
        $out = & git -C $Path @GitArgs 2>&1
        $code = $LASTEXITCODE
    }
    finally {
        foreach ($n in $saved.Keys) {
            # An unset variable is removed, never set to $null or '' (the same rule as Clear-GitLocalEnv).
            if ([string]::IsNullOrEmpty($saved[$n])) { Remove-Item -LiteralPath "Env:\$n" -ErrorAction SilentlyContinue }
            else { [Environment]::SetEnvironmentVariable($n, $saved[$n]) }
        }
    }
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

function Get-CheckedOutBranches {
    # Branch names checked out in any worktree, read from git now (never cached). $null when the list cannot be
    # read: the caller keeps the branch then.
    param([Parameter(Mandatory)][string]$Root)
    try { return @(Get-GitWorktrees -Root $Root | Where-Object { $_.Branch } | ForEach-Object { $_.Branch }) }
    catch { return $null }
}

function Get-PullRequestsOfBranch {
    # Pull requests of one branch, from the bulk index of Get-AllPullRequests. Returns @{ Ok; Prs; Error }.
    # With -FixtureFile (self-test) the answer comes from a JSON map branch -> [pulls] or the string "error".
    param(
        [Parameter(Mandatory)][string]$Repo,
        [Parameter(Mandatory)][string]$Branch,
        [string]$FixtureFile,
        $Index
    )
    if ($FixtureFile) {
        $map = Get-Content -LiteralPath $FixtureFile -Raw | ConvertFrom-Json -AsHashtable
        if (-not $map.ContainsKey($Branch)) { return [pscustomobject]@{ Ok = $true; Prs = @(); Error = '' } }
        $v = $map[$Branch]
        if ($v -is [string]) { return [pscustomobject]@{ Ok = $false; Prs = @(); Error = "fixture: $v" } }
        return [pscustomobject]@{ Ok = $true; Prs = @($v); Error = '' }
    }
    # Bulk mode: the answer comes from the index built once by Get-AllPullRequests. An incomplete index is
    # UNKNOWN for every branch (never "no PR").
    if (-not $Index -or -not $Index.Ok) {
        return [pscustomobject]@{ Ok = $false; Prs = @(); Error = $(if ($Index) { $Index.Error } else { 'no pull request index' }) }
    }
    $hit = $Index.Map[$Branch]
    return [pscustomobject]@{ Ok = $true; Prs = @($hit | Where-Object { $_ }); Error = '' }
}

$script:ApiCalls = 0

function ConvertTo-PrShape {
    # GraphQL node -> the REST-like shape the reaper decides on (state open|closed, merged_at, head.sha, base.ref).
    param($Node)
    @{
        number    = $Node.number
        state     = if ($Node.state -eq 'OPEN') { 'open' } else { 'closed' }
        merged_at = $Node.mergedAt
        head      = @{ sha = $Node.headRefOid; ref = $Node.headRefName }
        base      = @{ ref = $Node.baseRefName }
    }
}

function Get-GhGraphQlArgs {
    # The argument list of "gh api graphql". Strings go with -f (raw string); integers MUST go with -F (typed),
    # otherwise an Int! variable such as $number is sent as a string and GraphQL rejects the call.
    param([Parameter(Mandatory)][string]$Query, [hashtable]$Variables = @{})
    $ghArgs = @('api', 'graphql', '-f', "query=$Query")
    foreach ($k in ($Variables.Keys | Sort-Object)) {
        $v = $Variables[$k]
        $flag = if ($v -is [int] -or $v -is [long]) { '-F' } else { '-f' }
        $ghArgs += @($flag, "$k=$v")
    }
    return $ghArgs
}

function Invoke-GhGraphQl {
    # One GraphQL call with up to three attempts; counts every attempt. Returns the parsed "data" or throws.
    param([Parameter(Mandatory)][string]$Query, [hashtable]$Variables = @{})
    $last = ''
    for ($attempt = 1; $attempt -le 3; $attempt++) {
        $script:ApiCalls++
        $ghArgs = Get-GhGraphQlArgs -Query $Query -Variables $Variables
        $out = & gh @ghArgs 2>&1
        if ($LASTEXITCODE -eq 0) {
            try {
                $parsed = ($out -join "`n") | ConvertFrom-Json -AsHashtable
                if ($parsed.ContainsKey('errors') -and $parsed['errors']) { $last = 'graphql errors' }
                elseif ($parsed.ContainsKey('data')) { return $parsed['data'] }
                else { $last = 'no data in response' }
            }
            catch { $last = "unparsable response: $($_.Exception.GetType().Name)" }
        }
        else { $last = (($out | ForEach-Object { "$_" }) -join ' ') }
        if ($attempt -lt 3) { Start-Sleep -Seconds (2 * $attempt) }
    }
    throw $last
}

function Get-AllPullRequests {
    # Pages every pull request of the repository once (100 per page) and indexes the non-cross-repository
    # ones by head branch. Returns @{ Ok; Map; Total; Error; Calls }. Ok is false on any failed call, a page
    # with no nodes before the end, or fewer nodes than totalCount: the index is then UNKNOWN.
    # -PagesFixture (self-test): JSON array of pages { totalCount, hasNextPage, endCursor, nodes } instead of gh.
    param([Parameter(Mandatory)][string]$Repo, [string]$PagesFixture)
    $owner, $name = $Repo -split '/', 2
    $query = 'query($owner:String!,$name:String!,$cursor:String){repository(owner:$owner,name:$name){pullRequests(first:100,after:$cursor,orderBy:{field:CREATED_AT,direction:DESC}){totalCount pageInfo{hasNextPage endCursor} nodes{number state headRefName headRefOid baseRefName isCrossRepository mergedAt}}}}'
    $map = @{}
    $seen = 0
    $total = -1
    $cursor = $null
    $fixturePages = if ($PagesFixture) { @(Get-Content -LiteralPath $PagesFixture -Raw | ConvertFrom-Json -AsHashtable) } else { $null }
    $pageNo = 0
    try {
        while ($true) {
            if ($fixturePages) {
                if ($pageNo -ge $fixturePages.Count) { throw 'fixture ran out of pages' }
                $script:ApiCalls++
                $pr = $fixturePages[$pageNo]
            }
            else {
                $vars = @{ owner = $owner; name = $name }
                if ($cursor) { $vars['cursor'] = $cursor }
                $pr = (Invoke-GhGraphQl -Query $query -Variables $vars)['repository']['pullRequests']
            }
            $pageNo++
            $total = [int]$pr['totalCount']
            $nodes = @($pr['nodes'] | Where-Object { $_ })
            foreach ($n in $nodes) {
                $seen++
                if ($n['isCrossRepository']) { continue }
                $node = [pscustomobject]$n
                $b = $n['headRefName']
                if (-not $map.ContainsKey($b)) { $map[$b] = New-Object System.Collections.Generic.List[object] }
                $map[$b].Add((ConvertTo-PrShape $node))
            }
            if (-not $pr['pageInfo']['hasNextPage']) { break }
            if ($nodes.Count -eq 0) { throw 'empty page before the end' }
            $cursor = $pr['pageInfo']['endCursor']
        }
    }
    catch {
        return [pscustomobject]@{ Ok = $false; Map = @{}; Total = $total; Error = "pull request listing failed: $($_.Exception.Message)"; Calls = $script:ApiCalls }
    }
    if ($seen -lt $total) {
        return [pscustomobject]@{ Ok = $false; Map = @{}; Total = $total; Error = "short listing: $seen of $total pull requests"; Calls = $script:ApiCalls }
    }
    return [pscustomobject]@{ Ok = $true; Map = $map; Total = $total; Error = ''; Calls = $script:ApiCalls }
}

function Get-FreshPullRequest {
    # One fresh call for one pull request, right before a removal. Returns the REST-like shape or $null on any
    # failure (the caller keeps the branch). -PagesFixture (self-test) reads the same fixture pages instead.
    param([Parameter(Mandatory)][string]$Repo, [Parameter(Mandatory)][int]$Number, [string]$PagesFixture)
    try {
        if ($PagesFixture) {
            $script:ApiCalls++
            foreach ($p in @(Get-Content -LiteralPath $PagesFixture -Raw | ConvertFrom-Json -AsHashtable)) {
                foreach ($n in @($p['nodes'])) { if ($n['number'] -eq $Number) { return (ConvertTo-PrShape ([pscustomobject]$n)) } }
            }
            return $null
        }
        $owner, $name = $Repo -split '/', 2
        $q = 'query($owner:String!,$name:String!,$number:Int!){repository(owner:$owner,name:$name){pullRequest(number:$number){number state headRefName headRefOid baseRefName isCrossRepository mergedAt}}}'
        $d = Invoke-GhGraphQl -Query $q -Variables @{ owner = $owner; name = $name; number = $Number }
        $n = $d['repository']['pullRequest']
        if (-not $n) { return $null }
        return (ConvertTo-PrShape ([pscustomobject]$n))
    }
    catch { return $null }
}
