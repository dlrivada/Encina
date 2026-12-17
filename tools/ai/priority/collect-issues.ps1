# tools/ai/priority/collect-issues.ps1 (#1552, #5040)
#
# Keeps artifacts/priority/issues.json, the cache of every OPEN issue of dlrivada/Encina read through gh's
# GraphQL API: one entry per issue with number, title, labels, milestone, createdAt, updatedAt, body, and
# 'dependents' — the numbers of OTHER open issues whose body references this issue with a dependency keyword
# ("blocked by", "depends on", "requires", "after", "needs", "part of" + #n).
#
# Incremental by default (#5040). When the cache has collectWatermarkUtc (the time the previous collection
# started) and every record has updatedAt, it reads the full nodes of the open issues updated since the
# watermark minus 5 minutes, the numbers of the issues closed since then and the numbers of all open issues.
# Changed or new issues replace or join the cache, closed issues and issues no longer open (deleted or
# transferred) leave it, the rest is kept as it is, and dependents are recomputed from the merged bodies.
# Without such a cache (the first run after #5040), or with -FullCollect (the repair path), every open issue
# is read in full. Every gh call goes through Invoke-PriorityGh, so the text is decoded as UTF-8 whatever the
# console code page (#2377). issues.json is written through a temp file and a rename.
#
# Usage: pwsh -NoProfile -File tools/ai/priority/collect-issues.ps1 [-Out <file>] [-Repo owner/name] [-PageSize 100] [-FullCollect]

param(
    [string]$Out = (Join-Path (git rev-parse --show-toplevel) 'artifacts/priority/issues.json'),
    [string]$Repo = 'dlrivada/Encina',
    [int]$PageSize = 100,
    [switch]$FullCollect
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '_priority-lib.ps1')
. (Join-Path $PSScriptRoot '..\gh-quota.ps1')

function Invoke-PriorityIssuesQuery {
    <#
        .SYNOPSIS
        Reads one issue list through gh's GraphQL API, paged. Test-Priority.ps1 runs it for real with only Invoke-PriorityGh and the quota helpers stubbed (#5113). Kinds:
        open-full (every open issue, full nodes), open-since (open issues updated since $Since, full nodes),
        closed-since (numbers of the issues closed since $Since), open-numbers (numbers of every open issue).
    #>
    param(
        [Parameter(Mandatory)][ValidateSet('open-full', 'open-since', 'closed-since', 'open-numbers')][string]$Kind,
        [Parameter(Mandatory)][string]$Owner,
        [Parameter(Mandatory)][string]$Name,
        [string]$Since,
        [int]$PageSize = 100
    )
    $state = if ($Kind -eq 'closed-since') { 'CLOSED' } else { 'OPEN' }
    $filter = if ($Kind -in 'open-since', 'closed-since') { ', filterBy: {since: $since}' } else { '' }
    $sinceVariable = if ($filter) { ', $since: DateTime' } else { '' }
    $fields = if ($Kind -in 'open-full', 'open-since') { 'number title createdAt updatedAt body milestone { title } labels(first: 30) { nodes { name } }' } else { 'number' }
    $query = "query(`$owner: String!, `$name: String!, `$pageSize: Int!, `$cursor: String$sinceVariable) { repository(owner: `$owner, name: `$name) { issues(states: $state, first: `$pageSize, after: `$cursor, orderBy: {field: CREATED_AT, direction: ASC}$filter) { pageInfo { hasNextPage endCursor } nodes { $fields } } } }"

    $nodes = New-Object System.Collections.Generic.List[object]
    $cursor = $null
    $hasNext = $true
    $page = 0
    while ($hasNext) {
        $page++
        $ghArgs = @('api', 'graphql', '-f', "query=$query", '-f', "owner=$Owner", '-f', "name=$Name", '-F', "pageSize=$PageSize")
        if ($filter) { $ghArgs += @('-f', "since=$Since") }
        if ($cursor) { $ghArgs += @('-f', "cursor=$cursor") } else { $ghArgs += @('-F', 'cursor=null') }
        # #2568: GraphQL-only bulk read: wait for the shared quota (until resetAt when low), then record the call.
        # #3329: a page refused for a rate limit is retried (up to 3 times) after the back-off of its kind, not abandoned.
        $attempt = 0
        while ($true) {
            [void](Wait-GhGraphQLQuota -Caller 'collect-issues' -MinRemaining 200)
            $gh = Invoke-PriorityGh -Arguments $ghArgs
            Write-GhQuotaUsage -Caller 'collect-issues' -Operation "$Kind page $page"
            if ($gh.ExitCode -eq 0 -or $attempt -ge 3) { break }
            $limitKind = Get-GhRateLimitKind -Text "$($gh.Output)`n$($gh.Error)"
            if ($limitKind -eq 'none') { break }
            $attempt++
            [void](Invoke-GhRateLimitBackoff -Caller 'collect-issues' -Kind $limitKind -Attempt $attempt)
        }
        if ($gh.ExitCode -ne 0) { throw "gh api graphql failed ($Kind, page $page): $($gh.Output) $($gh.Error)" }
        $conn = ($gh.Output | ConvertFrom-Json -DateKind String).data.repository.issues
        foreach ($n in $conn.nodes) { $nodes.Add($n) }
        $hasNext = [bool]$conn.pageInfo.hasNextPage
        $cursor = $conn.pageInfo.endCursor
        Write-Host "$Kind page $page`: +$(@($conn.nodes).Count) issues (total $($nodes.Count))"
    }
    # No unary comma: every caller wraps the call in @(...), which covers zero and one result. ', $array' would
    # wrap the array in one more element and the callers would loop once over the whole list (#5113).
    return $nodes.ToArray()
}

function ConvertTo-PriorityIssueRecord($Issue) {
    # One cache record from a GraphQL node (labels and milestone as objects) or a cached record (as strings).
    $labels = @($Issue.labels.nodes | ForEach-Object { $_.name })
    if ($Issue.labels -is [array]) { $labels = @($Issue.labels) }
    $milestone = if ($Issue.milestone -is [string]) { $Issue.milestone } elseif ($Issue.milestone) { $Issue.milestone.title } else { $null }
    return [ordered]@{
        number     = [int]$Issue.number
        title      = $Issue.title
        labels     = $labels
        milestone  = $milestone
        createdAt  = $Issue.createdAt
        updatedAt  = $Issue.updatedAt
        body       = $Issue.body
        dependents = @()
    }
}

function Invoke-PriorityCollect {
    <# Collects (incrementally when the cache allows it, see the header) and writes $Out. #>
    param([Parameter(Mandatory)][string]$Out, [string]$Repo = 'dlrivada/Encina', [int]$PageSize = 100, [switch]$FullCollect)
    $parts = $Repo.Split('/')
    if ($parts.Count -ne 2) { throw "Repo must be 'owner/name', got '$Repo'" }
    $owner, $name = $parts
    $startedUtc = (Get-Date).ToUniversalTime()

    $cache = $null
    if (-not $FullCollect -and (Test-Path $Out)) {
        try { $cache = Get-Content $Out -Raw | ConvertFrom-Json -DateKind String } catch { $cache = $null }
    }
    $incremental = $null -ne $cache -and $cache.collectWatermarkUtc -and @(@($cache.issues) | Where-Object { $null -eq $_ -or -not $_.updatedAt }).Count -eq 0

    $byNumber = New-Object 'System.Collections.Generic.SortedDictionary[int,object]'
    if ($incremental) {
        $styles = [Globalization.DateTimeStyles]::AssumeUniversal -bor [Globalization.DateTimeStyles]::AdjustToUniversal
        $since = [datetimeoffset]::Parse([string]$cache.collectWatermarkUtc, [Globalization.CultureInfo]::InvariantCulture, $styles).UtcDateTime.AddMinutes(-5).ToString('yyyy-MM-ddTHH:mm:ssZ')
        foreach ($i in @($cache.issues)) { $byNumber[[int]$i.number] = ConvertTo-PriorityIssueRecord $i }
        $changed = @(Invoke-PriorityIssuesQuery -Kind 'open-since' -Owner $owner -Name $name -Since $since -PageSize $PageSize)
        $closed = @(Invoke-PriorityIssuesQuery -Kind 'closed-since' -Owner $owner -Name $name -Since $since -PageSize $PageSize)
        $open = New-Object System.Collections.Generic.HashSet[int]
        foreach ($n in @(Invoke-PriorityIssuesQuery -Kind 'open-numbers' -Owner $owner -Name $name -PageSize $PageSize)) { [void]$open.Add([int]$n.number) }
        foreach ($n in $changed) { $byNumber[[int]$n.number] = ConvertTo-PriorityIssueRecord $n }
        $before = $byNumber.Count
        foreach ($n in $closed) { [void]$byNumber.Remove([int]$n.number) }
        foreach ($k in @($byNumber.Keys)) { if (-not $open.Contains($k)) { [void]$byNumber.Remove($k) } }
        $summary = "incremental: +$($changed.Count) changed/new, -$($before - $byNumber.Count) closed, $($byNumber.Count) total"
    }
    else {
        foreach ($n in @(Invoke-PriorityIssuesQuery -Kind 'open-full' -Owner $owner -Name $name -PageSize $PageSize)) { $byNumber[[int]$n.number] = ConvertTo-PriorityIssueRecord $n }
        $summary = "full: $($byNumber.Count) total"
    }

    # Reverse-dependency map: for every issue A, every keyword+#n reference to an OTHER open issue n records A
    # as one of n's dependents.
    $dependents = @{}
    foreach ($k in $byNumber.Keys) { $dependents[$k] = New-Object 'System.Collections.Generic.SortedSet[int]' }
    foreach ($a in $byNumber.Values) {
        foreach ($t in (Get-PriorityDependencyTargets -Body $a.body -SelfNumber ([int]$a.number))) {
            if ($dependents.ContainsKey([int]$t)) { [void]$dependents[[int]$t].Add([int]$a.number) }
        }
    }
    $issuesList = New-Object System.Collections.Generic.List[object]
    foreach ($k in $byNumber.Keys) {
        $record = $byNumber[$k]
        $record.dependents = @($dependents[$k])
        $issuesList.Add($record)
    }
    # .ToArray(), not a bare 'foreach (...) {...}' assignment or '@($issuesList)': both unwrap a
    # single-element result to a bare OrderedDictionary in this PowerShell build (#1552 knowledge
    # record gotcha), which would report the wrong 'count' below and serialize 'issues' as one object
    # instead of a one-element array when exactly one open issue exists.
    $issues = $issuesList.ToArray()

    $json = [ordered]@{
        collectedAtUtc      = (Get-Date).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ')
        collectWatermarkUtc = $startedUtc.ToString('yyyy-MM-ddTHH:mm:ssZ')
        repo                = $Repo
        count               = $issues.Count
        issues              = $issues
    } | ConvertTo-Json -Depth 8
    Write-PriorityJsonFile -Path $Out -Json $json
    Write-Output "$summary -> $Out"
}

# Dot-sourcing (invocation name '.') only defines the functions, so Test-Priority.ps1 can test the merge (with
# Invoke-PriorityIssuesQuery stubbed) and the real query function (with Invoke-PriorityGh stubbed) without gh.
if ($MyInvocation.InvocationName -eq '.') { return }

Invoke-PriorityCollect -Out $Out -Repo $Repo -PageSize $PageSize -FullCollect:$FullCollect
