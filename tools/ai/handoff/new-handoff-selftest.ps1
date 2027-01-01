# Self-test of new-handoff.ps1 (#5170). Runs a copy of the generator in a throwaway repository layout under the
# temp folder; it never writes to the real artifacts/handoff folder. Golden outputs are built inline below.
# Usage: pwsh tools/ai/handoff/new-handoff-selftest.ps1   (exit 0 = all checks passed)

$ErrorActionPreference = 'Stop'
$src = $PSScriptRoot
$tmp = Join-Path ([IO.Path]::GetTempPath()) ("handoff-selftest-" + [guid]::NewGuid().ToString('N').Substring(0, 8))
New-Item -ItemType Directory -Force -Path $tmp | Out-Null
$script:fail = 0

function Assert-That([bool]$Condition, [string]$Message) {
    if ($Condition) { Write-Host "  ok   $Message" } else { Write-Host "  FAIL $Message"; $script:fail++ }
}
function Write-Fixture([string]$Path, [string]$Text) {
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $Path) | Out-Null
    [IO.File]::WriteAllText($Path, $Text, (New-Object System.Text.UTF8Encoding($false)))
}
function Read-Fixture([string]$Path) { return ([IO.File]::ReadAllText($Path)) -replace "`r`n", "`n" }

try {
    # Layout: <tmp>/root/tools/ai/handoff (copy of the generator), <tmp>/root/artifacts/handoff (output),
    # <tmp>/private (fragments outside the "repository").
    $root = Join-Path $tmp 'root'
    $bin = Join-Path $root 'tools/ai/handoff'
    $out = Join-Path $root 'artifacts/handoff'
    $priv = Join-Path $tmp 'private'
    New-Item -ItemType Directory -Force -Path $bin, $priv, (Join-Path $root 'artifacts') | Out-Null
    & git init -q -b main $root 2>&1 | Out-Null
    Write-Fixture (Join-Path $root '.gitignore') ("artifacts" + "/`n")
    Copy-Item (Join-Path $src 'new-handoff.ps1') $bin
    Copy-Item (Join-Path $src 'handoff-template.md') $bin
    $gen = Join-Path $bin 'new-handoff.ps1'
    $tplPath = Join-Path $bin 'handoff-template.md'
    $realTemplate = Read-Fixture $tplPath

    function Invoke-Gen([string[]]$GenArgs) {
        $o = & pwsh -NoProfile -File $gen $GenArgs 2>&1
        return @{ Code = $LASTEXITCODE; Text = (($o | ForEach-Object { "$_" }) -join "`n") }
    }
    function New-State([hashtable]$Fragments, [hashtable]$Extra = @{}) {
        $s = [ordered]@{
            schema = 1; date = '2026-12-16'
            budget = [ordered]@{ weeklyPercentStart = 40; capPercent = 55; stopPercent = 53 }
            openPrs = @(@{ number = 1; head = 'a/b'; waitsFor = 'CI' }, @{ number = 2; head = 'c'; waitsFor = 'review' })
            fronts = @(@{ name = 'Front one'; issue = 7; status = 'running' })
            pendingDecisions = @(11, 12)
            fragments = $Fragments
        }
        foreach ($k in $Extra.Keys) { $s[$k] = $Extra[$k] }
        $p = Join-Path $tmp ("state-" + [guid]::NewGuid().ToString('N').Substring(0, 6) + '.json')
        Write-Fixture $p ($s | ConvertTo-Json -Depth 6)
        return $p
    }
    function Clear-Out { if (Test-Path $out) { Remove-Item -Recurse -Force $out } }

    Write-Fixture (Join-Path $priv 'role.md') "ROLE TEXT {{not_a_placeholder}}`n"
    Write-Fixture (Join-Path $priv 'extra.md') "EXTRA`n"

    # 1. Golden output with a fixture template.
    Write-Host 'golden output'
    $fixtureTemplate = "<!-- template-version: 3 -->`n<!-- part: prompt -->`nDay {{date}} v{{template_version}}`n{{budget}}`n{{open_prs}}`n{{include: role}}`n<!-- part: note -->`n{{fronts}}`n{{pending_decisions}}`n{{include: extra}}`n"
    Write-Fixture $tplPath $fixtureTemplate
    $st = New-State @{ role = (Join-Path $priv 'role.md'); extra = (Join-Path $priv 'extra.md') }
    Clear-Out
    $r = Invoke-Gen @('-State', $st)
    $bt = [char]96
    $expPrompt = "<!-- template: handoff-template v3 -->`nDay 2026-12-16 v3`nWeekly budget: started at 40%, cap 55%, stop at 53%.`n- #1 (head ${bt}a/b${bt}): waits for CI`n- #2 (head ${bt}c${bt}): waits for review`nROLE TEXT {{not_a_placeholder}}`n"
    $expNote = "<!-- template: handoff-template v3 -->`n- Front one (#7): running`n- #11`n- #12`nEXTRA`n"
    Assert-That ($r.Code -eq 0) "exit 0 (got $($r.Code): $($r.Text))"
    Assert-That ((Test-Path "$out/prompt-2026-12-16.md") -and (Read-Fixture "$out/prompt-2026-12-16.md") -ceq $expPrompt) 'prompt equals the golden text (fragment braces kept verbatim)'
    Assert-That ((Test-Path "$out/next-session-2026-12-16.md") -and (Read-Fixture "$out/next-session-2026-12-16.md") -ceq $expNote) 'note equals the golden text'
    Assert-That (@(Get-ChildItem $out -File).Count -eq 2) 'exactly two files written'

    # 2. -Date overrides the state date; -WhatIf writes nothing.
    Write-Host 'WhatIf and -Date'
    Clear-Out
    $r = Invoke-Gen @('-State', $st, '-Date', '2026-12-17', '-WhatIf')
    Assert-That ($r.Code -eq 0 -and $r.Text -match 'prompt-2026-12-17\.md' -and $r.Text -match 'next-session-2026-12-17\.md') '-WhatIf prints both paths'
    Assert-That (-not (Test-Path $out)) '-WhatIf writes nothing'

    # 3. Unfilled placeholder.
    Write-Host 'unfilled placeholder'
    Write-Fixture $tplPath ($fixtureTemplate -replace '\{\{budget\}\}', '{{budget_typo}}')
    Clear-Out
    $r = Invoke-Gen @('-State', $st)
    Assert-That ($r.Code -ne 0 -and $r.Text -match 'unfilled placeholder') 'an unknown placeholder fails the run'
    Assert-That (-not (Test-Path $out)) 'nothing is written on failure'
    Write-Fixture $tplPath ($fixtureTemplate + "{{ broken`n")
    $r = Invoke-Gen @('-State', $st)
    Assert-That ($r.Code -ne 0 -and $r.Text -match 'malformed placeholder') 'a malformed placeholder fails the run'
    Write-Fixture $tplPath $fixtureTemplate

    # 4. Missing fragment (path and key).
    Write-Host 'missing fragment'
    $stMissing = New-State @{ role = (Join-Path $priv 'absent.md'); extra = (Join-Path $priv 'extra.md') }
    $r = Invoke-Gen @('-State', $stMissing)
    Assert-That ($r.Code -ne 0 -and $r.Text -match 'fragment file not found') 'a fragment path that does not exist fails the run'
    $stNoKey = New-State @{ extra = (Join-Path $priv 'extra.md') }
    $r = Invoke-Gen @('-State', $stNoKey)
    Assert-That ($r.Code -ne 0 -and $r.Text -match "include 'role'") 'an include without a fragment entry fails the run'
    Assert-That (-not (Test-Path $out)) 'nothing is written on failure'

    # 5. Output outside artifacts/handoff.
    Write-Host 'output location'
    $r = Invoke-Gen @('-State', $st, '-OutDir', (Join-Path $tmp 'elsewhere'))
    Assert-That ($r.Code -ne 0 -and $r.Text -match 'outside artifacts/handoff') 'an output folder outside artifacts/handoff fails the run'
    $r = Invoke-Gen @('-State', $st, '-OutDir', (Join-Path $out '../escape'))
    Assert-That ($r.Code -ne 0 -and $r.Text -match 'outside artifacts/handoff') 'a .. escape out of artifacts/handoff fails the run'
    Assert-That (-not (Test-Path (Join-Path $tmp 'elsewhere')) -and -not (Test-Path (Join-Path (Join-Path $root 'artifacts') 'escape'))) 'no folder is created outside'

    # 6. Existing file without -Force; with -Force keeps a .bak.
    Write-Host 'overwrite protection'
    Clear-Out
    $null = Invoke-Gen @('-State', $st)
    Write-Fixture "$out/prompt-2026-12-16.md" "OLD`n"
    $r = Invoke-Gen @('-State', $st)
    Assert-That ($r.Code -ne 0 -and $r.Text -match 'without -Force') 'an existing file without -Force fails the run'
    Assert-That ((Read-Fixture "$out/prompt-2026-12-16.md") -ceq "OLD`n") 'the existing file is untouched'
    $r = Invoke-Gen @('-State', $st, '-Force')
    Assert-That ($r.Code -eq 0 -and (Read-Fixture "$out/prompt-2026-12-16.md") -ceq $expPrompt) '-Force rewrites the file'
    Assert-That ((Test-Path "$out/prompt-2026-12-16.md.bak") -and (Read-Fixture "$out/prompt-2026-12-16.md.bak") -ceq "OLD`n") '-Force keeps the previous content in a .bak copy'

    $r = Invoke-Gen @('-State', $st, '-Force')
    Assert-That ($r.Code -eq 0 -and (Test-Path "$out/prompt-2026-12-16.md.bak1")) 'a second -Force keeps the first .bak and adds .bak1'
    Assert-That ((Read-Fixture "$out/prompt-2026-12-16.md.bak") -ceq "OLD`n") 'the first backup still holds the original content'
    $r = Invoke-Gen @('-State', $st, '-WhatIf')
    Assert-That ($r.Code -eq 0 -and $r.Text -match 'would write') '-WhatIf with existing files still prints the paths'
    Clear-Out
    New-Item -ItemType Directory -Force -Path "$out/next-session-2026-12-16.md" | Out-Null
    $r = Invoke-Gen @('-State', $st, '-Force')
    Assert-That ($r.Code -ne 0 -and -not (Test-Path "$out/prompt-2026-12-16.md") -and @(Get-ChildItem $out -Filter '*.tmp').Count -eq 0) 'a failing target writes nothing (no partial output)'

    # 7. Fragment age warning.
    Write-Host 'stale fragment warning'
    Clear-Out
    $r = Invoke-Gen @('-State', $st)
    Assert-That ($r.Code -eq 0 -and $r.Text -notmatch 'last written') 'a fresh fragment produces no warning'
    (Get-Item (Join-Path $priv 'role.md')).LastWriteTimeUtc = [datetime]::UtcNow.AddDays(-40)
    Clear-Out
    $r = Invoke-Gen @('-State', $st)
    Assert-That ($r.Code -eq 0 -and $r.Text -match "fragment 'role'.*last written 4\d days ago") 'a 40-day-old fragment warns (default limit 30) and the run still succeeds'
    Clear-Out
    $r = Invoke-Gen @('-State', $st, '-MaxFragmentAgeDays', '60')
    Assert-That ($r.Code -eq 0 -and $r.Text -notmatch 'last written') 'the limit is configurable on the command line'
    $stAge = New-State @{ role = (Join-Path $priv 'role.md'); extra = (Join-Path $priv 'extra.md') } @{ fragmentMaxAgeDays = 10 }
    Clear-Out
    $r = Invoke-Gen @('-State', $stAge)
    Assert-That ($r.Code -eq 0 -and $r.Text -match 'limit 10') 'the limit is configurable in the state file'
    (Get-Item (Join-Path $priv 'role.md')).LastWriteTimeUtc = [datetime]::UtcNow

    # 8. Private text must stay out of tracked folders; schema checks.
    Write-Host 'privacy and schema'
    Write-Fixture (Join-Path $root 'tools/inside.md') "TRACKED`n"
    $stInside = New-State @{ role = (Join-Path $root 'tools/inside.md'); extra = (Join-Path $priv 'extra.md') }
    $r = Invoke-Gen @('-State', $stInside)
    Assert-That ($r.Code -ne 0 -and $r.Text -match 'inside the repository') 'a fragment inside a tracked folder is refused'
    $stExtra = New-State @{ role = (Join-Path $priv 'role.md'); extra = (Join-Path $priv 'extra.md') } @{ notes = 'free text' }
    $r = Invoke-Gen @('-State', $stExtra)
    Assert-That ($r.Code -ne 0 -and $r.Text -match "unknown key 'notes'") 'a free-text key in the state file is refused'
    $r = Invoke-Gen @('-State', $st, '-Date', '2026-13-45')
    Assert-That ($r.Code -ne 0 -and $r.Text -match 'date') 'an invalid date fails the run'

    # 8b. Privacy is decided by git (ignored and untracked), the budget order, the date warning, the worktree refusal.
    Write-Host 'git-based privacy, budget, date warning, worktree'
    Copy-Item $st (Join-Path $root 'tools/state-inside.json')
    $r = Invoke-Gen @('-State', (Join-Path $root 'tools/state-inside.json'))
    Assert-That ($r.Code -ne 0 -and $r.Text -match 'state file .* inside the repository') 'a state file inside a tracked folder is refused'
    $art = Join-Path $root 'artifacts'
    Write-Fixture (Join-Path $art 'ok.md') "OK`n"
    $stIgnored = New-State @{ role = (Join-Path $art 'ok.md'); extra = (Join-Path $art 'ok.md') }
    Copy-Item $stIgnored (Join-Path $art 'state-ok.json') -Force
    Clear-Out
    $r = Invoke-Gen @('-State', (Join-Path $art 'state-ok.json'))
    Assert-That ($r.Code -eq 0) "a git-ignored state file and fragments inside the repository are accepted (got $($r.Code): $($r.Text))"
    Write-Fixture (Join-Path $art 'forced.md') "FORCED`n"
    & git -C $root add -f (Join-Path $art 'forced.md') 2>&1 | Out-Null
    $stForced = New-State @{ role = (Join-Path $art 'forced.md'); extra = (Join-Path $priv 'extra.md') }
    $r = Invoke-Gen @('-State', $stForced)
    Assert-That ($r.Code -ne 0 -and $r.Text -match 'tracked or not git-ignored') 'a force-added file under artifacts is refused as a fragment'
    $stBudget = New-State @{ role = (Join-Path $priv 'role.md'); extra = (Join-Path $priv 'extra.md') } @{ budget = @{ weeklyPercentStart = 40; capPercent = 50; stopPercent = 53 } }
    $r = Invoke-Gen @('-State', $stBudget)
    Assert-That ($r.Code -ne 0 -and $r.Text -match 'capPercent .* below budget.stopPercent') 'capPercent below stopPercent is rejected'
    Clear-Out
    $r = Invoke-Gen @('-State', $st, '-Date', '2026-12-17')
    Assert-That ($r.Code -eq 0 -and $r.Text -match 'differs from the date in the state file') '-Date different from the state date warns'
    $wtBin = Join-Path $tmp 'wt/.claude/worktrees/x/tools/ai/handoff'
    New-Item -ItemType Directory -Force -Path $wtBin | Out-Null
    Copy-Item (Join-Path $bin 'new-handoff.ps1') $wtBin
    Copy-Item (Join-Path $bin 'handoff-template.md') $wtBin
    $o = & pwsh -NoProfile -File (Join-Path $wtBin 'new-handoff.ps1') -State $st 2>&1
    Assert-That ($LASTEXITCODE -ne 0 -and (($o | ForEach-Object { "$_" }) -join "`n") -match 'not from a worktree') 'running from a worktree is refused'

    # Case-sensitive containment (Linux semantics, forced by a switch so it can be checked on Windows).
    $wrongCase = Join-Path (Join-Path $root 'Artifacts') 'Handoff'
    $r = Invoke-Gen @('-State', $st, '-OutDir', $wrongCase, '-CaseSensitivePaths')
    Assert-That ($r.Code -ne 0 -and $r.Text -match 'outside artifacts/handoff') 'with case-sensitive paths a different-case output folder is refused'
    Clear-Out
    $r = Invoke-Gen @('-State', $st, '-OutDir', $wrongCase)
    if ($IsWindows) {
        Assert-That ($r.Code -eq 0) 'by default on Windows a differently cased output folder is accepted'
    }
    else {
        Assert-That ($r.Code -ne 0 -and $r.Text -match 'outside artifacts/handoff') 'by default on a non-Windows system a differently cased output folder is refused'
    }

    # Publication lock: a stale lock stops the run, and an interleaved second run is refused.
    Write-Host 'publication lock'
    Clear-Out
    New-Item -ItemType Directory -Force -Path $out | Out-Null
    Write-Fixture "$out/.handoff-2026-12-16.lock" "stale`n"
    $r = Invoke-Gen @('-State', $st)
    Assert-That ($r.Code -ne 0 -and $r.Text -match 'stale: delete that file') 'an existing lock stops the run and says how to remove it'
    Assert-That ((Test-Path "$out/.handoff-2026-12-16.lock") -and -not (Test-Path "$out/prompt-2026-12-16.md")) 'a lock owned by another run is left in place and nothing is written'
    Clear-Out
    $env:NEW_HANDOFF_TEST_NESTED_STATE = $st
    try { $r = Invoke-Gen @('-State', $st, '-Force') } finally { $env:NEW_HANDOFF_TEST_NESTED_STATE = $null }
    Assert-That ($r.Code -eq 0 -and $r.Text -match 'nested run exit 1 : .*another run is publishing') 'a second run started while the first holds the lock is refused'
    Assert-That ((Read-Fixture "$out/prompt-2026-12-16.md") -ceq $expPrompt -and (Read-Fixture "$out/next-session-2026-12-16.md") -ceq $expNote) 'the first run still publishes the golden pair'
    Assert-That (@(Get-ChildItem $out -Force | Where-Object { $_.Name -match '\.tmp$|\.lock$' }).Count -eq 0) 'no staging or lock file is left behind'

    Clear-Out
    $env:NEW_HANDOFF_TEST_BEFORE_LOCK_STATE = $st
    try { $r = Invoke-Gen @('-State', $st) } finally { $env:NEW_HANDOFF_TEST_BEFORE_LOCK_STATE = $null }
    Assert-That ($r.Code -ne 0 -and $r.Text -match 'published by another run meanwhile') 'a run that lost the race is refused without -Force after taking the lock'
    Assert-That ((Read-Fixture "$out/prompt-2026-12-16.md") -ceq $expPrompt) 'the file published by the winning run is untouched'
    Assert-That (@(Get-ChildItem $out -Force | Where-Object { $_.Name -match '\.tmp$|\.lock$|\.bak' }).Count -eq 0) 'the losing run leaves no lock, staging or backup file'

    # Rollback: when the second replacement fails, the first file is restored (needs an exclusive lock: Windows only).
    if ($IsWindows) {
        Clear-Out
        $null = Invoke-Gen @('-State', $st)
        Write-Fixture "$out/prompt-2026-12-16.md" "KEEP1`n"
        $lock = [IO.File]::Open("$out/next-session-2026-12-16.md", 'Open', 'Read', 'None')
        try { $r = Invoke-Gen @('-State', $st, '-Force') } finally { $lock.Dispose() }
        Assert-That ($r.Code -ne 0) 'a failing second replacement fails the run'
        Assert-That ((Read-Fixture "$out/prompt-2026-12-16.md") -ceq "KEEP1`n") 'the first file is rolled back to its previous content'
        Assert-That (@(Get-ChildItem $out -Filter '*.tmp').Count -eq 0) 'no staged .tmp file is left behind'
    }

    # 9. The real template renders from the committed example state with fixture fragments.
    Write-Host 'real template and example state'
    Write-Fixture $tplPath $realTemplate
    $ex = Get-Content (Join-Path $src 'handoff-state.example.json') -Raw | ConvertFrom-Json
    $frag = [ordered]@{}
    foreach ($p in $ex.fragments.PSObject.Properties) { $frag[$p.Name] = (Join-Path $priv 'extra.md') }
    $ex.fragments = [pscustomobject]$frag
    $exState = Join-Path $tmp 'example-state.json'
    Write-Fixture $exState ($ex | ConvertTo-Json -Depth 6)
    Clear-Out
    $r = Invoke-Gen @('-State', $exState)
    Assert-That ($r.Code -eq 0) "the example state renders with the real template (got $($r.Code): $($r.Text))"
    $p = "$out/prompt-2026-12-16.md"
    $n = "$out/next-session-2026-12-16.md"
    Assert-That ((Test-Path $p) -and (Test-Path $n)) 'prompt and note exist'
    if ((Test-Path $p) -and (Test-Path $n)) {
        $pt = Read-Fixture $p; $nt = Read-Fixture $n
        $stamp = '^<!-- template: handoff-template v\d+ -->'
        Assert-That ($pt -match $stamp -and $nt -match $stamp) 'both outputs start with the template version stamp'
        Assert-That ($pt -notmatch '\{\{[a-z]' -and $nt -notmatch '\{\{[a-z]') 'no placeholder is left in the outputs'
        Assert-That ($pt -match '#1001' -and $pt -match '#1002') 'state values reach the prompt'
        Assert-That ($nt -match '(?m)^\| Lane \| Status \| Next \|$' -and $nt -match '(?m)^\| example-lane \| stopped \| #1003, #1004 \|$') 'the lanes table is rendered in the note'
        Assert-That ($nt -match 'State at the orderly stop') 'stateLine reaches the note'
    }

    # 10. No personal data in the committed files: no e-mail address, no handle mention other than the bot, no artifacts path
    #     other than the documented output folder.
    Write-Host 'committed files'
    $emailRx = '[\w.+-]+@[\w-]+\.[\w.-]+'
    $handleRx = '(?<![\w.@])@[A-Za-z][\w-]*'
    $artifactsRx = 'artifacts' + '[/\\]' + '(?!handoff(?![\w-]))'
    foreach ($f in Get-ChildItem $src -File) {
        $t = Get-Content -LiteralPath $f.FullName -Raw
        Assert-That ($t -notmatch $emailRx) "$($f.Name): no e-mail address"
        $bad = @([regex]::Matches($t, $handleRx) | Where-Object { $_.Value -ne '@coderabbitai' })
        Assert-That ($bad.Count -eq 0) "$($f.Name): no handle mention (found: $((($bad | ForEach-Object { $_.Value }) -join ', ')))"
        Assert-That ($t -notmatch $artifactsRx) "$($f.Name): no artifacts path other than artifacts/handoff"
    }
    $expected = 'handoff-state.example.json', 'handoff-template.md', 'new-handoff-selftest.ps1', 'new-handoff.ps1', 'README.md'
    $actual = @(Get-ChildItem $src -File | ForEach-Object { $_.Name } | Sort-Object)
    Assert-That (($actual -join '|') -ceq (($expected | Sort-Object) -join '|')) "the folder holds exactly the documented files (found: $($actual -join ', '))"
}
finally {
    Remove-Item -Recurse -Force -LiteralPath $tmp -ErrorAction SilentlyContinue
}

if ($script:fail -gt 0) { Write-Host "$($script:fail) check(s) failed"; exit 1 }
Write-Host 'all checks passed'
exit 0
