# Self-test of reap-merged.ps1 (#5168). Builds throwaway repositories under the temp folder, runs a copy of the
# scripts there, and never touches the real repository: -Execute is only ever run against those fixtures.
# Usage: pwsh tools/ai/session/reap-merged-selftest.ps1   (exit 0 = all checks passed)

$ErrorActionPreference = 'Stop'
$src = $PSScriptRoot
. (Join-Path $src '_session-lib.ps1')
# Inherited GIT_DIR / GIT_INDEX_FILE / ... would send every "git -C <fixture>" call (and the child reaper
# processes) to the invoking repository: clear them before any git call and restore them at the end.
$savedGitEnv = Clear-GitLocalEnv
function Q([string]$Path) { return $Path.Replace("'", "''") }   # a path as the body of a single-quoted literal
$tmp = Join-Path ([IO.Path]::GetTempPath()) ("reap-selftest-" + [guid]::NewGuid().ToString('N').Substring(0, 8))
New-Item -ItemType Directory -Force -Path $tmp | Out-Null
$script:fail = 0
$script:held = $null

function Assert-That([bool]$Condition, [string]$Message) {
    if ($Condition) { Write-Host "  ok   $Message" } else { Write-Host "  FAIL $Message"; $script:fail++ }
}
function TGit([string]$Dir, [string[]]$GitArgs) {
    $o = & git -C $Dir -c user.name=selftest -c user.email=selftest@example.invalid -c commit.gpgsign=false @GitArgs 2>&1
    if ($LASTEXITCODE -ne 0) { throw "git $($GitArgs -join ' ') failed in ${Dir}: $o" }
    return (($o | ForEach-Object { "$_" }) -join "`n").Trim()
}

try {
    # Copies of the scripts outside any .claude/worktrees folder, so -Execute is allowed there.
    $bin = Join-Path $tmp 'bin'
    New-Item -ItemType Directory -Force -Path $bin | Out-Null
    foreach ($f in '_session-lib.ps1', 'reap-merged.ps1') { Copy-Item (Join-Path $src $f) $bin }
    $reaper = Join-Path $bin 'reap-merged.ps1'

    # Repository: a bare origin, a main checkout, and one worktree per scenario.
    $origin = Join-Path $tmp 'origin.git'
    $main = Join-Path $tmp 'main'
    $wts = Join-Path $tmp 'wts'
    New-Item -ItemType Directory -Force -Path $wts | Out-Null
    & git init --bare -b main $origin 2>&1 | Out-Null
    & git init -b main $main 2>&1 | Out-Null
    # Marks the repository as the self-test's throwaway one: the only place where -Execute accepts fixtures.
    Set-Content -LiteralPath (Join-Path $main '.git\reap-selftest-throwaway') -Value 'selftest'
    Set-Content -LiteralPath (Join-Path $main '.gitignore') -Value "artifacts/`n*.tmp"
    Set-Content -LiteralPath (Join-Path $main 'a.txt') -Value 'a'
    TGit $main @('add', '-A'); TGit $main @('commit', '-m', 'base')
    TGit $main @('remote', 'add', 'origin', $origin); TGit $main @('push', '-u', 'origin', 'main')

    $prs = @{}
    function New-Case([string]$Name, [string]$Pr = 'merged') {
        # A worktree on its own branch with one commit; $Pr: merged | open | closed | none | error | moved.
        TGit $main @('worktree', 'add', '-b', $Name, (Join-Path $wts $Name), 'main') | Out-Null
        $d = Join-Path $wts $Name
        Set-Content -LiteralPath (Join-Path $d "$Name.txt") -Value $Name
        $null = TGit $d @('add', '-A'); $null = TGit $d @('commit', '-m', $Name)
        $sha = TGit $d @('rev-parse', 'HEAD')
        switch ($Pr) {
            { $_ -in 'merged', 'stacked' } { $prs[$Name] = @(@{ number = 1; state = 'closed'; merged_at = '2026-12-01T00:00:00Z'; head = @{ sha = $sha }; base = @{ ref = $(if ($Pr -eq 'stacked') { 'feature-a' } else { 'main' }) } }) }
            'moved'  { $prs[$Name] = @(@{ number = 2; state = 'closed'; merged_at = '2026-12-01T00:00:00Z'; head = @{ sha = $sha }; base = @{ ref = $(if ($Pr -eq 'stacked') { 'feature-a' } else { 'main' }) } })
                       Set-Content -LiteralPath (Join-Path $d 'more.txt') -Value 'x'; $null = TGit $d @('add', '-A'); $null = TGit $d @('commit', '-m', 'after merge') }
            'open'   { $prs[$Name] = @(@{ number = 3; state = 'open'; merged_at = $null; head = @{ sha = $sha }; base = @{ ref = $(if ($Pr -eq 'stacked') { 'feature-a' } else { 'main' }) } }) }
            'closed' { $prs[$Name] = @(@{ number = 4; state = 'closed'; merged_at = $null; head = @{ sha = $sha }; base = @{ ref = $(if ($Pr -eq 'stacked') { 'feature-a' } else { 'main' }) } }) }
            'both'   { $prs[$Name] = @(
                           @{ number = 5; state = 'closed'; merged_at = $null; head = @{ sha = $sha }; base = @{ ref = 'main' } },
                           @{ number = 6; state = 'closed'; merged_at = '2026-12-01T00:00:00Z'; head = @{ sha = $sha }; base = @{ ref = 'main' } }) }
            'error'  { $prs[$Name] = 'error' }
            'none'   { }
        }
        return $d
    }

    $null = New-Case 'merged-clean'
    $null = New-Case 'merged-a'
    $null = New-Case 'merged-b'
    $null = New-Case 'tip-moved' 'moved'
    $dirty = New-Case 'dirty'; Add-Content -LiteralPath (Join-Path $dirty "dirty.txt") -Value 'edit'
    $staged = New-Case 'staged'; Add-Content -LiteralPath (Join-Path $staged "staged.txt") -Value 'edit'; TGit $staged @('add', '-A')
    $untracked = New-Case 'untracked'; Set-Content -LiteralPath (Join-Path $untracked 'new.txt') -Value 'u'
    $null = New-Case 'open-pr' 'open'
    $null = New-Case 'closed-pr' 'closed'
    $null = New-Case 'no-pr' 'none'
    $null = New-Case 'lookup-fail' 'error'
    $null = New-Case 'locked'; TGit $main @('worktree', 'lock', (Join-Path $wts 'locked'))
    $null = New-Case 'wia-5'
    $iss = New-Case 'issue-files'; New-Item -ItemType Directory -Force -Path (Join-Path $iss 'artifacts\issues') | Out-Null
    Set-Content -LiteralPath (Join-Path $iss 'artifacts\issues\followup.md') -Value 'draft'
    $null = New-Case 'stacked-pr' 'stacked'
    $null = New-Case 'both-prs' 'both'
    $led = New-Case 'ledger'; New-Item -ItemType Directory -Force -Path (Join-Path $led 'artifacts\local-ai') | Out-Null
    Set-Content -LiteralPath (Join-Path $led 'artifacts\local-ai\ledger.csv') -Value "date,task`n2026-12-15,draft"
    $null = New-Case 'ledger-empty'; New-Item -ItemType Directory -Force -Path (Join-Path $wts 'ledger-empty\artifacts\local-ai') | Out-Null
    Set-Content -LiteralPath (Join-Path $wts 'ledger-empty\artifacts\local-ai\ledger.csv') -Value 'date,task'
    $null = New-Case 'race-dirty'
    $null = New-Case 'race-moved'
    TGit $main @('config', 'branch.merged-a.remote', 'origin')
    # Ledger rows already copied to the main checkout do not block the removal.
    $lc = New-Case 'ledger-copied'; New-Item -ItemType Directory -Force -Path (Join-Path $lc 'artifacts\local-ai') | Out-Null
    Set-Content -LiteralPath (Join-Path $lc 'artifacts\local-ai\copied.csv') -Value "date,task`n2026-12-16,copied"
    $null = New-Case 'identity'
    # Quiet period: both are merged and clean; only the old one is past the default 60-minute window.
    $null = New-Case 'quiet-fresh'
    $null = New-Case 'quiet-old'
    $qoGit = TGit (Join-Path $wts 'quiet-old') @('rev-parse', '--absolute-git-dir')
    foreach ($f in 'HEAD', 'index', 'logs\HEAD') {
        $qp = Join-Path $qoGit $f
        if (Test-Path -LiteralPath $qp) { (Get-Item -LiteralPath $qp -Force).LastWriteTime = (Get-Date).AddDays(-2) }
    }
    $hd = New-Case 'hidden-draft'; New-Item -ItemType Directory -Force -Path (Join-Path $hd 'artifacts\issues') | Out-Null
    Set-Content -LiteralPath (Join-Path $hd 'artifacts\issues\.draft.md') -Value 'hidden draft'
    $lcase = New-Case 'ledger-case'; New-Item -ItemType Directory -Force -Path (Join-Path $lcase 'artifacts\local-ai') | Out-Null
    Set-Content -LiteralPath (Join-Path $lcase 'artifacts\local-ai\case.csv') -Value "date,task`n2026-12-16,Task"
    New-Item -ItemType Directory -Force -Path (Join-Path $main 'artifacts\local-ai') | Out-Null
    Set-Content -LiteralPath (Join-Path $main 'artifacts\local-ai\case.csv') -Value "date,task`n2026-12-16,task"
    Set-Content -LiteralPath (Join-Path $main 'artifacts\local-ai\copied.csv') -Value "date,task`n2026-12-16,copied"
    $dec = New-Case 'decisions'; New-Item -ItemType Directory -Force -Path (Join-Path $dec 'artifacts\decisions') | Out-Null
    Set-Content -LiteralPath (Join-Path $dec 'artifacts\decisions\5.md') -Value 'register'
    $stashd =New-Case 'stashed'; Add-Content -LiteralPath (Join-Path $stashd 'stashed.txt') -Value 'edit'; TGit $stashd @('stash')
    $det = New-Case 'detached-src'; TGit $det @('checkout', '--detach')
    $null = New-Case 'cwd-wt'
    $lockedFile = New-Case 'locked-file'
    Set-Content -LiteralPath (Join-Path $lockedFile 'held.tmp') -Value 'held'
    # Branch-only (no worktree): merged and moved.
    foreach ($b in 'branch-merged', 'branch-moved', 'branch-race') {
        TGit $main @('branch', $b, 'main'); $d = Join-Path $wts "tmp-$b"
        TGit $main @('worktree', 'add', $d, $b); Set-Content -LiteralPath (Join-Path $d "$b.txt") -Value $b
        TGit $d @('add', '-A'); TGit $d @('commit', '-m', $b); $sha = TGit $d @('rev-parse', 'HEAD')
        TGit $main @('worktree', 'remove', $d)
        $prs[$b] = @(@{ number = 7; state = 'closed'; merged_at = '2026-12-01T00:00:00Z'; head = @{ sha = $(if ($b -eq 'branch-moved') { 'f' * 40 } else { $sha }) }; base = @{ ref = 'main' } })
    }

    $fixture = Join-Path $tmp 'prs.json'
    $prs | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $fixture -Encoding utf8
    $log = Join-Path $tmp 'reaper.log'
    $json = Join-Path $tmp 'out.json'

    # The quiet period is off (0) in every run except the activity check; the -QuietMinutes 60 run below is the only one with it on.
    function Invoke-Reaper([string]$Cwd, [string[]]$More = @(), [string]$Script = $reaper) {
        Push-Location $Cwd
        try {
            $out = & pwsh -NoProfile -File $Script -Root $main -PrFixture $fixture -LogPath $log -OutJson $json -BaseRef main -QuietMinutes 0 @More 2>&1
            return [pscustomobject]@{ Exit = $LASTEXITCODE; Out = (($out | ForEach-Object { "$_" }) -join "`n") }
        }
        finally { Pop-Location }
    }
    function Get-Rows { Get-Content -LiteralPath $json -Raw | ConvertFrom-Json }
    function Dec([string]$Name) { (Get-Rows | Where-Object { $_.Name -eq $Name } | Select-Object -First 1).Decision }
    function Branches { (TGit $main @('branch', '--format=%(refname:short)')) -split "`n" }

    Write-Host 'gh argument list and fixture-switch guard'
    $ghArgs = Get-GhGraphQlArgs -Query 'q' -Variables @{ owner = 'o'; name = 'n'; number = 5177 }
    Assert-That (($ghArgs -join ' ') -eq 'api graphql -f query=q -f name=n -F number=5177 -f owner=o') 'integer variables go with -F, strings with -f (exact argument list)'
    $plain = Join-Path $tmp 'plain'
    & git init -b main $plain 2>&1 | Out-Null
    $o = & pwsh -NoProfile -File $reaper -Root $plain -Execute -PrFixture $fixture 2>&1
    Assert-That ($LASTEXITCODE -eq 2 -and ($o -join "`n") -match 'REFUSED') '-Execute with -PrFixture outside the self-test repository: refused'
    $o = & pwsh -NoProfile -File $reaper -Root $plain -Execute -SelfTestHook $fixture 2>&1
    Assert-That ($LASTEXITCODE -eq 2 -and ($o -join "`n") -match 'REFUSED') '-Execute with -SelfTestHook outside the self-test repository: refused'

    Write-Host 'Dry run from the main checkout'
    $r = Invoke-Reaper $main
    Assert-That ($r.Exit -eq 0) 'dry run exits 0'
    Assert-That ((Dec 'merged-clean') -eq 'reap') 'merged and clean: reap'
    Assert-That ((Dec 'tip-moved') -eq 'keep: tip moved') 'tip moved after merge: kept'
    Assert-That ((Dec 'dirty') -eq 'keep: dirty') 'modified file: kept'
    Assert-That ((Dec 'staged') -eq 'keep: dirty') 'staged change: kept'
    Assert-That ((Dec 'untracked') -eq 'keep: dirty') 'untracked file: kept'
    Assert-That ((Dec 'open-pr') -eq 'keep: open PR') 'open PR: kept'
    Assert-That ((Dec 'closed-pr') -eq 'keep: PR closed unmerged') 'PR closed without merge: kept'
    Assert-That ((Dec 'no-pr') -eq 'keep: no PR') 'no PR: kept'
    Assert-That ((Dec 'lookup-fail') -eq 'keep: lookup failed') 'lookup failure: kept'
    Assert-That ((Dec 'locked') -eq 'keep: locked') 'locked worktree: kept'
    Assert-That ((Dec 'wia-5') -eq 'keep: audit worktree') 'wia- worktree: kept'
    Assert-That ((Dec 'issue-files') -eq 'keep: issue files') 'artifacts/issues/*.md present: kept'
    Assert-That ((Dec 'stashed') -eq 'keep: stash') 'stash on the branch: kept'
    Assert-That ((Dec 'stacked-pr') -eq 'keep: PR base is not main') 'PR merged into another branch: kept'
    Assert-That ((Dec 'decisions') -eq 'keep: issue files') 'artifacts/decisions content: kept'
    Assert-That ((Dec 'hidden-draft') -eq 'keep: issue files') 'hidden draft (.draft.md) under artifacts/issues: kept (-Force)'
    Assert-That ((Dec 'ledger-case') -like 'keep: unmerged ledger rows*') 'ledger row differing only in case is a different row (ordinal comparison)'
    $rowsNow = Get-Rows
    Assert-That (($rowsNow | Where-Object Name -eq 'dirty').MergedPrAtTip -eq $true -and ($rowsNow | Where-Object Name -eq 'dirty').MergedPrNumber -eq '1') 'OutJson: a row kept for another reason still says a merged PR exists at its sha'
    Assert-That (($rowsNow | Where-Object Name -eq 'tip-moved').MergedPrAtTip -eq $false -and ($rowsNow | Where-Object Name -eq 'no-pr').MergedPrAtTip -eq $false) 'OutJson: no merged PR at the sha reads false'
    Assert-That ($null -eq ($rowsNow | Where-Object Name -eq 'lookup-fail').MergedPrAtTip) 'OutJson: an unknown lookup reads null'
    Assert-That ((Dec 'both-prs') -eq 'reap') 'closed-unmerged and merged PR at the same tip: the merged one decides'
    Assert-That ((Dec 'ledger') -like 'keep: unmerged ledger rows*') 'local-ai ledger with rows: kept'
    Assert-That ((Dec 'ledger-empty') -eq 'reap') 'local-ai ledger with only a header: reap'
    Assert-That ((Get-Rows | Where-Object { $_.Kind -eq 'worktree' -and $_.Path -like '*detached-src' }).Decision -eq 'keep: detached') 'detached HEAD: kept'
    Assert-That ((Get-Rows | Where-Object { $_.Kind -eq 'worktree' -and $_.Path -ieq $main }).Decision -eq 'keep: main checkout') 'main checkout: never touched'
    Assert-That ((Dec 'branch-merged') -eq 'reap') 'branch without worktree, merged: reap'
    Assert-That ((Dec 'branch-moved') -eq 'keep: tip moved') 'branch without worktree, tip moved: kept'
    Assert-That (-not (Test-Path $log)) 'dry run writes no log'
    Assert-That ((Test-Path (Join-Path $wts 'merged-clean')) -and ((Branches) -contains 'merged-clean')) 'dry run deleted nothing'

    Write-Host 'Quiet period (-QuietMinutes 60, the default)'
    Push-Location $main
    try { $qOut = & pwsh -NoProfile -File $reaper -Root $main -PrFixture $fixture -LogPath $log -OutJson $json -BaseRef main -QuietMinutes 60 2>&1 }
    finally { Pop-Location }
    Assert-That ((Dec 'quiet-fresh') -eq 'keep: recent activity') 'worktree written within the quiet period: kept'
    Assert-That ((Dec 'quiet-old') -eq 'reap') 'the same worktree with old times (2 days): reap'
    Assert-That ((Test-Path (Join-Path $wts 'quiet-fresh')) -and (Test-Path (Join-Path $wts 'quiet-old'))) 'quiet period: dry run deleted nothing'

    $env:GIT_INDEX_FILE = Join-Path $tmp 'bogus-index'; $env:GIT_DIR = Join-Path $tmp 'bogus-gitdir'
    $r = Invoke-Reaper $main
    Remove-Item Env:\GIT_INDEX_FILE, Env:\GIT_DIR
    Assert-That ($r.Exit -eq 0 -and (Dec 'merged-clean') -eq 'reap' -and (Dec 'dirty') -eq 'keep: dirty') 'inherited GIT_INDEX_FILE / GIT_DIR do not redirect the reaper (it clears them)'

    Write-Host 'Dry run from a worktree (current session)'
    $r = Invoke-Reaper (Join-Path $wts 'cwd-wt')
    Assert-That ((Dec 'cwd-wt') -eq 'keep: current session') "the session's cwd worktree: kept"

    Write-Host '-Execute refused from inside .claude/worktrees'
    $fake = Join-Path $tmp 'fake\.claude\worktrees\w-1'
    New-Item -ItemType Directory -Force -Path $fake | Out-Null
    $r = Invoke-Reaper $fake @('-Execute')
    Assert-That ($r.Exit -eq 2 -and $r.Out -match 'REFUSED') 'cwd inside .claude/worktrees: refused'
    $fakeBin = Join-Path $tmp 'fake2\.claude\worktrees\w-2'
    New-Item -ItemType Directory -Force -Path $fakeBin | Out-Null
    foreach ($f in '_session-lib.ps1', 'reap-merged.ps1') { Copy-Item (Join-Path $src $f) $fakeBin }
    $r = Invoke-Reaper $main @('-Execute') (Join-Path $fakeBin 'reap-merged.ps1')
    Assert-That ($r.Exit -eq 2 -and $r.Out -match 'REFUSED') 'script inside .claude/worktrees: refused'
    Assert-That ((Test-Path (Join-Path $wts 'merged-clean')) -and -not (Test-Path $log)) 'refusal deleted nothing'

    Write-Host '-Execute -Limit 1'
    $r = Invoke-Reaper $main @('-Execute', '-Limit', '1')
    Assert-That ($r.Exit -eq 0) 'execute exits 0'
    Assert-That (@(Get-Content -LiteralPath $log | Where-Object { $_ -match ' REAPED ' }).Count -eq 1) 'limit caps deletions at 1'

    Write-Host '-Execute (all), with a locked file inside one worktree'
    $script:held = [IO.File]::Open((Join-Path $lockedFile 'held.tmp'), 'Open', 'Read', 'None')
    # The hook changes two worktrees between the decision and the removal: an untracked file, a new commit.
    $hook = Join-Path $tmp 'hook.ps1'
    $rd = Join-Path $wts 'race-dirty'; $rm2 = Join-Path $wts 'race-moved'; $idw = Join-Path $wts 'identity'
    $ld = Join-Path $wts 'late-draft'
    # Paths go through Q so an apostrophe in the temp folder cannot break the generated statements.
    Set-Content -LiteralPath $hook -Value @(
        "if (`$HookPoint -eq 'after-decision') {",
        "  Set-Content -LiteralPath '$(Q $rd)\late.txt' -Value 'late'",
        "  Set-Content -LiteralPath '$(Q $rm2)\late.txt' -Value 'late'",
        "  & git -C '$(Q $rm2)' add -A",
        "  & git -C '$(Q $rm2)' -c user.name=t -c user.email=t@example.invalid commit -q -m late",
        "  & git -C '$(Q $main)' worktree add -q '$(Q (Join-Path $wts 'late-race'))' branch-race",
        "  & git -C '$(Q $idw)' checkout -q --detach",
        "  & git -C '$(Q $idw)' -c user.name=t -c user.email=t@example.invalid commit -q --allow-empty -m detached-work",
        "}",
        "if (`$HookPoint -eq 'after-fresh' -and `$row.Branch -eq 'late-draft') {",
        "  New-Item -ItemType Directory -Force -Path '$(Q $ld)\artifacts\issues' | Out-Null",
        "  Set-Content -LiteralPath '$(Q $ld)\artifacts\issues\late.md' -Value 'written during the remote lookup'",
        "}")
    $r = Invoke-Reaper $main @('-Execute', '-SelfTestHook', $hook)
    $script:held.Dispose(); $script:held = $null
    Assert-That ((Test-Path $rd) -and ((Branches) -contains 'race-dirty')) 'file added after the decision: kept at removal time'
    Assert-That ((Test-Path $rm2) -and ((Branches) -contains 'race-moved')) 'commit added after the decision: kept (compare-and-delete)'
    Assert-That ((Branches) -contains 'branch-race' -and (Test-Path (Join-Path $wts 'late-race'))) 'branch checked out in a new worktree after the decision: kept (the worktree list read before the delete keeps it)'
    Assert-That (-not (Test-Path (Join-Path $wts 'ledger-copied')) -and ((Branches) -notcontains 'ledger-copied')) 'ledger rows already in the main ledger: reaped'
    Assert-That (-not (Test-Path (Join-Path $wts 'both-prs')) -and ((Branches) -notcontains 'both-prs')) 'both-prs reaped'
    Assert-That (-not (Test-Path (Join-Path $wts 'ledger-empty')) -and ((Branches) -notcontains 'ledger-empty')) 'header-only ledger worktree reaped'
    Assert-That ((Test-Path (Join-Path $wts 'ledger')) -and ((Branches) -contains 'ledger')) 'ledger with rows still present after -Execute'
    Assert-That (-not ((& git -C $main config --get-regexp '^branch\.merged-a\.' 2>&1) -match 'merged-a')) 'branch config section removed with the branch'
    Assert-That ($r.Exit -eq 0) 'execute exits 0 even when a worktree cannot be removed'
    $logText = Get-Content -LiteralPath $log -Raw
    $lockedGone = -not (Test-Path (Join-Path $wts 'locked-file\locked-file.txt'))
    if ($IsWindows) {
        Assert-That ($logText -match 'FAILED worktree remove branch=locked-file') 'file lock: failure logged'
        Assert-That ((Branches) -contains 'locked-file') 'file lock: branch kept'
    }
    Assert-That ((Test-Path (Join-Path $wts 'locked-file')) -or $lockedGone) 'locked-file worktree state consistent'
    foreach ($n in 'merged-clean', 'merged-a', 'merged-b') {
        Assert-That (-not (Test-Path (Join-Path $wts $n)) -and ((Branches) -notcontains $n)) "$n reaped (worktree and branch)"
    }
    Assert-That ((Branches) -notcontains 'branch-merged') 'branch without worktree reaped'
    Assert-That ($logText -match 'restore: git branch merged-a [0-9a-f]{40}' -or $logText -match 'restore: git branch merged-b [0-9a-f]{40}') 'log carries the restore command'
    foreach ($n in 'tip-moved', 'dirty', 'staged', 'untracked', 'open-pr', 'closed-pr', 'no-pr', 'lookup-fail', 'locked', 'wia-5', 'issue-files', 'stashed', 'detached-src', 'branch-moved', 'stacked-pr', 'decisions', 'hidden-draft', 'ledger-case', 'identity') {
        $kept = (Test-Path (Join-Path $wts $n)) -or ((Branches) -contains $n)
        Assert-That $kept "$n still present after -Execute"
    }
    Assert-That (Test-Path (Join-Path $main '.git')) 'main checkout still present'
    Assert-That ((Dec 'identity') -eq 'keep: worktree changed' -and (Test-Path (Join-Path $wts 'identity'))) 'worktree detached and committed to after the decision: kept (identity re-read)'
    Assert-That ($logText -match 'REMOVED worktree branch=merged-a' -or $logText -match 'REMOVED worktree branch=merged-b') 'the worktree removal is logged immediately (REMOVED line)'

    Write-Host 'Bulk GraphQL read (pages fixture): paging, short page, fresh confirmation'
    $null = New-Case 'bulk-ok'
    $prs['bulk-ok'][0].number = 999
    $null = New-Case 'late-draft'
    $prs['late-draft'][0].number = 998
    $nodes = New-Object System.Collections.Generic.List[object]
    foreach ($k in $prs.Keys) {
        if ($prs[$k] -is [string]) { continue }
        foreach ($p in $prs[$k]) {
            $st = if ($p.state -eq 'open') { 'OPEN' } elseif ($p.merged_at) { 'MERGED' } else { 'CLOSED' }
            $nodes.Add(@{ number = $p.number; state = $st; headRefName = $k; headRefOid = $p.head.sha; baseRefName = $p.base.ref; isCrossRepository = $false; mergedAt = $p.merged_at })
        }
    }
    $half = [int]($nodes.Count / 2)
    $complete = @(
        @{ totalCount = $nodes.Count; pageInfo = @{ hasNextPage = $true; endCursor = 'c1' }; nodes = @($nodes[0..($half - 1)]) },
        @{ totalCount = $nodes.Count; pageInfo = @{ hasNextPage = $false; endCursor = 'c2' }; nodes = @($nodes[$half..($nodes.Count - 1)]) })
    $short = @(@{ totalCount = $nodes.Count + 5; pageInfo = @{ hasNextPage = $false; endCursor = 'c1' }; nodes = $nodes.ToArray() })
    $pagesOk = Join-Path $tmp 'pages-ok.json'; $pagesShort = Join-Path $tmp 'pages-short.json'
    $complete | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $pagesOk -Encoding utf8
    $short | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $pagesShort -Encoding utf8

    function Invoke-ReaperBulk([string]$Pages, [string[]]$More = @()) {
        Push-Location $main
        try {
            $out = & pwsh -NoProfile -File $reaper -Root $main -PagesFixture $Pages -LogPath $log -OutJson $json -BaseRef main -QuietMinutes 0 @More 2>&1
            return [pscustomobject]@{ Exit = $LASTEXITCODE; Out = (($out | ForEach-Object { "$_" }) -join "`n") }
        }
        finally { Pop-Location }
    }
    $r = Invoke-ReaperBulk $pagesOk
    Assert-That ($r.Exit -eq 0 -and (Dec 'bulk-ok') -eq 'reap') 'complete pages: merged branch decided from the bulk read'
    Assert-That ((Dec 'open-pr') -eq 'keep: open PR' -and (Dec 'no-pr') -eq 'keep: no PR') 'complete pages: open PR and no PR decided from the bulk read'
    Assert-That ($r.Out -match 'API calls: 2') 'API calls are counted and printed (2 pages)'
    $r = Invoke-ReaperBulk $pagesShort
    Assert-That ($r.Exit -eq 0 -and (Dec 'bulk-ok') -eq 'keep: lookup failed' -and (Dec 'no-pr') -eq 'keep: lookup failed') 'short page (fewer nodes than totalCount): UNKNOWN, everything kept, never "no PR"'
    Assert-That (@(Get-Rows | Where-Object { $_.Decision -eq 'reap' }).Count -eq 0) 'short page: nothing is reap'
    $r = Invoke-ReaperBulk $pagesShort @('-Execute')
    Assert-That ($r.Exit -eq 0 -and (Test-Path (Join-Path $wts 'bulk-ok'))) 'short page with -Execute deletes nothing'
    $r = Invoke-ReaperBulk $pagesOk @('-Execute', '-SelfTestHook', $hook)
    Assert-That ((Dec 'late-draft') -eq 'keep: issue files' -and (Test-Path (Join-Path $wts 'late-draft\artifacts\issues\late.md'))) 'draft written during the remote lookup: the local checks run after it and keep the worktree'
    Assert-That (-not (Test-Path (Join-Path $wts 'bulk-ok')) -and ((Branches) -notcontains 'bulk-ok')) 'complete pages with -Execute: reaped after the fresh confirmation'
    # The fixture reuses PR number 1 for several branches, so some fresh confirmations legitimately mismatch;
    # every candidate still costs exactly one call.
    # (late-draft is also a candidate: it was confirmed remotely, then kept by the later local checks.)
    $candidates = @(Get-Rows | Where-Object { $_.Decision -in 'reaped', 'keep: PR changed or unconfirmed' }).Count + 1
    Assert-That ($candidates -ge 1 -and $r.Out -match "API calls: $(2 + $candidates)\b") 'one fresh call per removal candidate is counted (2 pages + one each)'

    Write-Host 'Limit accounting, partial removal and branch delete races'
    # A sweep first, so the earlier cases leave no reap candidate ahead of the ones below.
    $prs | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $fixture -Encoding utf8
    $null = Invoke-Reaper $main @('-Execute')
    $null = New-Case 'lim-a'; $null = New-Case 'lim-b'
    $limSha = TGit $main @('rev-parse', 'lim-a')
    # A detached worktree at lim-a's tip: the hook makes it check lim-a out between the delete and the second read.
    $null = TGit $main @('worktree', 'add', '--detach', (Join-Path $wts 'late-lim'), 'lim-a')
    foreach ($b in 'sha-race') {
        TGit $main @('branch', $b, 'main'); $d = Join-Path $wts "tmp-$b"
        TGit $main @('worktree', 'add', $d, $b); Set-Content -LiteralPath (Join-Path $d "$b.txt") -Value $b
        $null = TGit $d @('add', '-A'); $null = TGit $d @('commit', '-m', $b); $sha = TGit $d @('rev-parse', 'HEAD')
        $null = TGit $main @('worktree', 'remove', $d)
        $prs[$b] = @(@{ number = 8; state = 'closed'; merged_at = '2026-12-01T00:00:00Z'; head = @{ sha = $sha }; base = @{ ref = 'main' } })
    }
    $origSha = TGit $main @('rev-parse', 'sha-race')
    $prs | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $fixture -Encoding utf8
    $once = Join-Path $tmp 'hook2.once'
    $hook2 = Join-Path $tmp 'hook2.ps1'
    Set-Content -LiteralPath $hook2 -Value @(
        "if (`$HookPoint -eq 'before-delete' -and `$row.Branch -eq 'sha-race') {",
        "  `$t = (& git -C '$(Q $main)' rev-parse 'sha-race^{tree}')",
        "  `$c = (& git -C '$(Q $main)' -c user.name=t -c user.email=t@example.invalid commit-tree `$t -p sha-race -m moved)",
        "  & git -C '$(Q $main)' update-ref refs/heads/sha-race `$c",
        "}",
        "if (`$HookPoint -eq 'after-delete' -and `$row.Branch -eq 'lim-a' -and -not (Test-Path '$(Q $once)')) {",
        "  Set-Content -LiteralPath '$(Q $once)' -Value 'x'",
        "  & git -C '$(Q (Join-Path $wts 'late-lim'))' symbolic-ref HEAD refs/heads/lim-a",
        "}")
    Remove-Item -LiteralPath $log -ErrorAction SilentlyContinue
    $r = Invoke-Reaper $main @('-Execute', '-Limit', '1', '-SelfTestHook', $hook2)
    $logText = Get-Content -LiteralPath $log -Raw
    Assert-That ($logText -match 'REMOVED worktree branch=lim-a' -and $logText -match 'PARTIAL branch=lim-a.*checked out during the delete') 'worktree removal logged at once; the checkout during the delete is PARTIAL, not KEPT'
    Assert-That ((Dec 'lim-a') -like 'partial:*') 'decision reported as partial'
    Assert-That ((Branches) -contains 'lim-a' -and (TGit $main @('rev-parse', 'lim-a')) -eq $limSha -and -not (Test-Path (Join-Path $wts 'lim-a'))) 'checked out during the delete: the ref is recreated at the decided sha'
    Assert-That ((Test-Path (Join-Path $wts 'lim-b')) -and ((Branches) -contains 'lim-b')) '-Limit 1: the partially removed candidate was charged once, the next one untouched'
    Assert-That ((Branches) -contains 'sha-race' -and (TGit $main @('rev-parse', 'sha-race')) -eq $origSha) 'sha-race left alone while over the limit'
    $r = Invoke-Reaper $main @('-Execute', '-SelfTestHook', $hook2)
    $logText = Get-Content -LiteralPath $log -Raw
    Assert-That ((Branches) -notcontains 'lim-b') 'second run reaps the next candidate'
    Assert-That ((Dec 'sha-race') -eq 'keep: tip moved' -and (Branches) -contains 'sha-race' -and (TGit $main @('rev-parse', 'sha-race')) -ne $origSha) 'tip moved before the delete: kept at its new tip'
    Assert-That ($logText -match 'KEPT branch=sha-race expected=[0-9a-f]{40} now=[0-9a-f]{40}: the tip moved before the delete') 'the tip move is logged as KEPT with the decided and the current sha'

    Write-Host 'Locale: -Execute with LC_ALL=es_ES.UTF-8 and LANGUAGE=es in the caller'
    $null = New-Case 'locale-merged'
    $prs | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $fixture -Encoding utf8
    $savedLocale = @{ LC_ALL = $env:LC_ALL; LANGUAGE = $env:LANGUAGE }
    $env:LC_ALL = 'es_ES.UTF-8'; $env:LANGUAGE = 'es'
    try { $r = Invoke-Reaper $main @('-Execute') }
    finally {
        foreach ($n in $savedLocale.Keys) {
            if ([string]::IsNullOrEmpty($savedLocale[$n])) { Remove-Item -LiteralPath "Env:\$n" -ErrorAction SilentlyContinue }
            else { [Environment]::SetEnvironmentVariable($n, $savedLocale[$n]) }
        }
    }
    $localeLog = Get-Content -LiteralPath $log -Raw
    Assert-That ($r.Exit -eq 0 -and (Dec 'locale-merged') -eq 'reaped') 'localized caller environment: the merged branch is reaped'
    Assert-That (-not (Test-Path (Join-Path $wts 'locale-merged')) -and ((Branches) -notcontains 'locale-merged')) 'localized caller environment: worktree and branch deleted'
    Assert-That ($localeLog -match 'REAPED worktree branch=locale-merged') 'localized caller environment: REAPED logged'
    Assert-That (@(Get-Rows | Where-Object { $_.Decision -match 'unverified' }).Count -eq 0) 'localized caller environment: the deleted sha is verified (no "unverified" decision)'

    Write-Host 'Checkout between the delete and the second worktree read'
    $null = TGit $main @('branch', 'checkout-race', 'main')
    $crTmp = Join-Path $wts 'tmp-checkout-race'
    $null = TGit $main @('worktree', 'add', $crTmp, 'checkout-race')
    Set-Content -LiteralPath (Join-Path $crTmp 'checkout-race.txt') -Value 'checkout-race'
    $null = TGit $crTmp @('add', '-A'); $null = TGit $crTmp @('commit', '-m', 'checkout-race')
    $crSha = TGit $crTmp @('rev-parse', 'HEAD')
    $null = TGit $main @('worktree', 'remove', $crTmp)
    # A detached worktree at the same tip: the hook points its HEAD at the branch after the delete.
    $crLate = Join-Path $wts 'late-co'
    $null = TGit $main @('worktree', 'add', '--detach', $crLate, $crSha)
    $prs['checkout-race'] = @(@{ number = 9; state = 'closed'; merged_at = '2026-12-01T00:00:00Z'; head = @{ sha = $crSha }; base = @{ ref = 'main' } })
    $prs | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $fixture -Encoding utf8
    $hook3 = Join-Path $tmp 'hook3.ps1'
    Set-Content -LiteralPath $hook3 -Value @(
        "if (`$HookPoint -eq 'after-delete' -and `$row.Branch -eq 'checkout-race') {",
        "  & git -C '$(Q $crLate)' symbolic-ref HEAD refs/heads/checkout-race",
        "}")
    $r = Invoke-Reaper $main @('-Execute', '-SelfTestHook', $hook3)
    Assert-That ($r.Exit -eq 0 -and (Dec 'checkout-race') -eq 'keep: checked out during the delete') 'checked out between the delete and the second read: kept'
    Assert-That ((TGit $main @('rev-parse', 'refs/heads/checkout-race')) -eq $crSha) 'the ref is recreated at the decided sha'
    Assert-That ((Get-Content -LiteralPath $log -Raw) -match "KEPT branch=checkout-race sha=$crSha pr=9: checked out during the delete, ref recreated at $crSha") 'logged as KEPT with the recreate'
}
finally {
    if ($script:held) { $script:held.Dispose() }
    Restore-GitLocalEnv $savedGitEnv
    # Unlock so cleanup of the throwaway repository works; the temp folder is ours.
    try { Get-ChildItem $tmp -Recurse -Force -ErrorAction SilentlyContinue | ForEach-Object { if ($_.Attributes -band 'ReadOnly') { $_.Attributes = 'Normal' } } } catch { }
    Remove-Item -LiteralPath $tmp -Recurse -Force -ErrorAction SilentlyContinue
}

if ($script:fail -gt 0) { Write-Host "SELFTEST FAILED: $($script:fail) check(s)"; exit 1 }
Write-Host 'SELFTEST PASSED'
exit 0
