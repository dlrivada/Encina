#requires -Version 7.0
<#
.SYNOPSIS
    Structural gate for implementation plans under docs/plans (issue #1927).

.DESCRIPTION
    Checks that a plan follows the maintainer's prompt
    (docs/engineering/prompts/implementation-plan-prompt.md, section 2 a-f) and fails with
    one line per gap, naming the plan, the check and the location (line number and heading).

    Checks (the id is the bracketed tag in each message):
      sections        the '##' sections of the prompt, in its order; nothing else at '##'
      design-choices  at least 4 decisions in <details>; each with an Options Considered table
                      (Pros and Cons columns), a Chosen Option and a Rationale
      phases          each '### Phase N' has a Tasks <details> and a
                      'Prompt for AI Agents - Phase N' <details> whose fenced block holds
                      CONTEXT, TASK, KEY RULES and REFERENCE FILES
      research        the four tables: standards, existing infrastructure, Event ID allocation,
                      file count
      combined        one <details> with PROJECT CONTEXT, IMPLEMENTATION OVERVIEW, KEY PATTERNS,
                      REFERENCE FILES
      matrix          exactly the 12 functions of AGENTS.md section 6, each with status and note
      decisions       decision register (#2470): each Design Choice has a class. Settled or Trivial: a
                      'Settled by:' citation and 'Verified: adversarial-reviewer <yyyy-MM-dd>'. Dilemma
                      (or no class): a dated entry in ## Maintainer Decisions (last section), numbered like
                      the choices. The section is needed only when a Dilemma exists. 'No open design
                      choices' with a register table (Id | Choice | Class | Settled by | Verified) is valid. No
                      choice may still be 'pending the maintainer' (skipped by -Draft)
      pr-files        a table PR | Files | Lines lists every file of each pull request as backticked paths:
                      at most 15 distinct files and 1500 lines per row unless the plan names
                      size-exception-approved (#5160). A plan added by the pull request must carry the
                      table; an existing plan without it only counts for a notice. Runs under -Draft
      settled-pending a Settled or Trivial choice whose 'Settled by' cites a Dilemma ('D2', 'Dilemma 2')
                      that has no dated entry in ## Maintainer Decisions. Runs under -Draft
      unknown-type    a backticked whole type name with a type suffix (Store, Options, Handler, Behavior,
                      Provider, Service, Factory, Validator, Attribute, Exception, Orchestrator, Monitor,
                      Resolver, Registry, Repository; optional I prefix) must be declared in src/ or tests/,
                      be listed in known-external-types.txt (framework and NuGet types) or be declared new by
                      the plan ('New types: `A`, `B`' line or a 'New type' table column) (#5161). A plan added
                      by the pull request fails; an existing plan only gets a notice. Runs under -Draft
      missing-path    a backticked src/...cs path must exist or be listed as new ('New files: `path`' line or
                      a 'New file' table column); same policy as unknown-type (#5161)
      eventid-claimed a DECLARED EventId range (NNNNN-MMMMM, 10000 and above, in the Range column of the
                      '### Event ID Allocation' table or on an 'EventId range:' line) that overlaps a
                      reserved or registered row of docs/engineering/eventid-block-registry.md whose owner is
                      not this plan (issue '#N' or plan file name), a range of EventIdRanges.cs, or a claim of
                      another plan; a row marked existing/unchanged equal to a registered range is accepted.
                      Prose that mentions a range is not a claim (#5162). Same policy as unknown-type
      target-mismatch a line 'Current targets `Package`: unit 70, guard 20' (or `cov:Package/path.cs`) whose
                      values differ from .github/coverage-manifest/<Package>.json, or whose manifest does not
                      exist. A proposed value is written without the label and is not compared (#5162)
      filename        {feature}-implementation-plan-{issue}.md
      issue           the issue exists and its title starts with [FEATURE]; runs only when gh is
                      installed and authenticated, otherwise it is skipped with a notice

    Exit codes: 0 pass (or exempt), 1 gaps found, 2 usage error.

.PARAMETER Path
    One plan file.
.PARAMETER Changed
    Every plan under docs/plans changed between -BaseRef and HEAD.
.PARAMETER All
    Every docs/plans/*-implementation-plan-*.md.
.PARAMETER SelfTest
    Run the checker against the fixtures in tools/ai/plans/fixtures.
.PARAMETER NoExempt
    Strict mode: ignore the allow-list of plans that predate the current prompt.
.PARAMETER Draft
    Skips only the decisions check (## Maintainer Decisions), so a plan writer can validate the
    structure before the maintainer decides. CI always uses it (plans merge with pending
    recommendations); the full check without -Draft is the gate before a worker brief.
.PARAMETER AsNew
    Judges every plan as if the pull request added it, so the pr-files, settled-pending, unknown-type and
    missing-path findings of existing plans print as gaps. A measuring aid (for example with -All); CI does
    not use it.
.PARAMETER BaseRef
    Base of -Changed, and of the new-or-existing judgment of -Path: a plan file that does not exist on this ref
    is judged as new (as -AsNew does), one that exists there stays existing. Default origin/main; when the ref
    cannot be resolved, -Path prints a NOTICE and judges the plan as existing.
#>
[CmdletBinding()]
param(
    [string]$Path,
    [switch]$Changed,
    [switch]$All,
    [switch]$SelfTest,
    [switch]$NoExempt,
    [switch]$Draft,
    [switch]$AsNew,
    [string]$BaseRef = 'origin/main'
)

$ErrorActionPreference = 'Stop'

# The 20 plan files added before 2026-09-22 (git log --diff-filter=A). Static on purpose: the list
# never grows, so a new plan can never become exempt by date.
$ExemptPlans = @(
    'abac-implementation-plan-401.md'
    'aiact-implementation-plan-415.md'
    'anonymization-implementation-plan-407.md'
    'audit-marten-implementation-plan-800.md'
    'breach-notification-implementation-plan-408.md'
    'cross-border-transfer-implementation-plan-412.md'
    'crypto-shredding-implementation-plan-322.md'
    'data-residency-implementation-plan-405.md'
    'dpia-implementation-plan-409.md'
    'dsr-implementation-plan-404.md'
    'message-encryption-implementation-plan-129.md'
    'nis2-implementation-plan-414.md'
    'persistent-pap-implementation-plan-691.md'
    'privacy-by-design-implementation-plan-411.md'
    'processor-agreements-implementation-plan-410.md'
    'read-auditing-implementation-plan-573.md'
    'retention-implementation-plan-406.md'
    'scheduled-message-processor-implementation-plan-765.md'
    'secrets-caching-migration-implementation-plan-694.md'
    'xacml-xml-serializer-implementation-plan-692.md'
)

$EmDash = [string][char]0x2014

# '##' sections in the order of the prompt. 'Combined AI Agent Prompt' (singular) is a variant that
# four existing plans use.
$SectionDefs = @(
    @{ Name = 'Summary';                          Pattern = '^Summary$';                          Required = $true }
    @{ Name = 'Design Choices';                   Pattern = '^Design Choices$';                   Required = $true }
    @{ Name = 'Implementation Phases';            Pattern = '^Implementation Phases$';            Required = $true }
    @{ Name = 'Research';                         Pattern = '^Research$';                         Required = $true }
    @{ Name = 'Combined AI Agent Prompts';        Pattern = '^Combined AI Agent Prompts?$';       Required = $true }
    @{ Name = 'Cross-Cutting Integration Matrix'; Pattern = '^Cross-Cutting Integration Matrix$'; Required = $true }
    @{ Name = 'Prerequisites & Dependencies';     Pattern = '^Prerequisites (&|and) Dependencies$'; Required = $false }
    @{ Name = 'Next Steps';                       Pattern = '^Next Steps$';                       Required = $true }
    # Mandatory for non-exempt, non-draft plans (checked by Test-Decisions) and only as the last '##'
    # section. 'Decisions of the maintainer' is the variant #751 uses.
    @{ Name = 'Maintainer Decisions';             Pattern = '^(Maintainer decisions|Decisions of the maintainer)(\s*\(.*\))?$'; Required = $false }
)

# AGENTS.md section 6, in order; compared after lower-casing and dropping spaces and hyphens.
$MatrixFunctions = @(
    'Caching', 'OpenTelemetry', 'Structured Logging', 'Health Checks', 'Validation', 'Resilience',
    'Distributed Locks', 'Transactions', 'Idempotency', 'Multi-Tenancy', 'Module Isolation', 'Audit Trail'
)

function Format-Key([string]$Text) {
    return ($Text -replace '[\*`_\s\-]', '').ToLowerInvariant()
}

function New-Gap([string]$Check, [int]$Line, [string]$Message) {
    return [pscustomobject]@{ Check = $Check; Line = $Line; Message = $Message }
}

# Splits the file into lines tagged text / fence (inside a code fence) / delim (the fence lines).
function ConvertTo-PlanLines([string[]]$Raw) {
    $out = [System.Collections.Generic.List[object]]::new()
    $fenceChar = ''
    $fenceLen = 0
    for ($i = 0; $i -lt $Raw.Count; $i++) {
        $t = $Raw[$i]
        $kind = 'text'
        if ($fenceLen -eq 0) {
            if ($t -match '^\s{0,12}(`{3,}|~{3,})') {
                $fenceChar = $Matches[1].Substring(0, 1)
                $fenceLen = $Matches[1].Length
                $kind = 'delim'
            }
        }
        elseif ($t -match '^\s{0,12}(`{3,}|~{3,})\s*$' -and $Matches[1].Substring(0, 1) -eq $fenceChar -and $Matches[1].Length -ge $fenceLen) {
            $fenceLen = 0
            $kind = 'delim'
        }
        else {
            $kind = 'fence'
        }
        $out.Add([pscustomobject]@{ N = $i + 1; Text = $t; Kind = $kind })
    }
    return , $out
}

function Get-BlockSummary($L, [int]$Start, [int]$End) {
    $buf = ''
    $inside = $false
    $last = [Math]::Min($End, $Start + 5)
    for ($i = $Start; $i -le $last; $i++) {
        $t = $L[$i].Text
        if (-not $inside) {
            $m = [regex]::Match($t, '<summary[^>]*>(.*)$', 'IgnoreCase')
            if (-not $m.Success) { continue }
            $t = $m.Groups[1].Value
            $inside = $true
        }
        $e = [regex]::Match($t, '^(.*?)</summary', 'IgnoreCase')
        if ($e.Success) { $buf += ' ' + $e.Groups[1].Value; break }
        $buf += ' ' + $t
    }
    $plain = [regex]::Replace($buf, '<[^>]+>', '')
    return ([regex]::Replace([System.Net.WebUtility]::HtmlDecode($plain), '\s+', ' ')).Trim()
}

# Top-level <details> blocks between two 0-based line indexes (inclusive).
function Get-DetailsBlocks($L, [int]$From, [int]$To) {
    $blocks = [System.Collections.Generic.List[object]]::new()
    $depth = 0
    $cur = $null
    for ($i = $From; $i -le $To; $i++) {
        if ($L[$i].Kind -ne 'text') { continue }
        $t = $L[$i].Text
        # Inline code spans and HTML comments may mention <details> without opening one.
        $t = [regex]::Replace([regex]::Replace($t, '`[^`]*`', ''), '<!--.*?-->', '')
        $o = [regex]::Matches($t, '<details\b', 'IgnoreCase').Count
        $c = [regex]::Matches($t, '</details\s*>', 'IgnoreCase').Count
        if ($o -gt 0 -and $depth -eq 0 -and $null -eq $cur) { $cur = @{ Start = $i } }
        $depth += $o - $c
        if ($null -ne $cur -and $depth -le 0) {
            $blocks.Add([pscustomobject]@{
                    Start = $cur.Start; End = $i; Unclosed = $false
                    Summary = (Get-BlockSummary $L $cur.Start $i)
                })
            $cur = $null
            $depth = 0
        }
    }
    if ($null -ne $cur) {
        $blocks.Add([pscustomobject]@{
                Start = $cur.Start; End = $To; Unclosed = $true
                Summary = (Get-BlockSummary $L $cur.Start $To)
            })
    }
    return , $blocks
}

function Split-TableRow([string]$Line) {
    $inner = $Line.Trim()
    if ($inner.StartsWith('|')) { $inner = $inner.Substring(1) }
    if ($inner.EndsWith('|')) { $inner = $inner.Substring(0, $inner.Length - 1) }
    return @([regex]::Split($inner, '(?<!\\)\|') | ForEach-Object { $_.Trim() })
}

# Markdown tables between two 0-based indexes: header cells, data rows (arrays of cells), line.
function Get-Tables($L, [int]$From, [int]$To) {
    $tables = [System.Collections.Generic.List[object]]::new()
    $i = $From
    while ($i -lt $To) {
        if ($L[$i].Kind -eq 'text' -and $L[$i].Text -match '^\s*\|' -and
            $L[$i + 1].Kind -eq 'text' -and $L[$i + 1].Text -match '^\s*\|[\s:|\-]+\|\s*$' -and $L[$i + 1].Text -match '---') {
            $rows = [System.Collections.Generic.List[object]]::new()
            $j = $i + 2
            while ($j -le $To -and $L[$j].Kind -eq 'text' -and $L[$j].Text -match '^\s*\|') {
                $rows.Add(@{ Cells = (Split-TableRow $L[$j].Text); Line = $L[$j].N })
                $j++
            }
            $tables.Add([pscustomobject]@{ Line = $L[$i].N; Header = (Split-TableRow $L[$i].Text); Rows = $rows })
            $i = $j
        }
        else { $i++ }
    }
    return , $tables
}

function Test-HasLine($L, [int]$From, [int]$To, [string]$Pattern, [string[]]$Kinds = @('text')) {
    for ($i = $From; $i -le $To; $i++) {
        if ($Kinds -contains $L[$i].Kind -and $L[$i].Text -match $Pattern) { return $true }
    }
    return $false
}

function Test-FeatureTitle([string]$Title) {
    return $Title -match '^\[FEATURE\]'
}

function Test-IsExempt([string]$FileName) {
    return $ExemptPlans -contains $FileName
}

# ---------------------------------------------------------------------------------------------
# One check per function; each returns gaps.
# ---------------------------------------------------------------------------------------------

function Test-FileName([string]$FileName) {
    if ($FileName -notmatch '^[a-z0-9]+(-[a-z0-9]+)*-implementation-plan-\d+\.md$') {
        return @(New-Gap 'filename' 0 "file name '$FileName' must match {feature}-implementation-plan-{issue}.md (feature in kebab-case, issue number at the end)")
    }
    return @()
}

function Get-Sections($L) {
    $sections = [System.Collections.Generic.List[object]]::new()
    for ($i = 0; $i -lt $L.Count; $i++) {
        if ($L[$i].Kind -eq 'text' -and $L[$i].Text -match '^##(?!#)\s*(.+?)\s*$') {
            $name = ($Matches[1] -replace '[\*`]', '').Trim().TrimEnd(':')
            $sections.Add([pscustomobject]@{ Name = $name; Index = $i; Line = $L[$i].N; End = $L.Count - 1 })
        }
    }
    for ($k = 0; $k -lt $sections.Count - 1; $k++) { $sections[$k].End = $sections[$k + 1].Index - 1 }
    return , $sections
}

function Test-Sections($Sections) {
    $gaps = [System.Collections.Generic.List[object]]::new()
    $seen = @{}
    $maxPos = -1
    $maxName = ''
    foreach ($s in $Sections) {
        $pos = -1
        for ($d = 0; $d -lt $SectionDefs.Count; $d++) {
            if ($s.Name -match $SectionDefs[$d].Pattern) { $pos = $d; break }
        }
        if ($pos -lt 0) {
            $gaps.Add((New-Gap 'sections' $s.Line "unexpected '##' section '$($s.Name)' (not in the prompt; review logs go to PR or issue comments; the only allowed extra is a last 'Maintainer Decisions' section)"))
            continue
        }
        if ($seen.ContainsKey($pos)) {
            $gaps.Add((New-Gap 'sections' $s.Line "duplicate '##' section '$($s.Name)' (first at line $($seen[$pos]))"))
            continue
        }
        $seen[$pos] = $s.Line
        if ($pos -lt $maxPos) {
            $gaps.Add((New-Gap 'sections' $s.Line "section '$($s.Name)' comes after '$maxName'; the prompt's order is $(($SectionDefs | ForEach-Object { $_.Name }) -join ' > ')"))
        }
        else { $maxPos = $pos; $maxName = $s.Name }
    }
    for ($d = 0; $d -lt $SectionDefs.Count; $d++) {
        if ($SectionDefs[$d].Required -and -not $seen.ContainsKey($d)) {
            $gaps.Add((New-Gap 'sections' 0 "missing '##' section '$($SectionDefs[$d].Name)' (order: $(($SectionDefs | ForEach-Object { $_.Name }) -join ' > '))"))
        }
    }
    return $gaps
}

function Find-Section($Sections, [string]$Name) {
    $def = $SectionDefs | Where-Object { $_.Name -eq $Name }
    return $Sections | Where-Object { $_.Name -match $def.Pattern } | Select-Object -First 1
}

function Test-DesignChoices($L, $Section) {
    $gaps = [System.Collections.Generic.List[object]]::new()
    $blocks = Get-DetailsBlocks $L ($Section.Index + 1) $Section.End
    # #2470: "No open design choices" with a register table (Id, Choice, Class, Settled by, Verified) replaces the
    # minimum of 4 <details> decisions: zero open choices is valid, every settled one is still listed in the table.
    # A <details> block or a Dilemma row is not a substitute for the table.
    $sectionText = (($L | Where-Object { $_.Kind -eq 'text' -and $_.N -gt $Section.Line -and $_.N -le ($Section.End + 1) } | ForEach-Object { $_.Text }) -join "`n")
    $noOpen = $sectionText -match '(?i)no open design choices'
    if ($noOpen) {
        $rows = @(Get-ChoiceRegister $L $Section | Where-Object { $_.Source -eq 'table' })
        if ($rows.Count -eq 0) {
            $gaps.Add((New-Gap 'design-choices' $Section.Line "'Design Choices' says 'No open design choices' but has no register table with the columns Id | Choice | Class | Settled by | Verified (a <details> block is not a substitute)"))
        }
        foreach ($r in $rows) {
            $rc = if ([string]::IsNullOrWhiteSpace($r.Class)) { '' } else { ($r.Class -split '[\s:(\-]')[0].ToLowerInvariant() }
            if ($rc -in '', 'dilemma') {
                $gaps.Add((New-Gap 'design-choices' $r.Line "$($r.Where) is a Dilemma or unclassified, which contradicts 'No open design choices'; present it as a <details> decision and drop the statement"))
            }
        }
    }
    elseif ($blocks.Count -lt 4) {
        $gaps.Add((New-Gap 'design-choices' $Section.Line "'Design Choices' has $($blocks.Count) decision(s) inside <details>; the prompt requires at least 4, or the statement 'No open design choices' with the register table of settled choices"))
    }
    $k = 0
    foreach ($b in $blocks) {
        $k++
        $where = "decision $k '$($b.Summary)'"
        $line = $L[$b.Start].N
        if ($b.Unclosed) { $gaps.Add((New-Gap 'design-choices' $line "$where has a <details> that is never closed")) }
        $s = $b.Start + 1
        $e = $b.End
        if (-not (Test-HasLine $L $s $e '^\s*(#{2,6}\s*|\*\*)?Options Considered')) {
            $gaps.Add((New-Gap 'design-choices' $line "$where has no 'Options Considered' heading"))
        }
        $tables = Get-Tables $L $s $e
        $proscons = $tables | Where-Object {
            $h = $_.Header | ForEach-Object { Format-Key $_ }
            ($h -contains 'pros') -and ($h -contains 'cons')
        } | Select-Object -First 1
        if ($null -eq $proscons) {
            $gaps.Add((New-Gap 'design-choices' $line "$where has no options table with Pros and Cons columns"))
        }
        elseif ($proscons.Rows.Count -lt 2) {
            $gaps.Add((New-Gap 'design-choices' $proscons.Line "$where lists $($proscons.Rows.Count) option(s) in its Pros/Cons table; compare at least 2"))
        }
        if (-not (Test-HasLine $L $s $e '^\s*(#{2,6}\s*|\*\*)?Chosen Option\*{0,2}\s*:\s*\*{0,2}\s*\S')) {
            $gaps.Add((New-Gap 'design-choices' $line "$where has no 'Chosen Option: <name>' line"))
        }
        $rat = $null
        for ($i = $s; $i -le $e; $i++) {
            if ($L[$i].Kind -eq 'text' -and $L[$i].Text -match '^\s*(#{2,6}\s*|\*\*)Rationale') { $rat = $i; break }
        }
        if ($null -eq $rat) {
            $gaps.Add((New-Gap 'design-choices' $line "$where has no 'Rationale' heading"))
        }
        else {
            $hasText = $false
            for ($i = $rat + 1; $i -lt $e; $i++) {
                if ($L[$i].Kind -eq 'text' -and $L[$i].Text -match '^\s*#{1,6}\s') { break }
                if ($L[$i].Text.Trim() -ne '' -and $L[$i].Text -notmatch '^\s*</?details') { $hasText = $true; break }
            }
            if (-not $hasText) { $gaps.Add((New-Gap 'design-choices' $L[$rat].N "$where has an empty 'Rationale'")) }
        }
    }
    return $gaps
}

function Test-Phases($L, $Section) {
    $gaps = [System.Collections.Generic.List[object]]::new()
    $phases = [System.Collections.Generic.List[object]]::new()
    $headings = [System.Collections.Generic.List[object]]::new()
    for ($i = $Section.Index + 1; $i -le $Section.End; $i++) {
        if ($L[$i].Kind -eq 'text' -and $L[$i].Text -match '^###(?!#)\s') {
            $id = $null
            if ($L[$i].Text -match '^###(?!#)\s+Phase\s+(\d+[a-z]?)\b') { $id = $Matches[1] }
            $headings.Add([pscustomobject]@{ Id = $id; Index = $i; End = $Section.End })
        }
    }
    for ($k = 0; $k -lt $headings.Count; $k++) {
        if ($k -lt $headings.Count - 1) { $headings[$k].End = $headings[$k + 1].Index - 1 }
        if ($null -ne $headings[$k].Id) { $phases.Add($headings[$k]) }
    }
    if ($phases.Count -eq 0) {
        $gaps.Add((New-Gap 'phases' $Section.Line "'Implementation Phases' has no '### Phase N: <title>' headings"))
        return $gaps
    }
    $keywords = 'CONTEXT', 'TASK', 'KEY RULES', 'REFERENCE FILES'
    foreach ($p in $phases) {
        $line = $L[$p.Index].N
        $where = "Phase $($p.Id)"
        $blocks = Get-DetailsBlocks $L ($p.Index + 1) $p.End
        foreach ($b in $blocks | Where-Object { $_.Unclosed }) {
            $gaps.Add((New-Gap 'phases' $L[$b.Start].N "$where has a <details> ('$($b.Summary)') that is never closed"))
        }
        $tasks = @($blocks | Where-Object { $_.Summary -match '^Tasks$' })
        $prompts = @($blocks | Where-Object { $_.Summary -match '^Prompt for AI Agents' })
        if ($tasks.Count -eq 0) {
            $gaps.Add((New-Gap 'phases' $line "$where has no <details><summary>Tasks</summary> block"))
        }
        if ($prompts.Count -eq 0) {
            $gaps.Add((New-Gap 'phases' $line "$where has no <details><summary>Prompt for AI Agents $EmDash Phase $($p.Id)</summary> block"))
            continue
        }
        $pb = $prompts[0]
        if ($pb.Summary -notmatch "^Prompt for AI Agents $EmDash Phase $([regex]::Escape($p.Id))$") {
            $gaps.Add((New-Gap 'phases' $L[$pb.Start].N "$where prompt summary is '$($pb.Summary)'; it must be 'Prompt for AI Agents $EmDash Phase $($p.Id)'"))
        }
        $hasFence = Test-HasLine $L $pb.Start $pb.End '.' @('fence')
        if (-not $hasFence) {
            $gaps.Add((New-Gap 'phases' $L[$pb.Start].N "$where prompt block has no fenced code block"))
            continue
        }
        foreach ($kw in $keywords) {
            if (-not (Test-HasLine $L $pb.Start $pb.End ("^\s*(\*\*)?$kw\b") @('fence'))) {
                $gaps.Add((New-Gap 'phases' $L[$pb.Start].N "$where prompt code block has no '$kw' line"))
            }
        }
    }
    return $gaps
}

# The decision register (#2470). Every Design Choice carries a class: Trivial (follows a cited convention),
# Settled (the only option that complies, with a verifiable citation) or Dilemma (two or more valid options,
# each better in a named scenario). Only a Dilemma goes to the maintainer. A choice is either a <details>
# block with 'Class:', 'Settled by:' and 'Verified:' lines, or a row of a register table (columns Id, Class,
# Settled by, Verified) when the section says 'No open design choices'. A choice with no class counts as a
# Dilemma, so plans written before the register keep their rule.
$PlaceholderCitation = '^(-+|none|n/?a|tbd|pending|todo|obvious|\?+)\.?$'
# A citation must name a recognisable source: an AGENTS.md section, a SPEC, ADR, DEC or REQ id, an issue
# (#n), a law article or regulation, a link, or named comparable products. "obvious" or "see above" fails.
$CitationAnchor = '(?i)AGENTS\.md|CLAUDE\.md|\bSPEC-\d+|\bADR-?\d+|\bDEC-\d+|\bREQ-\d+|#\d+|\bArt(?:icle|iculo|\.)?\s*\d+|\b(?:GDPR|RGPD|LOPDGDD|HIPAA|NIS2|DORA)\b|https?://|\bcompar\w+\s+products?\b|\bproducts?:'

function Test-VerifiedMark([string]$Value) {
    $m = [regex]::Match([string]$Value, '^(?i)adversarial-reviewer\s+(\d{4}-\d{2}-\d{2})\s*$')
    if (-not $m.Success) { return $false }
    $d = [datetime]::MinValue
    if (-not [datetime]::TryParseExact($m.Groups[1].Value, 'yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture, [Globalization.DateTimeStyles]::None, [ref]$d)) { return $false }
    return ($d.Date -le [datetime]::UtcNow.Date)
}

function Get-LabelValue([string]$Text, [string]$Label) {
    $m = [regex]::Match($Text, "^\s*(?:[-*+]\s+)?\**\s*$Label\s*\**\s*:\s*\**\s*(.*?)\s*\**\s*$", 'IgnoreCase')
    if ($m.Success) { return $m.Groups[1].Value.Trim() }
    return $null
}

function Get-ChoiceRegister($L, $Section) {
    $choices = [System.Collections.Generic.List[object]]::new()
    if ($null -eq $Section) { return , $choices }
    $k = 0
    foreach ($b in (Get-DetailsBlocks $L ($Section.Index + 1) $Section.End)) {
        $k++
        $c = @{ Number = $k; Line = $L[$b.Start].N; Where = "decision $k '$($b.Summary)'"; Class = $null; SettledBy = $null; Verified = $null; Source = 'details' }
        for ($i = $b.Start; $i -le $b.End; $i++) {
            if ($L[$i].Kind -ne 'text') { continue }
            $t = $L[$i].Text
            if ($null -eq $c.Class) { $c.Class = Get-LabelValue $t 'Class' }
            if ($null -eq $c.SettledBy) { $c.SettledBy = Get-LabelValue $t 'Settled by' }
            if ($null -eq $c.Verified) { $c.Verified = Get-LabelValue $t 'Verified' }
        }
        $choices.Add([pscustomobject]$c)
    }
    $text = (($L | Where-Object { $_.Kind -eq 'text' -and $_.N -gt $Section.Line -and $_.N -le ($Section.End + 1) } | ForEach-Object { $_.Text }) -join "`n")
    if ($text -match '(?i)no open design choices') {
        foreach ($t in (Get-Tables $L ($Section.Index + 1) $Section.End)) {
            $h = @($t.Header | ForEach-Object { Format-Key $_ })
            if (-not (($h -contains 'id') -and ($h -contains 'choice') -and ($h -contains 'class') -and ($h -contains 'settledby') -and ($h -contains 'verified'))) { continue }
            $ic = [Math]::Max(0, $h.IndexOf('id'))
            foreach ($r in $t.Rows) {
                # A row shorter than the header is judged with empty cells, so a missing citation or mark fails.
                $cells = @($r.Cells) + @(1..([Math]::Max(0, $h.Count - @($r.Cells).Count)) | ForEach-Object { '' })
                $n = if ($cells[$ic] -match '(\d{1,3})') { [int]$Matches[1] } else { $choices.Count + 1 }
                $clean = { param($s) ([regex]::Replace($s, '[\*`]', '')).Trim() }
                $choices.Add([pscustomobject]@{
                        Number = $n; Source = 'table'; Line = $r.Line; Where = "register row '$($cells[$ic])'"
                        Class = (& $clean $cells[$h.IndexOf('class')]); SettledBy = (& $clean $cells[$h.IndexOf('settledby')]); Verified = (& $clean $cells[$h.IndexOf('verified')])
                    })
            }
        }
    }
    return , $choices
}

# Entries of ## Maintainer Decisions by choice number: a line starting with a number (1., D1, **D1**,
# Design Choice 1, | 1 |) plus its continuation lines. A null section has no entries.
function Get-DecisionEntries($L, $Section) {
    $entries = @{}
    if ($null -eq $Section) { return $entries }
    $current = $null
    for ($i = $Section.Index + 1; $i -le $Section.End; $i++) {
        if ($L[$i].Kind -ne 'text') { continue }
        $t = $L[$i].Text
        # The number has 1-3 digits, so a wrapped line that starts with a date (2026-...) is not an entry.
        if ($t -match '^\s*(?:#{1,6}\s+|[-*+]\s+|\|\s*)?(?:\*\*)?(?:D|Design Choice\s+|Decision\s+)?(\d{1,3})\b') {
            $current = [int]$Matches[1]
            if (-not $entries.ContainsKey($current)) { $entries[$current] = '' }
        }
        if ($null -ne $current) { $entries[$current] += ' ' + $t }
    }
    return $entries
}

# A Settled or Trivial choice whose 'Settled by' names a Dilemma ('D2', 'Dilemma 2') that is still a Dilemma
# with no dated maintainer entry contradicts the register (#5160). Runs under -Draft too: CI always uses it.
function Test-SettledVsDilemma($L, $Section, $DesignSection) {
    $gaps = [System.Collections.Generic.List[object]]::new()
    $choices = @(foreach ($x in (Get-ChoiceRegister $L $DesignSection)) { $x })
    $entries = Get-DecisionEntries $L $Section
    foreach ($c in $choices) {
        $cls = if ([string]::IsNullOrWhiteSpace($c.Class)) { '' } else { ($c.Class -split '[\s:(\-]')[0].ToLowerInvariant() }
        if ($cls -notin 'settled', 'trivial' -or [string]::IsNullOrWhiteSpace($c.SettledBy)) { continue }
        # 'Dilemma 2' always; a bare 'D2' only when the citation names no ADR, SPEC, DEC or issue (there 'D4'
        # is that source's own decision id, as in 'ADR-054 D4').
        $idPattern = if ($c.SettledBy -match '(?i)\bADR-?\d+|\bSPEC-\d+|\bDEC-\d+|#\d+') { '\bDilemma\s+#?(\d{1,3})\b' } else { '\b(?:Dilemma\s+|Decision\s+|D)#?(\d{1,3})\b' }
        foreach ($m in [regex]::Matches($c.SettledBy, $idPattern, 'IgnoreCase')) {
            $n = [int]$m.Groups[1].Value
            $target = $choices | Where-Object { $_.Number -eq $n } | Select-Object -First 1
            if ($null -eq $target) { continue }
            $tc = if ([string]::IsNullOrWhiteSpace($target.Class)) { '' } else { ($target.Class -split '[\s:(\-]')[0].ToLowerInvariant() }
            if ($tc -notin '', 'dilemma') { continue }
            if (-not ($entries.ContainsKey($n) -and $entries[$n] -match '\b\d{4}-\d{2}-\d{2}\b')) {
                $gaps.Add((New-Gap 'settled-pending' $c.Line "$($c.Where) is $($c.Class) but 'Settled by' cites Dilemma $n, which has no dated entry in ## Maintainer Decisions; the register contradicts itself (answer the Dilemma, or cite a source that does not wait for the maintainer)"))
            }
        }
    }
    return $gaps
}

# The pull request split (#5160): a table with the columns PR | Files | Lines lists every file of each pull
# request as backticked paths (csproj, DI registration, PublicAPI, coverage manifest, tests, docs, changelog
# fragment, the plan, the knowledge record: the pr-size gate excludes nothing). A row over 15 distinct files
# or 1500 lines is a gap unless the plan names size-exception-approved. A new plan must carry the table; an
# existing plan without it only counts for a notice.
$MaxPrFiles = 15
$MaxPrLines = 1500
function Test-PrFiles($L, [bool]$IsNew) {
    $gaps = [System.Collections.Generic.List[object]]::new()
    $tables = @(foreach ($t in (Get-Tables $L 0 ($L.Count - 1))) {
            $h = @($t.Header | ForEach-Object { Format-Key $_ })
            if (($h -contains 'pr') -and ($h -contains 'files') -and (@($h | Where-Object { $_ -like 'lines*' }).Count -gt 0)) { $t }
        })
    if ($tables.Count -eq 0) {
        if ($IsNew) {
            $gaps.Add((New-Gap 'pr-files' 0 "a new plan must declare its pull request split in a table with the columns PR | Files | Lines (every file of each PR as backticked paths, at most $MaxPrFiles files and $MaxPrLines lines per PR)"))
        }
        else { $script:PrTableMissing = $true }
        return $gaps
    }
    # size-exception-approved lifts the limits of ONE planned PR: write the label in the row's own cells, or in a
    # dedicated line 'size-exception-approved: PR-1, PR-2' that names the planned PR. Prose elsewhere lifts nothing.
    $excepted = [System.Collections.Generic.List[string]]::new()
    foreach ($x in $L) {
        if ($x.Kind -eq 'text' -and $x.Text -match '^\s*(?:[-*+]\s+)?\**size-exception-approved\**\s*:\s*(.+?)\s*$') {
            foreach ($name in ($Matches[1] -split '[,;]')) { $excepted.Add((Format-Key $name)) }
        }
    }
    foreach ($table in $tables) {
        $h = @($table.Header | ForEach-Object { Format-Key $_ })
        $ip = $h.IndexOf('pr'); $if = $h.IndexOf('files'); $il = 0
        for ($k = 0; $k -lt $h.Count; $k++) { if ($h[$k] -like 'lines*') { $il = $k; break } }
        foreach ($r in $table.Rows) {
            $cells = @($r.Cells) + @(1..([Math]::Max(0, $h.Count - @($r.Cells).Count)) | ForEach-Object { '' })
            $pr = $cells[$ip]
            # A total or summary row is not a pull request.
            if ((Format-Key $pr) -match '^(total|sum|grand)') { continue }
            $exception = (($cells -join ' ') -match 'size-exception-approved') -or ($excepted -contains (Format-Key $pr))
            if ($exception) { Write-Host "NOTICE PR table row '$pr' (line $($r.Line)) relies on size-exception-approved: the label must exist on the issue and on the pull request, or the pr-size gate fails it" }
            $paths = @([regex]::Matches($cells[$if], '`([^`]+)`') | ForEach-Object { $_.Groups[1].Value.Trim() } | Sort-Object -Unique)
            if ($paths.Count -eq 0) {
                # Existing plans laid the table out as counts or prose; only a new plan is held to the path list.
                if ($IsNew) { $gaps.Add((New-Gap 'pr-files' $r.Line "PR table row '$pr' lists no backticked file paths in the Files column")) }
            }
            else {
                if ($IsNew) {
                    # A glob, a directory or a bare name hides the real file count.
                    foreach ($p in ($paths | Where-Object { $_ -match '[*?]' -or $_.EndsWith('/') -or $_ -notmatch '[^/]\.[A-Za-z0-9]+$' })) {
                        $gaps.Add((New-Gap 'pr-files' $r.Line "PR table row '$pr' lists '$p', which is a glob, a directory or not a file path; list every file separately (with its extension)"))
                    }
                }
                if ($paths.Count -gt $MaxPrFiles -and -not $exception) {
                    $gaps.Add((New-Gap 'pr-files' $r.Line "PR table row '$pr' lists $($paths.Count) distinct files; the limit is $MaxPrFiles (AGENTS.md section 11; the csproj, DI registration, PublicAPI, coverage manifest, tests, docs and plan count too). Split the PR or name size-exception-approved"))
                }
            }
            $lines = Get-DeclaredLines $cells[$il]
            if ($null -ne $lines) {
                if ($lines -gt $MaxPrLines -and -not $exception) {
                    $gaps.Add((New-Gap 'pr-files' $r.Line "PR table row '$pr' declares $lines lines; the limit is $MaxPrLines (AGENTS.md section 11). Split the PR or name size-exception-approved"))
                }
            }
            elseif ($IsNew) {
                $gaps.Add((New-Gap 'pr-files' $r.Line "PR table row '$pr' declares no readable line count in the Lines column ('$($cells[$il])'; write a number, for example 450, 1.2k, 400-600 or 300 + 150)"))
            }
        }
    }
    return $gaps
}

# File names of the plans a pull request adds, from 'git diff --name-status -M' lines: A, or R below 100 (a
# rename with changes); a pure rename (R100) is an existing plan.
function Get-AddedPlanNames([string[]]$StatusLines) {
    foreach ($s in $StatusLines) {
        $f = $s -split "`t"
        if ($f[0] -eq 'A') { Split-Path -Leaf $f[1] }
        elseif ($f[0] -match '^R(\d+)$' -and [int]$Matches[1] -lt 100) { Split-Path -Leaf $f[2] }
    }
}

# The line count of a Lines cell: numbers with an optional k suffix ('1.8k'), a range reads as its upper bound
# ('1500-1800' is 1800), several numbers add up ('+1200/-300' is 1500). $null when the cell holds no number.
function Get-DeclaredLines([string]$Cell) {
    $t = ($Cell -replace '[\*`~]', '').ToLowerInvariant()
    $t = [regex]::Replace($t, '\b(\d{1,3}(?:,\d{3})+)\b', { param($m) $m.Value -replace ',', '' })
    $nums = @([regex]::Matches($t, '(\d+(?:\.\d+)?)\s*(k)?\b') | ForEach-Object {
            $v = [double]::Parse($_.Groups[1].Value, [Globalization.CultureInfo]::InvariantCulture)
            if ($_.Groups[2].Success) { $v *= 1000 }
            $v
        })
    if ($nums.Count -eq 0) { return $null }
    if ($t -match '\d\s*k?\s*(-|–|—|\bto\b)\s*\d') { return [int](($nums | Measure-Object -Maximum).Maximum) }
    return [int](($nums | Measure-Object -Sum).Sum)
}

# Cited types and paths (#5161). A backticked token that is a whole type name with one of the type suffixes
# (optionally prefixed I) must be declared in src/ or tests/, listed in known-external-types.txt (framework and
# third-party types, kept as data next to this script) or declared new by the plan ('New types: `A`, `B`' line or a
# 'New type' table column). A backticked src/...cs path must exist or be listed as new ('New files:' line or a
# 'New file' column). Members, namespaces, generic parameters and verb-prefixed method names are out of scope.
$TypeSuffixes = 'Store|Options|Handler|Behavior|Provider|Service|Factory|Validator|Attribute|Exception|Orchestrator|Monitor|Resolver|Registry|Repository'
$TypeTokenPattern = "^(?:I(?=[A-Z]))?[A-Z][A-Za-z0-9]*(?:$TypeSuffixes)$"
$MemberPrefixPattern = '^(?:Add|Use|Decorate|Register|With|PublishAs|Get|From|Handle|Throw|Resolve|On|Enable|For|Switch|Start|Is|Has|Ensure|Map|Try)[A-Z]'
$GenericParamPattern = '^T[A-Z][a-z]'
$ExternalTypesFile = Join-Path $PSScriptRoot 'known-external-types.txt'

$script:SourceTypes = $null
$script:SourceTypesLower = $null
$script:ExternalTypes = $null

# One pass over src/ and tests/ (git grep, untracked files included), built once per run.
function Get-SourceTypeIndex {
    # The unary comma keeps the HashSet whole: PowerShell would unroll it into object[] (an empty one into $null).
    if ($null -ne $script:SourceTypes) { return , $script:SourceTypes }
    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    $found = @(git -C $repoRoot grep --untracked -h -o -E '\b(class|record|struct|interface|enum)\s+[A-Z][A-Za-z0-9_]*' -- 'src/*.cs' 'tests/*.cs')
    if ($LASTEXITCODE -ne 0) { throw "check-plan: git grep over src/ and tests/ failed (exit $LASTEXITCODE); the type check needs a git checkout" }
    $set = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
    $lower = @{}
    foreach ($f in $found) {
        $name = ($f -split '\s+')[-1]
        if ($set.Add($name)) { $lower[$name.ToLowerInvariant()] = $name }
    }
    $script:SourceTypes = $set
    $script:SourceTypesLower = $lower
    Write-Host "NOTICE type index: $($set.Count) types declared in src/ and tests/, built in $([Math]::Round($sw.Elapsed.TotalSeconds, 2)) s"
    return , $set
}

# Every .cs path under src/ (tracked or untracked), compared case-sensitively so Windows and the Linux CI runner
# agree (Test-Path ignores case on Windows).
$script:SourcePaths = $null
function Get-SourcePaths {
    if ($null -ne $script:SourcePaths) { return , $script:SourcePaths }
    $found = @(git -C $repoRoot ls-files --cached --others --exclude-standard -- 'src/*.cs')
    if ($LASTEXITCODE -ne 0) { throw "check-plan: git ls-files over src/ failed (exit $LASTEXITCODE); the path check needs a git checkout" }
    $script:SourcePaths = [System.Collections.Generic.HashSet[string]]::new([string[]]$found, [System.StringComparer]::Ordinal)
    return , $script:SourcePaths
}

function Get-ExternalTypes {
    if ($null -ne $script:ExternalTypes) { return , $script:ExternalTypes }
    $set = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
    if (Test-Path -LiteralPath $ExternalTypesFile) {
        foreach ($line in (Get-Content -LiteralPath $ExternalTypesFile -Encoding utf8)) {
            $t = $line.Trim()
            if ($t -ne '' -and -not $t.StartsWith('#')) { [void]$set.Add($t) }
        }
    }
    $script:ExternalTypes = $set
    return , $set
}

function ConvertTo-TypeToken([string]$Span) {
    return ([regex]::Replace($Span.Trim(), '<.*$', '')).TrimEnd('?')
}

# The types and files the plan declares as new.
function Get-PlanDeclarations($L) {
    $types = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
    $files = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
    $add = {
        param($set, [string]$Text, [bool]$AsType)
        foreach ($m in [regex]::Matches($Text, '`([^`\r\n]+)`')) {
            $v = $m.Groups[1].Value.Trim()
            [void]$set.Add($(if ($AsType) { ConvertTo-TypeToken $v } else { $v }))
        }
    }
    for ($i = 0; $i -lt $L.Count; $i++) {
        if ($L[$i].Kind -ne 'text') { continue }
        $isTypes = $L[$i].Text -match '^\s*(?:[-*+]\s+)?\**\s*New types?\s*\**\s*:'
        $isFiles = $L[$i].Text -match '^\s*(?:[-*+]\s+)?\**\s*New files?\s*\**\s*:'
        if (-not ($isTypes -or $isFiles)) { continue }
        # The label line and its indented continuation lines (a wrapped list); an unindented line ends it.
        for ($j = $i; $j -lt $L.Count -and $L[$j].Kind -eq 'text' -and $L[$j].Text.Trim() -ne '' -and ($j -eq $i -or $L[$j].Text -match '^\s+\S'); $j++) {
            if ($isTypes) { & $add $types $L[$j].Text $true } else { & $add $files $L[$j].Text $false }
        }
    }
    foreach ($t in (Get-Tables $L 0 ($L.Count - 1))) {
        $h = @($t.Header | ForEach-Object { Format-Key $_ })
        $ti = if ($h -contains 'newtype') { $h.IndexOf('newtype') } elseif ($h -contains 'newtypes') { $h.IndexOf('newtypes') } else { -1 }
        $fi = if ($h -contains 'newfile') { $h.IndexOf('newfile') } elseif ($h -contains 'newfiles') { $h.IndexOf('newfiles') } else { -1 }
        foreach ($r in $t.Rows) {
            if ($ti -ge 0 -and $ti -lt @($r.Cells).Count) { & $add $types $r.Cells[$ti] $true }
            if ($fi -ge 0 -and $fi -lt @($r.Cells).Count) { & $add $files $r.Cells[$fi] $false }
        }
    }
    return [pscustomobject]@{ Types = $types; Files = $files }
}

function Test-PlanTypes($L) {
    $gaps = [System.Collections.Generic.List[object]]::new()
    $index = Get-SourceTypeIndex
    $external = Get-ExternalTypes
    $decl = Get-PlanDeclarations $L
    $seen = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
    foreach ($ln in $L) {
        if ($ln.Kind -ne 'text') { continue }
        foreach ($m in [regex]::Matches($ln.Text, '`([^`\r\n]+)`')) {
            $span = $m.Groups[1].Value.Trim()
            if ($span -cmatch '^src/[A-Za-z0-9_./\-]+\.cs$') {
                if (-not $seen.Add($span) -or $decl.Files.Contains($span)) { continue }
                if ((Get-SourcePaths).Contains($span)) { continue }
                $gaps.Add((New-Gap 'missing-path' $ln.N "'$span' does not exist in the repository and is not declared new; fix the path, or list it in a 'New files: ``path``, ``path``' line (or a 'New file' table column) when the plan creates it"))
                continue
            }
            $tok = ConvertTo-TypeToken $span
            if ($tok -cnotmatch $TypeTokenPattern -or $tok -cmatch $MemberPrefixPattern -or $tok -cmatch $GenericParamPattern) { continue }
            if (-not $seen.Add($tok)) { continue }
            if ($index.Contains($tok) -or $external.Contains($tok) -or $decl.Types.Contains($tok)) { continue }
            $hint = if ($script:SourceTypesLower.ContainsKey($tok.ToLowerInvariant())) { " (src/ has '$($script:SourceTypesLower[$tok.ToLowerInvariant()])', which differs only in case)" } else { '' }
            $gaps.Add((New-Gap 'unknown-type' $ln.N "type '$tok' is not declared in src/ or tests/, is not a known external type and is not declared new$hint; fix the spelling, or declare it in a 'New types: ``A``, ``B``' line (or a 'New type' table column) when the plan creates it, or, when it lives outside this repository (framework or NuGet package), add the exact name to tools/ai/plans/known-external-types.txt"))
        }
    }
    return $gaps
}

# EventId claims and quoted coverage targets (#5162). Only a DECLARED claim is checked, never a mention in prose:
#   EventId claim  a range NNNNN-MMMMM (10000 and above) in the Range column of the '### Event ID Allocation' table,
#                  or on a line 'EventId range: NNNNN-MMMMM'. A row or line that says existing / already registered /
#                  unchanged is accepted when its range equals a registered range exactly (the marker counts in the range cell
#                  or as the whole text of another cell, not in a note).
#   Current target a line 'Current targets `Package`: unit 70, guard 20' (or `cov:Package/path.cs` for one file);
#                  the values are compared with the manifest. A proposed future value is written without that label.
# A range is taken when it overlaps a 'reserved' or 'registered' row of docs/engineering/eventid-block-registry.md
# whose owner is neither this plan (owner: the issue number '#N' or the plan file name) nor a parent issue the plan
# declares ('Parent: #N' / 'Part of #N' on its own line) when the claim lies inside that row, a range in EventIdRanges.cs, or
# a claim of another plan under docs/plans. No network calls.
$IdRangePattern = '\b([1-9]\d{4})\s*[-–]\s*([1-9]\d{4})\b'
$ExistingRangeMarker = '(?i)\b(existing|already registered|registered range|unchanged)\b'
# A slot is 50 or 100 ids; a range of 250 ids or more names a whole block, not a claim.
$MaxClaimWidth = 250
$script:RegistryRanges = $null
$script:OtherPlanClaims = $null
$script:Manifests = [System.Collections.Generic.Dictionary[string, object]]::new([System.StringComparer]::Ordinal)

function Get-IdRanges([string]$Text) {
    $out = [System.Collections.Generic.List[object]]::new()
    foreach ($m in [regex]::Matches($Text, $IdRangePattern)) {
        $a = [int]$m.Groups[1].Value; $b = [int]$m.Groups[2].Value
        if ($a -le $b -and ($b - $a + 1) -lt $MaxClaimWidth) { $out.Add([pscustomobject]@{ Min = $a; Max = $b; End = $m.Index + $m.Length }) }
    }
    return $out
}

# Declared claims of one plan, from its lines (fenced lines already blanked).
function Get-EventIdClaims([string[]]$Lines) {
    $claims = [System.Collections.Generic.List[object]]::new()
    $inSection = $false
    $col = -1
    for ($i = 0; $i -lt $Lines.Count; $i++) {
        $t = $Lines[$i]
        if ($t -match '^#{1,3}\s') { $inSection = ($t -match '^###\s*Event\s*ID\s*Allocation'); $col = -1; continue }
        if ($t -notmatch '^\s*\|') { $col = -1 }
        if ($t -match '^\s*(?:[-*+]\s+)?\**\s*Event ?ID ranges?\s*\**\s*:') {
            # The marker counts only right after the range ('EventId range: 10900-10949 (existing)'), not anywhere
            # on the line.
            foreach ($r in (Get-IdRanges $t)) {
                $claims.Add([pscustomobject]@{ Min = $r.Min; Max = $r.Max; Line = $i + 1; Existing = ($t.Substring($r.End) -match "^\s*[\(\[,;:–—-]*\s*\**\s*$ExistingRangeMarker") })
            }
            continue
        }
        if (-not $inSection -or $t -notmatch '^\s*\|') { continue }
        $cells = @(Split-TableRow $t)
        if ($col -lt 0) {
            for ($c = 0; $c -lt $cells.Count; $c++) { if ((Format-Key $cells[$c]) -like '*range*') { $col = $c; break } }
            continue
        }
        if ($col -ge $cells.Count) { continue }
        # The marker counts in the range cell, or as the whole text of another cell (a Status column); a note that
        # merely mentions 'existing' ('replaces the existing logger') does not accept the claim.
        $isExisting = ($cells[$col] -match $ExistingRangeMarker)
        for ($c = 0; $c -lt $cells.Count -and -not $isExisting; $c++) {
            if ($c -ne $col -and (($cells[$c] -replace '[\*`_~]', '').Trim() -match "^(?:$ExistingRangeMarker)\.?$")) { $isExisting = $true }
        }
        foreach ($r in (Get-IdRanges $cells[$col])) { $claims.Add([pscustomobject]@{ Min = $r.Min; Max = $r.Max; Line = $i + 1; Existing = $isExisting }) }
    }
    return $claims
}

# Reserved and registered rows of the registry page, plus every range of EventIdRanges.cs (10000 and above).
function Get-RegistryRanges {
    if ($null -ne $script:RegistryRanges) { return $script:RegistryRanges }
    $list = [System.Collections.Generic.List[object]]::new()
    $page = Join-Path $repoRoot 'docs/engineering/eventid-block-registry.md'
    if (Test-Path -LiteralPath $page) {
        foreach ($line in (Get-Content -LiteralPath $page -Encoding utf8)) {
            $m = [regex]::Match($line, '^\|\s*(\d{5,6})\s*[-–]\s*(\d{5,6})\s*\|\s*([^|]*?)\s*\|\s*([^|]*?)\s*\|\s*(reserved|registered)\s*\|\s*$')
            if ($m.Success) {
                # The package names of the Owner cell ('#4007 DomainModelingRepository (CM-2)'): the words that are not
                # an issue number, a parenthesised tag or a filler word.
                $names = @(([regex]::Replace($m.Groups[4].Value, '#\d+|\([^)]*\)', ' ') -split '[^A-Za-z0-9.]+') | Where-Object { $_.Length -ge 3 -and $_ -notmatch '^(?i:reserved|registered|plan|the|and|for)$' })
                $list.Add([pscustomobject]@{ Min = [int]$m.Groups[1].Value; Max = [int]$m.Groups[2].Value; Owner = $m.Groups[4].Value; Status = $m.Groups[5].Value; Source = 'registry page'; Names = $names })
            }
        }
    }
    $cs = Join-Path $repoRoot 'src/Encina/Diagnostics/EventIdRanges.cs'
    if (Test-Path -LiteralPath $cs) {
        foreach ($line in (Get-Content -LiteralPath $cs -Encoding utf8)) {
            $m = [regex]::Match($line, '\bMax\)\s+(\w+)\s*=\s*\((\d{5,6}),\s*(\d{5,6})\)')
            if ($m.Success) { $list.Add([pscustomobject]@{ Min = [int]$m.Groups[2].Value; Max = [int]$m.Groups[3].Value; Owner = 'EventIdRanges.cs'; Status = 'registered'; Source = 'EventIdRanges.cs'; Names = @($m.Groups[1].Value) }) }
        }
    }
    $script:RegistryRanges = $list
    return $list
}

# The declared claims of every plan under docs/plans, read once per run.
function Get-OtherPlanClaims {
    if ($null -ne $script:OtherPlanClaims) { return $script:OtherPlanClaims }
    $all = [System.Collections.Generic.List[object]]::new()
    foreach ($f in (Get-ChildItem -LiteralPath $plansDir -Filter '*-implementation-plan-*.md' -File)) {
        $issue = if ($f.Name -match '-implementation-plan-(\d+)\.md$') { $Matches[1] } else { '' }
        # Fenced lines are blanked, as for the plan under review: an example in a code block is not a claim.
        $otherPlan = ConvertTo-PlanLines @(Get-Content -LiteralPath $f.FullName -Encoding utf8)
        $otherLines = @($otherPlan | ForEach-Object { $_ } | ForEach-Object { if ($_.Kind -eq 'text') { $_.Text } else { '' } })
        $otherParents = Get-PlanParents $otherLines
        foreach ($c in @(Get-EventIdClaims $otherLines)) {
            $all.Add([pscustomobject]@{ Plan = $f.Name; Issue = $issue; Parents = @($otherParents); Min = $c.Min; Max = $c.Max; Line = $c.Line; Existing = $c.Existing })
        }
    }
    $script:OtherPlanClaims = $all
    return $all
}

# A claim A clashes with a claim B of another plan when they overlap, except when A lies strictly inside B: that
# is a sub-allocation of B's block (a follow-up plan), which cannot be told from a collision without the ids
# actually used. A claim that equals or wraps B, or overlaps it partly, clashes. Against the registry any overlap
# clashes; a plan that extends a registered block says so ('existing' in the row) and is accepted before this.
function Test-RangeClash($AMin, $AMax, $BMin, $BMax) {
    if ($AMin -gt $BMax -or $BMin -gt $AMax) { return $false }
    if ($AMin -eq $BMin -and $AMax -eq $BMax) { return $true }
    return -not ($AMin -ge $BMin -and $AMax -le $BMax)
}
function Test-RangeOverlap($AMin, $AMax, $BMin, $BMax) { return ($AMin -le $BMax -and $BMin -le $AMax) }

function Test-OwnedByPlan([string]$Owner, [string]$FileName) {
    if ($FileName -notmatch '^(.*)-implementation-plan-(\d+)\.md$') { return $false }
    $n = $Matches[2]
    return ($Owner -match "#$n(?!\d)") -or ($Owner -match "(?i)\bplan[- ]?$n(?!\d)") -or $Owner.Contains($FileName)
}

# The parent issues a plan declares on its own line: 'Parent: #4007', 'Parent issue: #4007' or 'Part of #4007'
# (bullets, quotes and bold allowed; several '#N' on the line count).
function Get-PlanParents([string[]]$Lines) {
    $parents = [System.Collections.Generic.List[string]]::new()
    foreach ($t in $Lines) {
        $m = [regex]::Match($t, '^\s*(?:[-*+>]\s*)*\**\s*(?:Parent(?:\s+issue)?\s*\**\s*:|Part\s+of\s*:?)\s*\**\s*((?:\[?#\d+\]?(?:\([^)]*\))?[\s,;/&]*(?:and\s+)?)+)')
        if ($m.Success) { foreach ($n in [regex]::Matches($m.Groups[1].Value, '#(\d+)')) { $parents.Add($n.Groups[1].Value) } }
    }
    return , $parents
}

# True when the plan (its text with every non-alphanumeric character removed) names a package of the registry row;
# a row with no package name accepts every plan.
function Test-PlanNamesRowPackage([string]$PlanNorm, $Row) {
    $names = @($Row.Names)
    if ($names.Count -eq 0 -or $null -eq $names[0]) { return $true }
    foreach ($n in $names) {
        $k = $n -replace '[^A-Za-z0-9]', ''
        if ($k -ne '' -and $PlanNorm.IndexOf($k, [StringComparison]::OrdinalIgnoreCase) -ge 0) { return $true }
        # 'MessagingOutbox' is also named by a plan that writes the package 'Encina.Messaging' and the feature 'Outbox':
        # every CamelCase part of the row name appears.
        $parts = @([regex]::Matches($n, '[A-Z][a-z0-9]+|[A-Z]+(?![a-z])') | ForEach-Object { $_.Value })
        if ($parts.Count -ge 2 -and @($parts | Where-Object { $PlanNorm.IndexOf($_, [StringComparison]::OrdinalIgnoreCase) -lt 0 }).Count -eq 0) { return $true }
    }
    return $false
}

# A reserved row owned by a parent issue of the plan (the plan of a sub-issue claims its own slice of that block).
function Test-OwnedByParent([string]$Owner, $Parents) {
    foreach ($p in $Parents) { if ($Owner -match "#$p(?!\d)") { return $true } }
    return $false
}

function Test-PlanEventIds($L, [string]$FileName) {
    $gaps = [System.Collections.Generic.List[object]]::new()
    $lines = @($L | ForEach-Object { if ($_.Kind -eq 'text') { $_.Text } else { '' } })
    $claims = @(Get-EventIdClaims $lines)
    if ($claims.Count -eq 0) { return $gaps }
    $issue = if ($FileName -match '-implementation-plan-(\d+)\.md$') { $Matches[1] } else { '' }
    $registry = Get-RegistryRanges
    $others = Get-OtherPlanClaims
    $parents = Get-PlanParents $lines
    $planNorm = ($lines -join ' ') -replace '[^A-Za-z0-9]', ''
    foreach ($c in $claims) {
        $range = "$($c.Min)-$($c.Max)"
        # An 'existing' claim is accepted inside a registered row only when the plan also names a package of that row
        # (a row without a package name accepts it): 'existing' cannot launder somebody else's block.
        if ($c.Existing -and @($registry | Where-Object { $_.Status -eq 'registered' -and $_.Min -le $c.Min -and $c.Max -le $_.Max -and (Test-PlanNamesRowPackage $planNorm $_) }).Count -gt 0) { continue }
        $hit = $registry | Where-Object { (Test-RangeOverlap $c.Min $c.Max $_.Min $_.Max) -and -not (Test-OwnedByPlan $_.Owner $FileName) -and -not ((Test-OwnedByParent $_.Owner $parents) -and $c.Min -ge $_.Min -and $c.Max -le $_.Max) } | Select-Object -First 1
        $unnamed = if ($c.Existing) { $registry | Where-Object { $_.Status -eq 'registered' -and $_.Min -le $c.Min -and $c.Max -le $_.Max } | Select-Object -First 1 }
        if ($null -ne $hit -and $null -ne $unnamed) {
            $gaps.Add((New-Gap 'eventid-claimed' $c.Line "EventId range $range is marked existing, but the plan names no package of the registered row $($unnamed.Min)-$($unnamed.Max) (owner '$($unnamed.Owner)', $($unnamed.Source)); name that package in the plan: '$(@($unnamed.Names) -join "', '")' (or its parts, for example the package 'Encina.Messaging' and the feature 'Outbox' for 'MessagingOutbox'), or take the next free slot of the area"))
            continue
        }
        if ($null -ne $hit) {
            $gaps.Add((New-Gap 'eventid-claimed' $c.Line "EventId range $range overlaps $($hit.Min)-$($hit.Max) ($($hit.Status), owner '$($hit.Owner)', $($hit.Source)); take the next free slot of the area (docs/engineering/eventid-block-registry.md, 'How to add a block'), mark the row 'existing' for a range this plan's package already owns, or, for a slice of a block reserved by the parent issue, declare it on its own line ('Parent: #N' or 'Part of #N') and keep the claim inside that row"))
            continue
        }
        # A sub-plan takes its range from its parent's: the claims of a declared parent, and of a plan that declares this
        # plan's issue as its parent, are not collisions.
        $other = $others | Where-Object { $_.Plan -ne $FileName -and $_.Issue -ne $issue -and $parents -notcontains $_.Issue -and @($_.Parents) -notcontains $issue -and -not $_.Existing -and (Test-RangeClash $c.Min $c.Max $_.Min $_.Max) } | Select-Object -First 1
        if ($null -ne $other) {
            $gaps.Add((New-Gap 'eventid-claimed' $c.Line "EventId range $range overlaps $($other.Min)-$($other.Max), which $($other.Plan) claims (line $($other.Line)); take the next free slot of the area"))
        }
    }
    return $gaps
}

function Get-Manifest([string]$Package) {
    if ($script:Manifests.ContainsKey($Package)) { return $script:Manifests[$Package] }
    $path = Join-Path $repoRoot ".github/coverage-manifest/$Package.json"
    # The name is compared ordinally against the directory listing: Test-Path ignores case on Windows, so a
    # wrongly cased package would pass there and fail on the Linux CI runner.
    $listed = $false
    if ($Package -match '^[A-Za-z0-9_.\-]+$' -and (Test-Path -LiteralPath (Split-Path -Parent $path))) {
        $listed = @([IO.Directory]::GetFiles((Split-Path -Parent $path)) | ForEach-Object { [IO.Path]::GetFileName($_) }) -ccontains "$Package.json"
    }
    $m = if ($listed) { Get-Content -LiteralPath $path -Raw -Encoding utf8 | ConvertFrom-Json } else { $null }
    $script:Manifests[$Package] = $m
    return $m
}

# 'Current targets `Package`: unit 70, guard 20' (or `cov:Package/path.cs`) must equal the manifest.
function Test-PlanTargets($L) {
    $gaps = [System.Collections.Generic.List[object]]::new()
    foreach ($ln in $L) {
        if ($ln.Kind -ne 'text') { continue }
        $m = [regex]::Match($ln.Text, '^\s*(?:[-*+]\s+)?\**\s*Current targets?\s*\**\s*(?:of|for)?\s*`([^`]+)`\s*\**\s*:\s*(.+)$', 'IgnoreCase')
        if (-not $m.Success) { continue }
        $subject = $m.Groups[1].Value.Trim()
        $file = $null
        $pkg = $subject -replace '^cov:', ''
        if ($subject -match '^cov:([^/]+)/(.+\.cs)$') { $pkg = $Matches[1]; $file = $Matches[2] }
        $manifest = Get-Manifest $pkg
        if ($null -eq $manifest) {
            $gaps.Add((New-Gap 'target-mismatch' $ln.N "'$subject' quotes current targets but .github/coverage-manifest/$pkg.json does not exist; a package the plan creates has no current target (write the proposed values without the 'Current targets' label)"))
            continue
        }
        $node = $manifest.targets
        if ($null -ne $file) {
            $entry = $manifest.files.PSObject.Properties | Where-Object { $_.Name -ceq $file } | Select-Object -First 1
            if ($null -eq $entry) { $gaps.Add((New-Gap 'target-mismatch' $ln.N "'$subject' quotes current targets but the manifest of $pkg has no entry for '$file'")); continue }
            $node = $entry.Value.targets
        }
        # Values after 'proposed', 'will' or an arrow are future values, not current ones.
        $currentPart = [regex]::Split($m.Groups[2].Value, '(?i)\bpropos|\bwill\b|->|→')[0]
        foreach ($p in [regex]::Matches($currentPart,'\b(unit|guard|contract|property|integration)\s*[=:]?\s*(\d+)\b', 'IgnoreCase')) {
            $flag = $p.Groups[1].Value.ToLowerInvariant()
            $quoted = [int]$p.Groups[2].Value
            $prop = if ($null -ne $node) { $node.PSObject.Properties[$flag] } else { $null }
            if ($null -eq $prop) {
                $gaps.Add((New-Gap 'target-mismatch' $ln.N "'$subject' quotes $flag $quoted as current, but the manifest has no $flag target there"))
            }
            elseif ([int]$prop.Value -ne $quoted) {
                $gaps.Add((New-Gap 'target-mismatch' $ln.N "'$subject' quotes $flag $quoted as current, but the manifest says $($prop.Value) (.github/coverage-manifest/$pkg.json); fix the figure, or write a proposed value without the 'Current targets' label"))
            }
        }
    }
    return $gaps
}

# A Dilemma (or an unclassified choice) is answered only by the maintainer: it needs a dated entry in
# ## Maintainer Decisions, numbered like the choices. A Settled or Trivial choice needs a citation ('Settled by')
# and the adversarial mark ('Verified: adversarial-reviewer <yyyy-MM-dd>'). No choice may still be 'pending the
# maintainer'.
function Test-Decisions($L, $Section, $DesignSection) {
    $gaps = [System.Collections.Generic.List[object]]::new()
    $needEntry = [System.Collections.Generic.List[int]]::new()
    foreach ($c in (Get-ChoiceRegister $L $DesignSection)) {
        $cls = if ([string]::IsNullOrWhiteSpace($c.Class)) { '' } else { ($c.Class -split '[\s:(\-]')[0].ToLowerInvariant() }
        if ($cls -in '', 'dilemma') { $needEntry.Add($c.Number); continue }
        if ($cls -notin 'settled', 'trivial') {
            $gaps.Add((New-Gap 'decisions' $c.Line "$($c.Where) has class '$($c.Class)'; the class is Trivial, Settled or Dilemma"))
            continue
        }
        if ([string]::IsNullOrWhiteSpace($c.SettledBy) -or $c.SettledBy -match $PlaceholderCitation) {
            $gaps.Add((New-Gap 'decisions' $c.Line "$($c.Where) is $($c.Class) but has no 'Settled by:' citation (an AGENTS.md section or rule, a SPEC id, an ADR number, a law article, a link to an earlier maintainer decision or named comparable products); without a citation it is a Dilemma"))
        }
        elseif ($c.SettledBy -notmatch $CitationAnchor) {
            $gaps.Add((New-Gap 'decisions' $c.Line "$($c.Where) is $($c.Class) but 'Settled by:' names no recognisable source (AGENTS.md section, SPEC-/ADR-/DEC- id, #issue, law article, link or named comparable products): '$($c.SettledBy)'"))
        }
        if (-not (Test-VerifiedMark $c.Verified)) {
            $gaps.Add((New-Gap 'decisions' $c.Line "$($c.Where) is $($c.Class) but is not verified: add 'Verified: adversarial-reviewer <yyyy-MM-dd>' (a real date, not in the future) after the adversarial-reviewer tried to break it"))
        }
    }
    if ($needEntry.Count -gt 0 -and $null -eq $Section) {
        $gaps.Add((New-Gap 'decisions' 0 "Dilemma(s) $($needEntry -join ', ') await the maintainer: present them and record the answers in ## Maintainer Decisions (last section, one dated entry per Dilemma, numbered like the choices); a Settled or Trivial choice needs 'Class:', 'Settled by:' and 'Verified:' instead"))
    }
    if ($null -eq $Section) {
        # With a Dilemma waiting, the gap above is the whole story; without one, a leftover marker still fails.
        for ($i = 0; $needEntry.Count -eq 0 -and $i -lt $L.Count; $i++) {
            if ($L[$i].Kind -eq 'text' -and $L[$i].Text -match 'pending the maintainer') {
                $gaps.Add((New-Gap 'decisions' $L[$i].N "choice still marked 'pending the maintainer'; classify it (Settled with a citation, or Dilemma with a Maintainer Decisions entry)"))
            }
        }
        return $gaps
    }
    $entries = Get-DecisionEntries $L $Section
    $missing = @($needEntry | Where-Object { -not ($entries.ContainsKey($_) -and $entries[$_] -match '\b\d{4}-\d{2}-\d{2}\b') })
    if ($missing.Count -gt 0) {
        $gaps.Add((New-Gap 'decisions' $Section.Line "'$($Section.Name)' has no dated (yyyy-MM-dd) entry for Dilemma / unclassified Design Choice(s) $($missing -join ', '); the maintainer answers every Dilemma, numbered like the choices (a Settled or Trivial choice needs 'Class:', 'Settled by:' and 'Verified:' instead). Accepted entry starts (1-3 digit number, date anywhere in the entry): '1. (date) ...', '- 1 ...', '**D1** (date): ...', 'D1 ...', 'Design Choice 1 ...', '### 1.', '### D1', '| 1 | ... |'"))
    }
    for ($i = 0; $i -lt $L.Count; $i++) {
        if ($L[$i].N -ge $Section.Line -and $i -le $Section.End) { continue }
        if ($L[$i].Kind -eq 'text' -and $L[$i].Text -match 'pending the maintainer') {
            $gaps.Add((New-Gap 'decisions' $L[$i].N "choice still marked 'pending the maintainer' although ## Maintainer Decisions exists; update Chosen Option to the maintainer's answer"))
        }
    }
    return $gaps
}

function Test-Research($L, $Section) {
    $gaps = [System.Collections.Generic.List[object]]::new()
    $subs = [System.Collections.Generic.List[object]]::new()
    for ($i = $Section.Index + 1; $i -le $Section.End; $i++) {
        if ($L[$i].Kind -eq 'text' -and $L[$i].Text -match '^###(?!#)\s*(.+?)\s*$') {
            $subs.Add([pscustomobject]@{ Title = $Matches[1]; Index = $i; End = $Section.End; Line = $L[$i].N })
        }
    }
    for ($k = 0; $k -lt $subs.Count - 1; $k++) { $subs[$k].End = $subs[$k + 1].Index - 1 }
    $kinds = @{ infra = $null; event = $null; files = $null; standards = $null }
    foreach ($s in $subs) {
        $hasTable = (Get-Tables $L $s.Index $s.End).Count -gt 0
        $kind = 'standards'
        if ($s.Title -match 'infrastructure') { $kind = 'infra' }
        elseif ($s.Title -match 'event\s*id') { $kind = 'event' }
        elseif ($s.Title -match 'file\s+(count|estimate)|files?\s+count') { $kind = 'files' }
        if ($hasTable -and $null -eq $kinds[$kind]) { $kinds[$kind] = $s }
        elseif (-not $hasTable -and $kind -ne 'standards') {
            $gaps.Add((New-Gap 'research' $s.Line "Research subsection '$($s.Title)' has no table"))
        }
    }
    $expected = [ordered]@{
        standards = "a table of relevant standards/specifications (a '###' subsection of Research with a table, for example '### Relevant Standards & Specifications')"
        infra     = "'### Existing Encina Infrastructure to Leverage' table (component, location, usage)"
        event     = "'### Event ID Allocation' table (package, range, notes)"
        files     = "'### Estimated File Count' table (category, files, notes)"
    }
    foreach ($key in $expected.Keys) {
        if ($null -eq $kinds[$key]) { $gaps.Add((New-Gap 'research' $Section.Line "Research is missing $($expected[$key])")) }
    }
    return $gaps
}

function Test-Combined($L, $Section) {
    $gaps = [System.Collections.Generic.List[object]]::new()
    $blocks = Get-DetailsBlocks $L ($Section.Index + 1) $Section.End
    if ($blocks.Count -ne 1) {
        $gaps.Add((New-Gap 'combined' $Section.Line "'$($Section.Name)' must be a single <details> block; found $($blocks.Count)"))
    }
    if ($blocks.Count -eq 0) { return $gaps }
    $b = $blocks[0]
    if ($b.Unclosed) { $gaps.Add((New-Gap 'combined' $L[$b.Start].N "the <details> block is never closed")) }
    foreach ($kw in 'PROJECT CONTEXT', 'IMPLEMENTATION OVERVIEW', 'KEY PATTERNS', 'REFERENCE FILES') {
        if (-not (Test-HasLine $L $b.Start $b.End ("^\s*(\*\*)?$kw\b") @('text', 'fence'))) {
            $gaps.Add((New-Gap 'combined' $L[$b.Start].N "combined prompt has no '$kw' line"))
        }
    }
    return $gaps
}

function Test-Matrix($L, $Section) {
    $gaps = [System.Collections.Generic.List[object]]::new()
    $tables = Get-Tables $L $Section.Index $Section.End
    $matrix = $tables | Where-Object { (($_.Header | ForEach-Object { Format-Key $_ }) -contains 'function') } | Select-Object -First 1
    if ($null -eq $matrix) {
        $gaps.Add((New-Gap 'matrix' $Section.Line "'$($Section.Name)' has no table with the columns # | Function | Status | Notes"))
        return $gaps
    }
    $header = @($matrix.Header | ForEach-Object { Format-Key $_ })
    if (($header -join '|') -ne '#|function|status|notes') {
        $gaps.Add((New-Gap 'matrix' $matrix.Line "matrix header is '$($matrix.Header -join ' | ')'; it must be '# | Function | Status | Notes'"))
    }
    if ($matrix.Rows.Count -ne 12) {
        $gaps.Add((New-Gap 'matrix' $matrix.Line "matrix has $($matrix.Rows.Count) rows; it must have exactly the 12 functions of AGENTS.md section 6"))
    }
    for ($i = 0; $i -lt $matrix.Rows.Count; $i++) {
        $row = $matrix.Rows[$i]
        $c = $row.Cells
        if ($i -ge 12) {
            $gaps.Add((New-Gap 'matrix' $row.Line "unexpected matrix row $($i + 1) '$($c -join ' | ')'"))
            continue
        }
        $fn = $MatrixFunctions[$i]
        if ($c.Count -lt 4) {
            $gaps.Add((New-Gap 'matrix' $row.Line "matrix row $($i + 1) ($fn) has $($c.Count) cells; it needs #, Function, Status, Notes"))
            continue
        }
        if ((Format-Key $c[0]) -ne [string]($i + 1)) {
            $gaps.Add((New-Gap 'matrix' $row.Line "matrix row $($i + 1) is numbered '$($c[0])'"))
        }
        if ((Format-Key $c[1]) -ne (Format-Key $fn)) {
            $gaps.Add((New-Gap 'matrix' $row.Line "matrix row $($i + 1) is '$($c[1])'; expected '$fn'"))
        }
        if ([regex]::Matches($c[2], '[✅⏭❌]').Count -ne 1) {
            $gaps.Add((New-Gap 'matrix' $row.Line "matrix row $($i + 1) ($fn) needs exactly one status emoji (Include, Defer or N/A from the prompt: check mark, next-track, cross mark); found '$($c[2])'"))
        }
        $note = (($c[3..($c.Count - 1)]) -join '').Trim()
        if ($note -eq '' -or $note -eq 'Justification') {
            $gaps.Add((New-Gap 'matrix' $row.Line "matrix row $($i + 1) ($fn) has an empty or placeholder note"))
        }
    }
    return $gaps
}

# No separate "is gh authenticated" probe (gh auth status can fail on an invalid GITHUB_TOKEN while a
# keyring account works): the real call decides, and a failure other than 404 skips with a notice.
# In CI (the CI environment variable is set) an unreadable issue is a gap, never a silent skip.
$script:GhMissingReported = $false
$script:IssueSkipReason = ''
function Get-IssueTitle([string]$Number) {
    $script:IssueSkipReason = ''
    if (-not (Get-Command gh -ErrorAction SilentlyContinue)) {
        $script:IssueSkipReason = 'gh is not installed'
        if (-not $script:GhMissingReported) {
            $script:GhMissingReported = $true
            Write-Host 'NOTICE gh is not installed: the issue check ([FEATURE] title) is skipped'
        }
        return $null
    }
    # REST, not GraphQL: the gate must not depend on the GraphQL rate limit.
    $out = (gh api "repos/dlrivada/Encina/issues/$Number" --jq .title 2>&1 | Out-String).Trim()
    if ($LASTEXITCODE -eq 0 -and $out -ne '') { return $out }
    if ($out -match '404|Not Found') { return '' }
    $script:IssueSkipReason = ($out -replace '\s+', ' ')
    Write-Host "NOTICE issue #$Number could not be read ($($script:IssueSkipReason)): the issue check is skipped for it"
    return $null
}

function Test-Issue([string]$FileName) {
    if ($FileName -notmatch '-implementation-plan-(\d+)\.md$') { return @() }
    $n = $Matches[1]
    $title = Get-IssueTitle $n
    if ($null -eq $title) {
        if (-not [string]::IsNullOrEmpty($env:CI)) {
            return @(New-Gap 'issue' 0 "issue #$n could not be read in CI ($($script:IssueSkipReason)); the [FEATURE] check cannot be skipped there")
        }
        return @()
    }
    if ($title -eq '') {
        return @(New-Gap 'issue' 0 "issue #$n does not exist in dlrivada/Encina (the number in the file name must be the feature's issue)")
    }
    if (-not (Test-FeatureTitle $title)) {
        return @(New-Gap 'issue' 0 "issue #$n is '$title'; an implementation plan belongs to a [FEATURE] issue")
    }
    return @()
}

function Test-Plan([string]$File, [switch]$SkipIssue, [switch]$Draft, [switch]$New) {
    $script:PrTableMissing = $false
    $script:LegacyFindings = 0
    $script:LegacyTypeFindings = 0
    $script:LegacyRegistryFindings = 0
    $name = Split-Path -Leaf $File
    $gaps = [System.Collections.Generic.List[object]]::new()
    foreach ($g in (Test-FileName $name)) { $gaps.Add($g) }
    if (-not $SkipIssue) { foreach ($g in (Test-Issue $name)) { $gaps.Add($g) } }
    $raw = @(Get-Content -LiteralPath $File -Encoding utf8)
    $L = ConvertTo-PlanLines $raw
    $sections = Get-Sections $L
    foreach ($g in (Test-Sections $sections)) { $gaps.Add($g) }
    $checks = @(
        @{ Name = 'Design Choices'; Fn = { param($l, $s) Test-DesignChoices $l $s } }
        @{ Name = 'Implementation Phases'; Fn = { param($l, $s) Test-Phases $l $s } }
        @{ Name = 'Research'; Fn = { param($l, $s) Test-Research $l $s } }
        @{ Name = 'Combined AI Agent Prompts'; Fn = { param($l, $s) Test-Combined $l $s } }
        @{ Name = 'Cross-Cutting Integration Matrix'; Fn = { param($l, $s) Test-Matrix $l $s } }
    )
    foreach ($c in $checks) {
        $sec = Find-Section $sections $c.Name
        if ($null -ne $sec) { foreach ($g in (& $c.Fn $L $sec)) { $gaps.Add($g) } }
    }
    # These two run under -Draft too: CI always passes -Draft.
    # A plan that already exists is never made to fail by them (about 25 merged plans cite a pending Dilemma or
    # exceed the split limits): its findings are counted as notices; a plan added by the pull request fails.
    $dsec = Find-Section $sections 'Design Choices'
    # Unknown types and missing paths (#5161) follow the same policy.
    $typeGaps = @(Test-PlanTypes $L)
    # EventId claims and quoted coverage targets (#5162) follow it too.
    $regGaps = @(Test-PlanEventIds $L $name) + @(Test-PlanTargets $L)
    $newChecks = @(Test-PrFiles $L ([bool]$New)) + @(Test-SettledVsDilemma $L (Find-Section $sections 'Maintainer Decisions') $dsec) + $typeGaps + $regGaps
    foreach ($g in $newChecks) {
        if ($New) { $gaps.Add($g) } else { $script:LegacyFindings++ }
    }
    if (-not $New) { $script:LegacyTypeFindings = $typeGaps.Count; $script:LegacyRegistryFindings = $regGaps.Count }
    if (-not $Draft) {
        foreach ($g in (Test-Decisions $L (Find-Section $sections 'Maintainer Decisions') $dsec)) { $gaps.Add($g) }
    }
    return $gaps
}

function Write-Gaps([string]$Name, $Gaps) {
    foreach ($g in $Gaps) {
        $loc = if ($g.Line -gt 0) { "${Name}:$($g.Line)" } else { $Name }
        Write-Output "GAP $loc [$($g.Check)] $($g.Message)"
    }
}

function Invoke-PlanFiles([string[]]$Files) {
    $failed = 0
    $exempt = 0
    $passed = 0
    $noTable = 0
    $legacy = 0
    $legacyTypes = 0
    $legacyRegistry = 0
    foreach ($f in $Files) {
        $name = Split-Path -Leaf $f
        if (-not $NoExempt -and (Test-IsExempt $name)) {
            Write-Output "EXEMPT $name (predates the current prompt; allow-list in check-plan.ps1)"
            $exempt++
            continue
        }
        $isNew = $AsNew -or ($script:AddedPlans -contains $name)
        $gaps = @(Test-Plan $f -Draft:$Draft -New:$isNew)
        if ($script:PrTableMissing) {
            $noTable++
            if (-not $All) { Write-Output "NOTICE $name has no PR | Files | Lines table (not a gap: the plan already existed)" }
        }
        if ($script:LegacyFindings -gt 0) {
            $legacy++
            if (-not $All) { Write-Output "NOTICE $name has $($script:LegacyFindings) pr-files, settled-pending, unknown-type or missing-path finding(s) (not a gap: the plan already existed)" }
        }
        if ($script:LegacyTypeFindings -gt 0) { $legacyTypes++ }
        if ($script:LegacyRegistryFindings -gt 0) { $legacyRegistry++ }
        if ($gaps.Count -eq 0) { Write-Output "PASS $name"; $passed++ }
        else { Write-Gaps $name $gaps; Write-Output "FAIL $name ($($gaps.Count) gap(s))"; $failed++ }
    }
    Write-Output "NOTICE $legacy plan(s) already carry pr-files, settled-pending, unknown-type, missing-path, eventid-claimed or target-mismatch findings (a notice only; a plan added by the pull request fails on them)"
    Write-Output "NOTICE $legacyTypes plan(s) cite a type or src path that does not exist and is not declared new (unknown-type, missing-path; a notice only; use -AsNew to list them as gaps)"
    Write-Output "NOTICE $legacyRegistry plan(s) claim an EventId range that is taken or quote a coverage target that differs from its manifest (eventid-claimed, target-mismatch; a notice only; use -AsNew to list them as gaps)"
    Write-Output "NOTICE $noTable plan(s) carry no PR | Files | Lines table (a notice only; a plan added by the pull request must have it)"
    Write-Output "SUMMARY $($Files.Count) plan(s): $passed pass, $exempt exempt, $failed fail"
    $script:Failures = $failed
}

# Types and a path of the live tree for the fixtures that cite existing code, so renaming a type or a file in src/
# or tests/ cannot turn the self-test (and with it every plan pull request) red. Values are picked in ordinal order.
function Get-LiveFixtureValues {
    $names = [string[]]@((Get-SourceTypeIndex))
    [Array]::Sort($names, [System.StringComparer]::Ordinal)
    $stores = @($names | Where-Object { $_ -cmatch '^(?!I[A-Z])[A-Z][A-Za-z0-9]*Store$' })
    $factories = @($names | Where-Object { $_ -cmatch '^(?!I[A-Z])[A-Z][A-Za-z0-9]*Factory$' })
    $paths = [string[]]@((Get-SourcePaths))
    [Array]::Sort($paths, [System.StringComparer]::Ordinal)
    $storePath = @($paths | Where-Object { $_ -cmatch '/I[A-Z][A-Za-z0-9]*Store\.cs$' })[0]
    if ($stores.Count -lt 2 -or $factories.Count -lt 1 -or -not $storePath) { throw 'check-plan self-test: the tree holds no Store, Factory or IStore file to resolve the fixtures from' }
    return @{
        'store-class'     = $stores[0]
        'fake-store'      = $stores[1]
        'factory-type'    = $factories[0]
        'store-path'      = $storePath
        'store-interface' = [IO.Path]::GetFileNameWithoutExtension($storePath)
    }
}

# Copies a fixture to a temp folder, under the same file name, with every {{name}} replaced by its live value.
function Copy-FixtureResolved([string]$Path, [hashtable]$Values, [string]$TempDir) {
    $text = Get-Content -LiteralPath $Path -Raw -Encoding utf8
    foreach ($k in $Values.Keys) { $text = $text.Replace("{{$k}}", $Values[$k]) }
    $out = Join-Path $TempDir (Split-Path -Leaf $Path)
    [IO.File]::WriteAllText($out, $text, [Text.UTF8Encoding]::new($false))
    return $out
}

function Invoke-SelfTest {
    $dir = Join-Path $PSScriptRoot 'fixtures'
    $tempDir = Join-Path ([IO.Path]::GetTempPath()) "check-plan-selftest-$([guid]::NewGuid().ToString('N'))"
    [void](New-Item -ItemType Directory -Path $tempDir)
    $live = Get-LiveFixtureValues
    $cases = @(
        # Draft = $true: the structural fixtures carry no decisions section, so they run in -Draft mode.
        @{ File = 'conforming-implementation-plan-1.md'; Fails = @() }
        @{ File = 'conforming-wrapped-implementation-plan-1.md'; Fails = @() }
        @{ File = 'draft-pending-implementation-plan-1.md'; Fails = @(); Draft = $true }
        @{ File = 'draft-pending-implementation-plan-1.md'; Fails = @('decisions') }
        @{ File = 'fail-decisions-unanswered-implementation-plan-1.md'; Fails = @('decisions') }
        @{ File = 'fail-decisions-pending-implementation-plan-1.md'; Fails = @('decisions') }
        # Decision register (#2470).
        @{ File = 'pass-settled-implementation-plan-1.md'; Fails = @() }
        @{ File = 'pass-mixed-implementation-plan-1.md'; Fails = @() }
        @{ File = 'pass-register-table-implementation-plan-1.md'; Fails = @() }
        @{ File = 'fail-settled-no-citation-implementation-plan-1.md'; Fails = @('decisions') }
        @{ File = 'fail-settled-no-citation-implementation-plan-1.md'; Fails = @(); Draft = $true }
        @{ File = 'fail-settled-unverified-implementation-plan-1.md'; Fails = @('decisions') }
        @{ File = 'fail-dilemma-no-entry-implementation-plan-1.md'; Fails = @('decisions') }
        @{ File = 'fail-register-table-unverified-implementation-plan-1.md'; Fails = @('decisions') }
        @{ File = 'fail-placeholder-citation-implementation-plan-1.md'; Fails = @('decisions') }
        @{ File = 'fail-invalid-class-implementation-plan-1.md'; Fails = @('decisions') }
        @{ File = 'fail-trivial-no-citation-implementation-plan-1.md'; Fails = @('decisions') }
        @{ File = 'fail-future-date-implementation-plan-1.md'; Fails = @('decisions') }
        @{ File = 'fail-no-open-no-table-implementation-plan-1.md'; Fails = @('design-choices') }
        @{ File = 'fail-decisions-order-implementation-plan-1.md'; Fails = @('sections'); Draft = $true }
        @{ File = 'fail-sections-implementation-plan-1.md'; Fails = @('sections'); Draft = $true }
        @{ File = 'fail-design-choices-implementation-plan-1.md'; Fails = @('design-choices'); Draft = $true }
        @{ File = 'fail-phases-implementation-plan-1.md'; Fails = @('phases'); Draft = $true }
        @{ File = 'fail-research-implementation-plan-1.md'; Fails = @('research'); Draft = $true }
        @{ File = 'fail-combined-implementation-plan-1.md'; Fails = @('combined'); Draft = $true }
        @{ File = 'fail-matrix-implementation-plan-1.md'; Fails = @('matrix'); Draft = $true }
        @{ File = 'fail-filename.md'; Fails = @('filename'); Draft = $true }
        # PR split and Settled-vs-Dilemma (#5160). Existing fixtures have no PR table and are judged as edited
        # (a notice); only the fixtures below are judged as new. The -Draft runs prove CI sees both checks.
        @{ File = 'pass-pr-files-table-implementation-plan-1.md'; Fails = @(); New = $true }
        @{ File = 'pass-pr-files-table-implementation-plan-1.md'; Fails = @(); New = $true; Draft = $true }
        @{ File = 'fail-pr-files-over-limit-implementation-plan-1.md'; Fails = @('pr-files'); New = $true }
        @{ File = 'fail-pr-files-over-limit-implementation-plan-1.md'; Fails = @('pr-files'); New = $true; Draft = $true }
        @{ File = 'pass-mixed-implementation-plan-1.md'; Fails = @('pr-files'); New = $true }
        @{ File = 'pass-settled-cites-decided-dilemma-implementation-plan-1.md'; Fails = @(); Draft = $true }
        @{ File = 'pass-settled-cites-decided-dilemma-implementation-plan-1.md'; Fails = @() }
        @{ File = 'fail-settled-cites-pending-dilemma-implementation-plan-1.md'; Fails = @('pr-files', 'settled-pending'); Draft = $true; New = $true }   # no PR table: a new plan needs it too
        # An existing plan is never made to fail by the two checks: notices only.
        @{ File = 'fail-settled-cites-pending-dilemma-implementation-plan-1.md'; Fails = @(); Draft = $true }
        @{ File = 'fail-pr-files-over-limit-implementation-plan-1.md'; Fails = @(); Draft = $true }
        # Cited types and source paths (#5161). Judged as new unless the case says otherwise; every case also
        # runs under -Draft, which is how CI runs.
        # Subst: the fixture cites live code through {{name}} placeholders, resolved by Get-LiveFixtureValues.
        @{ File = 'pass-existing-type-implementation-plan-1.md'; Fails = @(); New = $true; Subst = $true }
        @{ File = 'pass-existing-type-implementation-plan-1.md'; Fails = @(); New = $true; Draft = $true; Subst = $true }
        @{ File = 'pass-declared-new-type-implementation-plan-1.md'; Fails = @(); New = $true; Draft = $true }
        @{ File = 'pass-new-file-declared-implementation-plan-1.md'; Fails = @(); New = $true; Draft = $true }
        @{ File = 'fail-unknown-type-implementation-plan-1.md'; Fails = @('unknown-type'); New = $true }
        @{ File = 'fail-unknown-type-implementation-plan-1.md'; Fails = @('unknown-type'); New = $true; Draft = $true }
        @{ File = 'fail-missing-src-path-implementation-plan-1.md'; Fails = @('missing-path'); New = $true }
        @{ File = 'fail-missing-src-path-implementation-plan-1.md'; Fails = @('missing-path'); New = $true; Draft = $true }
        # EventId claims and quoted coverage targets (#5162).
        @{ File = 'pass-eventid-free-implementation-plan-1.md'; Fails = @(); New = $true; Draft = $true }
        @{ File = 'fail-eventid-claimed-implementation-plan-1.md'; Fails = @('eventid-claimed'); New = $true }
        @{ File = 'fail-eventid-claimed-implementation-plan-1.md'; Fails = @('eventid-claimed'); New = $true; Draft = $true }
        @{ File = 'pass-target-matches-manifest-implementation-plan-1.md'; Fails = @(); New = $true; Draft = $true }
        @{ File = 'fail-target-mismatch-implementation-plan-1.md'; Fails = @('target-mismatch'); New = $true }
        @{ File = 'fail-target-mismatch-implementation-plan-1.md'; Fails = @('target-mismatch'); New = $true; Draft = $true }
        @{ File = 'fail-eventid-claimed-implementation-plan-1.md'; Fails = @(); Draft = $true }
        @{ File = 'fail-target-mismatch-implementation-plan-1.md'; Fails = @(); Draft = $true }
        # An existing plan is never made to fail by them: notices only.
        @{ File = 'fail-unknown-type-implementation-plan-1.md'; Fails = @(); Draft = $true }
        @{ File = 'fail-missing-src-path-implementation-plan-1.md'; Fails = @(); Draft = $true }
    )
    $bad = 0
    foreach ($c in $cases) {
        $path = Join-Path $dir $c.File
        if (-not (Test-Path -LiteralPath $path)) { Write-Output "SELFTEST FAIL $($c.File): fixture is missing"; $bad++; continue }
        # A fixture may quote a live manifest value as {{manifest:Package:flag}}; it is filled into a temp copy so the
        # fixture does not rot when a target is raised.
        $tmp = $null
        $text = Get-Content -LiteralPath $path -Raw -Encoding utf8
        if ($text -match '\{\{manifest:') {
            $text = [regex]::Replace($text, '\{\{manifest:([^:}]+):(\w+)\}\}', { param($m) [string](Get-Manifest $m.Groups[1].Value).targets.($m.Groups[2].Value) })
            $tmp = Join-Path ([System.IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString('N'))
            [void](New-Item -ItemType Directory -Path $tmp)
            $path = Join-Path $tmp $c.File
            [System.IO.File]::WriteAllText($path, $text, [System.Text.UTF8Encoding]::new($false))
        }
        $isDraft = [bool]$c.Draft
        $isNew = [bool]$c.New
        if ($c.Subst) { $path = Copy-FixtureResolved $path $live $tempDir }
        $got = @(Test-Plan $path -SkipIssue -Draft:$isDraft -New:$isNew | ForEach-Object { $_.Check } | Sort-Object -Unique)
        if ($null -ne $tmp) { Remove-Item -LiteralPath $tmp -Recurse -Force }
        $want = @($c.Fails)
        $label = "$($c.File)$(if ($isDraft) { ' (-Draft)' })$(if ($isNew) { ' (new)' })"
        if (($got -join ',') -eq ($want -join ',')) { Write-Output "SELFTEST ok   ${label}: $(if ($want.Count) { 'fails only [' + ($want -join ',') + ']' } else { 'passes' })" }
        else { Write-Output "SELFTEST FAIL ${label}: expected [$($want -join ',')] got [$($got -join ',')]"; $bad++ }
    }
    $units = @(
        @{ Name = 'FEATURE title accepted'; Ok = (Test-FeatureTitle '[FEATURE] x') }
        @{ Name = 'BUG title rejected'; Ok = -not (Test-FeatureTitle '[BUG] x') }
        @{ Name = 'untagged title rejected'; Ok = -not (Test-FeatureTitle 'feature x') }
        @{ Name = 'allow-list holds 20 plans'; Ok = ($ExemptPlans.Count -eq 20) }
        @{ Name = 'allow-list matches dsr-404'; Ok = (Test-IsExempt 'dsr-implementation-plan-404.md') }
        @{ Name = 'allow-list excludes 1705'; Ok = -not (Test-IsExempt 'security-context-population-implementation-plan-1705.md') }
        @{ Name = 'type index is a set that holds a live src type'; Ok = ((Get-SourceTypeIndex) -is [System.Collections.Generic.HashSet[string]]) -and (Get-SourceTypeIndex).Contains($live['store-class']) }
        @{ Name = 'type index holds a live Factory type'; Ok = (Get-SourceTypeIndex).Contains($live['factory-type']) }
        @{ Name = 'path check is case-sensitive'; Ok = (Get-SourcePaths).Contains($live['store-path']) -and -not (Get-SourcePaths).Contains($live['store-path'].ToLowerInvariant()) }
        @{ Name = 'path set is a set'; Ok = ((Get-SourcePaths) -is [System.Collections.Generic.HashSet[string]]) -and ((Get-ExternalTypes) -is [System.Collections.Generic.HashSet[string]]) }
        @{ Name = 'external list holds the ASP.NET Core handler and options types'; Ok = (Get-ExternalTypes).Contains('IAuthorizationHandler') -and (Get-ExternalTypes).Contains('IPostConfigureOptions') }
        @{ Name = 'a plan file on the base ref exists there'; Ok = (Test-ExistsOnRef 'HEAD' 'tools/ai/plans/check-plan.ps1') }
        @{ Name = 'a plan file absent from the base ref does not exist there'; Ok = -not (Test-ExistsOnRef 'HEAD' 'docs/plans/nothing-implementation-plan-1.md') }
        @{ Name = 'a range inside another is a sub-allocation, a partial overlap and an equal range clash'; Ok = -not (Test-RangeClash 80357 80361 80350 80399) -and (Test-RangeClash 80350 80399 80357 80361) -and (Test-RangeClash 10890 10949 10800 10899) -and (Test-RangeClash 100 149 100 149) -and (Test-RangeOverlap 52010 52019 52000 52099) }
        @{ Name = 'a reserved row owned by the plan is not a collision'; Ok = (Test-OwnedByPlan 'plan of #5162' 'x-implementation-plan-5162.md') -and -not (Test-OwnedByPlan 'plan of #51620' 'x-implementation-plan-5162.md') }
        @{ Name = 'prose that cites a range is not a claim'; Ok = (@(Get-EventIdClaims @('Package Foo keeps 30000-30049 for itself.', '### Event ID Allocation', '| Package | Range | Notes |', '|---|---|---|', '| Foo | 99900-99949 | new |')).Count -eq 1) }
        @{ Name = 'external list holds TimeProvider'; Ok = (Get-ExternalTypes).Contains('TimeProvider') }
        @{ Name = 'external list excludes a misspelled framework type'; Ok = -not (Get-ExternalTypes).Contains('IServicProvider') }
        @{ Name = 'verb-prefixed member is not a type token'; Ok = ('AddHostedService' -cmatch $MemberPrefixPattern) -and ('IServiceProvider' -cnotmatch $MemberPrefixPattern) }
    )
    # 'ADR-054 D4' is that ADR's own decision id, not this plan's pending Dilemma 4 (#5160 review).
    # Four choices: 1 cites the given source, 2 and 3 are Settled, 4 is a Dilemma with no Maintainer Decisions entry.
    $newRegister = {
        param([string]$Citation)
        $raw = @('## Design Choices', '')
        for ($k = 1; $k -le 4; $k++) {
            $cls = if ($k -eq 4) { 'Dilemma' } else { 'Settled' }
            $by = if ($k -eq 1) { $Citation } else { 'AGENTS.md section 1' }
            $raw += @('<details>', "<summary>$k. Choice</summary>", "Class: $cls", "Settled by: $by", 'Verified: adversarial-reviewer 2026-10-17', '</details>', '')
        }
        $l = ConvertTo-PlanLines $raw
        $sec = [pscustomobject]@{ Name = 'Design Choices'; Index = 0; Line = 1; End = $l.Count - 1 }
        return @(Test-SettledVsDilemma $l $null $sec).Count
    }
    $units += @{ Name = 'ADR-054 D4 next to a pending Dilemma 4 is not settled-pending'; Ok = ((& $newRegister 'ADR-054 D4') -eq 0) }
    $units += @{ Name = 'a bare D4 with no ADR next to a pending Dilemma 4 is settled-pending'; Ok = ((& $newRegister 'AGENTS.md section 1 and D4') -eq 1) }
    $units += @{ Name = 'Dilemma 4 next to ADR-054 is settled-pending'; Ok = ((& $newRegister 'ADR-054 and Dilemma 4') -eq 1) }
    # Settled by 'Decision 2' and 'Dilemma #2' name a pending Dilemma too.
    $units += @{ Name = "'Decision 4' next to a pending Dilemma 4 is settled-pending"; Ok = ((& $newRegister 'AGENTS.md section 1 and Decision 4') -eq 1) }
    $units += @{ Name = "'Dilemma #4' next to a pending Dilemma 4 is settled-pending"; Ok = ((& $newRegister 'Dilemma #4') -eq 1) }
    # PR table rows (#5160 review): $prGaps builds a plan with the given table rows and extra lines.
    $prGaps = {
        param([string[]]$Rows, [bool]$IsNew = $true, [string[]]$Extra = @())
        $raw = @('## Research', '', '| PR | Files | Lines |', '|----|-------|-------|') + $Rows + @('') + $Extra
        $l = ConvertTo-PlanLines $raw
        return @(Test-PrFiles $l $IsNew 6>$null).Count
    }
    $many = ((1..16 | ForEach-Object { "``src/A/F$_.cs``" }) -join ', ')
    $units += @{ Name = '16 files in a row without the label is a gap'; Ok = ((& $prGaps @("| PR-1 | $many | 400 |")) -eq 1) }
    $units += @{ Name = 'the label in the row lifts the limit of that row'; Ok = ((& $prGaps @("| PR-1 size-exception-approved | $many | 400 |")) -eq 0) }
    $units += @{ Name = 'a line naming the PR lifts its limit'; Ok = ((& $prGaps @("| PR-1 | $many | 400 |") $true @('size-exception-approved: PR-1')) -eq 0) }
    $units += @{ Name = 'a line naming another PR lifts nothing'; Ok = ((& $prGaps @("| PR-1 | $many | 400 |") $true @('size-exception-approved: PR-2')) -eq 1) }
    $units += @{ Name = 'the label in prose lifts nothing'; Ok = ((& $prGaps @("| PR-1 | $many | 400 |") $true @('This plan does not need size-exception-approved.')) -eq 1) }
    $units += @{ Name = 'Lines 1.8k is over the limit'; Ok = ((& $prGaps @('| PR-1 | `src/A/F1.cs` | 1.8k |')) -eq 1) }
    $units += @{ Name = 'Lines 1500-1800 reads as 1800'; Ok = ((& $prGaps @('| PR-1 | `src/A/F1.cs` | 1500-1800 |')) -eq 1) }
    $units += @{ Name = 'Lines 300 + 1300 adds up'; Ok = ((& $prGaps @('| PR-1 | `src/A/F1.cs` | 300 + 1300 |')) -eq 1) }
    $units += @{ Name = 'Lines +1200/-300 is 1500, within the limit'; Ok = ((& $prGaps @('| PR-1 | `src/A/F1.cs` | +1200/-300 |')) -eq 0) }
    $units += @{ Name = 'an unreadable Lines cell is a gap for a new plan'; Ok = ((& $prGaps @('| PR-1 | `src/A/F1.cs` | many |')) -eq 1) }
    $units += @{ Name = 'an unreadable Lines cell is no gap for an existing plan'; Ok = ((& $prGaps @('| PR-1 | `src/A/F1.cs` | many |') $false) -eq 0) }
    $units += @{ Name = 'a glob in Files is a gap for a new plan'; Ok = ((& $prGaps @('| PR-1 | `src/A/*.cs` | 100 |')) -eq 1) }
    $units += @{ Name = 'a directory in Files is a gap for a new plan'; Ok = ((& $prGaps @('| PR-1 | `src/A/` | 100 |')) -eq 1) }
    $units += @{ Name = 'a bare name in Files is a gap for a new plan'; Ok = ((& $prGaps @('| PR-1 | `Widget` | 100 |')) -eq 1) }
    $units += @{ Name = 'a glob in Files is no gap for an existing plan'; Ok = ((& $prGaps @('| PR-1 | `src/A/*.cs` | 100 |') $false) -eq 0) }
    $units += @{ Name = 'a second PR table is checked too'; Ok = ((& $prGaps @('| PR-1 | `src/A/F1.cs` | 100 |') $true @('| PR | Files | Lines |', '|----|-------|-------|', '| PR-2 | `src/A/F1.cs` | 2000 |')) -eq 1) }
    $units += @{ Name = 'a pure rename is an existing plan'; Ok = (@(Get-AddedPlanNames @("R100`tdocs/plans/a-implementation-plan-1.md`tdocs/plans/b-implementation-plan-1.md")).Count -eq 0) }
    $units += @{ Name = 'an added plan and a changed rename are new'; Ok = ((@(Get-AddedPlanNames @("A`tdocs/plans/a-implementation-plan-1.md", "R090`tdocs/plans/c-implementation-plan-2.md`tdocs/plans/d-implementation-plan-2.md")) -join ',') -eq 'a-implementation-plan-1.md,d-implementation-plan-2.md') }
    # -Path judges a plan absent from the base ref as new, the way CI (-Changed) does (the fixtures are not under
    # docs/plans, so they are absent from every ref).
    $pathRun = {
        param([string]$Fixture, [string[]]$Extra)
        return (pwsh -NoProfile -File $PSCommandPath -Path (Join-Path $dir $Fixture) -Draft @Extra 2>&1 | Out-String)
    }
    $units += @{ Name = '-Path judges a plan absent from the base ref as new'; Ok = ((& $pathRun 'fail-unknown-type-implementation-plan-1.md' @('-BaseRef', 'HEAD')) -match '\[unknown-type\]') }
    $units += @{ Name = '-Path without a resolvable base ref keeps the plan existing, with a NOTICE'; Ok = ((& $pathRun 'fail-unknown-type-implementation-plan-1.md' @('-BaseRef', 'no-such-ref-5161')) -match '(?s)NOTICE base ref.*PASS') }
    # Parent-owned reserved rows (E): a reserved row '#4007 ...' accepts the claim of a sub-issue's plan that declares
    # 'Parent: #4007' or 'Part of #4007', only when the claim lies inside that row.
    $units += @{ Name = 'Parent: and Part of declare parents, prose does not'; Ok = (((Get-PlanParents @('Parent: #4007', '- **Part of** #12, #13', '> Parent issue: #99', 'Part of the plan #5')) -join ',') -eq '4007,12,13,99') }
    $savedRegistry = $script:RegistryRanges
    $savedOthers = $script:OtherPlanClaims
    $script:RegistryRanges = @([pscustomobject]@{ Min = 90000; Max = 90999; Owner = '#4007 reserved block (XX-1)'; Status = 'reserved'; Source = 'registry page' })
    $script:OtherPlanClaims = @()
    $eventGaps = {
        param([string[]]$Extra, [string]$Range)
        $raw = $Extra + @('## Research', '', '### Event ID Allocation', '', '| Package | Range | Notes |', '|---|---|---|', "| Foo | $Range | new |")
        return @(Test-PlanEventIds (ConvertTo-PlanLines $raw) 'x-implementation-plan-5555.md').Count
    }
    $units += @{ Name = 'a claim inside a reserved row of a declared parent is accepted'; Ok = ((& $eventGaps @('Parent: #4007') '90100-90149') -eq 0) }
    $units += @{ Name = '"Part of #4007" accepts it too'; Ok = ((& $eventGaps @('Part of #4007') '90100-90149') -eq 0) }
    $units += @{ Name = 'the same claim without a declared parent is taken'; Ok = ((& $eventGaps @() '90100-90149') -eq 1) }
    $units += @{ Name = 'a claim of another parent is taken'; Ok = ((& $eventGaps @('Parent: #4008') '90100-90149') -eq 1) }
    $units += @{ Name = 'a claim that leaves the parent row is taken'; Ok = ((& $eventGaps @('Parent: #4007') '90980-91029') -eq 1) }
    # The repository's real parent forms.
    $units += @{ Name = 'the linked, bold and plain parent forms are read'; Ok = (((Get-PlanParents @('> **Parent**: [#1244](https://example.test/issues/1244), plan `x`', '**Parent**: #5', 'Part of [#7](https://example.test/issues/7)', '- Parent: #8 and #9')) -join ',') -eq '1244,5,7,8,9') }
    # A sub-plan takes its range from its parent's (and the parent from none of its sub-plans').
    $script:RegistryRanges = @()
    $script:OtherPlanClaims = @([pscustomobject]@{ Plan = 'p-implementation-plan-4007.md'; Issue = '4007'; Parents = @(); Min = 90100; Max = 90149; Line = 1; Existing = $false })
    $units += @{ Name = 'a range claimed by another plan clashes'; Ok = ((& $eventGaps @() '90100-90149') -eq 1) }
    $units += @{ Name = 'the claim of the declared parent plan is not a collision'; Ok = ((& $eventGaps @('Parent: #4007') '90100-90149') -eq 0) }
    $script:OtherPlanClaims = @([pscustomobject]@{ Plan = 'q-implementation-plan-6000.md'; Issue = '6000'; Parents = @('5555'); Min = 90100; Max = 90149; Line = 1; Existing = $false })
    $units += @{ Name = 'the claim of a plan that declares this plan as its parent is not a collision'; Ok = ((& $eventGaps @() '90100-90149') -eq 0) }
    # An existing claim needs the registered row's package named by the plan.
    $script:OtherPlanClaims = @()
    $script:RegistryRanges = @([pscustomobject]@{ Min = 95000; Max = 95999; Owner = '#4007 Encina.Foo'; Status = 'registered'; Source = 'registry page'; Names = @('Encina.Foo') })
    $units += @{ Name = 'an existing claim in a registered row is accepted when the plan names its package'; Ok = ((& $eventGaps @('Package Encina.Foo') '95000-95049 (existing)') -eq 0) }
    $units += @{ Name = 'an existing claim in a registered row of another package is taken'; Ok = ((& $eventGaps @() '95000-95049 (existing)') -eq 1) }
    $units += @{ Name = 'the message of an unnamed existing claim names the row package'; Ok = ((@(Test-PlanEventIds (ConvertTo-PlanLines @('### Event ID Allocation', '', '| Package | Range | Notes |', '|---|---|---|', '| Foo | 95000-95049 (existing) | x |')) 'x-implementation-plan-5555.md') | ForEach-Object { $_.Message }) -match "name that package in the plan: 'Encina.Foo'") }
    # A CamelCase row name is also named by its parts: the package 'Encina.Messaging' plus the feature 'Outbox'.
    $script:RegistryRanges = @([pscustomobject]@{ Min = 95000; Max = 95999; Owner = '#4007 MessagingOutbox (CM-3)'; Status = 'registered'; Source = 'registry page'; Names = @('MessagingOutbox') })
    $units += @{ Name = 'the parts of a row name, a dotted package and a feature, name the row'; Ok = ((& $eventGaps @('Package Encina.Messaging, feature Outbox') '95000-95049 (existing)') -eq 0) }
    $units += @{ Name = 'one part of a row name does not name the row'; Ok = ((& $eventGaps @('Package Encina.Messaging') '95000-95049 (existing)') -eq 1) }
    $script:RegistryRanges = $savedRegistry
    $script:OtherPlanClaims = $savedOthers
    # The marker of the line form counts only right after the range.
    $lineExisting = { param([string]$Line) $c = @(Get-EventIdClaims @($Line)); return ($c.Count -eq 1 -and $c[0].Existing) }
    $units += @{ Name = 'the line form: the marker right after the range marks it'; Ok = (& $lineExisting 'EventId range: 10900-10949 (existing)') }
    $units += @{ Name = 'the line form: the word later on the line does not'; Ok = -not (& $lineExisting 'EventId range: 10900-10949, replaces the existing logger') }
    $units += @{ Name = 'the line form: the word before the range does not'; Ok = -not (& $lineExisting 'EventId range: existing note, new 10900-10949') }
    # The existing marker (F): in the range cell, or as the whole text of a cell, never inside a note.
    $existing = {
        param([string]$Row)
        $c = @(Get-EventIdClaims @('### Event ID Allocation', '| Package | Range | Notes |', '|---|---|---|', $Row))
        return ($c.Count -eq 1 -and $c[0].Existing)
    }
    $units += @{ Name = 'a note that mentions existing does not mark the row existing'; Ok = -not (& $existing '| Foo | 30000-30049 | replaces the existing logger |') }
    $units += @{ Name = 'existing in the range cell marks the row'; Ok = (& $existing '| Foo | 30000-30049 (existing) | x |') }
    $units += @{ Name = 'a cell whose whole text is the marker marks the row'; Ok = (& $existing '| Foo | 30000-30049 | **Existing** |') }
    # Manifest names are compared ordinally (G).
    $manifestName = @(Get-ChildItem -LiteralPath (Join-Path $repoRoot '.github/coverage-manifest') -Filter '*.json' | ForEach-Object { $_.BaseName } | Where-Object { $_ -cmatch '[A-Z]' } | Select-Object -First 1)[0]
    $units += @{ Name = 'a manifest is found by its exact name'; Ok = ($null -ne (Get-Manifest $manifestName)) }
    $units += @{ Name = 'a wrongly cased manifest name is not found, on every system'; Ok = ($null -eq (Get-Manifest $manifestName.ToLowerInvariant())) }
    # Fenced lines of other plans are blanked (H).
    $otherDir = Join-Path $tempDir 'plans'
    [void](New-Item -ItemType Directory -Path $otherDir)
    [IO.File]::WriteAllLines((Join-Path $otherDir 'a-implementation-plan-7001.md'), @('### Event ID Allocation', '', '```', 'EventId range: 99000-99049', '```', '', 'EventId range: 99100-99149'), [Text.UTF8Encoding]::new($false))
    $savedDir = $plansDir
    $script:plansDir = $otherDir
    $script:OtherPlanClaims = $null
    $otherClaims = @(Get-OtherPlanClaims)
    $script:plansDir = $savedDir
    $script:OtherPlanClaims = $savedOthers
    $units += @{ Name = 'a fenced example of another plan is not its claim'; Ok = ($otherClaims.Count -eq 1 -and $otherClaims[0].Min -eq 99100) }
    Remove-Item -LiteralPath $tempDir -Recurse -Force
    foreach ($u in $units) {
        if ($u.Ok) { Write-Output "SELFTEST ok   $($u.Name)" } else { Write-Output "SELFTEST FAIL $($u.Name)"; $bad++ }
    }
    Write-Output "SELFTEST $(if ($bad -eq 0) { 'PASS' } else { "FAIL ($bad)" })"
    $script:Failures = $bad
}

# ---------------------------------------------------------------------------------------------
# Entry point
# ---------------------------------------------------------------------------------------------

# The base ref: -BaseRef when it resolves, else (only when -BaseRef was not given) local main; $null when neither.
function Resolve-BaseRef {
    git -C $repoRoot rev-parse --verify --quiet $BaseRef *> $null
    if ($LASTEXITCODE -eq 0) { return $BaseRef }
    if ($script:BaseRefGiven) { return $null }
    git -C $repoRoot rev-parse --verify --quiet main *> $null
    if ($LASTEXITCODE -eq 0) { return 'main' }
    return $null
}

function Test-ExistsOnRef([string]$Ref, [string]$RepoPath) {
    git -C $repoRoot cat-file -e "${Ref}:${RepoPath}" 2>$null
    return ($LASTEXITCODE -eq 0)
}

function Stop-Usage([string]$Message) {
    [Console]::Error.WriteLine("check-plan: $Message")
    [Console]::Error.WriteLine('usage: check-plan.ps1 (-Path <file> | -Changed | -All | -SelfTest) [-NoExempt] [-Draft] [-AsNew] [-BaseRef <ref>]')
    exit 2
}

$modes = @($PSBoundParameters.ContainsKey('Path'), $Changed.IsPresent, $All.IsPresent, $SelfTest.IsPresent) | Where-Object { $_ }
if ($modes.Count -ne 1) { Stop-Usage 'give exactly one of -Path, -Changed, -All, -SelfTest' }

$script:BaseRefGiven = $PSBoundParameters.ContainsKey('BaseRef')
$repoRoot = (Resolve-Path (Join-Path (Join-Path (Join-Path $PSScriptRoot '..') '..') '..')).Path
$plansDir = Join-Path (Join-Path $repoRoot 'docs') 'plans'

$script:Failures = 0
# Names of the plans the pull request adds (-Changed only); every other mode judges plans as already existing.
$script:AddedPlans = @()
$script:PrTableMissing = $false
if ($SelfTest) {
    Invoke-SelfTest
    exit $(if ($script:Failures -eq 0) { 0 } else { 1 })
}

if ($PSBoundParameters.ContainsKey('Path')) {
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { Stop-Usage "plan file not found: $Path" }
    $files = @((Resolve-Path -LiteralPath $Path).Path)
    # The author's local run must judge a plan the way CI (-Changed) will: one absent from the base ref is new.
    $planLeaf = Split-Path -Leaf $files[0]
    $pathBase = Resolve-BaseRef
    if ($null -eq $pathBase) {
        Write-Output "NOTICE base ref '$BaseRef' not found, so $planLeaf is judged as an existing plan; fetch it (git fetch origin main) or use -AsNew to judge it as new"
    }
    elseif (-not (Test-ExistsOnRef $pathBase "docs/plans/$planLeaf")) {
        $script:AddedPlans = @($planLeaf)
    }
}
elseif ($All) {
    $files = @(Get-ChildItem -LiteralPath $plansDir -Filter '*-implementation-plan-*.md' -File | Sort-Object Name | ForEach-Object { $_.FullName })
}
else {
    $base = Resolve-BaseRef
    if ($null -eq $base) { Stop-Usage "base ref '$BaseRef' not found (fetch it: git fetch origin main)" }
    # New: added (A) or renamed with changes (R below 100); a pure rename (R100) is an existing plan.
    $script:AddedPlans = @(Get-AddedPlanNames @(git -C $repoRoot diff --name-status -M "$base...HEAD" -- docs/plans))
    $names = @(git -C $repoRoot diff --name-only --diff-filter=ACMR "$base...HEAD" -- docs/plans)
    $files = @($names | Where-Object { $_ -match '^docs/plans/[^/]*-implementation-plan-[^/]*\.md$' } |
            ForEach-Object { Join-Path $repoRoot $_ } | Where-Object { Test-Path -LiteralPath $_ })
    if ($files.Count -eq 0) {
        Write-Output "No implementation plan changed against $base."
        exit 0
    }
}

Invoke-PlanFiles $files
exit $(if ($script:Failures -eq 0) { 0 } else { 1 })
