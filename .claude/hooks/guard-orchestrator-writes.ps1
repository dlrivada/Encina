# PreToolUse hook (Write|Edit|NotebookEdit and Bash|PowerShell), wired in the project .claude/settings.json:
# the main session (the orchestrator) does not edit src/ or tests/, in the main checkout or in any worktree;
# it briefs an issue-worker instead (#1181). A rebase conflict in src/ or tests/ is resolved by an
# issue-worker too, briefed through the worker-brief skill.
#
# Exempt: the governed writing agents, told apart by the hook input's agent_type (issue-worker,
# mechanical-fixer, docs-writer), which carry their own frontmatter hooks. Every other caller is treated like
# the main session: the main session itself (no agent_id) and any other subagent it spawns (general-purpose,
# Plan, claude, ...), so the orchestrator cannot route an edit through an ungoverned agent. Everything outside
# src/** and tests/** stays allowed (specifications, plans, .claude, memory, scratch files, git operations
# that do not write those folders).
#
# Denied:
#   - a Write/Edit/NotebookEdit whose path resolves under <checkout>/src/ or <checkout>/tests/, where
#     <checkout> is the main checkout or a worktree under .claude\worktrees\;
#   - a shell write whose target resolves there (the write detection of _write-targets.ps1, shared with
#     block-main-checkout-writes.ps1, including Invoke-WebRequest/Invoke-RestMethod -OutFile and
#     Start-Process -RedirectStandardOutput/-RedirectStandardError), and an Expand-Archive whose destination is
#     there or is the root of a checkout;
#   - `git checkout [<rev>] -- <paths>` / `git checkout <rev> <paths>` and `git restore` (other than --staged
#     alone) whose pathspecs resolve there or to a checkout root;
#   - `git apply` / `git am` whose patch names a file there, or whose patch cannot be read (stdin, a variable);
#   - `dotnet run <file>.cs` / `dotnet run --file <file>.cs` / `pwsh`/`powershell -File <file>.ps1`: the hook
#     reads the named script's own text. A .ps1 is judged by its write targets (#2892,
#     Test-ScriptWritesAreSafe in _write-targets.ps1: Set-Content, Add-Content, Out-File, New-Item, Copy-Item,
#     redirections, [IO.File]:: and StreamWriter calls, resolved through the script's literal variables,
#     Join-Path, concatenation and the literal arguments of its own functions): it is denied when a target
#     resolves under src/ or tests/ (a relative target with a src or tests segment counts), and when it both
#     references src/ or tests/ in its text and writes files that the analysis cannot show to be elsewhere
#     (an unresolved target, a command or call it does not know, a nested launch). An unresolved target (for
#     example one bound to a script parameter) takes the literal the launching command passes that parameter
#     (`-Sp 'D:\x'`, #3896) and is judged by it; one it cannot read is also denied when the launching command (script path removed)
#     names src/ or tests/, or the launching cwd is under them. An unresolved target with NO such mention in the
#     script, the command or the cwd is ALLOWED, and so is any other construct the analysis cannot finish when
#     the text has no src/tests word: the gate does not fail closed for them. Open evasions (follow-up B1, B3,
#     B4): a wildcard in a parent segment (`[s]rc\...`), a target longer than 8192 characters built without a
#     literal src/tests word (unresolved and allowed; the value cap SwEval extends to -f, Join-Path, Combine and
#     .Replace the exposure SwCross already had), targets built in the launching command from 's'+'rc',
#     splatting, an environment variable, a cwd that is a junction to src/ (GetFullPath does not resolve reparse
#     points), computed command names and nested launches (Invoke-Expression with a computed argument, robocopy,
#     xcopy, mklink and junction/symlink creation are denied outright, see below, #3237). A mention of
#     src/ or tests/ in a string, comment or here-string is never a target by itself. Any other script (`dotnet run <file>.cs`)
#     is denied when it both references src/ or tests/ and contains a file-write API
#     (Test-ScriptHasWriteApi/Test-ScriptReferencesPath), so a throwaway
#     probe script or `gh` stub outside src/ and tests/ runs freely (a relative path resolves against the
#     payload cwd or a prior Set-Location; a payload without cwd uses the hook process's directory when it is
#     inside a checkout, else CLAUDE_PROJECT_DIR, #3281; call-operator and quoted paths count). A script that the same
#     command creates or overwrites is trusted only when every write to it is a literal in the command text: a
#     quoted or here-string -Value/-InputObject of Set-Content/Add-Content/Out-File/Tee-Object/New-Item, a
#     literal piped into them, or `'literal' > file`. Every literal such a command writes must not reference
#     src/ or tests/ or launch another script, and the old text of an existing script is judged like any
#     script text. Every other way of creating it (git or native output, a download, a copy, a file read, a
#     variable or a subexpression, a wildcard target) is denied, naming the creating statement, and so is any
#     other statement the hook cannot name while a script is created (a rename, a copy, a .NET call; #1854).
#     A script path the hook cannot resolve, a script that does not exist and is not created by the same
#     command, and one that exists but cannot be read are denied, since they cannot rule out a write there; a
#     `& $variable` launch counts as unresolvable only when the same command writes a file. The message names
#     the path tried, the raw argument and the base directory (#1181; this only partially closes the gap,
#     since it is a text heuristic, not an execution of the script).
#     A read-only reviewer (adversarial-reviewer, pr-reviewer, docs-reviewer, ci-diagnoser) that launches a script
#     by a literal absolute path under the temp folder (a copy of the pull request under review in the session
#     scratchpad; outside the main checkout and every worktree, not created by the command, launching cwd not under
#     src/ or tests/, text naming no checkout path with a src/tests segment) is judged by its resolved write
#     targets only: the text-mention denials (unresolved target, unfinished analysis, write API next to a src/tests
#     word) are skipped for it (#5518, `$relaxed`). A write that resolves under src/ or tests/ is still denied. This
#     holds for a .ps1 only (a .cs has no analysis: it keeps the text rule), needs a plain launching command
#     (Test-ReviewerCommandPlain) and a cwd outside every checkout, and never applies to a script that changes the
#     environment; a launching command that names src/ or tests/ next to a script that can write is denied.
#     Exempt: a script matching Test-ScriptIsSanctioned (_write-targets.ps1), unless the command writes it:
#     the pipeline's own tooling (.claude/hooks/tests/Test-Hooks.ps1, tools/ai/audit/*.ps1, tools/ai/*.ps1,
#     .github/scripts/*.cs), which the orchestrator runs by design and which legitimately mentions src/ or
#     tests/ in template guidance or search regexes while writing only under artifacts/ or its own temp
#     workspace (#1368, #1380).
#     Also exempt, by command shape as well as by path: the routine runs of tools/ai/priority/score-issues.ps1
#     that pass no parameter able to redirect its writes (Test-RoutineScoreRun in _write-targets.ps1, #4001).
#   - the evasion constructs no repository script uses (#3237, maintainer decision 2026-11-05), in the command and
#     in the text of a .ps1 the hook reads (only the body of .claude/hooks/tests/Test-Hooks.ps1, resolved to its real
#     path in the repository, is exempt: it creates a junction in its #2234 test; the command line never is):
#     Invoke-Expression/iex with an argument that is not a
#     quoted literal, robocopy, xcopy, mklink, and New-Item -ItemType Junction|SymbolicLink. They are matched as
#     commands (aliases, case, `.exe`, a path, `& 'robocopy'`, `cmd /c mklink`, wrappers), never as words in a
#     string, comment, commit message, gh body or Select-String pattern; iex with a quoted literal stays allowed.
#     The message says what to do instead. This guard is a guardrail against workflow mistakes, not a fail-closed
#     gate: `& $var` and computed git arguments stay allowed, and nothing beyond this list is denied.
# The commands of a `pwsh -Command` / `bash -c` wrapper are analysed like the others.
# A relative script path whose launching base is unknown (an earlier `Set-Location $var`) is resolved against the
# checkout root of the payload cwd (#3600) and judged on its text, but never sanctioned by path, with its relative
# write targets left unresolved; it is not tried when the command writes a file whose target is unresolved. The
# base is a guess: the shell may run another file of that name (open evasion, same family as the others above).
# A relative write target is resolved against the known working directory before it is judged (#3242); the
# src/tests segment rule applies only to a target with no known base.
# Not seen: targets that depend on a variable, deletions, and writes by other programs (dotnet run of a script
# that is not itself a bare or `--file` .cs argument, compiled tools, ...).
# Exit code 2 blocks the call and shows stderr to Claude; any failure of the hook itself allows the call
# (fail open).

$ErrorActionPreference = 'Stop'

try {
    . (Join-Path $PSScriptRoot '_command-text.ps1')
    . (Join-Path $PSScriptRoot '_repo-paths.ps1')
    . (Join-Path $PSScriptRoot '_write-targets.ps1')

    . (Join-Path $PSScriptRoot '_read-payload.ps1')
    $payload = Read-HookStdin | ConvertFrom-Json
    # agent_id/agent_type: present (agent_type names the caller) for a subagent's own tool call, absent for the
    # main session's (https://code.claude.com/docs/en/hooks.md, https://code.claude.com/docs/en/sub-agents.md).
    $governed = @('issue-worker', 'mechanical-fixer', 'docs-writer')
    if (-not [string]::IsNullOrWhiteSpace([string]$payload.agent_id) -and $governed -ccontains [string]$payload.agent_type) { exit 0 }
    $who = if ([string]::IsNullOrWhiteSpace([string]$payload.agent_id)) { 'The orchestrator' } else { "A $([string]$payload.agent_type) subagent (not a governed writing agent)" }

    # #5518: the read-only reviewers run the self-test of the pull request under review from a copy outside every
    # checkout (the reviewer rules ask for that), so the guesses of the script analysis do not apply to a script
    # they launch from there (see $relaxed below).
    $readOnlyReviewers = @('adversarial-reviewer', 'pr-reviewer', 'docs-reviewer', 'ci-diagnoser')
    $isReviewer = -not [string]::IsNullOrWhiteSpace([string]$payload.agent_id) -and $readOnlyReviewers -ccontains [string]$payload.agent_type
    # A script that changes the environment: SetEnvironmentVariable, an assignment to $env:X or ${env:X}, and the
    # item and content cmdlets given an env: path (Set-Item, Set-Content, Add-Content, New-Item, Set-ItemProperty, ...).
    # The temp folder and every $env: value are read from the hook's own environment, so such a script is not analysable.
    $script:EnvChangePattern = '(?i)SetEnvironmentVariable|\$\{?env:\w+\}?\s*[-+*/.]?=|\b(Set-Item|si|New-Item|ni|Set-Variable|sv|New-Variable|nv|Set-Content|sc|Add-Content|ac|Set-ItemProperty|sp|New-ItemProperty|Clear-Item|cli|Rename-Item|rni|Copy-Item|cpi|Move-Item|mi)\b[^\r\n]*\benv:'

    $projectDir = [string]$env:CLAUDE_PROJECT_DIR
    if ([string]::IsNullOrWhiteSpace($projectDir)) { exit 0 }
    $layout = Get-RepoLayout $projectDir
    if ($null -eq $layout) { exit 0 }

    # #5518: the directory a launched script runs in is known and outside the main checkout and every worktree: the
    # base the launching command tracked (a `Set-Location` to a literal folder that exists), else, when the command
    # changes directory by no literal folder, nothing is known and this is false; with no directory change the
    # payload cwd (and the fallback cwd) must be outside every checkout.
    function Test-ReviewerCwdOutsideCheckouts($Script) {
        $outside = { param([string]$Dir) $full = Get-FullPath $Dir $null; return ($null -ne $full -and $null -eq (Get-RepoLocation $full $layout)) }
        # The base the tracker knows is trusted only when the whole command is plain (below): any other way to change
        # the directory (-WorkingDirectory, iex, an alias, `& $var`, a pipe into Set-Location, .NET calls) is not tracked.
        if (-not (Test-ReviewerCommandPlain)) { return $false }
        if (-not [string]::IsNullOrWhiteSpace([string]$Script.Base)) { return (& $outside ([string]$Script.Base)) }
        if ($command -match '(?i)(?<![\w.-])(set-location|sl|cd|chdir|push-location|pushd|pop-location|popd)(?![\w.-])') { return $false }
        return ((& $outside $cwd) -and (& $outside $scriptCwd))
    }

    # #5518 (review): an allowlist of the statements a reviewer's scratchpad launch may consist of: a directory change
    # to a literal folder (Set-Location, cd, sl, chdir, pushd, Push-Location, never fed by a pipe), a `pwsh`/`powershell
    # -File` or `dotnet run` launch without -WorkingDirectory, and output trimming (Select-Object, Out-String, Out-Null).
    # No word of any statement may be a variable or a subexpression. Anything else (an alias, `iex`, `& $x`, a
    # variable assignment, Invoke-Command, a .NET call) can change the directory the tracker does not see.
    function Test-ReviewerCommandPlain {
        try {
            $count = 0
            foreach ($tokens in (Split-CommandStatements -Text $command -Bash:($tool -eq 'Bash'))) {
                $k = Resolve-Executable $tokens
                if ($k -lt 0) { return $false }
                $count++
                foreach ($t in $tokens) { if ($t.Dynamic -or $t.Subexpression) { return $false } }
                $name = ([string]$tokens[$k].Value).Replace('\', '/').Split('/')[-1].ToLowerInvariant() -replace '\.exe$', ''
                if ($name -in 'set-location', 'cd', 'sl', 'chdir', 'push-location', 'pushd') { if ($null -ne $tokens[0].PipeSource) { return $false }; continue }
                if ($name -in 'pwsh', 'powershell', 'dotnet') {
                    # pwsh takes any unambiguous prefix of a host option: -wo, -work, ... -WorkingDirectory; -c, -co ... -Command;
                    # -ec, -en ... -EncodedCommand; -cwa ... -CommandWithArgs. All of them are refused, quoted or not.
                    foreach ($t in $tokens) {
                        $v = [string]$t.Value
                        if (-not $v.StartsWith('-') -or $v.Length -lt 2) { continue }
                        $opt = ($v.TrimStart('-') -split ':', 2)[0].ToLowerInvariant()
                        if ($opt.Length -eq 0) { continue }
                        $isWd = $opt -eq 'wd' -or ($opt.Length -ge 2 -and 'workingdirectory'.StartsWith($opt))
                        $isCmd = $name -ne 'dotnet' -and ('command'.StartsWith($opt) -or 'commandwithargs'.StartsWith($opt) -or 'encodedcommand'.StartsWith($opt) -or $opt -eq 'ec' -or $opt -eq 'cwa')
                        if ($isWd -or $isCmd) { return $false }
                    }
                    continue
                }
                if ($name -in 'select-object', 'select', 'out-string', 'out-null') { continue }
                return $false
            }
            return ($count -gt 0 -and $count -le 6)
        }
        catch { return $false }
    }

    # #5518: true when the text names the root of the main checkout or of a registered worktree (`D:\repo`,
    # `D:\\repo\\src`, `D:/repo/.claude/worktrees/w`): such a script is judged by the full rules even from the
    # scratchpad. A path built at run time or an 8.3 spelling is not seen.
    function Test-NamesGuardedCheckoutPath([string]$Text) {
        if ([string]::IsNullOrEmpty($Text)) { return $false }
        $roots = @($layout.MainRoot) + @(Get-RegisteredWorktrees $layout.MainRoot)
        foreach ($root in $roots) {
            $segments = @(([string]$root) -split '[\\/]+' | Where-Object { $_ })
            if ($segments.Count -eq 0) { continue }
            $lead = if (([string]$root).StartsWith('/') -or ([string]$root).StartsWith('\')) { '[\\/]+' } else { '' }
            $pattern = '(?i)' + $lead + (($segments | ForEach-Object { [regex]::Escape($_) }) -join '[\\/]+') + '(?![\w-])'
            try { if ([regex]::IsMatch($Text, $pattern, [System.Text.RegularExpressions.RegexOptions]::None, [TimeSpan]::FromSeconds(2))) { return $true } } catch { return $true }
        }
        return $false
    }

    function Test-Guarded([string]$Full, [bool]$CheckoutRoot = $false) {
        if ([string]::IsNullOrEmpty($Full)) { return $false }
        $location = Get-RepoLocation $Full $layout
        if ($null -eq $location) { return $false }
        return $location.Relative -match '^(src|tests)(/|$)' -or ($CheckoutRoot -and $location.Relative -eq '')
    }

    function Write-Block([string]$What) {
        [Console]::Error.WriteLine("Blocked: $who does not edit src/ or tests/; brief an issue-worker (worker-brief skill), which also resolves rebase conflicts there. $What (#1181; .claude/agents/README.md, Delegation).")
        exit 2
    }

    # #3237 (maintainer decision 2026-11-05, option c): the evasion constructs no repository script uses are denied
    # outright, whatever the text names, because each hides what it writes from this hook: Invoke-Expression/iex
    # with an argument that is not a quoted literal, robocopy, xcopy, mklink, and junction or symlink creation
    # (New-Item -ItemType Junction|SymbolicLink|SymLink; -Type and any -It... abbreviation count). Everything else
    # stays allow-on-Unknown (`& $var`, computed git arguments, ...): the guard is a guardrail against workflow
    # mistakes, not a fail-closed gate. The same words in a string, a comment, a commit message, a gh body or a
    # Select-String pattern are arguments, not commands, so they stay allowed; so does iex with a quoted literal.
    # The command is read through the statement tokenizer (aliases, case, `.exe`, a path, `& 'robocopy'`, `cmd /c
    # mklink` and `pwsh -Command`/`bash -c` wrappers); the text of a launched .ps1 is read through the PowerShell
    # parser. An `Items` entry is @{ V = text; Param = a -name; Dynamic = not a literal }.
    function New-EvasionFinding([string]$What, [string]$Instead) {
        return [pscustomobject]@{ What = $What; Instead = $Instead }
    }

    # The program name of a command word, lower case: the file name without an executable extension. A word with
    # any other extension (`mklink.ps1`, `robocopy.log`) is a file, not the native tool, and gives ''.
    function Get-EvasionProgramName([string]$Value) {
        if ([string]::IsNullOrWhiteSpace($Value)) { return '' }
        $leaf = $Value.Replace('\', '/').Split('/')[-1]
        $m = [regex]::Match($leaf, '^(?<n>.+?)(?:\.(?<e>[^.]+))?$')
        if ($m.Groups['e'].Success -and $m.Groups['e'].Value -notin 'exe', 'com', 'cmd', 'bat') { return '' }
        return $m.Groups['n'].Value.ToLowerInvariant()
    }

    function Get-EvasionFinding([string]$Name, $Items, [string]$Pipe) {
        $Name = $Name.ToLowerInvariant()
        $Items = @($Items)
        $copyInstead = 'copy with Copy-Item and literal paths (or let git do it), which the hook can read'
        $linkInstead = 'do not create links: copy the files, or pass the real path (a git worktree needs no junction)'
        if ($Name -in 'robocopy', 'xcopy') { return New-EvasionFinding $Name $copyInstead }
        if ($Name -eq 'mklink') { return New-EvasionFinding 'mklink' $linkInstead }

        if ($Name -eq 'cmd') {
            $at = -1
            for ($i = 0; $i -lt $Items.Count; $i++) { if (-not $Items[$i].Param -and $Items[$i].V -match '^(?i)/{1,2}[ckr]$') { $at = $i; break } }
            if ($at -ge 0) {
                $rest = (@($Items | Select-Object -Skip ($at + 1) | ForEach-Object { $_.V }) -join ' ')
                $m = [regex]::Match($rest, '(?i)(?:^|[&|(])\s*(?:@|call\s+|start(?:\s+/\w+)*\s+)?["'']?(?:[^\s&|()"'']*[\\/])?(?<n>mklink|robocopy|xcopy)(?:\.exe)?(?=["'']?(?:\s|$|[&|)]))')
                if ($m.Success) { return New-EvasionFinding "cmd /c $($m.Groups['n'].Value.ToLowerInvariant())" $(if ($m.Groups['n'].Value -ieq 'mklink') { $linkInstead } else { $copyInstead }) }
            }
            return $null
        }

        if ($Name -in 'start-process', 'saps', 'start') {
            $target = $null
            for ($i = 0; $i -lt $Items.Count -and $null -eq $target; $i++) {
                $it = $Items[$i]
                if ($it.Param) {
                    $p = $it.V.Substring(1).ToLowerInvariant()
                    if ($p.Length -ge 1 -and 'filepath'.StartsWith($p) -and $i + 1 -lt $Items.Count -and -not $Items[$i + 1].Param) { $target = $Items[$i + 1] }
                    continue
                }
                if ($i -eq 0 -or -not $Items[$i - 1].Param -or $Items[$i - 1].V -match '^(?i)-(wait|nonewwindow|passthru|usenewenvironment|loaduserprofile)$') { $target = $it }
            }
            if ($null -ne $target -and -not $target.Dynamic) {
                $n = Get-EvasionProgramName $target.V
                if ($n -eq 'cmd') {
                    # `Start-Process cmd -ArgumentList "/c","robocopy a b"`: the arguments are a cmd command line.
                    for ($i = 0; $i -lt $Items.Count; $i++) {
                        if (-not $Items[$i].Param -or $i + 1 -ge $Items.Count) { continue }
                        $p = $Items[$i].V.Substring(1).ToLowerInvariant()
                        if ($p.Length -ge 1 -and 'argumentlist'.StartsWith($p)) {
                            $words = @($Items[$i + 1].V -split '[,\s]+' | Where-Object { $_ } | ForEach-Object { @{ V = $_; Param = $false; Dynamic = $false } })
                            $inner = Get-EvasionFinding 'cmd' $words 'none'
                            if ($null -ne $inner) { return New-EvasionFinding "Start-Process $($inner.What)" $inner.Instead }
                        }
                    }
                }
                if ($n -in 'robocopy', 'xcopy') { return New-EvasionFinding "Start-Process $n" $copyInstead }
                if ($n -eq 'mklink') { return New-EvasionFinding 'Start-Process mklink' $linkInstead }
            }
            return $null
        }

        if ($Name -in 'new-item', 'ni') {
            for ($i = 0; $i -lt $Items.Count; $i++) {
                if (-not $Items[$i].Param) { continue }
                $p = $Items[$i].V.Substring(1).ToLowerInvariant()
                if (-not (($p.Length -ge 1 -and 'itemtype'.StartsWith($p)) -or ($p.Length -ge 2 -and 'type'.StartsWith($p)))) { continue }
                if ($i + 1 -lt $Items.Count -and -not $Items[$i + 1].Param -and -not $Items[$i + 1].Dynamic -and $Items[$i + 1].V -match '^(?i)(junction|symboliclink|symlink)$') {
                    return New-EvasionFinding "New-Item -ItemType $($Items[$i + 1].V)" $linkInstead
                }
            }
            return $null
        }

        if ($Name -in 'invoke-expression', 'iex') {
            $command = $null
            for ($i = 0; $i -lt $Items.Count -and $null -eq $command; $i++) {
                $it = $Items[$i]
                if ($it.Param) {
                    $p = $it.V.Substring(1).ToLowerInvariant()
                    if ($p.Length -ge 1 -and 'command'.StartsWith($p)) { if ($i + 1 -lt $Items.Count -and -not $Items[$i + 1].Param) { $command = $Items[$i + 1] }; break }
                    if ($p -match '^(ea|erroraction|wa|warningaction|ia|informationaction|infa|ev|errorvariable|wv|warningvariable|iv|informationvariable|ov|outvariable|ob|outbuffer|pv|pipelinevariable)$') { $i++ }
                    continue
                }
                $command = $it
            }
            $computed = if ($null -ne $command) { [bool]$command.Dynamic } else { $Pipe -eq 'computed' }
            if ($computed) { return New-EvasionFinding "$Name with an argument that is not a quoted literal" 'run the command directly, or write it to a script file and run it with pwsh -File so the hook can read it (iex with a quoted literal stays allowed)' }
        }
        return $null
    }

    # The finding of a command text (PowerShell or Bash tool), through the statement tokenizer; $null when none.
    function Find-CommandEvasion([string]$Text, [bool]$Bash) {
        # A Bash here-document body is data (a commit message, a gh body), not statements: drop it before reading.
        if ($Bash -and $Text.Contains('<<')) {
            $Text = [regex]::Replace($Text, '(?s)(<<-?\s*([''"]?)(?<tag>\w+)\2[^\r\n]*\r?\n).*?\r?\n[ \t]*\k<tag>[ \t]*(?=\r?\n|$|\))', '$1')
        }
        foreach ($tokens in (Split-CommandStatements -Text $Text -Bash:$Bash)) {
            $k = Resolve-Executable $tokens
            if ($k -lt 0) { continue }
            if ($tokens[$k].Dynamic -and -not ($tokens[$k].Subexpression -and $tokens[$k].Value -match '^(?i)(iex|invoke-expression)[^\w\-]')) { continue }
            $statementBash = [bool]$tokens[0].Bash
            # A quoted word that starts a PowerShell statement is a string expression, not a program.
            if ($k -eq 0 -and $tokens[0].Quoted -and -not $statementBash) { continue }
            $name = Get-EvasionProgramName $tokens[$k].Value
            # `&robocopy a b`: the call operator glued to the name reads as one word.
            if (-not $tokens[$k].Quoted -and $tokens[$k].Value -match '^&[^&]') { $name = Get-EvasionProgramName $tokens[$k].Value.Substring(1) }
            $items = [System.Collections.Generic.List[object]]::new()
            # `iex($x)` / `Invoke-Expression($x)` reads as one word: the name, then a parenthesised argument.
            $glued = if ($tokens[$k].Quoted) { $null } else { [regex]::Match($tokens[$k].Value, '^(?i)(?<n>iex|invoke-expression)(?<a>[^\w\-].*)$') }
            if ($null -ne $glued -and $glued.Success -and $tokens[$k].Subexpression) {
                # The tokenizer drops the parentheses: `iex($x)` reads `iex$x`, `iex('a')` reads `iex'a'`.
                $name = $glued.Groups['n'].Value.ToLowerInvariant()
                $items.Add(@{ V = $glued.Groups['a'].Value; Param = $false; Dynamic = ($glued.Groups['a'].Value -notmatch '^(''[^'']*''|"[^"$`]*")$') })
            }
            if ($statementBash -and $name -in 'iex', 'invoke-expression', 'new-item', 'ni', 'start-process', 'saps', 'start') { continue }
            for ($i = $k + 1; $i -lt $tokens.Count; $i++) {
                $t = $tokens[$i]
                $named = if ($t.Quoted) { $null } else { [regex]::Match($t.Value, '^-(?<n>[A-Za-z]\w*)(?::(?<v>.*))?$') }
                if ($null -ne $named -and $named.Success) {
                    $items.Add(@{ V = "-$($named.Groups['n'].Value)"; Param = $true; Dynamic = $false })
                    if ($named.Groups['v'].Success -and $named.Groups['v'].Value.Length -gt 0) { $items.Add(@{ V = $named.Groups['v'].Value; Param = $false; Dynamic = ($t.Dynamic -or $t.Subexpression) }) }
                }
                else { $items.Add(@{ V = [string]$t.Value; Param = $false; Dynamic = [bool]($t.Dynamic -or $t.Subexpression) }) }
            }
            $pipe = 'none'
            $source = $tokens[0].PipeSource
            if ($null -ne $source) { $pipe = if ($source.Count -eq 1 -and $source[0].Literal -and $null -eq $source[0].PipeSource) { 'literal' } else { 'computed' } }
            $finding = Get-EvasionFinding $name $items $pipe
            if ($null -ne $finding) { return $finding }
        }
        return $null
    }

    # The finding of a script's text, through the PowerShell parser (a string or a comment is never a command);
    # a wrapper such as `pwsh -Command '...'` inside the script is read through the tokenizer. $null when none.
    function Find-ScriptEvasion([string]$Text) {
        if ([string]::IsNullOrWhiteSpace($Text) -or $Text.Length -gt 4000000) { return $null }
        $errors = $null
        $root = [System.Management.Automation.Language.Parser]::ParseInput($Text, [ref]$null, [ref]$errors)
        if ($null -eq $root) { return $null }
        $isConstant = {
            param($Ast)
            $Ast -is [System.Management.Automation.Language.StringConstantExpressionAst] -or
            ($Ast -is [System.Management.Automation.Language.ExpandableStringExpressionAst] -and $Ast.NestedExpressions.Count -eq 0)
        }
        foreach ($c in @($root.FindAll({ param($a) $a -is [System.Management.Automation.Language.CommandAst] }, $true))) {
            $commandName = [string]$c.GetCommandName()
            if ([string]::IsNullOrEmpty($commandName)) { continue }
            $name = Get-EvasionProgramName $commandName
            $items = [System.Collections.Generic.List[object]]::new()
            foreach ($e in @($c.CommandElements | Select-Object -Skip 1)) {
                if ($e -is [System.Management.Automation.Language.CommandParameterAst]) {
                    $items.Add(@{ V = "-$($e.ParameterName)"; Param = $true; Dynamic = $false })
                    if ($null -ne $e.Argument) { $items.Add(@{ V = [string]$e.Argument.Extent.Text; Param = $false; Dynamic = -not (& $isConstant $e.Argument) }) }
                }
                elseif ($e -is [System.Management.Automation.Language.RedirectionAst]) { continue }
                elseif (& $isConstant $e) { $items.Add(@{ V = [string]$e.Value; Param = $false; Dynamic = $false }) }
                else { $items.Add(@{ V = [string]$e.Extent.Text; Param = $false; Dynamic = $true }) }
            }
            $pipe = 'none'
            if ($c.Parent -is [System.Management.Automation.Language.PipelineAst]) {
                $elements = @($c.Parent.PipelineElements)
                $at = [array]::IndexOf($elements, $c)
                if ($at -ge 1) {
                    $pipe = 'computed'
                    if ($at -eq 1 -and $elements[0] -is [System.Management.Automation.Language.CommandExpressionAst] -and (& $isConstant $elements[0].Expression)) { $pipe = 'literal' }
                }
            }
            $finding = Get-EvasionFinding $name $items $pipe
            if ($null -ne $finding) { return $finding }
            if ($name -in 'pwsh', 'powershell', 'pwsh-preview', 'bash', 'sh', 'zsh', 'dash') {
                try { $finding = Find-CommandEvasion $c.Extent.Text $false } catch { $finding = $null }
                if ($null -ne $finding) { return $finding }
            }
        }
        return $null
    }

    function Write-EvasionBlock($Finding, [string]$Where = '') {
        [Console]::Error.WriteLine("Blocked: $who used $($Finding.What)$Where, which this guard denies for every caller it governs (#3237, maintainer decision 2026-11-05): it hides what it writes from the hook, which reads the command text. Instead: $($Finding.Instead). A guardrail against workflow mistakes, not a security boundary; .claude/agents/README.md, guard-orchestrator-writes.")
        exit 2
    }

    # #2009: the literal string variables of a PowerShell command, for a script path such as `"$wt\probe.ps1"`.
    # A variable counts only when the command assigns it exactly once, with `=`, at its top level (not inside an
    # if, loop, try or script block), to a quoted literal without variables, before any other mention of it, and
    # no rebinding form the hook knows applies (every other command is outside the launcher allowlist below;
    # also foreach or parameter variable, [ref], ++/--, -OutVariable family, multi or member assignment). The
    # guard is an allowlist heuristic, not a proof: it cannot see inside a program the command runs. Returns the table
    # (name -> value) and the argument texts of every command in the call (a script path counts only when it is
    # a command argument itself, not text inside a string a wrapper such as `pwsh -Command '...'` runs later).
    # Any parse problem gives an empty table: the script stays unresolved and is denied as before.
    function Get-LiteralVariableTable([string]$Command) {
        $table = [pscustomobject]@{ Variables = @{}; Arguments = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal) }
        try {
            $parseErrors = $null
            $root = [System.Management.Automation.Language.Parser]::ParseInput($Command, [ref]$null, [ref]$parseErrors)
            if ($null -eq $root -or $parseErrors.Count -gt 0) { return $table }

            function Get-VariableKey($VariableAst) {
                $key = ([string]$VariableAst.VariablePath.UserPath) -replace '^(?i)(script|global|local|private):', ''
                if ($key.Contains(':') -or $key -eq '') { return $null }
                return $key.ToLowerInvariant()
            }

            # An allowlist, not a denylist of rebinding forms (Set-Item variable:, Tee-Object -Variable, a .NET
            # call, ... are endless): every command of the call must be a launcher, a directory change or an
            # output command, and no .NET method call or dot-sourcing may appear. Anything else leaves the
            # table empty and the script path unresolved.
            $commands = @($root.FindAll({ param($a) $a -is [System.Management.Automation.Language.CommandAst] }, $true))
            $allowedNames = 'pwsh', 'powershell', 'pwsh-preview', 'dotnet', 'set-location', 'cd', 'sl', 'chdir', 'push-location', 'pushd', 'pop-location', 'popd', 'write-output', 'write-host', 'echo', 'test-path'
            foreach ($c in $commands) {
                if ($c.InvocationOperator -eq [System.Management.Automation.Language.TokenKind]::Dot) { return $table }
                # A dynamic command name (`& $p`, `& "$wt\x.ps1"`) has no name: it is the launcher.
                $commandName = [string]$c.GetCommandName()
                # A script named literally (`& 'C:\x\a.ps1'`) is not exempt: it runs before the launch and could set
                # `$global:wt`. The launch itself is `& $p` or `& "$wt\x.ps1"` (no static name).
                if ($commandName -ne '' -and $commandName -notin $allowedNames) { return $table }
            }
            if (@($root.FindAll({ param($a) $a -is [System.Management.Automation.Language.InvokeMemberExpressionAst] }, $true)).Count -gt 0) { return $table }

            $occurrences = @{}
            foreach ($v in @($root.FindAll({ param($a) $a -is [System.Management.Automation.Language.VariableExpressionAst] }, $true))) {
                $key = Get-VariableKey $v
                if ($null -eq $key) { continue }
                if (-not $occurrences.ContainsKey($key)) { $occurrences[$key] = [System.Collections.Generic.List[object]]::new() }
                $occurrences[$key].Add($v)
            }

            $tainted = [System.Collections.Generic.HashSet[string]]::new()
            function Add-Taint($Ast) {
                if ($null -eq $Ast) { return }
                foreach ($v in @($Ast.FindAll({ param($a) $a -is [System.Management.Automation.Language.VariableExpressionAst] }, $true))) {
                    $k = Get-VariableKey $v
                    if ($null -ne $k) { [void]$tainted.Add($k) }
                }
            }
            $assignments = [System.Collections.Generic.List[object]]::new()
            foreach ($a in @($root.FindAll({ param($x) $x -is [System.Management.Automation.Language.AssignmentStatementAst] }, $true))) {
                $left = $a.Left
                while ($left -is [System.Management.Automation.Language.ConvertExpressionAst]) { $left = $left.Child }
                if ($left -is [System.Management.Automation.Language.VariableExpressionAst]) {
                    $key = Get-VariableKey $left
                    if ($null -eq $key) { continue }
                    $assignments.Add([pscustomobject]@{ Key = $key; Statement = $a; Variable = $left })
                }
                else { Add-Taint $a.Left }
            }
            foreach ($f in @($root.FindAll({ param($x) $x -is [System.Management.Automation.Language.ForEachStatementAst] }, $true))) { Add-Taint $f.Variable }
            foreach ($p in @($root.FindAll({ param($x) $x -is [System.Management.Automation.Language.ParameterAst] }, $true))) { Add-Taint $p.Name }
            foreach ($u in @($root.FindAll({ param($x) $x -is [System.Management.Automation.Language.UnaryExpressionAst] -and $x.TokenKind -in 'PlusPlus', 'MinusMinus', 'PostfixPlusPlus', 'PostfixMinusMinus' }, $true))) { Add-Taint $u.Child }
            foreach ($r in @($root.FindAll({ param($x) $x -is [System.Management.Automation.Language.ConvertExpressionAst] -and $x.StaticType -eq [ref] }, $true))) { Add-Taint $r.Child }
            foreach ($c in $commands) {
                # -OutVariable / -ErrorVariable / ... bind the variable named by the next argument.
                for ($i = 0; $i -lt $c.CommandElements.Count; $i++) {
                    $e = $c.CommandElements[$i]
                    if ($e -is [System.Management.Automation.Language.CommandParameterAst] -and $e.ParameterName -match '^(ov|ev|wv|iv|pv|outv|errorv|warningv|informationv|pipelinev)') {
                        if ($null -ne $e.Argument) { Add-Taint $e.Argument; [void]$tainted.Add(([string]$e.Argument.Extent.Text).Trim('''"').ToLowerInvariant()) }
                        elseif ($i + 1 -lt $c.CommandElements.Count) { [void]$tainted.Add(([string]$c.CommandElements[$i + 1].Extent.Text).Trim('''"').ToLowerInvariant()) }
                    }
                }
            }

            foreach ($group in ($assignments | Group-Object Key)) {
                if ($group.Count -ne 1 -or $tainted.Contains($group.Name)) { continue }
                $entry = $group.Group[0]
                $statement = $entry.Statement
                if ($statement.Operator -ne [System.Management.Automation.Language.TokenKind]::Equals) { continue }
                if ($statement.Parent -isnot [System.Management.Automation.Language.NamedBlockAst] -or $statement.Parent.Parent -ne $root) { continue }
                $expression = if ($statement.Right -is [System.Management.Automation.Language.CommandExpressionAst]) { $statement.Right.Expression } else { $null }
                if ($expression -isnot [System.Management.Automation.Language.StringConstantExpressionAst] -or [string]::IsNullOrEmpty($expression.Value)) { continue }
                $first = $occurrences[$group.Name] | Sort-Object { $_.Extent.StartOffset } | Select-Object -First 1
                if ($first -ne $entry.Variable) { continue }
                $table.Variables[$group.Name] = [string]$expression.Value
            }

            foreach ($c in $commands) {
                foreach ($e in $c.CommandElements) {
                    [void]$table.Arguments.Add([string]$e.Extent.Text)
                    if ($e -is [System.Management.Automation.Language.StringConstantExpressionAst] -or $e -is [System.Management.Automation.Language.ExpandableStringExpressionAst]) { [void]$table.Arguments.Add([string]$e.Value) }
                }
            }
        }
        catch { $table.Variables.Clear() }
        return $table
    }

    # The absolute path of a script launched through variables whose value is a known literal, or $null (#2009).
    function Resolve-LiteralVariablePath($Script, $Table) {
        if ($Table.Variables.Count -eq 0 -or -not $Table.Arguments.Contains([string]$Script.Raw)) { return $null }
        $sb = [System.Text.StringBuilder]::new()
        $last = 0
        $raw = [string]$Script.Raw
        foreach ($m in [regex]::Matches($raw, '\$(?:\{(?<n>\w+)\}|(?<n>\w+))(?![\w:])')) {
            $name = $m.Groups['n'].Value.ToLowerInvariant()
            if (-not $Table.Variables.ContainsKey($name)) { return $null }
            [void]$sb.Append($raw, $last, $m.Index - $last)
            [void]$sb.Append([string]$Table.Variables[$name])
            $last = $m.Index + $m.Length
        }
        if ($last -eq 0) { return $null }
        [void]$sb.Append($raw, $last, $raw.Length - $last)
        $expanded = $sb.ToString()
        $token = New-CommandToken $expanded $false $expanded.Contains('$') $expanded.Contains('$(')
        $full = Resolve-TargetPath $token $Script.Base $false
        if ([string]::IsNullOrEmpty($full)) { return $null }
        return $full
    }

    # #3281: a payload without cwd uses the hook process's directory as its base. When that directory is outside
    # every checkout (for example C:\), a relative script path would "not exist" there, so the script launches are
    # also resolved against CLAUDE_PROJECT_DIR ($scriptCwd) and the script is read and judged from there; a missing
    # one is still denied. Write targets are judged against BOTH bases and denied if either is guarded, so the
    # fallback can only add denials, never remove one.
    $cwd = if ($payload.cwd) { [string]$payload.cwd } else { (Get-Location).Path }
    $scriptCwd = if (-not $payload.cwd -and $null -eq (Get-RepoLocation $cwd $layout)) { $projectDir } else { $cwd }
    $tool = [string]$payload.tool_name

    if ($tool -in 'Write', 'Edit', 'MultiEdit', 'NotebookEdit') {
        $target = [string]$payload.tool_input.file_path
        if ([string]::IsNullOrWhiteSpace($target)) { $target = [string]$payload.tool_input.notebook_path }
        foreach ($base in @($cwd, $scriptCwd | Select-Object -Unique)) {
            $full = Get-FullPath $target $base
            if (Test-Guarded $full) { Write-Block "Target: $full" }
        }
        exit 0
    }

    if ($tool -notin 'Bash', 'PowerShell') { exit 0 }
    $command = [string]$payload.tool_input.command
    if ([string]::IsNullOrWhiteSpace($command)) { exit 0 }

    $scan = Get-ShellWrites -Command $command -Bash:($tool -eq 'Bash') -Cwd $cwd
    $scriptScan = if ($scriptCwd -ne $cwd) { Get-ShellWrites -Command $command -Bash:($tool -eq 'Bash') -Cwd $scriptCwd } else { $scan }
    foreach ($w in @($scan.Writes) + @(if ($scriptCwd -ne $cwd) { $scriptScan.Writes })) {
        if (Test-Guarded $w.Full $w.Directory) { Write-Block "Target: $($w.Full) ($($w.What))" }
        # A move removes its source, so a source under src/ or tests/ is a write there too.
        if ($w.PSObject.Properties['MoveSource'] -and $w.MoveSource -and (Test-Guarded $w.MoveSource)) { Write-Block "Source of a move: $($w.MoveSource) ($($w.What))" }
    }

    foreach ($g in $scan.Git) {
        foreach ($p in $g.Paths) {
            if (Test-Guarded $p $true) { Write-Block "'git $($g.Verb)' writes $p" }
        }
        if ($g.Verb -notin 'apply', 'am') { continue }
        $location = if ($g.Dir) { Get-RepoLocation (Get-FullPath $g.Dir $null) $layout } else { $null }
        if ($null -eq $location) { continue }
        if ($g.PatchUnresolved) { Write-Block "'git $($g.Verb)' in $($g.Dir) applies a patch the hook cannot read (stdin or a variable), so it cannot tell whether it writes src/ or tests/; pass the patch file by its literal path" }
        foreach ($patch in $g.Patches) {
            $text = Get-Content -LiteralPath $patch -Raw
            foreach ($m in [regex]::Matches($text, '(?m)^(?:diff --git a/(?<a>\S+) b/(?<b>\S+)|(?:\+\+\+|---) (?:[ab]/)?(?<p>\S+))')) {
                foreach ($group in 'a', 'b', 'p') {
                    $relative = $m.Groups[$group].Value
                    if (-not $relative -or $relative -eq '/dev/null') { continue }
                    $full = Get-FullPath $relative $location.Root
                    if (Test-Guarded $full) { Write-Block "'git $($g.Verb)' applies $patch, which changes $relative" }
                }
            }
        }
    }

    # #3237: the evasion constructs, in the command text itself.
    $evasion = Find-CommandEvasion $command ($tool -eq 'Bash')
    if ($null -ne $evasion) { Write-EvasionBlock $evasion }

    # `dotnet run <file>.cs` / `pwsh -File <file>.ps1`: read the script's own text, since the analysis above
    # only sees the invoking statement, not what the launched script does (#1181).
    $variableTable = $null
    foreach ($s in $scriptScan.Scripts) {
        # #2009: a script path through a variable the command itself assigns once, at its top level, to a literal
        # (`$wt = 'D:\x'; pwsh -File "$wt\probe.ps1"`) resolves; the resolved script goes through every check
        # below. Not when the same command writes a file whose target the hook cannot resolve (it may create the
        # script), and not for Bash. A call through a variable that is not a .ps1 stays an executable, skipped below.
        if ($null -eq $s.Full -and $tool -eq 'PowerShell' -and @($scriptScan.Writes | Where-Object { $null -eq $_.Full -and -not $_.Directory }).Count -eq 0) {
            if ($null -eq $variableTable) { $variableTable = Get-LiteralVariableTable $command }
            $resolved = Resolve-LiteralVariablePath $s $variableTable
            if ($null -ne $resolved) {
                if ($s.Dynamic -and $resolved -notmatch '\.ps1$') { continue }
                $s.Full = $resolved
            }
        }
        # #3600: a relative script path whose launching base is unknown (an earlier `Set-Location $var`, or a
        # Pop-Location with an empty stack) resolves against the checkout root the hook knows (the root of the
        # payload cwd, else the project directory). A path with a variable stays unresolved and denied below, and
        # the resolved script is still read and judged like any other, so this only adds scripts to the analysis.
        # The base is a guess, so the fallback is as strict as the variable resolution above: not when the same
        # command writes a file whose target the hook cannot resolve (it may create the script), the script is
        # never sanctioned by path (the file the shell runs may be another one), and its own analysis keeps the
        # base unknown ($s.Base stays empty).
        $fallbackUsed = $false
        if ($null -eq $s.Full -and [string]::IsNullOrWhiteSpace([string]$s.Base) -and -not ([string]$s.Raw).Contains('$') -and
            @($scriptScan.Writes | Where-Object { $null -eq $_.Full -and -not $_.Directory }).Count -eq 0) {
            $rootLocation = Get-RepoLocation $scriptCwd $layout
            $fallbackBase = if ($null -ne $rootLocation) { $rootLocation.Root } else { $projectDir }
            $token = New-CommandToken ([string]$s.Raw) $false $false $false
            $fallbackFull = Resolve-TargetPath $token $fallbackBase $false
            if (-not [string]::IsNullOrEmpty($fallbackFull)) {
                $s.Full = $fallbackFull
                $fallbackUsed = $true
            }
        }
        # A launch through a variable (`& $x`) is usually an executable or a script block, not a script: it is
        # unresolvable only when the same command also writes a file, which could have created the script (#1854).
        if ($null -eq $s.Full -and $s.Dynamic -and @($scriptScan.Writes | Where-Object { $_.Content }).Count -eq 0) { continue }
        if ($null -eq $s.Full) { Write-Block "runs '$($s.Raw)' ($($s.Kind)), whose script path the hook cannot resolve (tried '$($s.Raw)' against base '$($s.Base)'), so it cannot rule out writes to src/ or tests/; the hook sees only the command in front of it, never a variable set in an earlier tool call, so pass its literal path, or assign the variable to a literal earlier in the same command (once, at the top level, e.g. `$wt = 'D:\path'; pwsh -File `"`$wt\script.ps1`"). A read-only reviewer running a pull request's self-test from a copy under the temp folder passes that copy's literal absolute path (#5518)" }
        # What this same command writes to the script (a script created or overwritten before it runs). The
        # hook trusts only text it can read in the command: a quoted or here-string literal written by
        # Set-Content/Add-Content/Out-File/Tee-Object/New-Item -Value, a literal piped into them, or
        # `'literal' > file`. Anything else that creates or changes the script (git or native output, a
        # download, a copy, a file read, a variable, a subexpression) is content the hook cannot see (#1854).
        $guardedTokens = @('src/', 'src\', 'tests/', 'tests\')
        $wildcard = '[*?\[]'
        # A write whose target holds a wildcard may land on the script: it counts as one, and never as a literal.
        # (an invalid wildcard pattern throws in -like: it is treated as a hit, never as a reason to allow)
        function Test-WriteHitsScript($Write, [string]$Full) {
            if (-not $Write.Full) { return $false }
            if ([string]::Equals($Write.Full, $Full, [StringComparison]::OrdinalIgnoreCase)) { return $true }
            if ($Write.Full -notmatch $wildcard) { return $false }
            try { return [bool]($Full -like $Write.Full) } catch { return $true }
        }
        $own = @($scriptScan.Writes | Where-Object { Test-WriteHitsScript $_ $s.Full })
        $newText = $null
        if ($own.Count -gt 0) {
            $opaque = @($own | Where-Object { $null -eq $_.Literal -or $_.Full -match $wildcard })
            if ($opaque.Count -gt 0) {
                Write-Block "runs '$($s.Full)' ($($s.Kind)), which the same command creates or changes with '$($opaque[0].What)' from content that is not a quoted literal in the command (git or native output, a download, a copy, a file read, a variable or a subexpression), so it cannot rule out writes to src/ or tests/; write the script with a quoted or here-string literal (-Value, -InputObject, a literal piped in, or 'literal' > file), or create it in one call and run it in the next"
            }
            $unresolved = @($scriptScan.Writes | Where-Object { $null -eq $_.Full -and -not $_.Directory })
            if ($unresolved.Count -gt 0) {
                Write-Block "runs '$($s.Full)' ($($s.Kind)), which the same command writes, next to '$($unresolved[0].What)' to '$($unresolved[0].Target.Value)', a target the hook cannot resolve and which may be the same script, so it cannot rule out writes to src/ or tests/; pass literal paths"
            }
            # While a script is created by this command, every other statement must be one the hook understands: a
            # program that copies, links, extracts, renames or calls a .NET method could replace the script's
            # content with text the hook never saw. Writers the hook models (Set-Content, ...) are judged above.
            $known = @('script', 'variable', 'set-content', 'add-content', 'ac', 'out-file', 'tee-object', 'tee', 'new-item', 'ni', 'mkdir', 'md',
                'set-location', 'cd', 'sl', 'chdir', 'push-location', 'pushd', 'pop-location', 'popd',
                'write-output', 'write-host', 'echo', 'get-content', 'gc', 'cat', 'type', 'test-path', 'get-childitem', 'gci', 'ls', 'dir', 'get-item', 'gi',
                'select-string', 'sls', 'remove-item', 'rm', 'del', 'ri', 'erase', 'rd', 'rmdir', 'out-null', 'select-object', 'select', 'where-object', 'where',
                'foreach-object', '%', '?', 'sort-object', 'measure-object', 'format-table', 'ft', 'format-list', 'fl', 'out-string', 'convertfrom-json', 'convertto-json',
                'get-location', 'pwd', 'join-path', 'split-path', 'resolve-path', 'start-sleep', 'pwsh', 'powershell', 'dotnet',
                'if', 'else', 'elseif', 'try', 'catch', 'finally', 'foreach', 'while', 'for', 'switch', 'exit', 'return', 'param')
            $unknown = @($scriptScan.Executables | Where-Object { $_ -notin $known })
            if ($unknown.Count -gt 0) {
                Write-Block "runs '$($s.Full)' ($($s.Kind)), which the same command creates, next to a statement running '$($unknown[0])', a program the hook does not understand and which may copy, link, extract or rewrite files, so it cannot rule out writes to src/ or tests/; create the script in one call and run it in the next"
            }
            # Every literal the command writes anywhere is judged: a script written here may launch another one
            # also written here, and neither may name src/ or tests/ or launch a third script the hook cannot read.
            foreach ($literal in @($scriptScan.Writes | Where-Object { $null -ne $_.Literal } | ForEach-Object { $_.Literal })) {
                if (Test-ScriptReferencesPath $literal $guardedTokens) {
                    Write-Block "runs '$($s.Full)' ($($s.Kind)), and the same command writes a literal that references src/ or tests/ (a script or a file), so it cannot rule out writes there; create the script in one call and run it in the next"
                }
                if ($literal -match '(?i)\.(ps1|psm1)\b|(^|[;&|(\s])[&.]\s*[''"`$\w.\\/:~-]|\s-File\s|\bdotnet\s+run\b|\b(Invoke-Expression|iex|Import-Module|Start-Process|Invoke-Command|icm)\b') {
                    Write-Block "runs '$($s.Full)' ($($s.Kind)), whose literal content written by the same command launches or imports another script, which the hook cannot analyse; create the script in one call and run it in the next"
                }
            }
            $newText = (@($own | ForEach-Object { $_.Literal }) -join "`n")
        }

        $text = $null
        $readError = $null
        try { $text = Get-Content -LiteralPath $s.Full -Raw -ErrorAction Stop } catch { $readError = $_.Exception.GetType().Name }
        if ($null -eq $text -and $null -eq $readError) { $text = '' }
        $exists = Test-Path -LiteralPath $s.Full -PathType Leaf
        if ($null -eq $text -and -not $exists) {
            if ($null -eq $newText) {
                Write-Block "runs '$($s.Full)' ($($s.Kind)), which does not exist (resolved from '$($s.Raw)' against base '$($s.Base)'), so it cannot rule out writes to src/ or tests/. A read-only reviewer runs the self-test of the pull request under review from a copy under the temp folder (the scratchpad), launched by its literal absolute path, or by a relative path after a `Set-Location` to a literal folder (the hook knows no base after `Set-Location `$var`, #5518)"
            }
            $text = ''
        }
        if ($null -eq $text) { Write-Block "runs '$($s.Full)' ($($s.Kind)), which the hook could not read ($readError), so it cannot rule out writes to src/ or tests/" }

        # The script's own text and, when the command writes it, the literal the command puts there: both run (the
        # command may run the old text before it rewrites it, or append to it), so each is judged; a script the
        # command writes is never sanctioned, since the sanction covers the repository's own file, not new text.
        $scriptLocation = Get-RepoLocation $s.Full $layout
        $sanctioned = $own.Count -eq 0 -and -not $fallbackUsed -and $null -ne $scriptLocation -and ((Test-ScriptIsSanctioned $s.Full $scriptLocation.Root) -or
            ($tool -eq 'PowerShell' -and (Test-RoutineScoreRun $command ([string]$payload.cwd) $s.Full $layout)))
        # #5518: a read-only reviewer's copy of the pull request under review. The script is launched by a literal
        # absolute path under the temp folder (the session scratchpad), outside the main checkout and every worktree,
        # and is not created by this command; the launching cwd is itself outside every checkout (a script run from
        # a checkout can reach src/ or tests/ through the cwd by paths no text analysis sees: `Get-Location`, a
        # relative `src/x.cs` in a .cs, `git rev-parse --show-toplevel`; the reviewer first does `Set-Location` to
        # the literal scratchpad folder); its text names no path
        # of a checkout with a src or tests segment. Then only a write target that RESOLVES under src/ or tests/
        # denies it (the Guarded verdict, which also covers a relative target against a known cwd): the three
        # text-mention rules below (an unresolved target, an analysis it could not finish, a write API next to a
        # src/tests word) exist to catch a script that may reach the repository, and a script of this location can
        # reach it only by a path the analysis would show. Everything else keeps its rules: the orchestrator and any
        # other caller, a path in a checkout (a registered worktree included), a path from a variable or a fallback
        # base, a script the command writes, the evasion constructs, the environment rule.
        $relaxed = $false
        # Only a PowerShell script: it has a write-target analysis behind the relaxation. A C# file has none (only the
        # text rule, which the scratchpad does not relax), and a root spelled `D:\x\.\repo`, `D:repo`, built from
        # CLAUDE_PROJECT_DIR or read from a file would pass any text check.
        if ($isReviewer -and $s.Full -match '(?i)\.ps1$' -and $own.Count -eq 0 -and -not $fallbackUsed -and $null -eq $scriptLocation -and -not ([string]$s.Raw).Contains('$') -and
            $text -notmatch $script:EnvChangePattern -and
            (([string]$s.Raw) -match '^[''"]?(?:[A-Za-z]:[\\/]|[\\/])' -or -not [string]::IsNullOrWhiteSpace([string]$s.Base)) -and
            (Test-Under (Get-FullPath $s.Full $null) ([IO.Path]::GetTempPath())) -and
            (Test-ReviewerCwdOutsideCheckouts $s) -and
            -not (Test-NamesGuardedCheckoutPath $text)) { $relaxed = $true }
        $reviewerHint = if (-not $isReviewer) { '' }
        elseif ($s.Full -match '(?i)\.ps1$') { ' A read-only reviewer runs the copy of a pull request from the scratchpad: Set-Location to a literal scratchpad folder under the temp root first (the launching cwd must be outside every checkout), then launch the copy by its literal absolute path with a plain pwsh -File command (#5518).' }
        else { ' The hook cannot analyse a C# file, so a .cs that names src/ or tests/ and writes files is denied for a reviewer too: run the self-test of a .cs that does not name them, or report that it could not be run (#5518).' }
        # A path handed to the script by the launching command is part of what it may write: a command that names
        # src/ or tests/, or the root of a checkout, next to a script that can write is denied for a reviewer's copy
        # (relaxed or not), as it was before the relaxation.
        $commandWithoutScript = if ([string]::IsNullOrEmpty($s.Raw)) { $command } else { $command.Replace([string]$s.Raw, ' ') }
        $commandNamesRepo = $isReviewer -and (Test-PathWordMention $commandWithoutScript)
        # An append leaves the old text in place, so old and new are judged as one script too (two harmless halves
        # can write src/ together).
        $candidates = [System.Collections.Generic.List[string]]::new()
        if (-not $sanctioned) { $candidates.Add($text) }
        if (@($own | Where-Object { $_.Append }).Count -gt 0 -and $null -ne $newText) { $candidates.Add($text + "`n" + $newText) }
        # #2892: a PowerShell script is judged by where it writes, not by the words in its text. A write target that
        # resolves under src/ or tests/ denies it; a text mention of those folders denies it only when the script
        # writes files and the analysis cannot show that every write target is elsewhere (Test-ScriptWritesAreSafe,
        # _write-targets.ps1). Other scripts (`dotnet run <file>.cs`) keep the text rule.
        foreach ($candidate in $candidates) {
            $analysis = if ($s.Full -match '(?i)\.ps1$') { Test-ScriptWritesAreSafe -Text $candidate -ScriptFull $s.Full -Base $s.Base -Layout $layout -LaunchArgs $s.LaunchArgs } else { $null }
            $note = if ($own.Count -gt 0) { ' (the text the same command writes into it is judged too)' } else { '' }
            if ($null -ne $analysis -and $analysis.Verdict -eq 'Guarded') {
                Write-Block "runs '$($s.Full)' ($($s.Kind)), which writes to src/ or tests/ ($($analysis.Detail))$note"
            }
            # A target the hook cannot resolve (typically bound to a script parameter) is denied only when the script's
            # text or the launching command names src/ or tests/ (the same text-mention rule as every other Unknown
            # case below); a parameter-driven repo script that never mentions them runs as it did before (#2892).
            if ($commandNamesRepo -and (($null -eq $analysis -and (Test-ScriptHasWriteApi $candidate)) -or ($null -ne $analysis -and $analysis.Verdict -eq 'Unknown' -and $analysis.Unresolved))) {
                Write-Block "runs '$($s.Full)' ($($s.Kind)), which can write files, while the launching command names src/ or tests/ (a path handed to the script), so it cannot rule out writes there$note$reviewerHint"
            }
            if (-not $relaxed -and $null -ne $analysis -and $analysis.Verdict -eq 'Unknown' -and $analysis.Unresolved -and ((Test-ScriptReferencesPath $candidate $guardedTokens) -or (Test-PathWordMention $candidate) -or (Test-PathWordMention $commandWithoutScript) -or (-not [string]::IsNullOrWhiteSpace($s.Base) -and (Test-Guarded (Get-FullPath ([string]$s.Base) $null))))) {
                Write-Block "runs '$($s.Full)' ($($s.Kind)), which writes to a path the hook cannot resolve while the script text, the launching command or the launching cwd names src/ or tests/, so it cannot rule out writes there$note$reviewerHint"
            }
            # An analysis it could not finish (a command or call it does not know, a nested launch, a script that does
            # not parse) is denied only when the script's text names src/ or tests/. An unfinished analysis whose text
            # has no src/tests word is NOT denied: opaque constructs (Invoke-Expression, computed command names, nested
            # launches, native copiers) are not analysed (#2892 follow-ups B1, B3, B4).
            if (-not $relaxed -and $null -ne $analysis -and $analysis.Verdict -eq 'Unknown' -and ((Test-ScriptReferencesPath $candidate $guardedTokens) -or (Test-PathWordMention $candidate))) {
                Write-Block "runs '$($s.Full)' ($($s.Kind)), which references src/ or tests/ and contains something the hook cannot analyse ($($analysis.Detail)), so it cannot rule out writes there$note$reviewerHint"
            }
            # $env:NAME in the script resolves from the hook's own environment; a launching command that changes the
            # environment (or the script itself, which the analysis treats as opaque) makes that value unreliable.
            if ($null -ne $analysis -and $analysis.Verdict -eq 'Safe' -and $candidate -match '(?i)\$env:|GetEnvironmentVariable' -and $command -match '(?i)\$\{?env:\w+\}?\s*[-+*/.]?=|SetEnvironmentVariable|\bset-item\b|\bsi\b[^\r\n]*env:|\bsetx?\s+\w+=') {
                Write-Block "runs '$($s.Full)' ($($s.Kind)), which reads an environment variable that the launching command changes, so the hook cannot resolve its write targets$note"
            }
            # [IO.Path]::GetTempPath() resolves from the hook's own environment as well (TMP, TEMP, TMPDIR): a launching
            # command that mentions the environment drive, those names or an environment setter makes it unreliable (#5518).
            if ($null -ne $analysis -and $analysis.Verdict -eq 'Safe' -and $candidate -match '(?i)GetTempPath|GetTempFileName' -and $command -match '(?i)(?<![\w\\/.-])\$?\{?env:|(?<![\w\\/.-])(TMP|TEMP|TMPDIR)(?![\w\\/.-])|SetEnvironmentVariable|\bset-item\b|(?<![\w\\/.-])si(?=\s+\S*env:)') {
                Write-Block "runs '$($s.Full)' ($($s.Kind)), which writes under the temp folder, while the launching command touches the environment (TEMP, TMP, TMPDIR or an environment setter) that decides where that folder is, so the hook cannot resolve its write targets$note"
            }
            if (-not $relaxed -and (Test-ScriptHasWriteApi $candidate) -and (Test-ScriptReferencesPath $candidate $guardedTokens) -and ($null -eq $analysis -or $analysis.Verdict -ne 'Safe')) {
                Write-Block "runs '$($s.Full)' ($($s.Kind)), which references src/ or tests/ and writes files$note$(if ($null -ne $analysis -and $analysis.Detail) { " (the hook could not show that every write target is outside them: $($analysis.Detail))" })$reviewerHint"
            }
        }
        # #3237: the evasion constructs inside the script the hook reads (its own text and the text the command
        # writes into it). Only the body of the one tracked script that needs it is exempt, and only when
        # Test-ScriptIsSanctioned accepts it by its real path in the repository (not through the guessed fallback
        # base, and not one this command writes): .claude/hooks/tests/Test-Hooks.ps1, which creates a junction in its
        # #2234 test. Every other sanctioned script (tools/ai/*.ps1, ...) is scanned, because the orchestrator could
        # first write a new one there. The command line itself is never exempt, and neither is a copy elsewhere.
        $bodyExempt = $own.Count -eq 0 -and -not $fallbackUsed -and $null -ne $scriptLocation -and (Test-ScriptIsSanctioned $s.Full $scriptLocation.Root) -and
            ($s.Full.Substring([Math]::Min($scriptLocation.Root.TrimEnd('\', '/').Length, $s.Full.Length)).TrimStart('\', '/').Replace('\', '/') -ieq '.claude/hooks/tests/Test-Hooks.ps1')
        if ($s.Full -match '(?i)\.ps1$' -and -not $bodyExempt) {
            foreach ($scriptText in @($text, $newText)) {
                $evasion = Find-ScriptEvasion ([string]$scriptText)
                if ($null -ne $evasion) { Write-EvasionBlock $evasion " inside the script '$($s.Full)' ($($s.Kind))" }
            }
        }
    }
    exit 0
}
catch {
    # The analysis budget (#3984) denies here too; every other failure of the hook allows the call (#3243).
    if ("$($_.Exception.Message)".StartsWith('ENCINA_HOOK_BUDGET_EXCEEDED', [StringComparison]::Ordinal)) {
        [Console]::Error.WriteLine('Blocked: guard-orchestrator-writes analysis budget exceeded, so this command cannot be checked. Split it into smaller commands (#3984).')
        exit 2
    }
    exit 0
}
