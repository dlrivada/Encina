# tools/ai/priority/Test-Priority.ps1 — self-test for the #1552 priority pipeline's deterministic
# functions. No gh call, no local-model call: everything here runs against canned data.
#
# Usage: pwsh -NoProfile -File tools/ai/priority/Test-Priority.ps1        (exit 1 when any case fails)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '_priority-lib.ps1')

$script:passCount = 0
$script:failCount = 0

function Assert-Equal($Expected, $Actual, [string]$Label) {
    $isNum = { param($v) $v -is [double] -or $v -is [int] -or $v -is [decimal] }
    $bothNumeric = (& $isNum $Expected) -and (& $isNum $Actual)
    # Numeric comparison avoids a culture-dependent string round trip: under a comma-decimal culture,
    # [string]100.0 and a naive re-parse of "100.0" as a thousands-grouped integer would disagree.
    $equal = if ($bothNumeric) { [Math]::Abs([double]$Expected - [double]$Actual) -lt 0.0001 } else { [string]$Expected -eq [string]$Actual }
    if ($equal) {
        $script:passCount++
    }
    else {
        $script:failCount++
        Write-Output "FAIL: $Label — expected '$Expected', got '$Actual'"
    }
}

function Assert-True([bool]$Condition, [string]$Label) {
    if ($Condition) { $script:passCount++ }
    else { $script:failCount++; Write-Output "FAIL: $Label" }
}

function Invoke-TestBlock([string]$Label, [scriptblock]$Body) {
    # A block that throws (a function missing on unfixed code, an unexpected error) counts as one failure; the
    # remaining blocks still run.
    try { & $Body } catch { $script:failCount++; Write-Output "FAIL: $Label threw: $($_.Exception.Message)" }
}

# --- Age cap logic ---------------------------------------------------------------------------
$now = [datetime]::Parse('2026-09-28T00:00:00Z').ToUniversalTime()
Assert-Equal 0 (Get-PriorityAgeScore -CreatedAtUtc $now -NowUtc $now) 'age: 0 days open scores 0'
Assert-Equal 50 (Get-PriorityAgeScore -CreatedAtUtc $now.AddDays(-90) -NowUtc $now) 'age: 90 of 180 days scores 50'
Assert-Equal 100 (Get-PriorityAgeScore -CreatedAtUtc $now.AddDays(-180) -NowUtc $now) 'age: exactly 180 days scores 100 (cap boundary)'
Assert-Equal 100 (Get-PriorityAgeScore -CreatedAtUtc $now.AddDays(-400) -NowUtc $now) 'age: 400 days open is capped at 100'

# --- Milestone -> fit mapping (#1552 decision 3, every entry) --------------------------------
$fitCases = [ordered]@{
    'v0.14.0'                 = 100
    'v0.15.0'                 = 90
    'v0.16.0'                 = 85
    'v0.17.0'                 = 80
    'v0.18.0'                 = 75
    'v0.19.0'                 = 70
    'v0.20.0'                 = 65
    'v0.21.0'                 = 60
    'v0.22.0'                 = 55
    'v1.0.0-rc.1'             = 50
}
foreach ($k in $fitCases.Keys) {
    Assert-Equal $fitCases[$k] (Get-PriorityMilestoneFitScore -MilestoneTitle $k) "fit: milestone '$k'"
}
# A milestone title with a trailing description still matches on its leading token.
Assert-Equal 100 (Get-PriorityMilestoneFitScore -MilestoneTitle 'v0.14.0 — Hardening') 'fit: milestone with trailing description'
Assert-Equal 40 (Get-PriorityMilestoneFitScore -MilestoneTitle $null) 'fit: no milestone scores 40'
Assert-Equal 40 (Get-PriorityMilestoneFitScore -MilestoneTitle '') 'fit: empty milestone scores 40'
Assert-Equal 40 (Get-PriorityMilestoneFitScore -MilestoneTitle 'v9.9.9-unknown') 'fit: unrecognized milestone falls back to 40'

# --- Effort checkbox parsing: the three template shapes (#1552 decision 8) -------------------
$effortSmall = "## Effort Estimate`n`n- [x] Small (< 1 hour)`n- [ ] Medium (1-4 hours)`n- [ ] Large (> 4 hours)`n`n## Related Issues`n"
$r = Get-PriorityEffortCheckboxScore -Body $effortSmall
Assert-Equal 100 $r.Score 'effort: Small ticked scores 100'
Assert-True $r.Ticked 'effort: Small ticked reports Ticked=true'

$effortMedium = "## Effort Estimate`n`n- [ ] Small (< 1 hour)`n- [X] Medium (1-4 hours)`n- [ ] Large (> 4 hours)`n"
$r = Get-PriorityEffortCheckboxScore -Body $effortMedium
Assert-Equal 60 $r.Score 'effort: Medium ticked (uppercase X) scores 60'

$effortLarge = "## Effort Estimate`n`n- [ ] Small (< 1 hour)`n- [ ] Medium (1-4 hours)`n- [x] Large (> 4 hours)`n"
$r = Get-PriorityEffortCheckboxScore -Body $effortLarge
Assert-Equal 25 $r.Score 'effort: Large ticked scores 25'

$effortUnticked = "## Effort Estimate`n`n- [ ] Small (< 1 hour)`n- [ ] Medium (1-4 hours)`n- [ ] Large (> 4 hours)`n"
$r = Get-PriorityEffortCheckboxScore -Body $effortUnticked
Assert-Equal '' $r.Score 'effort: nothing ticked falls back to judged (Score is null)'
Assert-True (-not $r.Ticked) 'effort: nothing ticked reports Ticked=false'

$effortNoSection = "## Description`n`nSome text with no Effort Estimate section at all.`n"
$r = Get-PriorityEffortCheckboxScore -Body $effortNoSection
Assert-Equal '' $r.Score 'effort: missing section falls back to judged (Score is null)'
Assert-True (-not $r.Ticked) 'effort: missing section reports Ticked=false'

# --- Dependency-reference parsing (#1552 decisions 1, 8) -------------------------------------
$depBody = 'This is blocked by #100 and also Depends on #200. See #300 for background. Requires #400 too. Needs #500. After #600 lands.'
$targets = Get-PriorityDependencyTargets -Body $depBody -SelfNumber 999
Assert-Equal '100,200,400,500,600' ($targets -join ',') 'dependencies: keyword references collected, mere mention (see #300) excluded'

$selfRefBody = "blocked by #999 and blocked by #700"
$targets2 = Get-PriorityDependencyTargets -Body $selfRefBody -SelfNumber 999
Assert-Equal '700' ($targets2 -join ',') 'dependencies: a self-reference is never counted'

$noDeps = Get-PriorityDependencyTargets -Body '' -SelfNumber 1
Assert-Equal 0 $noDeps.Count 'dependencies: empty body yields no targets'

$partOfBody = 'This feature is part of epic #123 and also part of #456.'
$targets3 = Get-PriorityDependencyTargets -Body $partOfBody -SelfNumber 999
Assert-Equal '123,456' ($targets3 -join ',') 'dependencies: "part of epic #n" and "part of #n" are both counted'

$multiNumberBody = 'Blocked by #100, #101 and #102. See #200 elsewhere.'
$targets4 = Get-PriorityDependencyTargets -Body $multiNumberBody -SelfNumber 999
Assert-Equal '100,101,102' ($targets4 -join ',') 'dependencies: every #n in the same clause after one keyword is counted, capped at the sentence end'
Assert-True (-not ($targets4 -contains 200)) 'dependencies: an unrelated later mention (see #200) in the next sentence is not swept into the earlier clause'

$multiLineBody = "Requires #700, #750`nSee #800 on the next line."
$targets5 = Get-PriorityDependencyTargets -Body $multiLineBody -SelfNumber 999
Assert-Equal '700,750' ($targets5 -join ',') 'dependencies: a clause captures every #n up to a newline, and the newline still excludes the next line'

$decimalBody = 'Requires v2.5 fix, see #100 and #101 for details.'
$targets6 = Get-PriorityDependencyTargets -Body $decimalBody -SelfNumber 999
Assert-Equal '100,101' ($targets6 -join ',') 'dependencies: a decimal like "v2.5" does not end the clause early (its period has no space+capital after it)'

$abbreviationBody = 'Depends on e.g. the auth module, see #100 and #101 for the design.'
$targets7 = Get-PriorityDependencyTargets -Body $abbreviationBody -SelfNumber 999
Assert-Equal '100,101' ($targets7 -join ',') 'dependencies: an abbreviation like "e.g." does not end the clause early'

$twoSentenceBody = 'Requires #900. The next sentence mentions #901 with no keyword.'
$targets8 = Get-PriorityDependencyTargets -Body $twoSentenceBody -SelfNumber 999
Assert-Equal '900' ($targets8 -join ',') 'dependencies: a real sentence break (period, space, capital letter) still ends the clause'

Assert-Equal 0 (Get-PriorityUnblockingScore -DependentCount 0) 'unblocking: 0 dependents scores 0'
Assert-Equal 50 (Get-PriorityUnblockingScore -DependentCount 2) 'unblocking: 2 dependents scores 50'
Assert-Equal 100 (Get-PriorityUnblockingScore -DependentCount 4) 'unblocking: 4 dependents scores 100 (cap boundary)'
Assert-Equal 100 (Get-PriorityUnblockingScore -DependentCount 10) 'unblocking: 10 dependents is capped at 100'

# --- Class assignment (#1552 decision 2) ------------------------------------------------------
Assert-Equal 'epics' (Get-PriorityIssueClass -Title '[EPIC] Something big' -MilestoneTitle 'v0.14.0') 'class: [EPIC] title is not ranked'
Assert-Equal 'post-1.0' (Get-PriorityIssueClass -Title '[FEATURE] Later' -MilestoneTitle 'Post-1.0: Someday') 'class: Post-1.0 milestone is not ranked'
Assert-Equal 'ranked' (Get-PriorityIssueClass -Title '[BUG] Fix it' -MilestoneTitle 'v0.14.0') 'class: everything else with a v0.x milestone is ranked'
Assert-Equal 'ranked' (Get-PriorityIssueClass -Title '[BUG] Fix it' -MilestoneTitle $null) 'class: no milestone is ranked (needs-milestone flag handled by the caller)'

# --- Total and rank computation, tie ordering (#1552 decision 5) ----------------------------
$fullScores = @{ unblocking = 100; importance = 100; regulatory = 100; transversality = 100; method = 100; effort = 100; fit = 100; age = 100 }
Assert-Equal 100.0 (Get-PriorityTotal -Scores $fullScores) 'total: all-100 scores sum to weight total / 100 = 100.0'
$zeroScores = @{ unblocking = 0; importance = 0; regulatory = 0; transversality = 0; method = 0; effort = 0; fit = 0; age = 0 }
Assert-Equal 0.0 (Get-PriorityTotal -Scores $zeroScores) 'total: all-0 scores sum to 0.0'
$onlyImportance = @{ unblocking = 0; importance = 100; regulatory = 0; transversality = 0; method = 0; effort = 0; fit = 0; age = 0 }
Assert-Equal 18.0 (Get-PriorityTotal -Scores $onlyImportance) 'total: importance alone contributes its 18-point weight'
$missingCriterion = @{ unblocking = 100 }
Assert-Equal 18.0 (Get-PriorityTotal -Scores $missingCriterion) 'total: a missing criterion counts as 0'

$older = @{ Number = 1; Total = 50.0; CreatedAtUtc = '2026-01-01T00:00:00Z' }
$newer = @{ Number = 2; Total = 50.0; CreatedAtUtc = '2026-06-01T00:00:00Z' }
$highest = @{ Number = 3; Total = 90.0; CreatedAtUtc = '2026-08-01T00:00:00Z' }
$rankedList = Get-PriorityRankedList -Items @($newer, $older, $highest)
Assert-Equal 3 $rankedList[0].Number 'rank: highest total ranks first'
Assert-Equal 1 $rankedList[1].Number 'rank: a tie is broken by the older issue first'
Assert-Equal 2 $rankedList[2].Number 'rank: a tie leaves the newer issue after the older one'
Assert-Equal 1 $rankedList[0].Rank 'rank: ranks are 1-based'
Assert-Equal 3 $rankedList[2].Rank 'rank: the last item gets the last rank number'

# --- Override application ---------------------------------------------------------------------
$scoresForOverride = @{ unblocking = 0; importance = 20; regulatory = 0; transversality = 0; method = 0; effort = 0; fit = 0; age = 0 }
$overrides = @(
    [pscustomobject]@{ issue = 42; criterion = 'importance'; score = 90; reason = 'maintainer call: security-adjacent' },
    [pscustomobject]@{ issue = 43; criterion = 'importance'; score = 10; reason = 'wrong issue number, must not apply' }
)
$applied = Merge-PriorityOverrides -Scores $scoresForOverride -IssueNumber 42 -Overrides $overrides
Assert-Equal 90 $scoresForOverride['importance'] 'override: applies the override matching the issue number'
Assert-Equal 1 $applied.Count 'override: only the matching override is reported as applied'

$scoresUntouched = @{ importance = 20 }
Merge-PriorityOverrides -Scores $scoresUntouched -IssueNumber 999 -Overrides $overrides | Out-Null
Assert-Equal 20 $scoresUntouched['importance'] 'override: an issue with no matching override is left untouched'

# --- Fingerprint (#5040): title + first 4000 body characters, independent of line endings and normalization ---
Invoke-TestBlock 'fingerprint' {
    $fp = Get-PriorityFingerprint -Title 'T' -Body "a`r`nb"
    Assert-Equal $fp (Get-PriorityFingerprint -Title 'T' -Body "a`nb") 'fingerprint: CRLF and LF give the same fingerprint'
    Assert-True ($fp -cmatch '^[0-9A-F]{64}$') 'fingerprint: uppercase SHA-256 hex'
    Assert-Equal (Get-PriorityFingerprint -Title "Cafe$([char]0x0301)" -Body '') (Get-PriorityFingerprint -Title "Caf$([char]0xE9)" -Body '') 'fingerprint: NFD and NFC text give the same fingerprint'
    $long = 'x' * 4000
    Assert-Equal (Get-PriorityFingerprint -Title 'T' -Body "$long tail one") (Get-PriorityFingerprint -Title 'T' -Body "$long tail two") 'fingerprint: a change after the first 4000 body characters is ignored'
    Assert-True ((Get-PriorityFingerprint -Title 'T2' -Body "a`nb") -ne $fp) 'fingerprint: a title change changes it'
    Assert-True ((Get-PriorityFingerprint -Title 'T' -Body "a`nc") -ne $fp) 'fingerprint: a body change changes it'
}

# --- gh output decoding (#5040, #2377): the same body decodes the same whatever the console code page ---------
Invoke-TestBlock 'gh decoding' {
    $sample = "Caf$([char]0xE9) $([char]0x2014) na$([char]0xEF)ve $([char]::ConvertFromUtf32(0x1F642)) $([char]0xD1)and$([char]0xFA)"
    $b64 = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($sample))
    # A native process this test controls writes the raw UTF-8 bytes to stdout, as gh does.
    $writer = "`$b = [Convert]::FromBase64String('$b64'); `$o = [Console]::OpenStandardOutput(); `$o.Write(`$b, 0, `$b.Length); `$o.Flush()"
    $pwshExe = (Get-Command pwsh).Source
    $saved = [Console]::OutputEncoding
    try {
        [Console]::OutputEncoding = [Text.Encoding]::GetEncoding(850)
        $direct = (& $pwshExe -NoProfile -Command $writer) -join "`n"
        $viaCp850 = Invoke-PriorityGh -FilePath $pwshExe -Arguments @('-NoProfile', '-Command', $writer)
        $after = [Console]::OutputEncoding.CodePage
        [Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
        $viaUtf8 = Invoke-PriorityGh -FilePath $pwshExe -Arguments @('-NoProfile', '-Command', $writer)
    }
    finally { [Console]::OutputEncoding = $saved }
    Assert-True ($direct -ne $sample) 'gh decoding: control, a plain native call under cp850 returns mojibake'
    Assert-Equal $sample $viaCp850.Output 'gh decoding: under cp850 the helper returns the original text'
    Assert-Equal $sample $viaUtf8.Output 'gh decoding: under UTF-8 the helper returns the original text'
    Assert-Equal 0 $viaCp850.ExitCode 'gh decoding: the exit code is returned'
    Assert-Equal 850 $after 'gh decoding: the previous console encoding is restored'
    Assert-Equal (Get-PriorityFingerprint -Title 'T' -Body $viaCp850.Output) (Get-PriorityFingerprint -Title 'T' -Body $viaUtf8.Output) 'gh decoding: the same body has the same fingerprint under both code pages'
}

$script:tempRoots = New-Object System.Collections.Generic.List[string]
function New-TestDir {
    $d = Join-Path ([IO.Path]::GetTempPath()) ('priority-5040-' + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Force -Path (Join-Path $d 'artifacts/priority') | Out-Null
    $script:tempRoots.Add($d)
    return $d
}

# --- Manual adjustments (#5040): validated, summed per issue, re-applied after the label bonus ---------------
Invoke-TestBlock 'adjustments' {
    $file = Join-Path (New-TestDir) 'adjustments.json'
    Set-Content $file '[{"issue":42,"delta":100,"reason":"boost","by":"maintainer","atUtc":"2026-12-10T10:00:00Z"},{"issue":42,"delta":-20.5,"reason":"trim","by":"maintainer","atUtc":"2026-12-10T11:00:00Z"},{"issue":7,"delta":5,"reason":"x","by":"m","atUtc":"2026-12-10T11:00:00Z"}]'
    $adj = Read-PriorityAdjustments -Path $file
    $m = Merge-PriorityAdjustments -IssueNumber 42 -Adjustments $adj
    Assert-Equal 79.5 $m.Delta 'adjustments: the deltas of one issue are summed'
    Assert-Equal 2 @($m.Applied).Count 'adjustments: only the entries of that issue are applied'
    Assert-Equal 0 (Merge-PriorityAdjustments -IssueNumber 1 -Adjustments $adj).Delta 'adjustments: an issue without entries gets 0'
    Assert-Equal 0 @(Read-PriorityAdjustments -Path "$file.missing").Count 'adjustments: a missing file means no adjustments'
    $ok = '{"issue":1,"delta":1,"reason":"ok","by":"m","atUtc":"2026-12-10T10:00:00Z"}'
    foreach ($bad in @(
            @("[$ok,{`"delta`":1,`"reason`":`"x`",`"by`":`"m`",`"atUtc`":`"2026-12-10T10:00:00Z`"}]", 'entry 1', 'a missing issue'),
            @('[{"issue":1,"delta":"abc","reason":"x","by":"m","atUtc":"2026-12-10T10:00:00Z"}]', 'entry 0', 'a non-numeric delta'),
            @('[{"issue":1,"delta":1,"reason":" ","by":"m","atUtc":"2026-12-10T10:00:00Z"}]', 'entry 0', 'an empty reason'),
            @('[{"issue":1,"delta":1,"reason":"x","by":"m","atUtc":"not a date"}]', 'entry 0', 'an invalid atUtc'),
            @('{"issue":1}', 'array', 'a top-level object'))) {
        Set-Content $file $bad[0]
        $msg = try { $null = Read-PriorityAdjustments -Path $file; '' } catch { $_.Exception.Message }
        Assert-True ($msg -match [regex]::Escape($bad[1])) "adjustments: $($bad[2]) throws naming '$($bad[1])' (got '$msg')"
    }
    # The -Issue path re-applies the current file to every ranked entry: baseTotal + label bonus + adjustment.
    $entry = @{ number = 42; baseTotal = 40.0; urgent = $true; p0Mandatory = $false; total = 140.0; flags = @('urgent') }
    Set-PriorityEntryAdjustment -Entry $entry -Adjustments $adj
    Assert-Equal 219.5 $entry.total 'adjustments: a re-applied total is baseTotal + label bonus + adjustment'
    Assert-True ($entry.flags -contains 'adjusted' -and $entry.flags -contains 'urgent') 'adjustments: the adjusted flag is added, the others kept'
    Assert-Equal 2 @($entry.adjustments).Count 'adjustments: the entry lists the applied adjustments'
    Set-PriorityEntryAdjustment -Entry $entry -Adjustments @()
    Assert-True ($entry.total -eq 140.0 -and $entry.flags -notcontains 'adjusted') 'adjustments: a removed adjustment leaves the entry'
}

# --- The judgement store (#5040 decisions 3 and 9, corrections C3 and C9) ----------------------------------
Invoke-TestBlock 'judgement store' {
    $jf = Join-Path (New-TestDir) 'judgements.json'
    Assert-True ($null -eq (Read-PriorityJudgements -Path $jf)) 'judgements: no file and no .bak reads as null (the migration may run)'
    Set-Content $jf '{"schema":1,"rubricHash":"R","issues":{"1":{"fingerprint":"DISK","judgedAtUtc":"2026-12-10T12:00:00Z"},"2":{"fingerprint":"OTHER","judgedAtUtc":"2026-12-10T10:00:00Z"}}}'
    $mine = @{ '1' = @{ fingerprint = 'MINE-OLDER'; judgedAtUtc = '2026-12-10T11:00:00Z' }; '3' = @{ fingerprint = 'NEW'; judgedAtUtc = '2026-12-10T11:00:00Z' } }
    $merged = Save-PriorityJudgements -Path $jf -Issues $mine -RubricHash 'R2'
    $back = Read-PriorityJudgements -Path $jf
    Assert-Equal '1,2,3' (@($back.issues.Keys | Sort-Object { [int]$_ }) -join ',') 'judgements: a save keeps the records another run wrote meanwhile'
    Assert-Equal 'DISK' $back.issues['1'].fingerprint 'judgements: per issue the later judgedAtUtc wins'
    Assert-Equal 'NEW' $back.issues['3'].fingerprint 'judgements: a new record is added'
    Assert-Equal 'DISK' $merged['1'].fingerprint 'judgements: the save returns the merged records'
    Assert-True (Test-Path "$jf.bak") 'judgements: the previous file is kept as judgements.json.bak'
    Set-Content $jf 'not json {'
    $msg = try { $null = Read-PriorityJudgements -Path $jf; '' } catch { $_.Exception.Message }
    Assert-True ($msg -ne '') 'judgements: an unparseable file throws'
    $msg = try { $null = Save-PriorityJudgements -Path $jf -Issues $mine -RubricHash 'R'; '' } catch { $_.Exception.Message }
    Assert-True ($msg -ne '' -and (Get-Content $jf -Raw).Trim() -eq 'not json {') 'judgements: a save never overwrites an unparseable file'
    Remove-Item $jf
    $msg = try { $null = Read-PriorityJudgements -Path $jf; '' } catch { $_.Exception.Message }
    Assert-True ($msg -match '\.bak') 'judgements: a missing file with a .bak left throws instead of allowing the migration'
}

# --- New-ScoredEntry reuse (#1560, #5040): a matching fingerprint reuses the judged criteria ----------------
# score-issues.ps1 is dot-sourced (invocation name '.') purely for its function definitions —
# the script itself detects that and returns before the -All/-Issue body runs, so this triggers
# no gh call, no collect-issues.ps1 refresh and no local-model call (the model call is stubbed below).
. (Join-Path $PSScriptRoot 'score-issues.ps1')

$cacheJson = '{"importance":{"score":80,"why":"x"},"regulatory":{"score":10,"why":"x"},"transversality":{"score":50,"why":"x"},"method":{"score":30,"why":"x"},"effort":{"score":60,"why":"x"}}'
$cacheRoot = New-TestDir
$modelOutDir = Join-Path $cacheRoot 'artifacts/priority/model-out'
$modelInDir = Join-Path $cacheRoot 'artifacts/priority/model-in'
New-Item -ItemType Directory -Force -Path $modelOutDir, $modelInDir | Out-Null
$RubricFile = Join-Path $PSScriptRoot 'rubric.md'
$Root = $cacheRoot
$script:modelCalls = 0
function Invoke-PriorityModelCall {
    param([string]$Task, [string]$InputFile, [string]$OutFile, [string]$LedgerFile)
    $script:modelCalls++
    Set-Content -Path $OutFile -Value $cacheJson -Encoding utf8
    return @{ ExitCode = 0; Log = 'stub' }
}

function New-TestJudgement([string]$Title, [string]$Body, $ModelEffort = @{ score = 45; why = 'previous effort why' }) {
    return @{
        fingerprint       = Get-PriorityFingerprint -Title $Title -Body $Body
        rubricHash        = 'test'
        scores            = @{ importance = 70; regulatory = 20; transversality = 40; method = 55; effort = 45 }
        why               = @{ importance = 'previous importance why'; regulatory = 'previous regulatory why'; transversality = 'previous transversality why'; method = 'previous method why'; effort = 'previous effort why' }
        source            = @{ importance = 'model'; regulatory = 'model'; transversality = 'model'; method = 'model'; effort = 'model' }
        modelEffort       = $ModelEffort
        judgedAtUtc       = '2026-01-01T12:00:00Z'
        lastSeenUpdatedAt = '2026-01-01T12:00:00Z'
    }
}

$resumeBody = "## Description`n`nSome debt.`n`n## Effort Estimate`n`n- [ ] Small (< 1 hour)`n- [ ] Medium (1-4 hours)`n- [ ] Large (> 4 hours)`n"
$tickedBody = "## Description`n`nSome debt.`n`n## Effort Estimate`n`n- [x] Small (< 1 hour)`n- [ ] Medium (1-4 hours)`n- [ ] Large (> 4 hours)`n"
$urgentBase = [ordered]@{ number = 1700; title = '[BUG] x'; milestone = 'v0.15.0'; createdAt = '2026-06-01T00:00:00Z'; body = $tickedBody; dependents = @() }

Invoke-TestBlock 'reuse' {
    $freshIssue = [ordered]@{
        number     = 1600
        title      = '[DEBT] Fresh title after milestone assigned'
        milestone  = 'v0.15.0'
        createdAt  = '2026-06-01T00:00:00Z'
        updatedAt  = '2026-12-01T00:00:00Z'
        body       = $resumeBody
        dependents = @(10, 11, 12)
    }
    $script:modelCalls = 0
    $r = New-ScoredEntry -IssueRecord $freshIssue -Overrides @() -Judgement (New-TestJudgement $freshIssue.title $resumeBody)
    $resumed = $r.Entry
    Assert-Equal 0 $script:modelCalls 'reuse: a matching fingerprint makes no model call'
    Assert-Equal 'reused-fingerprint' $r.Outcome 'reuse: the outcome names the fingerprint reuse'
    Assert-Equal 'v0.15.0' $resumed.milestone 'reuse: fresh milestone replaces the previous (stale) one'
    Assert-Equal '[DEBT] Fresh title after milestone assigned' $resumed.title 'reuse: title is recomputed from the fresh record'
    Assert-Equal 90 $resumed.scores.fit 'reuse: fit is recomputed from the fresh milestone'
    Assert-Equal 75 $resumed.scores.unblocking 'reuse: unblocking is recomputed from the fresh dependents (3 x 25)'
    Assert-Equal 0 $resumed.flags.Count 'reuse: needs-milestone flag drops once a fresh milestone exists'
    Assert-Equal 70 $resumed.scores.importance 'reuse: importance is reused from the judgement record'
    Assert-Equal 'previous importance why' $resumed.why.importance 'reuse: importance why is reused from the judgement record'
    Assert-Equal 'model' $resumed.source.importance 'reuse: importance source is reused from the judgement record'
    Assert-Equal 20 $resumed.scores.regulatory 'reuse: regulatory is reused from the judgement record'
    Assert-Equal 40 $resumed.scores.transversality 'reuse: transversality is reused from the judgement record'
    Assert-Equal 55 $resumed.scores.method 'reuse: method is reused from the judgement record'
    Assert-Equal 45 $resumed.scores.effort 'reuse: effort is the recorded model effort when the checkbox is unticked'
    Assert-Equal 'previous effort why' $resumed.why.effort 'reuse: effort why is reused with the score'
    Assert-Equal '2026-01-01T12:00:00Z' $resumed.judgedAtUtc 'reuse: judgedAtUtc keeps the recorded judged timestamp'
    Assert-True ($resumed.scoredAtUtc -ne '2026-01-01T12:00:00Z') 'reuse: scoredAtUtc is always stamped fresh, never reused'
    Assert-Equal '2026-12-01T00:00:00Z' $r.Judgement.lastSeenUpdatedAt 'reuse: the record notes the updatedAt it saw'
    Assert-True (-not $resumed.Contains('bodyHash')) 'reuse: entries carry no encoding-dependent bodyHash'

    # A ticked effort checkbox wins over the recorded model effort.
    $tickedIssue = [ordered]@{ number = 1600; title = '[DEBT] Fresh title, effort now ticked'; milestone = 'v0.15.0'; createdAt = '2026-06-01T00:00:00Z'; body = $tickedBody; dependents = @() }
    $resumedTicked = (New-ScoredEntry -IssueRecord $tickedIssue -Overrides @() -Judgement (New-TestJudgement $tickedIssue.title $tickedBody)).Entry
    Assert-Equal 100 $resumedTicked.scores.effort 'reuse: a ticked effort checkbox overrides the recorded model effort'
    Assert-Equal 'Effort Estimate checkbox ticked' $resumedTicked.why.effort 'reuse: checkbox effort why replaces the recorded why'
    Assert-Equal 'checkbox' $resumedTicked.source.effort 'reuse: checkbox effort source replaces the model source'
    Assert-Equal 70 $resumedTicked.scores.importance 'reuse: importance is still reused when effort comes from the checkbox'
    $null = New-ScoredEntry -IssueRecord $tickedIssue -Overrides @() -Judgement (New-TestJudgement $tickedIssue.title $tickedBody $null)
    Assert-Equal 0 $script:modelCalls 'reuse: a ticked checkbox needs no model effort'

    # An override is still re-applied on top of the reused judged scores.
    $resumeOverrides = @([pscustomobject]@{ issue = 1600; criterion = 'importance'; score = 5; reason = 'maintainer call: deprioritize on resume' })
    $resumedOverridden = (New-ScoredEntry -IssueRecord $freshIssue -Overrides $resumeOverrides -Judgement (New-TestJudgement $freshIssue.title $resumeBody)).Entry
    Assert-Equal 5 $resumedOverridden.scores.importance 'reuse: an override still applies on top of a reused judged score'
    Assert-Equal 'maintainer call: deprioritize on resume' $resumedOverridden.why.importance 'reuse: override why replaces the reused why'
    Assert-Equal 'override' $resumedOverridden.source.importance 'reuse: override source replaces the reused model source'

    # A changed title or body calls the model once and records the new fingerprint and the raw model effort.
    $r = New-ScoredEntry -IssueRecord $freshIssue -Overrides @() -Judgement (New-TestJudgement 'an older title' $resumeBody)
    Assert-Equal 1 $script:modelCalls 'reuse: a fingerprint mismatch calls the model once'
    Assert-Equal 'judged' $r.Outcome 'reuse: the outcome names the model judgement'
    Assert-Equal 80 $r.Entry.scores.importance 'reuse: the judged entry takes the model reply'
    Assert-Equal (Get-PriorityFingerprint -Title $freshIssue.title -Body $resumeBody) $r.Judgement.fingerprint 'reuse: the new record stores the current fingerprint'
    Assert-Equal 60 $r.Judgement.modelEffort.score 'reuse: the new record keeps the raw model effort'

    # A record without a model effort and an unticked checkbox: one call, for effort; the four criteria stay.
    $script:modelCalls = 0
    $r = New-ScoredEntry -IssueRecord $freshIssue -Overrides @() -Judgement (New-TestJudgement $freshIssue.title $resumeBody $null)
    Assert-Equal 1 $script:modelCalls 'reuse: a missing model effort with no ticked checkbox calls the model'
    Assert-Equal 70 $r.Entry.scores.importance 'reuse: the effort-only call keeps the recorded importance'
    Assert-Equal 60 $r.Entry.scores.effort 'reuse: the effort-only call takes the model effort'
    Assert-Equal 60 $r.Judgement.modelEffort.score 'reuse: the effort-only call records the model effort'
}

# --- End to end through the script (#5040): temp roots and a stubbed model only ------------------------------
# ENCINA_PRIORITY_MODEL_STUB makes score-issues.ps1 copy this reply instead of calling the local model and log
# one line per call in <stub>.calls. Every run passes -NoCollect (or -DryRun / -RejudgeAll without -Force).
$scorer = Join-Path $PSScriptRoot 'score-issues.ps1'
$stubReply = Join-Path (New-TestDir) 'stub-reply.json'
Set-Content $stubReply $cacheJson
$env:ENCINA_PRIORITY_MODEL_STUB = $stubReply
function Invoke-TestScorer([string[]]$Arguments) {
    Remove-Item "$stubReply.calls" -Force -ErrorAction SilentlyContinue
    $out = & pwsh -NoProfile -File $scorer @Arguments 2>&1 | Out-String
    $code = $LASTEXITCODE
    $calls = if (Test-Path "$stubReply.calls") { @(Get-Content "$stubReply.calls").Count } else { 0 }
    return @{ Out = $out; Code = $code; Calls = $calls }
}
function New-TestIssue([int]$Number, [string]$Title, [string]$Body, [string[]]$Labels = @(), [string]$Milestone = 'v0.15.0') {
    return [ordered]@{ number = $Number; title = $Title; labels = @($Labels); milestone = $Milestone; createdAt = '2026-01-01T00:00:00Z'; updatedAt = '2026-12-01T00:00:00Z'; body = $Body; dependents = @() }
}
function Write-TestIssues([string]$Dir, [array]$Issues, [switch]$NoWatermark) {
    # The watermark marks a cache written by the UTF-8 collect; the migration seeds only from such a cache (#5040).
    $cache = [ordered]@{ issues = $Issues }
    if (-not $NoWatermark) { $cache.collectWatermarkUtc = '2026-12-01T00:00:00Z' }
    $cache | ConvertTo-Json -Depth 8 | Set-Content (Join-Path $Dir 'artifacts/priority/issues.json') -Encoding utf8
}
function Get-TestEntry([string]$Dir, [int]$Number) {
    $s = Get-Content (Join-Path $Dir 'artifacts/priority/scores.json') -Raw | ConvertFrom-Json -DateKind String
    return @($s.ranked) | Where-Object { [int]$_.number -eq $Number } | Select-Object -First 1
}

Invoke-TestBlock 'incremental rescore' {
    $dir = New-TestDir
    $prio = Join-Path $dir 'artifacts/priority'
    $rubric = Join-Path $dir 'rubric.md'
    Copy-Item (Join-Path $PSScriptRoot 'rubric.md') $rubric
    $adjFile = Join-Path $dir 'adjustments.json'
    Set-Content $adjFile '[]'
    $a = New-TestIssue 6001 '[DEBT] Alpha' "## Description`n`nAlpha body.`n" @('technical-debt')
    $b = New-TestIssue 6002 '[BUG] Beta' "## Description`n`nBeta body.`n" @('bug') 'v0.16.0'
    Write-TestIssues $dir @($a, $b)
    $common = @('-All', '-NoCollect', '-Root', $dir, '-RubricFile', $rubric, '-AdjustmentsFile', $adjFile)
    $r = Invoke-TestScorer $common
    Assert-True ($r.Code -eq 0 -and $r.Calls -eq 2) "e2e: the first run judges both issues (exit $($r.Code), calls $($r.Calls))"
    $base = (Get-TestEntry $dir 6001).baseTotal

    # (b) An adjustment adds to the total, survives every later run and costs no model call.
    Set-Content $adjFile '[{"issue":6001,"delta":100,"reason":"maintainer boost","by":"maintainer","atUtc":"2026-12-10T10:00:00Z"}]'
    foreach ($run in 2, 3) {
        $r = Invoke-TestScorer $common
        $e = Get-TestEntry $dir 6001
        Assert-Equal 0 $r.Calls "e2e: run $run of an unchanged list makes zero model calls"
        Assert-Equal ([Math]::Round($base + 100, 1)) $e.total "e2e: run $run total = base + adjustment 100"
        Assert-True ($e.adjustment -eq 100 -and $e.flags -contains 'adjusted' -and @($e.adjustments).Count -eq 1) "e2e: run $run entry carries the adjustment"
    }
    Assert-True ($r.Out -match 'issue #6001: reused-fingerprint') 'e2e: the log names the fingerprint reuse'

    # (c) Labels and milestone recompute the deterministic fields only; a title or body change costs one call.
    $a.labels = @('technical-debt', 'urgent'); $a.milestone = 'v0.14.0'
    Write-TestIssues $dir @($a, $b)
    $r = Invoke-TestScorer $common
    $e = Get-TestEntry $dir 6001
    Assert-Equal 0 $r.Calls 'e2e: a label and milestone change makes zero model calls'
    Assert-Equal 100 $e.scores.fit 'e2e: fit is recomputed from the new milestone'
    Assert-True ($e.urgent -and $e.flags -contains 'urgent') 'e2e: the urgent flag follows the new label'
    Assert-Equal ([Math]::Round($e.baseTotal + 200, 1)) $e.total 'e2e: the urgent bonus and the adjustment both add'
    $b.body = "## Description`n`nBeta body, edited.`n"
    Write-TestIssues $dir @($a, $b)
    $r = Invoke-TestScorer $common
    Assert-True ($r.Calls -eq 1 -and $r.Out -match 'issue #6002: judged') "e2e: a body change makes exactly one model call (calls $($r.Calls))"
    $a.title = '[DEBT] Alpha renamed'
    Write-TestIssues $dir @($a, $b)
    Assert-Equal 1 (Invoke-TestScorer $common).Calls 'e2e: a title change makes exactly one model call'

    # (C6) An adjustment for an issue not ranked warns; a malformed one stops the run before any scoring.
    Set-Content $adjFile '[{"issue":9999,"delta":5,"reason":"closed meanwhile","by":"m","atUtc":"2026-12-10T10:00:00Z"}]'
    $r = Invoke-TestScorer $common
    Assert-True ($r.Code -eq 0 -and $r.Out -match 'not ranked[^\r\n]*#9999') 'e2e: an adjustment for an issue not ranked only warns'
    $scoresHash = (Get-FileHash (Join-Path $prio 'scores.json')).Hash
    Set-Content $adjFile '[{"issue":6001,"delta":"lots","reason":"x","by":"m","atUtc":"2026-12-10T10:00:00Z"}]'
    $r = Invoke-TestScorer $common
    Assert-True ($r.Code -ne 0 -and $r.Out -match 'entry 0' -and $r.Calls -eq 0) 'e2e: a malformed adjustment stops the run, naming the entry'
    Assert-Equal $scoresHash (Get-FileHash (Join-Path $prio 'scores.json')).Hash 'e2e: a malformed adjustment writes nothing'
    Set-Content $adjFile '[]'

    # (C1) A rubric edit keeps reusing and warns once with the count and the -RejudgeAll -Force hint.
    Add-Content $rubric "`nA typo fix."
    $r = Invoke-TestScorer $common
    Assert-True ($r.Calls -eq 0 -and $r.Out -match '2 judgements[^\r\n]*different rubric[^\r\n]*-RejudgeAll -Force') "e2e: a rubric change reuses every judgement and warns (calls $($r.Calls))"

    # (f) -RejudgeAll alone prints the cost and changes nothing; with -Force every candidate is judged.
    $hashes = { @('scores.json', 'judgements.json') | ForEach-Object { (Get-FileHash (Join-Path $prio $_)).Hash } }
    $before = (& $hashes) -join ','
    $r = Invoke-TestScorer ($common + '-RejudgeAll')
    Assert-True ($r.Code -eq 0 -and $r.Calls -eq 0 -and $r.Out -match 'RejudgeAll would send 2 ranked issues' -and $r.Out -match '-RejudgeAll -Force') 'e2e: -RejudgeAll without -Force prints the cost'
    Assert-Equal $before ((& $hashes) -join ',') 'e2e: -RejudgeAll without -Force writes nothing'
    Assert-Equal 2 (Invoke-TestScorer ($common + @('-RejudgeAll', '-Force'))).Calls 'e2e: -RejudgeAll -Force judges every candidate'
}

# --- Adjustments read the way score-issues.ps1 reads them (#5130) ----------------------------------------
# score-issues.ps1 wraps the call in @(...); a wrapped return made two or more entries one element.
Invoke-TestBlock 'adjustments call pattern' {
    $file = Join-Path (New-TestDir) 'adjustments.json'
    $e1 = '{"issue":11,"delta":10,"reason":"a","by":"m","atUtc":"2026-12-10T10:00:00Z"}'
    $e2 = '{"issue":12,"delta":20,"reason":"b","by":"m","atUtc":"2026-12-10T10:00:00Z"}'
    $e3 = '{"issue":11,"delta":-3,"reason":"c","by":"m","atUtc":"2026-12-10T11:00:00Z"}'
    Set-Content $file "[$e1,$e2]"
    $adj = @(Read-PriorityAdjustments -Path $file)
    Assert-Equal 2 $adj.Count 'adjustments call: two entries stay two elements'
    Assert-True ($adj[0] -isnot [array]) 'adjustments call: an element is an entry, not a wrapped array'
    Assert-Equal 10 (Merge-PriorityAdjustments -IssueNumber 11 -Adjustments $adj).Delta 'adjustments call: the first issue gets its delta'
    Assert-Equal 20 (Merge-PriorityAdjustments -IssueNumber 12 -Adjustments $adj).Delta 'adjustments call: the second issue gets its delta'
    Set-Content $file "[$e1,$e3]"
    $adj = @(Read-PriorityAdjustments -Path $file)
    $m = Merge-PriorityAdjustments -IssueNumber 11 -Adjustments $adj
    Assert-True ($adj.Count -eq 2 -and $m.Delta -eq 7 -and @($m.Applied).Count -eq 2) 'adjustments call: two entries for one issue are both summed'
    Set-Content $file "[$e2]"
    $adj = @(Read-PriorityAdjustments -Path $file)
    Assert-True ($adj.Count -eq 1 -and $adj[0] -isnot [array] -and (Merge-PriorityAdjustments -IssueNumber 12 -Adjustments $adj).Delta -eq 20) 'adjustments call: one entry stays one element'
    Set-Content $file '[]'
    $adj = @(Read-PriorityAdjustments -Path $file)
    Assert-Equal 0 $adj.Count 'adjustments call: an empty file gives no entries'
    Assert-Equal 0 (Merge-PriorityAdjustments -IssueNumber 11 -Adjustments $adj).Delta 'adjustments call: no entries add nothing'
}

Invoke-TestBlock 'adjustments end to end' {
    $dir = New-TestDir
    $rubric = Join-Path $dir 'rubric.md'
    Copy-Item (Join-Path $PSScriptRoot 'rubric.md') $rubric
    $adjFile = Join-Path $dir 'adjustments.json'
    Set-Content $adjFile '[]'
    $a = New-TestIssue 6201 '[DEBT] Gamma' "## Description`n`nGamma body.`n" @('technical-debt')
    $b = New-TestIssue 6202 '[BUG] Delta' "## Description`n`nDelta body.`n" @('bug', 'urgent') 'v0.16.0'
    Write-TestIssues $dir @($a, $b)
    $common = @('-All', '-NoCollect', '-Root', $dir, '-RubricFile', $rubric, '-AdjustmentsFile', $adjFile)
    $r = Invoke-TestScorer $common
    Assert-Equal 0 $r.Code "adjustments e2e: the first run with an empty file exits 0 ($($r.Out.Trim()))"
    $baseA = (Get-TestEntry $dir 6201).baseTotal
    $baseB = (Get-TestEntry $dir 6202).baseTotal
    Set-Content $adjFile '[{"issue":6201,"delta":40,"reason":"boost","by":"m","atUtc":"2026-12-10T10:00:00Z"},{"issue":6202,"delta":-5,"reason":"trim","by":"m","atUtc":"2026-12-10T10:00:00Z"}]'
    $r = Invoke-TestScorer $common
    Assert-True ($r.Code -eq 0 -and $r.Calls -eq 0) "adjustments e2e: two adjustments for two issues score with zero model calls (exit $($r.Code), calls $($r.Calls))"
    Assert-Equal ([Math]::Round($baseA + 40, 1)) (Get-TestEntry $dir 6201).total 'adjustments e2e: the first total = base + delta'
    Assert-Equal ([Math]::Round($baseB + 100 - 5, 1)) (Get-TestEntry $dir 6202).total 'adjustments e2e: the second total = base + label bonus + delta'
    Set-Content $adjFile '[{"issue":6201,"delta":40,"reason":"boost","by":"m","atUtc":"2026-12-10T10:00:00Z"}]'
    $null = Invoke-TestScorer $common
    Assert-Equal ([Math]::Round($baseA + 40, 1)) (Get-TestEntry $dir 6201).total 'adjustments e2e: one adjustment still applies'
    Assert-Equal ([Math]::Round($baseB + 100, 1)) (Get-TestEntry $dir 6202).total 'adjustments e2e: an issue left without an entry drops back to base + label bonus'
}

# --- One-time migration from scores.json (#5040 decision 8, corrections C8 and C9) -------------------------
Invoke-TestBlock 'migration' {
    $dir = New-TestDir
    $prio = Join-Path $dir 'artifacts/priority'
    $adjFile = Join-Path $dir 'adjustments.json'
    Set-Content $adjFile '[]'
    $cp850 = [Text.Encoding]::GetEncoding(850)
    $mojibake = { param([string]$s) $cp850.GetString([Text.Encoding]::UTF8.GetBytes($s)) }
    $sha = { param([string]$s) [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($s))) }
    $accentTitle = "[DEBT] Caf$([char]0xE9) $([char]0x2014) d$([char]0xE9)j$([char]0xE0) vu"
    $emojiBody = "## Description`n`nNa$([char]0xEF)ve $([char]::ConvertFromUtf32(0x1F642)) body.`n"
    Write-TestIssues $dir @(
        (New-TestIssue 7001 $accentTitle $emojiBody),
        (New-TestIssue 7002 '[DEBT] Body changed' 'new body'),
        (New-TestIssue 7003 '[DEBT] Title now' 'same body'),
        (New-TestIssue 7004 '[DEBT] Judged before the rubric' 'old body'))
    $recent = (Get-Date).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ')
    $entry = {
        param([int]$n, [string]$title, [string]$bodyHash, [string]$judgedAt)
        [ordered]@{
            number = $n; title = $title; bodyHash = $bodyHash; judgedAtUtc = $judgedAt; scoredAtUtc = $judgedAt
            scores = @{ importance = 77; regulatory = 11; transversality = 22; method = 33; effort = 44 }
            why    = @{ importance = 'i'; regulatory = 'r'; transversality = 't'; method = 'm'; effort = 'e' }
            source = @{ importance = 'model'; regulatory = 'model'; transversality = 'model'; method = 'model'; effort = 'model' }
        }
    }
    [ordered]@{ ranked = @(
            (& $entry 7001 (& $mojibake $accentTitle) (& $sha (& $mojibake $emojiBody)) $recent),
            (& $entry 7002 '[DEBT] Body changed' (& $sha 'old body') $recent),
            (& $entry 7003 '[DEBT] Title before' (& $sha 'same body') $recent),
            (& $entry 7004 '[DEBT] Judged before the rubric' (& $sha 'old body') '2020-01-01T00:00:00Z'))
    } | ConvertTo-Json -Depth 8 | Set-Content (Join-Path $prio 'scores.json') -Encoding utf8
    $common = @('-All', '-NoCollect', '-Root', $dir, '-AdjustmentsFile', $adjFile)

    # (C9) An unparseable judgements.json stops the run: no migration, no model call, the file is left as is.
    Set-Content (Join-Path $prio 'judgements.json') 'not json {'
    $r = Invoke-TestScorer $common
    Assert-True ($r.Code -ne 0 -and $r.Calls -eq 0 -and $r.Out -notmatch 'migrated') 'migration: an unparseable judgements.json stops the run'
    Assert-Equal 'not json {' (Get-Content (Join-Path $prio 'judgements.json') -Raw).Trim() 'migration: the unparseable file is not overwritten'
    Remove-Item (Join-Path $prio 'judgements.json')

    # (e) The cp850-mojibake entry is seeded; a changed body (e), a changed title (C8) and a judgement older
    # than the rubric (C8) are not, and only those reach the model.
    $r = Invoke-TestScorer $common
    Assert-True ($r.Out -match 'migrated 1 of 4 scored entries; 3 left for judgement') 'migration: one entry of four is seeded'
    Assert-Equal 3 $r.Calls 'migration: only the entries not seeded reach the model'
    Assert-Equal 77 (Get-TestEntry $dir 7001).scores.importance 'migration: the seeded mojibake entry keeps its judged scores'
    Assert-Equal 44 (Get-TestEntry $dir 7001).scores.effort 'migration: the seeded entry keeps its model effort'
    Assert-True ($r.Out -match 'issue #7001: reused-fingerprint') 'migration: the seeded entry is reused by fingerprint'
    $store = Get-Content (Join-Path $prio 'judgements.json') -Raw | ConvertFrom-Json -AsHashtable -DateKind String
    Assert-Equal (Get-PriorityFingerprint -Title $accentTitle -Body $emojiBody) $store.issues['7001'].fingerprint 'migration: the seeded record has the fingerprint of the current text'
}

# --- Migration waits for a cache collected with the UTF-8 method (#5040 pre-PR review, finding 1) ------------
Invoke-TestBlock 'migration needs the watermark' {
    $adjDir = New-TestDir
    $adjFile = Join-Path $adjDir 'adjustments.json'
    Set-Content $adjFile '[]'
    $body = "## Description`n`nPlain body.`n"
    $sha = { param([string]$s) [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($s))) }
    $scoresJson = [ordered]@{ ranked = @([ordered]@{
                number = 7101; title = '[DEBT] Seedable'; bodyHash = (& $sha $body); judgedAtUtc = (Get-Date).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ')
                scores = @{ importance = 77; regulatory = 11; transversality = 22; method = 33; effort = 44 }
                why    = @{ importance = 'i'; regulatory = 'r'; transversality = 't'; method = 'm'; effort = 'e' }
                source = @{ importance = 'model'; regulatory = 'model'; transversality = 'model'; method = 'model'; effort = 'model' }
            }) } | ConvertTo-Json -Depth 8
    foreach ($withWatermark in $false, $true) {
        $dir = New-TestDir
        $prio = Join-Path $dir 'artifacts/priority'
        $common = @('-All', '-NoCollect', '-Root', $dir, '-AdjustmentsFile', $adjFile)
        if ($withWatermark) { Write-TestIssues $dir @((New-TestIssue 7101 '[DEBT] Seedable' $body)) }
        else { Write-TestIssues $dir @((New-TestIssue 7101 '[DEBT] Seedable' $body)) -NoWatermark }
        Set-Content (Join-Path $prio 'scores.json') $scoresJson -Encoding utf8
        $r = Invoke-TestScorer $common
        $label = if ($withWatermark) { 'with the watermark' } else { 'without the watermark' }
        if ($withWatermark) {
            Assert-True ($r.Out -match 'migrated 1 of 1 scored entries' -and $r.Calls -eq 0) "migration: a cache $label is seeded, no model call"
            Assert-True (Test-Path (Join-Path $prio 'judgements.json')) "migration: a cache $label writes judgements.json"
        }
        else {
            Assert-True ($r.Out -notmatch 'migrated' -and $r.Out -match 'migration[^\r\n]*waits for a collection with the new method' -and $r.Calls -eq 1) "migration: a cache $label is not seeded and the issue is judged (calls $($r.Calls))"
            Assert-True (-not (Test-Path (Join-Path $prio 'judgements.json'))) "migration: a cache $label creates no judgements.json"
            Assert-True (-not (Test-Path (Join-Path $prio 'judgements.json.bak'))) "migration: a cache $label creates no judgements.json.bak"
            $dry = Invoke-TestScorer ($common + '-DryRun')
            Assert-True ($dry.Code -eq 0 -and -not (Test-Path (Join-Path $prio 'judgements.json'))) 'migration: -DryRun without the watermark writes no judgements.json'
        }
    }
}

# --- Migration bookkeeping and the model effort of checkbox entries (#5040 pre-PR review, findings 3 and 4) ----
Invoke-TestBlock 'migration counts and checkbox effort' {
    $dir = New-TestDir
    $prio = Join-Path $dir 'artifacts/priority'
    $adjFile = Join-Path $dir 'adjustments.json'
    Set-Content $adjFile '[]'
    $sha = { param([string]$s) [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($s))) }
    $ticked = "## Effort Estimate`n- [x] Large`n"
    $issue1 = New-TestIssue 7201 '[DEBT] Checkbox effort, fresh output' $ticked
    $issue2 = New-TestIssue 7202 '[DEBT] Checkbox effort, stale output' $ticked
    Write-TestIssues $dir @($issue1, $issue2)
    $judgedAt = (Get-Date).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ')
    $entry = {
        param([int]$n, [string]$title)
        [ordered]@{
            number = $n; title = $title; bodyHash = (& $sha $ticked); judgedAtUtc = $judgedAt
            scores = @{ importance = 77; regulatory = 11; transversality = 22; method = 33; effort = 100 }
            why    = @{ importance = 'i'; regulatory = 'r'; transversality = 't'; method = 'm'; effort = 'Effort Estimate checkbox ticked' }
            source = @{ importance = 'model'; regulatory = 'model'; transversality = 'model'; method = 'model'; effort = 'checkbox' }
        }
    }
    [ordered]@{ ranked = @((& $entry 7201 $issue1.title), (& $entry 7202 $issue2.title), (& $entry 7203 '[DEBT] Gone from the cache')) } |
        ConvertTo-Json -Depth 8 | Set-Content (Join-Path $prio 'scores.json') -Encoding utf8
    $outDir = Join-Path $prio 'model-out'
    New-Item -ItemType Directory -Force -Path $outDir | Out-Null
    foreach ($n in 7201, 7202) { Set-Content (Join-Path $outDir "$n.json") (Get-Content $stubReply -Raw) }
    $inputText = "Title: $($issue1.title)`nLabels: `nMilestone: v0.15.0`n`nBody (first 4000 chars):`n$ticked"
    $text2 = "Title: some other title`nLabels: `nMilestone: v0.15.0`n`nBody (first 4000 chars):`n$ticked"
    Set-Content (Join-Path $outDir '7201.meta.json') ([ordered]@{ inputHash = (& $sha $inputText); rubricHash = 'x' } | ConvertTo-Json)
    Set-Content (Join-Path $outDir '7202.meta.json') ([ordered]@{ inputHash = (& $sha $text2); rubricHash = 'x' } | ConvertTo-Json)
    $r = Invoke-TestScorer @('-All', '-NoCollect', '-Root', $dir, '-AdjustmentsFile', $adjFile)
    Assert-True ($r.Out -match 'migrated 2 of 3 scored entries; 0 left for judgement, 1 not in the cache') "migration: the log counts the entries missing from the cache (got: $(($r.Out -split "`n" | Where-Object { $_ -match 'migrated' }) -join ' '))"
    $store = Get-Content (Join-Path $prio 'judgements.json') -Raw | ConvertFrom-Json -AsHashtable -DateKind String
    Assert-Equal 60 $store.issues['7201'].modelEffort.score 'migration: a checkbox entry takes modelEffort from a model-out file whose inputHash matches'
    Assert-True ($null -eq $store.issues['7202'].modelEffort) 'migration: a checkbox entry ignores a model-out file whose inputHash differs'
}

# --- -Force needs -RejudgeAll (#5040 pre-PR review, finding 2) -----------------------------------------------
Invoke-TestBlock '-Force without -RejudgeAll' {
    $dir = New-TestDir
    $adjFile = Join-Path $dir 'adjustments.json'
    Set-Content $adjFile '[]'
    Write-TestIssues $dir @((New-TestIssue 7301 '[DEBT] Anything' 'body'))
    $r = Invoke-TestScorer @('-All', '-NoCollect', '-Force', '-Root', $dir, '-AdjustmentsFile', $adjFile)
    Assert-True ($r.Code -ne 0 -and $r.Out -match '-Force[^\r\n]*-RejudgeAll' -and $r.Calls -eq 0) '-Force: without -RejudgeAll the run stops with a clear message'
    Assert-True (-not (Test-Path (Join-Path $dir 'artifacts/priority/scores.json'))) '-Force: the rejected run writes nothing'
}

# --- -Issue mode (#5040 C3, C6): upserts its judgement and re-applies adjustments.json to every entry --------
# A fake gh.cmd first on PATH answers the REST read, so no GitHub call is made.
Invoke-TestBlock '-Issue mode' {
    if (-not $IsWindows) { return }
    $dir = New-TestDir
    $adjFile = Join-Path $dir 'adjustments.json'
    Set-Content $adjFile '[]'
    Write-TestIssues $dir @((New-TestIssue 6101 '[DEBT] Ranked before' 'body one'))
    $null = Invoke-TestScorer @('-All', '-NoCollect', '-Root', $dir, '-AdjustmentsFile', $adjFile)
    $base = (Get-TestEntry $dir 6101).baseTotal
    $bin = Join-Path $dir 'bin'
    New-Item -ItemType Directory -Force -Path $bin | Out-Null
    Set-Content (Join-Path $bin 'issue.json') '{"number":6102,"title":"[BUG] New one","labels":[{"name":"bug"}],"milestone":{"title":"v0.15.0"},"created_at":"2026-12-09T00:00:00Z","updated_at":"2026-12-09T00:00:00Z","body":"new body"}'
    Set-Content (Join-Path $bin 'gh.cmd') '@type "%~dp0issue.json"'
    Set-Content $adjFile '[{"issue":6101,"delta":30,"reason":"boost","by":"m","atUtc":"2026-12-10T10:00:00Z"}]'
    $savedPath = $env:PATH
    try {
        $env:PATH = "$bin;$savedPath"
        $first = Invoke-TestScorer @('-Issue', '6102', '-Root', $dir, '-AdjustmentsFile', $adjFile)
        $second = Invoke-TestScorer @('-Issue', '6102', '-Root', $dir, '-AdjustmentsFile', $adjFile)
    }
    finally { $env:PATH = $savedPath }
    Assert-True ($first.Code -eq 0 -and $first.Calls -eq 1 -and $first.Out -match 'rank \d+ of 2') "-Issue: the new issue is judged once and ranked (exit $($first.Code), calls $($first.Calls))"
    Assert-Equal 0 $second.Calls '-Issue: a second run reuses the upserted judgement'
    $store = Get-Content (Join-Path $dir 'artifacts/priority/judgements.json') -Raw | ConvertFrom-Json -AsHashtable
    Assert-Equal '6101,6102' (@($store.issues.Keys | Sort-Object) -join ',') '-Issue: the judgement is upserted next to the existing records'
    Assert-Equal ([Math]::Round($base + 30, 1)) (Get-TestEntry $dir 6101).total '-Issue: the current adjustments apply to the other ranked entries'
}

# --- Incremental collection (#5040 decision 7, correction C7): the GraphQL fetch is stubbed ----------------
Invoke-TestBlock 'incremental collect' {
    $collector = Join-Path $PSScriptRoot 'collect-issues.ps1'
    # Dot-source only when the script returns before collecting, so a red run never reaches the real gh.
    $guarded = (Get-Content $collector -Raw) -match "InvocationName -eq '\.'"
    Assert-True $guarded 'collect: the script can be dot-sourced without collecting'
    if (-not $guarded) { return }
    . $collector
    $tNode = { param([int]$n, [string]$title, [string]$body) [pscustomobject]@{ number = $n; title = $title; createdAt = '2026-01-01T00:00:00Z'; updatedAt = '2026-12-05T00:00:00Z'; body = $body; milestone = [pscustomobject]@{ title = 'v0.15.0' }; labels = [pscustomobject]@{ nodes = @([pscustomobject]@{ name = 'bug' }) } } }
    $script:queries = New-Object System.Collections.Generic.List[string]
    function Invoke-PriorityIssuesQuery {
        param([string]$Kind, [string]$Owner, [string]$Name, [string]$Since, [int]$PageSize)
        $script:queries.Add("$Kind|$Since")
        switch ($Kind) {
            'open-since' { return @((& $tNode 2 'Two v2' 'two, edited'), (& $tNode 5 'Five' 'Blocked by #1.')) }
            'closed-since' { return @([pscustomobject]@{ number = 3 }) }
            'open-numbers' { return @(1, 2, 5 | ForEach-Object { [pscustomobject]@{ number = $_ } }) }
            default { return @((& $tNode 1 'One' 'Requires #2.'), (& $tNode 2 'Two' 'two')) }
        }
    }
    $tOut = Join-Path (New-TestDir) 'issues.json'
    $tCached = { param([int]$n, [string]$title, [string]$body) [ordered]@{ number = $n; title = $title; labels = @('bug'); milestone = 'v0.15.0'; createdAt = '2026-01-01T00:00:00Z'; updatedAt = '2026-11-20T00:00:00Z'; body = $body; dependents = @() } }
    $oneTitle = "One $([char]0x2014) caf$([char]0xE9)"
    $writeCache = {
        param([bool]$WithWatermark)
        $c = [ordered]@{ collectedAtUtc = '2026-12-01T00:00:00Z'; repo = 'o/n'; count = 4; issues = @((& $tCached 1 $oneTitle 'Requires #2.'), (& $tCached 2 'Two' 'two'), (& $tCached 3 'Three' 'three'), (& $tCached 4 'Four' 'deleted')) }
        if ($WithWatermark) { $c.collectWatermarkUtc = '2026-12-01T00:00:00Z' }
        $c | ConvertTo-Json -Depth 8 | Set-Content $tOut -Encoding utf8
    }
    & $writeCache $true
    $log = Invoke-PriorityCollect -Out $tOut -Repo 'o/n' -PageSize 100 | Out-String
    $back = Get-Content $tOut -Raw | ConvertFrom-Json -DateKind String
    $byNumber = @{}; foreach ($i in $back.issues) { $byNumber[[int]$i.number] = $i }
    Assert-Equal '1,2,5' (@($back.issues | ForEach-Object { $_.number }) -join ',') 'collect: a closed and a deleted issue are dropped, a new one added'
    Assert-Equal 'Two v2' $byNumber[2].title 'collect: a delta replaces the cached issue'
    Assert-True ($byNumber[1].title -ceq $oneTitle -and $byNumber[1].body -ceq 'Requires #2.') 'collect: an untouched issue keeps its title and body'
    Assert-Equal '5' (@($byNumber[1].dependents) -join ',') 'collect: dependents are recomputed from the merged bodies (new issue)'
    Assert-Equal '1' (@($byNumber[2].dependents) -join ',') 'collect: dependents are recomputed from the merged bodies (cached issue)'
    Assert-Equal '2026-12-05T00:00:00Z' $byNumber[5].updatedAt 'collect: updatedAt is stored'
    Assert-True ($log -match 'incremental: \+2 changed/new, -2 closed, 3 total') "collect: the incremental summary line ($($log.Trim()))"
    $expected = @('open-since|2026-11-30T23:55:00Z', 'closed-since|2026-11-30T23:55:00Z', 'open-numbers|')
    Assert-True ($script:queries.Count -eq 3 -and @($expected | Where-Object { $script:queries -notcontains $_ }).Count -eq 0) "collect: the delta is read since the watermark minus 5 minutes ($($script:queries -join ', '))"
    Assert-True ([string]$back.collectWatermarkUtc -gt '2026-12-01T00:00:00Z') 'collect: the watermark moves to this collection start'
    # -FullCollect over a valid cache, and a cache without a watermark (the first run after #5040), collect in full.
    foreach ($full in $true, $false) {
        & $writeCache $full
        $script:queries.Clear()
        $log = Invoke-PriorityCollect -Out $tOut -Repo 'o/n' -PageSize 100 -FullCollect:$full | Out-String
        Assert-True ($log -match 'full: 2 total' -and ($script:queries -join ',') -eq 'open-full|') "collect: full collection (FullCollect=$full)"
    }
}

# --- The real Invoke-PriorityIssuesQuery (#5113): only gh and the quota helpers are stubbed --------------
# The block above replaces Invoke-PriorityIssuesQuery itself with a flat list, which hid a wrapped-array return.
Invoke-TestBlock 'real issues query' {
    . (Join-Path $PSScriptRoot 'collect-issues.ps1')
    # Defined after the dot-source so these replace the real helpers inside this block only.
    function Wait-GhGraphQLQuota { param([string]$Caller, [int]$MinRemaining) return $null }
    function Write-GhQuotaUsage { param([string]$Caller, [string]$Operation) }
    $script:ghPages = @{}
    $script:ghCalls = New-Object System.Collections.Generic.List[string]
    function Invoke-PriorityGh {
        param([string[]]$Arguments, [string]$FilePath = 'gh')
        $queryText = [string]($Arguments | Where-Object { $_ -like 'query=*' } | Select-Object -First 1)
        $cursorArg = [string]($Arguments | Where-Object { $_ -like 'cursor=*' } | Select-Object -First 1)
        $kind = if ($queryText -match 'states: CLOSED') { 'closed-since' } elseif ($queryText -match 'filterBy') { 'open-since' } elseif ($queryText -match 'updatedAt body') { 'open-full' } else { 'open-numbers' }
        $page = if ($cursorArg -eq 'cursor=null') { 0 } else { [int]($cursorArg -replace '\D', '') }
        $script:ghCalls.Add("$kind|$page")
        $nodes = @($script:ghPages[$kind][$page])
        $hasNext = $script:ghPages[$kind].ContainsKey($page + 1)
        $json = @{ data = @{ repository = @{ issues = @{ pageInfo = @{ hasNextPage = $hasNext; endCursor = "c$($page + 1)" }; nodes = $nodes } } } } | ConvertTo-Json -Depth 10
        return @{ Output = $json; Error = ''; ExitCode = 0 }
    }
    $node = { param([int]$n, [string]$title, [string]$body, [string]$updated = '2026-12-05T00:00:00Z') @{ number = $n; title = $title; createdAt = '2026-01-01T00:00:00Z'; updatedAt = $updated; body = $body; milestone = @{ title = 'v0.15.0' }; labels = @{ nodes = @(@{ name = 'bug' }) } } }
    $num = { param([int[]]$n) @($n | ForEach-Object { @{ number = $_ } }) }

    # (a) two pages, three issues in total: the result is one element per issue, not one wrapped array.
    $script:ghPages = @{ 'open-full' = @{ 0 = @((& $node 1 'One' 'a'), (& $node 2 'Two' 'b')); 1 = @((& $node 3 'Three' 'c')) } }
    $r = @(Invoke-PriorityIssuesQuery -Kind 'open-full' -Owner 'o' -Name 'n')
    Assert-Equal 3 $r.Count 'query: two pages yield one element per issue'
    Assert-Equal '1,2,3' (($r | ForEach-Object { $_.number }) -join ',') 'query: the numbers come back in page order'
    Assert-Equal 'open-full|0,open-full|1' ($script:ghCalls -join ',') 'query: the second page is requested after hasNextPage'
    # (b) one node.
    $script:ghPages = @{ 'open-full' = @{ 0 = @(, (& $node 7 'Solo' 'x')) } }
    $r = @(Invoke-PriorityIssuesQuery -Kind 'open-full' -Owner 'o' -Name 'n')
    Assert-True ($r.Count -eq 1 -and $r[0] -isnot [array] -and $r[0].number -eq 7) 'query: one node yields one element'
    # (c) zero nodes.
    $script:ghPages = @{ 'open-full' = @{ 0 = @() } }
    $r = @(Invoke-PriorityIssuesQuery -Kind 'open-full' -Owner 'o' -Name 'n')
    Assert-Equal 0 $r.Count 'query: zero nodes yield an empty result'

    # (d) a full collection through Invoke-PriorityCollect, with the real query function.
    $dir = New-TestDir
    $out = Join-Path $dir 'issues.json'
    $script:ghPages = @{ 'open-full' = @{ 0 = @((& $node 1 'One' 'Requires #2.'), (& $node 2 'Two' 'two')); 1 = @((& $node 3 'Three' 'Blocked by #2.')) } }
    $null = Invoke-PriorityCollect -Out $out -Repo 'o/n' -PageSize 2 | Out-String
    $c = Get-Content $out -Raw | ConvertFrom-Json -DateKind String
    Assert-Equal 3 $c.count 'collect real: count is the number of issues'
    Assert-Equal 3 @($c.issues).Count 'collect real: one record per issue'
    Assert-True ([bool]$c.collectWatermarkUtc) 'collect real: the watermark is written'
    $one = $c.issues | Where-Object { $_.number -eq 1 }
    Assert-True ($one.title -ceq 'One' -and $one.body -ceq 'Requires #2.' -and $one.milestone -eq 'v0.15.0' -and $one.updatedAt -eq '2026-12-05T00:00:00Z' -and (@($one.labels) -join ',') -eq 'bug') 'collect real: a record carries title, body, milestone, labels and updatedAt'
    Assert-Equal '1,3' (@(($c.issues | Where-Object { $_.number -eq 2 }).dependents) -join ',') 'collect real: dependents are recomputed'

    # (e) an incremental run: 2 changed, 4 new, 3 closed, 1 missing from open-numbers (deleted).
    $cacheIssues = @(
        [ordered]@{ number = 1; title = 'One'; labels = @('bug'); milestone = 'v0.15.0'; createdAt = '2026-01-01T00:00:00Z'; updatedAt = '2026-11-20T00:00:00Z'; body = 'Requires #2.'; dependents = @() }
        [ordered]@{ number = 2; title = 'Two'; labels = @('bug'); milestone = 'v0.15.0'; createdAt = '2026-01-01T00:00:00Z'; updatedAt = '2026-11-20T00:00:00Z'; body = 'two'; dependents = @() }
        [ordered]@{ number = 3; title = 'Three'; labels = @('bug'); milestone = 'v0.15.0'; createdAt = '2026-01-01T00:00:00Z'; updatedAt = '2026-11-20T00:00:00Z'; body = 'three'; dependents = @() }
        [ordered]@{ number = 4; title = 'Four'; labels = @('bug'); milestone = 'v0.15.0'; createdAt = '2026-01-01T00:00:00Z'; updatedAt = '2026-11-20T00:00:00Z'; body = 'gone'; dependents = @() })
    $writeCache = { [ordered]@{ collectedAtUtc = '2026-12-01T00:00:00Z'; collectWatermarkUtc = '2026-12-01T00:00:00Z'; repo = 'o/n'; count = 4; issues = $cacheIssues } | ConvertTo-Json -Depth 8 | Set-Content $out -Encoding utf8 }
    & $writeCache
    $script:ghCalls.Clear()
    $script:ghPages = @{
        'open-since'   = @{ 0 = @((& $node 2 'Two v2' 'two, edited'), (& $node 5 'Five' 'Blocked by #1.')) }
        'closed-since' = @{ 0 = (& $num 3) }
        'open-numbers' = @{ 0 = (& $num 1, 2, 5) }
    }
    $log = Invoke-PriorityCollect -Out $out -Repo 'o/n' -PageSize 100 | Out-String
    $c = Get-Content $out -Raw | ConvertFrom-Json -DateKind String
    Assert-Equal '1,2,5' (@($c.issues | ForEach-Object { $_.number }) -join ',') 'collect real incremental: changed and new join, closed and missing leave'
    Assert-Equal 'Two v2' ($c.issues | Where-Object { $_.number -eq 2 }).title 'collect real incremental: a changed issue is replaced'
    Assert-Equal '5' (@(($c.issues | Where-Object { $_.number -eq 1 }).dependents) -join ',') 'collect real incremental: dependents are recomputed'
    Assert-True ($log -match 'incremental: \+2 changed/new, -2 closed, 3 total') "collect real incremental: the summary line ($($log.Trim()))"
    Assert-Equal 'open-since|0,closed-since|0,open-numbers|0' ($script:ghCalls -join ',') 'collect real incremental: the three queries run'

    # (f) an incremental run where open-since and closed-since return zero nodes.
    & $writeCache
    $script:ghPages = @{ 'open-since' = @{ 0 = @() }; 'closed-since' = @{ 0 = @() }; 'open-numbers' = @{ 0 = (& $num 1, 2, 3, 4) } }
    $log = Invoke-PriorityCollect -Out $out -Repo 'o/n' -PageSize 100 | Out-String
    $c = Get-Content $out -Raw | ConvertFrom-Json -DateKind String
    Assert-Equal '1,2,3,4' (@($c.issues | ForEach-Object { $_.number }) -join ',') 'collect real incremental: zero deltas keep every cached issue'
    Assert-True ($log -match 'incremental: \+0 changed/new, -0 closed, 4 total') "collect real incremental: zero-delta summary ($($log.Trim()))"
}

# --- Urgent label bonus (#2483) ------------------------------------------------------------------
Assert-Equal 100 (Get-PriorityUrgentBonus -Labels @('bug', 'urgent')) 'urgent: label urgent gives the 100 bonus'
Assert-Equal 100 (Get-PriorityUrgentBonus -Labels @('URGENT')) 'urgent: label match is case-insensitive'
Assert-Equal 100 (Get-PriorityUrgentBonus -Labels 'Urgent') 'urgent: a single string label works'
Assert-Equal 0 (Get-PriorityUrgentBonus -Labels @('priority-critical')) 'urgent: priority-critical alone gives no bonus'
Assert-Equal 0 (Get-PriorityUrgentBonus -Labels @('urgent-ish', 'not-urgent')) 'urgent: only the exact label counts'
Assert-Equal 0 (Get-PriorityUrgentBonus -Labels $null) 'urgent: null labels give no bonus'
Assert-Equal 0 (Get-PriorityUrgentBonus -Labels @()) 'urgent: empty labels give no bonus'

$urgentJudgement = New-TestJudgement '[BUG] x' $tickedBody
$plainIssue = [ordered]@{} + $urgentBase
$plainIssue.labels = @('bug', 'priority-critical')
$urgentIssue = [ordered]@{} + $urgentBase
$urgentIssue.labels = @('bug', 'Urgent')
$noLabelsIssue = [ordered]@{} + $urgentBase

# Labels are not in the fingerprint (#5040): every label variant reuses the same judgement record.
$script:modelCalls = 0
$plainEntry = (New-ScoredEntry -IssueRecord $plainIssue -Overrides @() -Judgement $urgentJudgement).Entry
$urgentEntry = (New-ScoredEntry -IssueRecord $urgentIssue -Overrides @() -Judgement $urgentJudgement).Entry
$noLabelsEntry = (New-ScoredEntry -IssueRecord $noLabelsIssue -Overrides @() -Judgement $urgentJudgement).Entry
Assert-Equal 0 $script:modelCalls 'urgent: label variants of one title and body make no model call'
Assert-Equal $plainEntry.total $noLabelsEntry.total 'urgent: an issue record without labels scores like a non-urgent one'
Assert-True ($plainEntry.urgent -eq $false) 'urgent: priority-critical issue is not urgent'
Assert-True ($plainEntry.flags -notcontains 'urgent') 'urgent: non-urgent entry has no urgent flag'
Assert-Equal $plainEntry.total $plainEntry.baseTotal 'urgent: non-urgent total equals baseTotal'
Assert-True ($urgentEntry.urgent -eq $true) 'urgent: label urgent sets urgent=true'
Assert-True ($urgentEntry.flags -contains 'urgent') 'urgent: label urgent adds the urgent flag'
Assert-Equal ($plainEntry.baseTotal + 100) $urgentEntry.total 'urgent: total = base + 100'
Assert-Equal $plainEntry.baseTotal $urgentEntry.baseTotal 'urgent: baseTotal is the computed value'

# An urgent issue with a low base outranks a non-urgent one with a higher base.
$highBase = @{ Total = 90.0; CreatedAtUtc = '2026-01-01T00:00:00Z'; Id = 'high' }
$lowUrgent = @{ Total = [Math]::Round(10.0 + $script:PriorityUrgentBonus, 1); CreatedAtUtc = '2026-06-01T00:00:00Z'; Id = 'low-urgent' }
$rankedUrgent = Get-PriorityRankedList -Items @($highBase, $lowUrgent)
Assert-Equal 'low-urgent' $rankedUrgent[0].Id 'urgent: low-base urgent issue ranks above a higher-base non-urgent issue'

# Reuse: urgency follows the labels now, never a stale field of the judgement record.
$prevUrgent = New-TestJudgement '[BUG] x' $tickedBody
$prevUrgent.urgent = $true
$prevUrgent.flags = @('urgent')
$labelRemoved = (New-ScoredEntry -IssueRecord $plainIssue -Overrides @() -Judgement $prevUrgent).Entry
Assert-True ($labelRemoved.urgent -eq $false) 'reuse: urgent label removed since the record drops urgency'
Assert-True ($labelRemoved.flags -notcontains 'urgent') 'reuse: urgent flag is not carried from the record'
$labelAdded = (New-ScoredEntry -IssueRecord $urgentIssue -Overrides @() -Judgement $urgentJudgement).Entry
Assert-True ($labelAdded.urgent -eq $true) 'reuse: urgent label added since the record sets urgency'
Assert-Equal ($labelAdded.baseTotal + 100) $labelAdded.total 'reuse: added urgent label adds 100 to the reused total'
# --- p0-mandatory label bonus (#3386) ------------------------------------------------------------
Assert-Equal 50 (Get-PriorityP0Bonus -Labels @('bug', 'p0-mandatory')) 'p0: label p0-mandatory gives the 50 bonus'
Assert-Equal 50 (Get-PriorityP0Bonus -Labels 'P0-Mandatory') 'p0: match is case-insensitive and a single string works'
Assert-Equal 0 (Get-PriorityP0Bonus -Labels @('p0', 'not-p0-mandatory')) 'p0: only the exact label counts'
Assert-Equal 0 (Get-PriorityP0Bonus -Labels $null) 'p0: null labels give no bonus'
Assert-Equal 50 (Get-PriorityLabelBonus -Labels @('p0-mandatory')) 'p0: label bonus is 50 for p0-mandatory alone'
Assert-Equal 100 (Get-PriorityLabelBonus -Labels @('urgent')) 'p0: label bonus is 100 for urgent alone'
Assert-Equal 100 (Get-PriorityLabelBonus -Labels @('p0-mandatory', 'urgent')) 'p0: urgent wins over p0-mandatory, not 150'
Assert-Equal 0 (Get-PriorityLabelBonus -Labels @('bug')) 'p0: no bonus label gives 0'

$p0Issue = [ordered]@{} + $urgentBase
$p0Issue.labels = @('bug', 'p0-mandatory')
$bothIssue = [ordered]@{} + $urgentBase
$bothIssue.labels = @('p0-mandatory', 'urgent')
$p0Entry = (New-ScoredEntry -IssueRecord $p0Issue -Overrides @() -Judgement $urgentJudgement).Entry
$bothEntry = (New-ScoredEntry -IssueRecord $bothIssue -Overrides @() -Judgement $urgentJudgement).Entry
Assert-Equal ($plainEntry.baseTotal + 50) $p0Entry.total 'p0: total = base + 50'
Assert-True ($p0Entry.p0Mandatory -eq $true -and $p0Entry.urgent -eq $false) 'p0: p0Mandatory set, urgent not'
Assert-True ($p0Entry.flags -contains 'p0-mandatory' -and $p0Entry.flags -notcontains 'urgent') 'p0: flag p0-mandatory added, no urgent flag'
Assert-True ($plainEntry.p0Mandatory -eq $false) 'p0: a plain issue is not p0Mandatory'
Assert-Equal ($plainEntry.baseTotal + 100) $bothEntry.total 'p0: both labels give base + 100, not 150'
Assert-True ($bothEntry.urgent -eq $true -and $bothEntry.p0Mandatory -eq $true) 'p0: both labels keep both fields'
Assert-Equal $plainEntry.baseTotal $p0Entry.baseTotal 'p0: baseTotal is the computed value'

$boardUrgent = ConvertTo-BoardEntry ([hashtable]$urgentEntry)
Assert-True ($boardUrgent.urgent -eq $true -and $boardUrgent.baseTotal -eq $urgentEntry.baseTotal) 'urgent: the board entry keeps urgent and baseTotal'
Assert-True (-not $boardUrgent.Contains('fingerprint')) 'board: the entry drops the fingerprint'

# --- Model-out cache, sample runs and backups (#2233) -------------------------------------------
# Everything runs in a temp directory with a stubbed model call: no gh, no model, nothing under the
# real artifacts/priority.
$cacheIssue = [pscustomobject]@{
    number = 5001; title = '[DEBT] Cached'; labels = @('technical-debt'); milestone = 'v0.15.0'
    createdAt = '2026-01-01T00:00:00Z'; body = "## Description`n`nBody A.`n"; dependents = @()
}
$cacheIn = Get-JudgeInputText -IssueRecord $cacheIssue
$rubricHash = Get-RubricHash -Path $RubricFile
function Write-CacheEntry([string]$Out, [string]$InputText, [string]$MetaInputHash, [string]$MetaRubricHash) {
    Set-Content -Path (Join-Path $modelOutDir '5001.json') -Value $Out -Encoding utf8
    Set-Content -Path (Join-Path $modelInDir '5001.md') -Value $InputText -Encoding utf8
    Remove-Item (Join-Path $modelOutDir '5001.meta.json') -Force -ErrorAction SilentlyContinue
    if ($MetaInputHash) {
        [ordered]@{ inputHash = $MetaInputHash; rubricHash = $MetaRubricHash } | ConvertTo-Json | Set-Content -Path (Join-Path $modelOutDir '5001.meta.json') -Encoding utf8
    }
}
$inHash = Get-BodyHash -Body $cacheIn

# Matching sidecar: no model call.
Write-CacheEntry $cacheJson $cacheIn $inHash $rubricHash
$script:modelCalls = 0
$j = Invoke-JudgedScores -IssueRecord $cacheIssue -UseModelCache
Assert-Equal 0 $script:modelCalls 'cache: matching hashes make no model call'
Assert-Equal 80 ([double]$j.Parsed.importance.score) 'cache: matching hashes return the cached judgement'

# Without -UseModelCache the model is always called, and a sidecar is written for next time.
$script:modelCalls = 0
$null = Invoke-JudgedScores -IssueRecord $cacheIssue
Assert-Equal 1 $script:modelCalls 'cache: without -UseModelCache the cached output is ignored'
Assert-True (Test-Path (Join-Path $modelOutDir '5001.meta.json')) 'cache: a fresh model call writes the sidecar'
$script:modelCalls = 0
$null = Invoke-JudgedScores -IssueRecord $cacheIssue -UseModelCache
Assert-Equal 0 $script:modelCalls 'cache: the sidecar written by a fresh call is reusable'

# Changed body (same cached files): re-scored.
$changedIssue = $cacheIssue.PSObject.Copy(); $changedIssue.body = "## Description`n`nBody B.`n"
$script:modelCalls = 0
$null = Invoke-JudgedScores -IssueRecord $changedIssue -UseModelCache
Assert-Equal 1 $script:modelCalls 'cache: a mismatching body hash re-scores the issue'

# Rubric changed: re-scored.
Write-CacheEntry $cacheJson $cacheIn $inHash 'DIFFERENT'
$script:modelCalls = 0
$null = Invoke-JudgedScores -IssueRecord $cacheIssue -UseModelCache
Assert-Equal 1 $script:modelCalls 'cache: a mismatching rubric hash re-scores the issue'

# Invalid JSON: re-scored.
Write-CacheEntry 'not json at all' $cacheIn $inHash $rubricHash
$script:modelCalls = 0
$null = Invoke-JudgedScores -IssueRecord $cacheIssue -UseModelCache
Assert-Equal 1 $script:modelCalls 'cache: invalid JSON re-scores the issue'
Write-CacheEntry '{"importance":{"score":80,"why":"x"}}' $cacheIn $inHash $rubricHash
$script:modelCalls = 0
$null = Invoke-JudgedScores -IssueRecord $cacheIssue -UseModelCache
Assert-Equal 1 $script:modelCalls 'cache: JSON missing criteria re-scores the issue'

# Legacy output (no sidecar): reused only when the saved model input matches and the file is newer than the rubric.
Write-CacheEntry $cacheJson $cacheIn '' ''
$script:modelCalls = 0
$null = Invoke-JudgedScores -IssueRecord $cacheIssue -UseModelCache
Assert-Equal 0 $script:modelCalls 'cache: a legacy output with a matching saved input is reused'
Write-CacheEntry $cacheJson ($cacheIn + 'tampered') '' ''
$script:modelCalls = 0
$null = Invoke-JudgedScores -IssueRecord $cacheIssue -UseModelCache
Assert-Equal 1 $script:modelCalls 'cache: a legacy output whose saved input differs is re-scored'
Write-CacheEntry $cacheJson $cacheIn '' ''
(Get-Item (Join-Path $modelOutDir '5001.json')).LastWriteTimeUtc = [datetime]'2020-01-01'
$script:modelCalls = 0
$null = Invoke-JudgedScores -IssueRecord $cacheIssue -UseModelCache
Assert-Equal 1 $script:modelCalls 'cache: a legacy output older than the rubric is re-scored'

# End to end through the script: -Limit never touches scores.json/board.json; a full run backs it up.
$e2eRoot = Join-Path ([IO.Path]::GetTempPath()) ("priority-e2e-" + [guid]::NewGuid().ToString('N'))
$e2ePrio = Join-Path $e2eRoot 'artifacts/priority'
New-Item -ItemType Directory -Force -Path (Join-Path $e2ePrio 'model-out'), (Join-Path $e2ePrio 'model-in') | Out-Null
[ordered]@{ collectWatermarkUtc = '2026-12-01T00:00:00Z'; issues = @($cacheIssue) } | ConvertTo-Json -Depth 6 | Set-Content (Join-Path $e2ePrio 'issues.json') -Encoding utf8
Set-Content (Join-Path $e2ePrio 'model-out/5001.json') -Value $cacheJson -Encoding utf8
Set-Content (Join-Path $e2ePrio 'model-in/5001.md') -Value $cacheIn -Encoding utf8
[ordered]@{ inputHash = $inHash; rubricHash = $rubricHash } | ConvertTo-Json | Set-Content (Join-Path $e2ePrio 'model-out/5001.meta.json') -Encoding utf8
[IO.File]::WriteAllBytes((Join-Path $e2ePrio 'scores.json'), [Text.Encoding]::UTF8.GetBytes('{"ranked":[],"sentinel":"scores"}'))
[IO.File]::WriteAllBytes((Join-Path $e2ePrio 'board.json'), [Text.Encoding]::UTF8.GetBytes('{"ranked":[],"sentinel":"board"}'))
$scoresBefore = (Get-FileHash (Join-Path $e2ePrio 'scores.json')).Hash
$boardBefore = (Get-FileHash (Join-Path $e2ePrio 'board.json')).Hash

$null = pwsh -NoProfile -File $scorer -All -Limit 1 -NoCollect -Root $e2eRoot 2>&1
Assert-Equal 0 $LASTEXITCODE 'sample run: exits 0'
Assert-True (Test-Path (Join-Path $e2ePrio 'judgements.json')) 'sample run: the judgements it made are saved (#5040)'
Assert-Equal $scoresBefore (Get-FileHash (Join-Path $e2ePrio 'scores.json')).Hash 'sample run: scores.json is byte-identical'
Assert-Equal $boardBefore (Get-FileHash (Join-Path $e2ePrio 'board.json')).Hash 'sample run: board.json is byte-identical'
Assert-True (Test-Path (Join-Path $e2ePrio 'scores.sample.json')) 'sample run: scores.sample.json is written'
Assert-True (Test-Path (Join-Path $e2ePrio 'board.sample.json')) 'sample run: board.sample.json is written'
Assert-Equal 0 @(Get-ChildItem $e2ePrio -Filter 'scores.2*.json').Count 'sample run: no backup is made'

$null = pwsh -NoProfile -File $scorer -All -NoCollect -Root $e2eRoot 2>&1
Assert-Equal 0 $LASTEXITCODE 'full run: exits 0'
$backups = @(Get-ChildItem $e2ePrio -Filter 'scores.2*.json')
Assert-Equal 1 $backups.Count 'full run: one timestamped backup of the previous scores.json'
if ($backups.Count -eq 1) {
    Assert-Equal $scoresBefore (Get-FileHash $backups[0].FullName).Hash 'full run: the backup is the previous scores.json, byte for byte'
    Assert-True ($backups[0].Name -match '^scores\.\d{8}T\d{6}Z\.json$') 'full run: backup name is scores.<yyyyMMddTHHmmssZ>.json'
}
Assert-True ((Get-Content (Join-Path $e2ePrio 'scores.json') -Raw) -match '"number": 5001') 'full run: scores.json holds the newly scored issue'

$dry = pwsh -NoProfile -File $scorer -All -DryRun -Root $e2eRoot 2>&1 | Out-String
Assert-True ($dry -match 'reused-fingerprint: 1' -and $dry -match 'reused-cache: 0') 'dry run: the issue already judged is reused by fingerprint, not counted as a model-out reuse'

Remove-Item (Join-Path $e2ePrio 'scores.json'), (Join-Path $e2ePrio 'judgements.json*') -Force
$dry = pwsh -NoProfile -File $scorer -All -DryRun -Root $e2eRoot 2>&1 | Out-String
Assert-True ($dry -match 'reused-cache: 1') 'dry run: a valid cached output without a judgement record is counted'
Assert-True (-not (Test-Path (Join-Path $e2ePrio 'judgements.json'))) 'dry run: nothing is written'
$dry = pwsh -NoProfile -File $scorer -All -DryRun -RejudgeAll -Force -Root $e2eRoot 2>&1 | Out-String
Assert-True ($dry -match 'reused-cache: 0' -and $dry -match 'would-judge: 1') 'dry run: with -RejudgeAll -Force nothing is reusable'

# A failed model call must not leave the old output paired with the new input.
function Invoke-PriorityModelCall {
    param([string]$Task, [string]$InputFile, [string]$OutFile, [string]$LedgerFile)
    return @{ ExitCode = 1; Log = 'boom' }
}
Write-CacheEntry $cacheJson $cacheIn $inHash $rubricHash
$failIssue = $cacheIssue.PSObject.Copy(); $failIssue.body = "## Description`n`nBody C.`n"
$null = Invoke-JudgedScores -IssueRecord $failIssue -UseModelCache
$stale = Get-CachedModelJudgement -IssueRecord $failIssue -ModelOutDir $modelOutDir -ModelInDir $modelInDir -RubricHash $rubricHash -RubricChangedUtc ([datetime]'2020-01-01')
Assert-True ($null -eq $stale) 'cache: after a failed re-score the old output is not reusable for the changed body'

Remove-Item (@($e2eRoot) + $script:tempRoots.ToArray()) -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item Env:ENCINA_PRIORITY_MODEL_STUB -ErrorAction SilentlyContinue

# --- Invalid model JSON handling (#1552 decision 4/8) ------------------------------------------
$validJson = '{"importance":{"score":80,"why":"x"},"regulatory":{"score":10,"why":"x"},"transversality":{"score":50,"why":"x"},"method":{"score":30,"why":"x"},"effort":{"score":60,"why":"x"}}'
$parsedOk = ConvertFrom-PriorityModelJson -Text $validJson
Assert-True (Test-PriorityModelScores -Parsed $parsedOk) 'model json: a well-formed reply passes validation'

$fence = '```'
$fencedJson = $fence + "json`n" + $validJson + "`n" + $fence
$parsedFenced = ConvertFrom-PriorityModelJson -Text $fencedJson
Assert-True (Test-PriorityModelScores -Parsed $parsedFenced) 'model json: a Markdown code fence around the JSON is stripped'

$garbage = 'Sure! Here is my analysis: importance is high because of reasons.'
$parsedGarbage = ConvertFrom-PriorityModelJson -Text $garbage
Assert-True ($null -eq $parsedGarbage) 'model json: prose instead of JSON parses to null'

$truncatedJson = '{"importance":{"score":80,"why":"x"},"regulatory":{"sc'
$parsedTruncated = ConvertFrom-PriorityModelJson -Text $truncatedJson
Assert-True ($null -eq $parsedTruncated) 'model json: truncated JSON parses to null'

$missingField = '{"importance":{"score":80,"why":"x"},"regulatory":{"score":10,"why":"x"},"transversality":{"score":50,"why":"x"},"method":{"score":30,"why":"x"}}'
$parsedMissing = ConvertFrom-PriorityModelJson -Text $missingField
Assert-True (-not (Test-PriorityModelScores -Parsed $parsedMissing)) 'model json: valid JSON missing the effort key fails score validation (triggers a retry)'

$outOfRange = '{"importance":{"score":800,"why":"x"},"regulatory":{"score":10,"why":"x"},"transversality":{"score":50,"why":"x"},"method":{"score":30,"why":"x"},"effort":{"score":60,"why":"x"}}'
$parsedOor = ConvertFrom-PriorityModelJson -Text $outOfRange
Assert-True (-not (Test-PriorityModelScores -Parsed $parsedOor)) 'model json: a score outside 0-100 fails score validation'

$emptyText = ''
Assert-True ($null -eq (ConvertFrom-PriorityModelJson -Text $emptyText)) 'model json: empty reply parses to null'

# --- Summary ------------------------------------------------------------------------------------
Write-Output "Test-Priority: $script:passCount passed, $script:failCount failed."
if ($script:failCount -gt 0) { exit 1 }
exit 0
