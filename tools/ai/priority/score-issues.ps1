# tools/ai/priority/score-issues.ps1 (#1552, #5040)
#
# Scores every ranked open issue against the 8 weighted criteria and writes
# artifacts/priority/scores.json (full) and artifacts/priority/board.json (trimmed, for the
# control board). Two modes:
#
#   -All                Incremental rescore; the weekly Friday run is
#                         pwsh -NoProfile -File tools/ai/priority/score-issues.ps1 -All
#                        It refreshes artifacts/priority/issues.json through collect-issues.ps1 (incremental by
#                        updatedAt; -FullCollect forces a full collection; -NoCollect skips it), scores every
#                        'ranked' issue and replaces scores.json/board.json through a temp file and a rename. The
#                        previous scores.json is copied to scores.<yyyyMMddTHHmmssZ>.json first (#2233).
#   -Issue <n>           Single-issue mode for a newly opened issue: reads issue <n> with gh (REST), scores it,
#                        records its judgement and merges/re-ranks it into the existing scores.json (which must
#                        already exist from a previous -All run), re-applying adjustments.json to every entry.
#
# Reuse (#5040). artifacts/priority/judgements.json (-JudgementsFile) is the only record of "already scored":
# one record per issue with the fingerprint (Get-PriorityFingerprint: title + the first 4000 body characters,
# NFC, LF), the five judged criteria (score, why, source), the model's raw effort (modelEffort, may be null),
# the rubric hash, judgedAtUtc and lastSeenUpdatedAt. scores.json is output only. For each ranked issue:
#   1. the record's fingerprint matches: reuse it, no model call (logged "reused-fingerprint");
#   2. else a valid model-out/<n>.json for the same model input and rubric (sidecar <n>.meta.json; outputs from
#      before #2233 are matched against the saved model-in/<n>.md): reuse it ("reused-cache");
#   3. else call the local model ("judged").
# Effort: a ticked Effort Estimate checkbox wins; else the record's modelEffort; when that is null the model is
# called. Labels, milestone, age, dependents, flags and bonuses are always recomputed from the fresh issue, so
# they never reach the model. Labels and milestone are model input but not part of the fingerprint: after such
# a change the judged criteria stay as they were until the title or body changes or -RejudgeAll -Force runs.
# A rubric change re-judges nothing: -All keeps reusing and warns once with the count of records judged with
# another rubric. judgements.json is saved every 10 model judgements, at the end and when the run is stopped
# (finally), under a named mutex as a read-merge-write (per issue the later judgedAtUtc wins) through a temp
# file and a rename that keeps judgements.json.bak, so a stopped run or an -Issue run meanwhile loses nothing.
# An unparseable judgements.json stops the run.
#
# One-time migration: when neither judgements.json nor its .bak exists, the records are seeded from the ranked
# entries of scores.json without any model call. An entry is seeded when its four non-effort criteria have
# source 'model', its bodyHash and title match the current issue (directly or as the cp850 mojibake that #5040
# found) and it was judged after the rubric's last commit. It also runs in -Issue mode. It runs only when
# issues.json has collectWatermarkUtc (written by the UTF-8 collect), so fingerprints are never taken from mojibake
# text; otherwise -All, -Issue and -DryRun skip it, create and save no judgements.json (the judgements stay in
# model-out) and print that the migration waits for a collection with the new method.
# For a checkbox-sourced entry, modelEffort comes from model-out/<n>.json only when its meta inputHash matches.
# -Force without -RejudgeAll is rejected.
#
# Manual adjustments (#5040): tools/ai/priority/adjustments.json (-AdjustmentsFile), versioned in git and only
# read here, holds { issue, delta, reason, by, atUtc } entries. total = round(baseTotal + label bonus +
# sum(delta), 1); the entry carries 'adjustment', 'adjustments' and the flag 'adjusted'. A malformed entry stops
# the run before any scoring; an entry for an issue not ranked in the run is kept and reported in one warning.
# overrides.json still replaces single criteria before baseTotal.
#
# Other switches:
#   -FullCollect         With -All: passed to collect-issues.ps1 (repair path: collect every open issue again).
#   -RejudgeAll          With -All: prints how many ranked issues would reach the local model and an estimate of
#                         the time, then exits with no write and no model call. -RejudgeAll -Force ignores the
#                         records and the model-out cache and judges every ranked issue (rubric or model change).
#   -DryRun              With -All: read-only. Prints the counts reused-fingerprint / reused-cache / would-judge;
#                         writes nothing and calls no model. Implies -NoCollect.
#   -Limit <k>            Score only the first k ranked issues (collection order) — for samples.
#                         Writes scores.sample.json / board.sample.json and never touches scores.json /
#                         board.json (#2233); the judgements it makes are real and are saved.
#   -NoCollect            Skip the collect-issues.ps1 refresh in -All mode; reuse the cached
#                         issues.json (for tests and repeated sample runs against the same data).
#
# Urgent (#2483): an issue carrying the GitHub label 'urgent' (SPEC-004 REQ-010: broken CI on main,
# audit blocker, defect blocking other fronts) gets total = computed total + 100, so it ranks above
# every non-urgent issue in the single Priority list. The entry keeps 'baseTotal' (the computed
# value), 'urgent' (bool) and the flag 'urgent'. Urgency is recomputed from the issue's labels on
# every run of the issue being scored (-Issue refreshes only that issue; -All the rest). The label 'priority-critical' is a star rating, not urgency.
# p0-mandatory (#3386): the label 'p0-mandatory' adds +50 (flag 'p0-mandatory', field 'p0Mandatory'); with
# both labels the larger bonus applies (urgent, +100), never the sum. 'baseTotal' stays the computed value.
# Freshness: the ranking (scores.json generatedAtUtc) must be less than 24 h old when a front is
# picked; if older, run -All first (only new or changed issues reach the model).
# Tests: ENCINA_PRIORITY_MODEL_STUB names a reply file that is copied instead of calling the local model.
#
# Usage:
#   pwsh -NoProfile -File tools/ai/priority/score-issues.ps1 -All [-Limit 15] [-NoCollect] [-FullCollect] [-DryRun] [-RejudgeAll [-Force]]
#   pwsh -NoProfile -File tools/ai/priority/score-issues.ps1 -Issue 1552

[CmdletBinding(DefaultParameterSetName = 'All')]
param(
    [Parameter(ParameterSetName = 'All')]
    [switch]$All,

    [Parameter(ParameterSetName = 'Single', Mandatory)]
    [int]$Issue,

    [Parameter(ParameterSetName = 'All')]
    [int]$Limit = 0,

    [Parameter(ParameterSetName = 'All')]
    [switch]$NoCollect,

    [Parameter(ParameterSetName = 'All')]
    [switch]$FullCollect,

    [Parameter(ParameterSetName = 'All')]
    [switch]$DryRun,

    [Parameter(ParameterSetName = 'All')]
    [switch]$RejudgeAll,

    [Parameter(ParameterSetName = 'All')]
    [switch]$Force,

    [string]$Repo = 'dlrivada/Encina',
    [string]$Root = (git rev-parse --show-toplevel),
    [string]$IssuesFile,
    [string]$ScoresFile,
    [string]$BoardFile,
    [string]$OverridesFile,
    [string]$RubricFile,
    [string]$AdjustmentsFile,
    [string]$JudgementsFile
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '_priority-lib.ps1')

# A rough local-model time per issue, only for the -RejudgeAll cost estimate.
$script:PrioritySecondsPerJudgement = 20

function Get-BodyHash([string]$Body) {
    $bytes = [System.Text.Encoding]::UTF8.GetBytes([string]$Body)
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try { return [Convert]::ToHexString($sha.ComputeHash($bytes)) } finally { $sha.Dispose() }
}

function Get-PriorityOverrides {
    if (Test-Path $OverridesFile) {
        $raw = Get-Content $OverridesFile -Raw
        if ([string]::IsNullOrWhiteSpace($raw)) { return @() }
        return @(ConvertFrom-Json -InputObject $raw)
    }
    return @()
}

function Get-JudgeInputText {
    <# The exact text the model sees for one issue; its hash identifies the cached judgement. #>
    param([Parameter(Mandatory)]$IssueRecord)
    $bodyExcerpt = [string]$IssueRecord.body
    if ($bodyExcerpt.Length -gt 4000) { $bodyExcerpt = $bodyExcerpt.Substring(0, 4000) }
    $labels = ($IssueRecord.labels -join ', ')
    $milestone = if ($IssueRecord.milestone) { $IssueRecord.milestone } else { '(none)' }
    return "Title: $($IssueRecord.title)`nLabels: $labels`nMilestone: $milestone`n`nBody (first 4000 chars):`n$bodyExcerpt"
}

function Get-RubricHash {
    param([Parameter(Mandatory)][string]$Path)
    if (-not (Test-Path $Path)) { return '' }
    return Get-BodyHash -Body (Get-Content $Path -Raw)
}

function Get-CurrentRubricHash {
    <# The hash of $RubricFile, read once per run and stored in every new judgement record. #>
    if ($script:PriorityRubricHashPath -ne $RubricFile) {
        $script:PriorityRubricHash = Get-RubricHash -Path $RubricFile
        $script:PriorityRubricHashPath = $RubricFile
    }
    return $script:PriorityRubricHash
}

function Get-RubricChangedUtc {
    <# Last commit time of the rubric (file time when git has no history for it). #>
    param([Parameter(Mandatory)][string]$Path)
    try {
        $iso = git -C (Split-Path -Parent $Path) log -1 --format=%cI -- $Path 2>$null
        if ($LASTEXITCODE -eq 0 -and $iso) { return ([datetimeoffset]::Parse([string]$iso)).UtcDateTime }
    }
    catch { }
    return (Get-Item $Path).LastWriteTimeUtc
}

function Get-CachedModelJudgement {
    <#
        .SYNOPSIS
        Returns the parsed model judgement already on disk for an issue, or $null when it must be
        re-scored (#2233). A cached model-out/<n>.json is reusable only when it is valid JSON for
        the scoring schema AND it was produced for the same input:
          - with a sidecar model-out/<n>.meta.json: its inputHash must equal the hash of the
            current model input text and its rubricHash the current rubric hash;
          - without a sidecar (outputs of runs before #2233): the saved model-in/<n>.md must equal
            the current input text byte for byte, and the output file must be newer than the last
            change of the rubric.
    #>
    param(
        [Parameter(Mandatory)]$IssueRecord,
        [Parameter(Mandatory)][string]$ModelOutDir,
        [Parameter(Mandatory)][string]$ModelInDir,
        [string]$RubricHash,
        $RubricChangedUtc
    )
    $n = $IssueRecord.number
    $outFile = Join-Path $ModelOutDir "$n.json"
    if (-not (Test-Path $outFile)) { return $null }
    try {
        $parsed = ConvertFrom-PriorityModelJson -Text (Get-Content $outFile -Raw)
        if (-not (Test-PriorityModelScores -Parsed $parsed)) { return $null }
        $inputText = Get-JudgeInputText -IssueRecord $IssueRecord
        $metaFile = Join-Path $ModelOutDir "$n.meta.json"
        if (Test-Path $metaFile) {
            $meta = Get-Content $metaFile -Raw | ConvertFrom-Json
            if ([string]$meta.inputHash -ne (Get-BodyHash -Body $inputText)) { return $null }
            if ([string]$meta.rubricHash -ne $RubricHash) { return $null }
            return $parsed
        }
        $inFile = Join-Path $ModelInDir "$n.md"
        if (-not (Test-Path $inFile)) { return $null }
        # Set-Content -Encoding utf8 appends a line terminator; compare without it.
        $saved = (Get-Content $inFile -Raw).TrimEnd("`r", "`n")
        if ($saved -ne $inputText.TrimEnd("`r", "`n")) { return $null }
        if ($null -ne $RubricChangedUtc -and (Get-Item $outFile).LastWriteTimeUtc -lt [datetime]$RubricChangedUtc) { return $null }
        return $parsed
    }
    catch { return $null }
}

function Invoke-PriorityModelCall {
    <# The one place that calls the local model; a seam so tests can stub it. #>
    param([string]$Task, [string]$InputFile, [string]$OutFile, [string]$LedgerFile)
    if ($env:ENCINA_PRIORITY_MODEL_STUB) {
        # Test seam (#5040): the stub reply stands for the model's answer and each call is logged in <stub>.calls.
        Copy-Item -Path $env:ENCINA_PRIORITY_MODEL_STUB -Destination $OutFile -Force
        Add-Content -Path "$($env:ENCINA_PRIORITY_MODEL_STUB).calls" -Value $Task
        return @{ ExitCode = 0; Log = 'stub' }
    }
    $log = & dotnet run $localAiScript -- --task $Task --brief $RubricFile --input $InputFile --out $OutFile --ledger $LedgerFile --max-tokens 4096 2>&1
    return @{ ExitCode = $LASTEXITCODE; Log = $log }
}

function Invoke-JudgedScores {
    <#
        .SYNOPSIS
        One local-model call for importance/regulatory/transversality/method/effort, retried once
        on invalid JSON. Returns @{ Parsed = <object-or-$null>; Error = <string-or-$null> }.
        With -UseModelCache a valid cached judgement for the same input and rubric is returned
        without any model call (#2233).
    #>
    param([Parameter(Mandatory)]$IssueRecord, [switch]$UseModelCache)

    if ($UseModelCache) {
        $cached = Get-CachedModelJudgement -IssueRecord $IssueRecord -ModelOutDir $modelOutDir -ModelInDir $modelInDir -RubricHash (Get-RubricHash -Path $RubricFile) -RubricChangedUtc (Get-RubricChangedUtc -Path $RubricFile)
        if ($cached) { return @{ Parsed = $cached; Error = $null; FromCache = $true } }
    }

    $inputText = Get-JudgeInputText -IssueRecord $IssueRecord
    $inputFile = Join-Path $modelInDir "$($IssueRecord.number).md"
    Set-Content -Path $inputFile -Value $inputText -Encoding utf8

    $outFile = Join-Path $modelOutDir "$($IssueRecord.number).json"
    $metaFile = Join-Path $modelOutDir "$($IssueRecord.number).meta.json"
    # The saved input is rewritten above; drop the old output and sidecar with it so a failed or
    # aborted call can never leave an old judgement paired with the new input.
    Remove-Item $metaFile, $outFile -Force -ErrorAction SilentlyContinue
    $ledgerFile = Join-Path $Root 'artifacts/local-ai/ledger.csv'
    $lastError = $null
    for ($attempt = 1; $attempt -le 2; $attempt++) {
        # Any exception in this per-issue read/parse path (the model call, Get-Content on its
        # output, or JSON parsing) must not abort the whole -All batch: caught here, it is treated
        # exactly like an invalid reply — retried once, then the issue is marked unscored with the
        # error while the batch continues to the next issue.
        try {
            $call = Invoke-PriorityModelCall -Task "priority-$($IssueRecord.number)" -InputFile $inputFile -OutFile $outFile -LedgerFile $ledgerFile
            $log = $call.Log
            if ($call.ExitCode -in 3, 4) {
                $stopCode = $call.ExitCode
                [Console]::Error.WriteLine("local model switched off and the stand-in is unavailable or refused (exit $stopCode`: $($log -join ' ')); stopping the whole run (#1593)")
                exit $stopCode
            }
            if ($call.ExitCode -ne 0) {
                $lastError = "local-ai-ask.cs exited $($call.ExitCode)`: $log"
                continue
            }
            $raw = Get-Content $outFile -Raw
            $parsed = ConvertFrom-PriorityModelJson -Text $raw
            if (Test-PriorityModelScores -Parsed $parsed) {
                [ordered]@{
                    inputHash  = Get-BodyHash -Body $inputText
                    rubricHash = Get-RubricHash -Path $RubricFile
                } | ConvertTo-Json | Set-Content -Path $metaFile -Encoding utf8
                return @{ Parsed = $parsed; Error = $null }
            }
            $lastError = "invalid or incomplete JSON from the model (attempt $attempt): $($raw.Substring(0, [Math]::Min(200, $raw.Length)))"
        }
        catch {
            $lastError = "exception in the per-issue model read/parse path (attempt $attempt): $($_.Exception.Message)"
        }
    }
    return @{ Parsed = $null; Error = $lastError }
}

function New-ScoredEntry {
    <#
        .SYNOPSIS
        Scores one issue (#1560, #5040). Returns @{ Entry; Judgement; Outcome }: Outcome is reused-fingerprint,
        reused-cache, judged or unscored; Judgement is the record to keep for the issue (the given one when
        nothing new was judged, $null when there is none).

        Every entry field is recomputed from $IssueRecord (title, milestone, flags, unblocking, fit, age, the
        effort checkbox, overrides and adjustments). The four non-effort judged criteria come from $Judgement
        when its fingerprint equals the issue's current one, else from the model (or its valid model-out cache
        with -UseModelCache). Effort: a ticked checkbox wins, else the model's raw effort (the record's
        modelEffort when the fingerprint matches; a model call when that is null). Pass $Judgement = $null to
        ignore the record (-RejudgeAll -Force).
    #>
    param(
        [Parameter(Mandatory)]$IssueRecord,
        [array]$Overrides,
        [array]$Adjustments,
        $Judgement,
        [switch]$UseModelCache
    )
    $flags = @()
    if (-not $IssueRecord.milestone) { $flags += 'needs-milestone' }
    # Urgency is recomputed from the fresh labels on every run, a reused judgement included (#2483).
    $isUrgent = (Get-PriorityUrgentBonus -Labels $IssueRecord.labels) -gt 0
    if ($isUrgent) { $flags += 'urgent' }
    # p0-mandatory (#3386): +50, smaller than urgent; with both labels the larger bonus (urgent, 100) applies, not the sum.
    $isP0 = (Get-PriorityP0Bonus -Labels $IssueRecord.labels) -gt 0
    if ($isP0) { $flags += 'p0-mandatory' }

    $effortCk = Get-PriorityEffortCheckboxScore -Body $IssueRecord.body
    $fingerprint = Get-PriorityFingerprint -Title $IssueRecord.title -Body $IssueRecord.body
    $reuse = $null -ne $Judgement -and [string]$Judgement.fingerprint -eq $fingerprint
    $modelEffort = if ($reuse) { $Judgement.modelEffort } else { $null }
    $outcome = 'reused-fingerprint'
    $judged = $null
    if (-not $reuse -or (-not $effortCk.Ticked -and $null -eq $modelEffort)) {
        $judged = Invoke-JudgedScores -IssueRecord $IssueRecord -UseModelCache:$UseModelCache
        if ($null -eq $judged.Parsed) {
            $failed = [ordered]@{ number = $IssueRecord.number; title = $IssueRecord.title; milestone = $IssueRecord.milestone; flags = $flags; error = $judged.Error; unscored = $true }
            return @{ Entry = $failed; Judgement = $Judgement; Outcome = 'unscored' }
        }
        $outcome = if ($judged.FromCache) { 'reused-cache' } else { 'judged' }
        $modelEffort = [ordered]@{ score = [double]$judged.Parsed.effort.score; why = [string]$judged.Parsed.effort.why }
    }

    $judgedScores = [ordered]@{}; $why = [ordered]@{}; $source = [ordered]@{}
    foreach ($k in 'importance', 'regulatory', 'transversality', 'method') {
        if ($reuse) { $judgedScores[$k] = [double]$Judgement.scores.$k; $why[$k] = [string]$Judgement.why.$k; $source[$k] = [string]$Judgement.source.$k }
        else { $judgedScores[$k] = [double]$judged.Parsed.$k.score; $why[$k] = [string]$judged.Parsed.$k.why; $source[$k] = 'model' }
    }
    if ($effortCk.Ticked) { $judgedScores.effort = [double]$effortCk.Score; $why.effort = 'Effort Estimate checkbox ticked'; $source.effort = 'checkbox' }
    else { $judgedScores.effort = [double]$modelEffort.score; $why.effort = [string]$modelEffort.why; $source.effort = 'model' }

    # judgedAtUtc records when the judged criteria were last produced (by the model or its cache); a reused
    # record keeps its own, whereas scoredAtUtc always reflects this run.
    $now = (Get-Date).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ')
    $judgedAtUtc = if ($null -eq $judged) { (ConvertTo-PriorityUtcText $Judgement.judgedAtUtc) ?? $now } else { $now }
    $record = [ordered]@{
        fingerprint       = $fingerprint
        rubricHash        = if ($reuse) { [string]$Judgement.rubricHash } else { Get-CurrentRubricHash }
        scores            = [ordered]@{} + $judgedScores
        why               = [ordered]@{} + $why
        source            = [ordered]@{} + $source
        modelEffort       = $modelEffort
        judgedAtUtc       = $judgedAtUtc
        lastSeenUpdatedAt = ConvertTo-PriorityUtcText $IssueRecord.updatedAt
    }

    $scores = @{
        unblocking = Get-PriorityUnblockingScore -DependentCount ($IssueRecord.dependents.Count)
        fit        = Get-PriorityMilestoneFitScore -MilestoneTitle $IssueRecord.milestone
        age        = Get-PriorityAgeScore -CreatedAtUtc ([datetime]$IssueRecord.createdAt)
    }
    $entryWhy = @{}; $entrySource = @{ unblocking = 'deterministic'; fit = 'deterministic'; age = 'deterministic' }
    foreach ($k in $judgedScores.Keys) { $scores[$k] = $judgedScores[$k]; $entryWhy[$k] = $why[$k]; $entrySource[$k] = $source[$k] }

    $applied = Merge-PriorityOverrides -Scores $scores -IssueNumber $IssueRecord.number -Overrides $Overrides
    foreach ($o in $applied) {
        $entryWhy[[string]$o.criterion] = [string]$o.reason
        $entrySource[[string]$o.criterion] = 'override'
    }

    $entry = [ordered]@{
        number       = $IssueRecord.number
        title        = $IssueRecord.title
        milestone    = $IssueRecord.milestone
        createdAtUtc = $IssueRecord.createdAt
        flags        = $flags
        urgent       = $isUrgent
        p0Mandatory  = $isP0
        baseTotal    = Get-PriorityTotal -Scores $scores
        total        = $null
        scores       = $scores
        why          = $entryWhy
        source       = $entrySource
        fingerprint  = $fingerprint
        scoredAtUtc  = $now
        judgedAtUtc  = $judgedAtUtc
    }
    # total = round(baseTotal + label bonus + adjustment, 1), with the adjustment fields and the 'adjusted' flag.
    Set-PriorityEntryAdjustment -Entry $entry -Adjustments $Adjustments
    return @{ Entry = $entry; Judgement = $record; Outcome = $outcome }
}

function Invoke-PriorityJudgementMigration {
    <#
        .SYNOPSIS
        Seeds judgement records from the ranked entries of an existing scores.json, without any model call
        (#5040 decision 8, C8). Returns @{ Issues = @{ '<n>' = record }; Migrated; Considered; NotInCache }.
        The caller runs it only for a cache written by the UTF-8 collect (it has collectWatermarkUtc).
    #>
    param([Parameter(Mandatory)][string]$Path, [array]$Issues, $RubricChangedUtc, [string]$RubricHash, [string]$ModelOutDir)
    $records = @{}
    $notInCache = 0
    if (-not (Test-Path $Path)) { return @{ Issues = $records; Migrated = 0; Considered = 0; NotInCache = 0 } }
    $data = Get-Content $Path -Raw | ConvertFrom-Json -DateKind String
    $current = @{}
    foreach ($i in @($Issues)) { if ($null -ne $i) { $current[[int]$i.number] = $i } }
    $rubricChanged = ConvertTo-PriorityUtcText $RubricChangedUtc
    $considered = 0
    foreach ($e in @($data.ranked)) {
        if ($null -eq $e -or $e.unscored) { continue }
        $considered++
        $i = $current[[int]$e.number]
        if ($null -eq $i) { $notInCache++; continue }
        if (@('importance', 'regulatory', 'transversality', 'method' | Where-Object { [string]$e.source.$_ -ne 'model' }).Count -gt 0) { continue }
        $body = [string]$i.body
        $title = [string]$i.title
        # The stored hash and title are of the text as collected: UTF-8, or the cp850 mojibake of #5040.
        if ([string]$e.bodyHash -notin @((Get-BodyHash -Body $body), (Get-BodyHash -Body (Get-PriorityCp850Mojibake -Text $body)))) { continue }
        if ([string]$e.title -cnotin @($title, (Get-PriorityCp850Mojibake -Text $title))) { continue }
        $judgedAt = ConvertTo-PriorityUtcText ($e.judgedAtUtc ?? $e.scoredAtUtc)
        if (-not $judgedAt -or ($rubricChanged -and $judgedAt -le $rubricChanged)) { continue }
        $modelEffort = $null
        if ([string]$e.source.effort -eq 'model') { $modelEffort = [ordered]@{ score = [double]$e.scores.effort; why = [string]$e.why.effort } }
        elseif ($ModelOutDir -and (Test-Path (Join-Path $ModelOutDir "$($e.number).json")) -and (Test-Path (Join-Path $ModelOutDir "$($e.number).meta.json"))) {
            # Only an output made for this very input counts (its sidecar inputHash is that of the current text, or
            # of the same text as cp850 mojibake); otherwise a stale output could seed a wrong effort.
            # An unreadable sidecar or output (a run killed mid-write) leaves the effort null instead of stopping the run.
            try {
                $meta = Get-Content (Join-Path $ModelOutDir "$($e.number).meta.json") -Raw | ConvertFrom-Json
                $inputText = Get-JudgeInputText -IssueRecord $i
                if ([string]$meta.inputHash -in @((Get-BodyHash -Body $inputText), (Get-BodyHash -Body (Get-PriorityCp850Mojibake -Text $inputText)))) {
                    $parsed = ConvertFrom-PriorityModelJson -Text (Get-Content (Join-Path $ModelOutDir "$($e.number).json") -Raw)
                    if (Test-PriorityModelScores -Parsed $parsed) { $modelEffort = [ordered]@{ score = [double]$parsed.effort.score; why = [string]$parsed.effort.why } }
                }
            }
            catch { $modelEffort = $null }
        }
        $scores = [ordered]@{}; $why = [ordered]@{}; $source = [ordered]@{}
        foreach ($k in 'importance', 'regulatory', 'transversality', 'method', 'effort') {
            $scores[$k] = [double]$e.scores.$k; $why[$k] = [string]$e.why.$k; $source[$k] = [string]$e.source.$k
        }
        $records[[string]$e.number] = [ordered]@{
            fingerprint       = Get-PriorityFingerprint -Title $title -Body $body
            rubricHash        = $RubricHash
            scores            = $scores
            why               = $why
            source            = $source
            modelEffort       = $modelEffort
            judgedAtUtc       = $judgedAt
            lastSeenUpdatedAt = ConvertTo-PriorityUtcText $i.updatedAt
        }
    }
    return @{ Issues = $records; Migrated = $records.Count; Considered = $considered; NotInCache = $notInCache }
}

function Test-PriorityCacheMigratable($CacheData) {
    <# True for an issues.json written by the UTF-8 collect (it carries collectWatermarkUtc); older caches may hold cp850 mojibake text. #>
    return $null -ne $CacheData -and -not [string]::IsNullOrWhiteSpace([string]$CacheData.collectWatermarkUtc)
}

function Format-PriorityMigrationLog($Migration) {
    $left = $Migration.Considered - $Migration.Migrated - $Migration.NotInCache
    return "migrated $($Migration.Migrated) of $($Migration.Considered) scored entries; $left left for judgement, $($Migration.NotInCache) not in the cache"
}

$script:PriorityMigrationWaitsText = 'migration of the existing scores waits for a collection with the new method (run -All without -NoCollect); judgements.json is not created and the judgements are kept only in model-out'

function ConvertTo-BoardEntry([hashtable]$Entry) {
    $trimmedWhy = @{}
    if ($Entry.why) {
        foreach ($k in $Entry.why.Keys) {
            $v = [string]$Entry.why[$k]
            if ($v.Length -gt 140) { $v = $v.Substring(0, 140) }
            $trimmedWhy[$k] = $v
        }
    }
    $copy = $Entry.Clone()
    $copy.why = $trimmedWhy
    $copy.Remove('bodyHash')
    $copy.Remove('fingerprint')
    return $copy
}

function Get-TopCriteria([hashtable]$Scores, [int]$Take = 2) {
    if (-not $Scores) { return @() }
    $weighted = foreach ($k in $script:PriorityWeights.Keys) {
        [pscustomobject]@{ Criterion = $k; Contribution = $script:PriorityWeights[$k] * [double]$Scores[$k] }
    }
    return @($weighted | Sort-Object Contribution -Descending | Select-Object -First $Take | ForEach-Object { $_.Criterion })
}

function Write-PriorityRanking {
    <# Writes scores.json and board.json through a temp file and a rename; -Backup copies the previous scores.json first (#2233). #>
    param([array]$Ranked, [array]$Epics, [array]$Post10, [array]$Unscored, [switch]$Backup)
    $scoresOut = [ordered]@{
        generatedAtUtc = (Get-Date).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ')
        weights        = $script:PriorityWeights
        ranked         = $Ranked
        epics          = $Epics
        post10         = $Post10
        unscored       = $Unscored
    }
    if ($Backup -and (Test-Path $ScoresFile)) {
        $backupFile = Join-Path (Split-Path -Parent $ScoresFile) "scores.$((Get-Date).ToUniversalTime().ToString('yyyyMMddTHHmmssZ')).json"
        Copy-Item -Path $ScoresFile -Destination $backupFile
        Write-Output "previous $(Split-Path -Leaf $ScoresFile) backed up to $backupFile"
    }
    Write-PriorityJsonFile -Path $ScoresFile -Json ($scoresOut | ConvertTo-Json -Depth 8)
    $boardOut = [ordered]@{} + $scoresOut
    $boardOut.ranked = @($Ranked | ForEach-Object { ConvertTo-BoardEntry ([hashtable]$_) })
    Write-PriorityJsonFile -Path $BoardFile -Json ($boardOut | ConvertTo-Json -Depth 8)
}

function Write-PriorityAdjustmentWarning([array]$Adjustments, [int[]]$RankedNumbers) {
    # An adjustment for an issue not ranked in this run (closed, epic, post-1.0, outside -Limit) is kept in the
    # file and reported, never dropped (#5040 C6).
    $missing = @(@($Adjustments | ForEach-Object { [int]$_.issue }) | Where-Object { $_ -notin $RankedNumbers } | Sort-Object -Unique)
    if ($missing.Count -gt 0) {
        Write-Output "warning: adjustments.json has entries for issues not ranked in this run (kept in the file): $(($missing | ForEach-Object { "#$_" }) -join ', ')"
    }
}

# Guards the -All/-Issue execution below so this script can be dot-sourced (invocation name '.')
# for its function definitions alone -- Test-Priority.ps1 does this to exercise New-ScoredEntry's
# reuse logic (#1560, #5040) without a gh call, a collect-issues.ps1 refresh, or a local-model call.
if ($MyInvocation.InvocationName -eq '.') { return }

if ($Force -and -not $RejudgeAll) { throw '-Force only confirms -RejudgeAll; use -All -RejudgeAll -Force to re-judge every ranked issue.' }

$previewRejudge = $RejudgeAll -and -not $Force
if ($DryRun -or $previewRejudge) { $NoCollect = [switch]::new($true) }
$sampleRun = ($PSCmdlet.ParameterSetName -eq 'All') -and ($Limit -gt 0)
if (-not $IssuesFile) { $IssuesFile = Join-Path $Root 'artifacts/priority/issues.json' }
$canonicalScores = Join-Path $Root 'artifacts/priority/scores.json'
# A sample run (-Limit) writes *.sample.json and never touches scores.json / board.json (#2233);
# the migration still reads the real scores.json.
$previousScoresFile = if ($ScoresFile) { $ScoresFile } else { $canonicalScores }
if (-not $ScoresFile) { $ScoresFile = if ($sampleRun) { Join-Path $Root 'artifacts/priority/scores.sample.json' } else { $canonicalScores } }
if (-not $BoardFile) { $BoardFile = Join-Path $Root $(if ($sampleRun) { 'artifacts/priority/board.sample.json' } else { 'artifacts/priority/board.json' }) }
if (-not $OverridesFile) { $OverridesFile = Join-Path $PSScriptRoot 'overrides.json' }
if (-not $RubricFile) { $RubricFile = Join-Path $PSScriptRoot 'rubric.md' }
if (-not $AdjustmentsFile) { $AdjustmentsFile = Join-Path $PSScriptRoot 'adjustments.json' }
if (-not $JudgementsFile) { $JudgementsFile = Join-Path $Root 'artifacts/priority/judgements.json' }
$localAiScript = Join-Path $Root 'tools/ai/local-ai-ask.cs'
$modelOutDir = Join-Path $Root 'artifacts/priority/model-out'
$modelInDir = Join-Path $Root 'artifacts/priority/model-in'

# Validated first: a malformed adjustment stops the run before any collection, model call or write (#5040 C6).
$adjustments = @(Read-PriorityAdjustments -Path $AdjustmentsFile)
$overrides = Get-PriorityOverrides
$rubricHash = Get-CurrentRubricHash

if (-not $DryRun -and -not $previewRejudge) {
    New-Item -ItemType Directory -Force -Path $modelOutDir | Out-Null
    New-Item -ItemType Directory -Force -Path $modelInDir | Out-Null
}

if ($PSCmdlet.ParameterSetName -eq 'All') {
    if (-not $NoCollect) {
        & (Join-Path $PSScriptRoot 'collect-issues.ps1') -Out $IssuesFile -Repo $Repo -FullCollect:$FullCollect | Write-Output
    }
    if (-not (Test-Path $IssuesFile)) { throw "No issues file at '$IssuesFile'; run without -NoCollect first." }
    $data = Get-Content $IssuesFile -Raw | ConvertFrom-Json -DateKind String
    $allIssues = @($data.issues)

    $epics = New-Object System.Collections.Generic.List[object]
    $post10 = New-Object System.Collections.Generic.List[object]
    $ranked = New-Object System.Collections.Generic.List[object]
    $unscored = New-Object System.Collections.Generic.List[object]

    $rankedCandidates = New-Object System.Collections.Generic.List[object]
    foreach ($i in $allIssues) {
        $class = Get-PriorityIssueClass -Title $i.title -MilestoneTitle $i.milestone
        switch ($class) {
            'epics' { $epics.Add([ordered]@{ number = $i.number; title = $i.title; milestone = $i.milestone }) }
            'post-1.0' { $post10.Add([ordered]@{ number = $i.number; title = $i.title; milestone = $i.milestone }) }
            default { $rankedCandidates.Add($i) }
        }
    }

    if ($Limit -gt 0) { $rankedCandidates = @($rankedCandidates | Select-Object -First $Limit) }

    if ($previewRejudge) {
        # .Count, not @(...).Count: wrapping the List[object] with @() throws "Argument types do not match".
        $count = $rankedCandidates.Count
        $minutes = [Math]::Ceiling($count * $script:PrioritySecondsPerJudgement / 60.0)
        Write-Output "RejudgeAll would send $count ranked issues to the local model (estimated ~$minutes min at ~$($script:PrioritySecondsPerJudgement) s per issue); re-run with -RejudgeAll -Force to start"
        return
    }

    # The record of what is already judged; an unparseable file stops the run here (#5040 C9).
    $store = Read-PriorityJudgements -Path $JudgementsFile
    # Without the file the migration seeds it, but only from a cache collected with the UTF-8 method (it has the
    # watermark); otherwise nothing is migrated or saved and the run's judgements stay in model-out only.
    $persist = $true
    if ($null -ne $store) { $judgements = $store.issues }
    elseif (-not (Test-PriorityCacheMigratable $data)) {
        $judgements = @{}
        $persist = $false
        Write-Output "warning: $script:PriorityMigrationWaitsText"
    }
    else {
        $migration = Invoke-PriorityJudgementMigration -Path $previousScoresFile -Issues $allIssues -RubricChangedUtc (Get-RubricChangedUtc -Path $RubricFile) -RubricHash $rubricHash -ModelOutDir $modelOutDir
        $judgements = $migration.Issues
        Write-Output (Format-PriorityMigrationLog $migration)
    }

    if (-not $RejudgeAll) {
        $otherRubric = @($rankedCandidates | Where-Object { $rec = $judgements[[string]$_.number]; $null -ne $rec -and [string]$rec.rubricHash -ne $rubricHash }).Count
        if ($otherRubric -gt 0) {
            Write-Output "warning: $otherRubric judgements were made with a different rubric (rubric.md changed since); they are reused as they are. Run -All -RejudgeAll -Force to re-judge them."
        }
    }

    if ($DryRun) {
        $rubricChanged = Get-RubricChangedUtc -Path $RubricFile
        $fromRecord = 0; $fromCache = 0; $toJudge = 0
        foreach ($i in $rankedCandidates) {
            $rec = if ($RejudgeAll) { $null } else { $judgements[[string]$i.number] }
            $effortKnown = (Get-PriorityEffortCheckboxScore -Body $i.body).Ticked -or ($null -ne $rec -and $null -ne $rec.modelEffort)
            if ($null -ne $rec -and [string]$rec.fingerprint -eq (Get-PriorityFingerprint -Title $i.title -Body $i.body) -and $effortKnown) { $fromRecord++ }
            elseif (-not $RejudgeAll -and (Get-CachedModelJudgement -IssueRecord $i -ModelOutDir $modelOutDir -ModelInDir $modelInDir -RubricHash $rubricHash -RubricChangedUtc $rubricChanged)) { $fromCache++ }
            else { $toJudge++ }
        }
        Write-Output "dry run (no writes, no model calls): $($rankedCandidates.Count) ranked candidates; reused-fingerprint: $fromRecord; reused-cache: $fromCache; would-judge: $toJudge"
        return
    }

    $counts = [ordered]@{ 'reused-fingerprint' = 0; 'reused-cache' = 0; judged = 0; unscored = 0 }
    $judgedSinceSave = 0
    try {
        foreach ($i in $rankedCandidates) {
            $num = [int]$i.number
            $record = if ($RejudgeAll) { $null } else { $judgements[[string]$num] }
            # New-ScoredEntry already turns a bad model reply into an 'unscored' entry (see
            # Invoke-JudgedScores above); this catches anything else in the per-issue path (a
            # deterministic-score helper throwing on an unexpected value, disk I/O, ...) so one bad
            # issue never aborts the rest of the -All batch.
            try {
                $result = New-ScoredEntry -IssueRecord $i -Overrides $overrides -Adjustments $adjustments -Judgement $record -UseModelCache:(-not $RejudgeAll)
            }
            catch {
                $failed = [ordered]@{ number = $num; title = $i.title; milestone = $i.milestone; flags = @(); error = "unhandled exception scoring this issue: $($_.Exception.Message)"; unscored = $true }
                $result = @{ Entry = $failed; Judgement = $record; Outcome = 'unscored' }
            }
            if ($null -ne $result.Judgement) { $judgements[[string]$num] = $result.Judgement }
            $counts[$result.Outcome]++
            $entry = $result.Entry
            if ($entry.unscored) {
                $unscored.Add($entry)
                Write-Output "issue #$num`: UNSCORED ($($entry.error))"
            }
            else {
                $ranked.Add($entry)
                Write-Output "issue #$num`: $($result.Outcome) total=$($entry.total)"
            }
            if ($result.Outcome -eq 'judged') { $judgedSinceSave++ }
            if ($persist -and $judgedSinceSave -ge 10) {
                $judgements = Save-PriorityJudgements -Path $JudgementsFile -Issues $judgements -RubricHash $rubricHash
                $judgedSinceSave = 0
            }
        }
    }
    finally {
        # Saved at the end and also when the run is stopped, so no model judgement is ever lost (#5040 decision 9).
        if ($persist) { $judgements = Save-PriorityJudgements -Path $JudgementsFile -Issues $judgements -RubricHash $rubricHash }
    }

    # .ToArray(), not @($ranked): wrapping a List[object] of hashtables with the @() array
    # subexpression operator throws "Argument types do not match" in this PowerShell version.
    $rankedArr = Get-PriorityRankedList -Items $ranked.ToArray()
    Write-PriorityAdjustmentWarning -Adjustments $adjustments -RankedNumbers @($rankedArr | ForEach-Object { [int]$_.number })
    Write-PriorityRanking -Ranked $rankedArr -Epics $epics.ToArray() -Post10 $post10.ToArray() -Unscored $unscored.ToArray() -Backup:(-not $sampleRun)
    Write-Output "outcomes: $(($counts.Keys | ForEach-Object { "$_ $($counts[$_])" }) -join ', ')"
    Write-Output "scored $($rankedArr.Count) ranked, $($epics.Count) epics, $($post10.Count) post-1.0, $($unscored.Count) unscored -> $ScoresFile"
}
else {
    # -Issue <n>: single-issue mode for a newly opened issue.
    if (-not (Test-Path $ScoresFile)) { throw "No scores.json at '$ScoresFile'; run -All first." }
    # REST read (#2568): the GraphQL-backed `issue view` fails when the GraphQL quota is exhausted. Decoded as
    # UTF-8 whatever the console code page (#5040).
    $gh = Invoke-PriorityGh -Arguments @('api', "repos/$Repo/issues/$Issue")
    if ($gh.ExitCode -ne 0) { throw "gh api issues/$Issue failed: $($gh.Output) $($gh.Error)" }
    $restIssue = $gh.Output | ConvertFrom-Json -DateKind String

    $cacheData = if (Test-Path $IssuesFile) { Get-Content $IssuesFile -Raw | ConvertFrom-Json -DateKind String } else { $null }
    $cachedIssues = if ($null -ne $cacheData) { @($cacheData.issues) } else { $null }
    $cachedSelf = @($cachedIssues | Where-Object { $null -ne $_ -and [int]$_.number -eq $Issue }) | Select-Object -First 1
    $issueRecord = [ordered]@{
        number     = $restIssue.number
        title      = $restIssue.title
        labels     = @($restIssue.labels | ForEach-Object { $_.name })
        milestone  = if ($restIssue.milestone) { $restIssue.milestone.title } else { $null }
        createdAt  = $restIssue.created_at
        updatedAt  = $restIssue.updated_at
        body       = $restIssue.body
        dependents = if ($cachedSelf) { @($cachedSelf.dependents) } else { @() }
    }

    $class = Get-PriorityIssueClass -Title $issueRecord.title -MilestoneTitle $issueRecord.milestone
    if ($class -ne 'ranked') {
        Write-Output "issue #$Issue is class '$class' — not ranked."
        return
    }

    # The judgement is upserted into judgements.json. Without the file the migration runs first, so a first -Issue
    # run after #5040 never skips it; without issues.json there is nothing to migrate from, so nothing is saved.
    $store = Read-PriorityJudgements -Path $JudgementsFile
    $canSave = $true
    if ($null -ne $store) { $judgements = $store.issues }
    elseif (-not (Test-PriorityCacheMigratable $cacheData)) {
        $judgements = @{}
        $canSave = $false
        Write-Output "warning: $script:PriorityMigrationWaitsText"
    }
    else {
        $migration = Invoke-PriorityJudgementMigration -Path $ScoresFile -Issues $cachedIssues -RubricChangedUtc (Get-RubricChangedUtc -Path $RubricFile) -RubricHash $rubricHash -ModelOutDir $modelOutDir
        $judgements = $migration.Issues
        Write-Output (Format-PriorityMigrationLog $migration)
    }

    $result = New-ScoredEntry -IssueRecord $issueRecord -Overrides $overrides -Adjustments $adjustments -Judgement $judgements[[string]$Issue] -UseModelCache
    if ($canSave) {
        if ($null -ne $result.Judgement) { $judgements[[string]$Issue] = $result.Judgement }
        $null = Save-PriorityJudgements -Path $JudgementsFile -Issues $judgements -RubricHash $rubricHash
    }
    $entry = $result.Entry

    $scoresData = Get-Content $ScoresFile -Raw | ConvertFrom-Json -DateKind String
    $rankedList = New-Object System.Collections.Generic.List[object]
    foreach ($r in @($scoresData.ranked)) {
        if ($null -eq $r -or [int]$r.number -eq $Issue) { continue }
        $h = @{}
        $r.psobject.Properties | ForEach-Object { $h[$_.Name] = $_.Value }
        $h.Remove('bodyHash')
        # The current adjustments.json applies to every ranked entry, not only to the issue scored now (#5040 C6).
        Set-PriorityEntryAdjustment -Entry $h -Adjustments $adjustments
        $rankedList.Add($h)
    }
    $unscoredArr = @(@($scoresData.unscored) | Where-Object { $null -ne $_ -and [int]$_.number -ne $Issue })
    if ($entry.unscored) {
        Write-Output "issue #$Issue`: UNSCORED ($($entry.error))"
        $unscoredArr += $entry
    }
    else {
        $rankedList.Add($entry)
    }

    # .ToArray(), not @($rankedList): see the -All branch's identical note above.
    $rankedArr = Get-PriorityRankedList -Items $rankedList.ToArray()
    Write-PriorityAdjustmentWarning -Adjustments $adjustments -RankedNumbers @($rankedArr | ForEach-Object { [int]$_.number })
    Write-PriorityRanking -Ranked $rankedArr -Epics @($scoresData.epics) -Post10 @($scoresData.post10) -Unscored $unscoredArr

    if (-not $entry.unscored) {
        $mine = $rankedArr | Where-Object { [int]$_.number -eq $Issue }
        $top = Get-TopCriteria -Scores ([hashtable]$mine.scores) -Take 2
        Write-Output "issue #$Issue`: $($result.Outcome), rank $($mine.Rank) of $($rankedArr.Count), total $($mine.Total) (top criteria: $($top -join ', '))"
    }
}
