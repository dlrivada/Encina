# Shared by block-main-checkout-writes.ps1 and guard-orchestrator-writes.ps1 (#1181): finds the files a Bash
# or PowerShell command writes, and the git commands that change a working tree, so each hook applies its
# own rule to the same analysis. Requires _command-text.ps1 and _repo-paths.ps1.
#
# Write targets, resolved against the directory the statement runs in (followed through literal cd /
# Set-Location / Push-Location / Pop-Location; a variable target makes the directory unknown):
#   Set-Content, Add-Content, Out-File, Tee-Object (-Path/-FilePath or the first positional), New-Item (-Path
#   or the first positional, joined with -Name; a -Value makes it a content write), Copy-Item / Move-Item /
#   cp / mv (the destination, with PowerShell parameter binding: `Copy-Item -Path a b` copies to b), Bash cp /
#   mv / touch / tee, and > / >> redirections.
#   [IO.File]::Write*/Append*/Create*/OpenWrite (first argument), [IO.File]::Copy/Move/Replace (second
#   argument) and [IO.StreamWriter]::new (first argument); a relative path there resolves against the tool
#   call's cwd, where the process runs, not against Set-Location.
#   Invoke-WebRequest / Invoke-RestMethod -OutFile, Start-Process -RedirectStandardOutput /
#   -RedirectStandardError (content writes), and Expand-Archive -DestinationPath (the second positional, or
#   the current directory when omitted; a Directory write, whose files are not known).
# A target that uses only $env:NAME, $HOME, $PWD (PowerShell) or $NAME (Bash, from the environment) is
# resolved; a target that depends on any other variable or on a subexpression stays unresolved (Full = $null).
# The statements of a `pwsh -Command "..."` or `bash -c '...'` wrapper are analysed in their own shell (see
# _command-text.ps1); a directory change inside the wrapper is followed as if it ran in the outer shell.
#
# Git: every git command that changes a working tree or the index (Verb, Dir), with Paths (the full paths of
# the pathspecs of `git checkout [<rev>] -- <paths>` / `git checkout <rev> <paths>` and of `git restore`
# other than --staged alone) and, for `git apply` / `git am`, Patches (the patch files) and PatchUnresolved
# (the patch comes from stdin or a path that cannot be resolved).
#
# Not seen: writes by programs that the analysis does not know (dotnet, scripts other than the `dotnet run` /
# `pwsh -File` case below), Remove-Item / rm (deletions), and redirections attached to a word (x>f).
# Rename-Item / ren / rni is a write to the renamed path (the old folder plus -NewName, content unknown).
#
# Literal and Append (#1854): a write whose content is a quoted or here-string literal in the command
# (-Value / -InputObject, a lone literal piped in, `'literal' > file`) carries it in Literal; every other
# write has Literal = $null. Tokens carry Literal (exactly one quoted segment, no variable, escape or
# unquoted text) and PipeSource (the statement a single `|` pipes in); see _command-text.ps1.
#
# Sanctioned scripts (#1368, #1380): Test-ScriptIsSanctioned/$SanctionedScriptPatterns below give the pipeline's
# own scripts (the hook test suite, tools/ai/audit/*, tools/ai/*, .github/scripts/*.cs) a narrow allowlist
# exemption from the Scripts write-API/reference heuristic, since they are the orchestrator's or a worker's own
# sanctioned tools, not an arbitrary script that happens to mention src/ or tests/.
#
# Scripts: `dotnet run <file>.cs` / `dotnet run --file <file>.cs`, `pwsh`/`powershell -File <file>.ps1`, the
# PowerShell call operator (`& '<file>.ps1'`) and dot-sourcing (`. '<file>.ps1'`) name a script the statement's
# own write-target analysis cannot see into (#1181; ADR/hooks docs note this as a bypass: `Get-WrappedCommand`
# in _command-text.ps1 does not read a `pwsh -File` script either). Each match becomes a Scripts entry (Full,
# Raw, Kind, Base); the caller reads the file's own text and decides, since only it knows which path is guarded
# (src/tests for the orchestrator, the main checkout root for a worker) and how to react when the path cannot
# be resolved or the file cannot be read. Base is the directory the launching statement runs in (followed
# through a prior `cd`/`Set-Location`, same as every other write target): a script launched after
# `Set-Location <worktree>; dotnet run --file <script>` runs with the worktree as its own process directory, so
# the caller tests Base, not the tool call's raw cwd, to decide whether the statement runs from the main
# checkout (#1345; block-main-checkout-writes.ps1 tested the tool call's cwd and so still blocked a script
# launched after a Set-Location into a worktree). A `pwsh -Command "& '<file>.ps1'"` wrapper needs no separate
# handling here: Split-CommandStatements (_command-text.ps1) already re-tokenises the wrapper's -Command text
# as its own statement, so the call-operator detection below sees it there (#1345, a blocked `pwsh -File`
# script launch replayed as `& '<path>.ps1'` and the hooks let it through — #1190).

$script:ValueParameters = @(
    '-value', '-encoding', '-itemtype', '-type', '-name', '-stream', '-filter', '-include', '-exclude', '-width',
    '-inputobject', '-credential', '-delimiter', '-path', '-literalpath', '-lp', '-pspath', '-filepath',
    '-destination', '-target', '-t', '-variable', '-outvariable', '-ov', '-errorvariable', '-ev', '-erroraction',
    '-ea', '-warningaction', '-wa', '-informationaction', '-ia', '-pipelinevariable', '-pv', '-outbuffer', '-ob')

$script:GitMutatingVerbs = @('add', 'am', 'apply', 'checkout', 'cherry-pick', 'clean', 'commit', 'merge', 'mv', 'pull', 'rebase', 'reset', 'restore', 'revert', 'rm', 'stash', 'switch')

# Binds a PowerShell cmdlet's arguments the way the engine does: named parameters first (-Name value,
# -Name:value, unambiguous prefixes of three letters or more), then the remaining positional arguments fill
# the positions that are still free, in order. $Positions lists the alias set of each position. Returns the
# token bound to position $Want, or $null.
function Get-BoundArgument($Tokens, [int]$From, [object[]]$Positions, [int]$Want) {
    $named = @{}
    $positional = [System.Collections.Generic.List[object]]::new()
    for ($i = $From; $i -lt $Tokens.Count; $i++) {
        $t = $Tokens[$i]
        if (-not $t.Quoted -and $t.Value.Length -gt 1 -and $t.Value.StartsWith('-') -and $t.Value -notmatch '^-\d') {
            $name = $t.Value.ToLowerInvariant()
            $inline = $null
            $colon = $name.IndexOf(':')
            if ($colon -gt 0) { $inline = New-CommandToken $t.Value.Substring($colon + 1) $t.Quoted $t.Dynamic $t.Subexpression; $name = $name.Substring(0, $colon) }
            $slot = -1
            for ($s = 0; $s -lt $Positions.Count -and $slot -lt 0; $s++) {
                foreach ($alias in $Positions[$s]) {
                    if ($alias -eq $name -or ($name.Length -ge 4 -and $alias.StartsWith($name))) { $slot = $s; break }
                }
            }
            if ($slot -ge 0) {
                if ($null -ne $inline) { $named[$slot] = $inline }
                elseif ($i + 1 -lt $Tokens.Count) { $named[$slot] = $Tokens[$i + 1]; $i++ }
                continue
            }
            if ($null -eq $inline -and $script:ValueParameters -contains $name) { $i++ }
            continue
        }
        $positional.Add($t)
    }
    $p = 0
    for ($s = 0; $s -lt $Positions.Count; $s++) {
        if ($named.ContainsKey($s)) { if ($s -eq $Want) { return $named[$s] }; continue }
        if ($p -lt $positional.Count) { if ($s -eq $Want) { return $positional[$p] }; $p++ }
    }
    return $null
}

# #3896, #3240: the arguments that follow a launched script (`pwsh -NoProfile -File s.ps1 -Sp 'D:\x' -All 'y'`), in
# order, for Test-ScriptWritesAreSafe to bind against the script's own param() block. Returns Items (one per
# argument: IsName with Name (lower case, no dash) and HasInline/Inline for `-Name:value`, or a value; Value is the
# literal the script receives, or $null when the hook cannot read it), Complete (every argument is one the hook can
# place: no variable, subexpression or expanded token that could turn into a parameter name or several arguments,
# no `--`, no attached redirection) and NoProfile (the host was started with -NoProfile, so no profile can set
# $PSDefaultParameterValues for the script). pwsh hands its -File arguments to the script as plain strings, so a
# quoted '-Name' is a parameter name too. Redirections (`2>&1`, `> file`) are not arguments; the outer analysis
# judges their targets. A `--` followed by a plain value, or an unknown or attached redirection, leave Complete false:
# Test-ScriptWritesAreSafe then binds only exact named literals, never a positional or a default. A `--` right after a
# parameter name or before a parameter name, and an unquoted token with an `&` other than a lone `&` or a stream merge
# (Bash `&>file`), bind nothing at all, like the tokens below. A token that can move the other arguments (a
# variable or other shell-rewritten token, `-Name:` with an empty value, `-1`, an empty or double-quoted argument, an
# en or em dash, a quoted segment joined to more text, Unicode white space other than space, tab and line breaks in
# the command, $PSNativeCommandArgumentPassing in the command) returns no items at all: nothing binds. NoProfile is
# true only when every host token before the file is a value-less flag and one of them is -NoProfile/-nop.
function Get-LaunchArguments($Tokens, $FileToken, [bool]$NoProfile = $false, [bool]$Untrusted = $false) {
    $result = [pscustomobject]@{ Items = [System.Collections.Generic.List[object]]::new(); Complete = $false; NoProfile = $NoProfile }
    # The caller saw $PSNativeCommandArgumentPassing in the command: Legacy passing drops empty arguments and splits
    # ones with a double quote, so the arguments the script receives are not the tokens (review of #3240).
    if ($Untrusted) { return $result }
    # PowerShell reads U+2018..U+201F as quotes and U+2013..U+2015 as dashes, but this tokenizer does not: the
    # argument list cannot be trusted (an en dash starts a parameter name, review of #3240).
    $curly = '[' + [char]0x2013 + '-' + [char]0x2015 + [char]0x2018 + '-' + [char]0x201F + ']'
    foreach ($tk in $Tokens) { if ([regex]::IsMatch([string]$tk.Value, $curly)) { return $result } }
    # The stop-parsing token `--%` passes the rest of the line with %VAR% expanded, before or after the file: no
    # argument can be trusted.
    foreach ($tk in $Tokens) { if (-not $tk.Quoted -and [string]$tk.Value -ceq '--%') { return $result } }
    $at = -1
    for ($i = 0; $i -lt $Tokens.Count; $i++) { if ([object]::ReferenceEquals($Tokens[$i], $FileToken)) { $at = $i; break } }
    if ($at -lt 0) { return $result }
    $complete = $true
    $afterDash = $false
    # #3896: a value the shell expands (an escape, `$$`, `$?`, `$^` in double quotes) is not what the script receives,
    # so it never binds. A whitelist: only a value made of simple path characters (letters, digits, space,
    # `\ / : . _ -`) binds. Any other character (`$`, a backtick, `%`, `@`, a quote, a wildcard) may be expanded by an
    # outer shell wrapper (`pwsh -Command "..."`, `bash -c "..."`), so the parameter stays unresolved. A drive-relative
    # value (`D:src`) resolves against the hook's own current directory, so it stays unresolved too.
    $readValue = {
        param($Token, [bool]$Trusted)
        if ($null -ne $Token -and $Trusted -and -not $Token.Dynamic -and -not $Token.Subexpression -and [regex]::IsMatch([string]$Token.Value, '\A[A-Za-z0-9 \\/:._-]*\z') -and -not [regex]::IsMatch([string]$Token.Value, '\A[A-Za-z]:(?![\\/])')) { return [string]$Token.Value }
        return $null
    }
    for ($i = $at + 1; $i -lt $Tokens.Count; $i++) {
        $t = $Tokens[$i]
        $v = [string]$t.Value
        # A lone background `&` ends this command: what follows belongs to the next one. Any other unquoted token with
        # an `&` that is not exactly a stream merge (`2>&1`, `*>&1`) is a Bash `&>file`, `&>>file` or `x&y`: it does
        # not end the command and the arguments after it still reach the script, so none can be placed (PR 5317 review).
        if (-not $t.Quoted -and $v -match '&') {
            if ($v -ceq '&') { break }
            if ($v -notmatch '\A(\d|\*)?>&\d\z') { return [pscustomobject]@{ Items = [System.Collections.Generic.List[object]]::new(); Complete = $false; NoProfile = $NoProfile } }
        }
        if (-not $t.Quoted) {
            # A merge (`2>&1`) is no argument; a redirection operator takes the next token as its file.
            if ($v -match '\A(\d|\*)?>&\d\z' -or $v -match '\A(\d|\*)?>>?\$null\z') { continue }
            if ($v -match '\A(\d|\*)?>>?\z') { $i++; continue }
            if ($v -match '[<>]') { $complete = $false; continue }
        }
        # Shapes that change which parameter receives the OTHER arguments, so nothing binds, named or positional
        # (review of #3240): a token the shell rewrites (a variable, a subexpression, an escape: it may become `-X:`
        # or several arguments); `-Name:` with nothing after the colon (it takes the next argument, even a parameter
        # name); `-1` (a parameter name for pwsh -File, which may take the next argument); an empty argument or one
        # with a double quote (Legacy native passing drops or splits it).
        if ($t.Dynamic -or $t.Subexpression -or $t.Expanded) { return [pscustomobject]@{ Items = [System.Collections.Generic.List[object]]::new(); Complete = $false; NoProfile = $NoProfile } }
        if ($v -eq '' -or $v.Contains('"') -or $v -match '\A-\d' -or $v -match '\A-[^:]*:\z') { return [pscustomobject]@{ Items = [System.Collections.Generic.List[object]]::new(); Complete = $false; NoProfile = $NoProfile } }
        # A quoted segment joined to more text (`'x'src`) is one token here but two arguments for PowerShell, which
        # ends an argument that starts with a quote at the closing quote (second review of #3240).
        if ($t.Quoted -and -not ($t.PSObject.Properties['Literal'] -and $t.Literal)) { return [pscustomobject]@{ Items = [System.Collections.Generic.List[object]]::new(); Complete = $false; NoProfile = $NoProfile } }
        # `--` ends the parameters: what follows is positional, so a name after it is a value, and right after a
        # parameter name PowerShell may take it as that parameter's value. Either way the arguments cannot be placed
        # (PR 5317 review); a plain value after `--` leaves the named literals standing and voids positionals/defaults.
        if ($v -ceq '--') {
            $last = if ($result.Items.Count -gt 0) { $result.Items[$result.Items.Count - 1] } else { $null }
            if ($null -ne $last -and $last.IsName -and -not $last.HasInline) { return [pscustomobject]@{ Items = [System.Collections.Generic.List[object]]::new(); Complete = $false; NoProfile = $NoProfile } }
            $afterDash = $true
            $complete = $false
            continue
        }
        if ($afterDash -and $v.StartsWith('-')) { return [pscustomobject]@{ Items = [System.Collections.Generic.List[object]]::new(); Complete = $false; NoProfile = $NoProfile } }
        if ($v.StartsWith('-') -and $v.Length -ge 2) {
            $name = $v.Substring(1)
            $colon = $name.IndexOf(':')
            if ($colon -gt 0) {
                $inlineToken = New-CommandToken $name.Substring($colon + 1) $t.Quoted $t.Dynamic $t.Subexpression $t.Bash
                # A quoted `-Name:'v'` passes the quotes' content; the hook does not reconstruct it, so it binds nothing.
                $inline = & $readValue $inlineToken (-not $t.Quoted)
                $result.Items.Add([pscustomobject]@{ IsName = $true; Name = $name.Substring(0, $colon).ToLowerInvariant(); HasInline = $true; Inline = $inline })
            }
            else { $result.Items.Add([pscustomobject]@{ IsName = $true; Name = $name.ToLowerInvariant(); HasInline = $false; Inline = $null }) }
            continue
        }
        $result.Items.Add([pscustomobject]@{ IsName = $false; Value = (& $readValue $t $true) })
    }
    $result.Complete = $complete
    return $result
}

function Get-NamedArgument($Tokens, [int]$From, [string[]]$Names, [switch]$Last) {
    # -Last: the last match wins, as pwsh takes the last -WorkingDirectory it is given (#5518); the value of a match is not
    # read as an option.
    $lastValue = $null
    for ($i = $From; $i -lt $Tokens.Count; $i++) {
        $t = $Tokens[$i]
        # pwsh accepts `/wd` for `-wd`; a `/` token only matches a name that is spelled with `/` (#5518).
        # pwsh also reads an en dash, an em dash or a horizontal bar (U+2013..U+2015) as the dash of an option.
        $value = [string]$t.Value -replace '^[\u2013\u2014\u2015]', '-' -replace '^--(?=[A-Za-z])', '-'
        if ($t.Quoted -or -not ($value.StartsWith('-') -or $value.StartsWith('/'))) { continue }
        $name = $value.ToLowerInvariant()
        $inline = $null
        $colon = $name.IndexOf(':')
        if ($colon -gt 0) { $inline = New-CommandToken $value.Substring($colon + 1) $t.Quoted $t.Dynamic $t.Subexpression $t.Bash; $name = $name.Substring(0, $colon) }
        foreach ($n in $Names) {
            if ($name -eq $n -or ($name.Length -ge 5 -and $n.StartsWith($name))) {
                if (-not $Last) {
                    if ($null -ne $inline) { return $inline }
                    if ($i + 1 -lt $Tokens.Count) { return $Tokens[$i + 1] }
                    return $null
                }
                if ($null -ne $inline) { $lastValue = $inline }
                elseif ($i + 1 -lt $Tokens.Count) { $lastValue = $Tokens[$i + 1]; $i++ }
                else { $lastValue = $null }
                break
            }
        }
    }
    return $lastValue
}

function Test-NamedArgument($Tokens, [int]$From, [string[]]$Names) {
    for ($i = $From; $i -lt $Tokens.Count; $i++) {
        $t = $Tokens[$i]
        if ($t.Quoted -or -not $t.Value.StartsWith('-')) { continue }
        $name = $t.Value.ToLowerInvariant()
        $colon = $name.IndexOf(':')
        if ($colon -gt 0) { $name = $name.Substring(0, $colon) }
        if ($Names -contains $name) { return $true }
    }
    return $false
}

# Replaces the variables whose value the hook knows; $null when any other variable remains.
function Expand-KnownVariables([string]$Value, [bool]$Bash, [string]$Base) {
    $pattern = if ($Bash) { '\$(?:\{(?<n>\w+)\}|(?<n>\w+))' } else { '\$(?:\{(?<env>env:)?(?<n>\w+)\}|(?<env>env:)?(?<n>\w+))' }
    $sb = [System.Text.StringBuilder]::new()
    $last = 0
    foreach ($m in [regex]::Matches($Value, $pattern)) {
        [void]$sb.Append($Value, $last, $m.Index - $last)
        $name = $m.Groups['n'].Value
        $isEnv = $m.Groups['env'].Success
        $v = $null
        if (-not $isEnv -and $name -ieq 'HOME') { $v = Get-HomeDirectory }
        elseif (-not $isEnv -and $name -ieq 'PWD') { $v = $Base }
        elseif ($Bash -or $isEnv) { $v = [Environment]::GetEnvironmentVariable($name) }
        if ([string]::IsNullOrEmpty($v)) { return $null }
        [void]$sb.Append($v)
        $last = $m.Index + $m.Length
    }
    [void]$sb.Append($Value, $last, $Value.Length - $last)
    $out = $sb.ToString()
    if ($out.Contains('$')) { return $null }
    return $out
}

# Whether a script's own source text writes files: the file-write APIs a `dotnet run <file>.cs` /
# `pwsh -File <file>.ps1` script could use to bypass the shell-level write-target analysis (#1181).
$script:ScriptWriteApiPattern = '\bFile\.(Write\w*|AppendAll\w*|Copy|Move|Replace)\s*\(|\b(New-Object\s+)?(System\.IO\.)?(Stream|File)Writer\b|\bnew\s+(System\.IO\.)?FileStream\s*\([^)]*FileAccess\.(Write|ReadWrite)|(?im)^[ \t]*(Set-Content|Add-Content|Out-File|Copy-Item|Move-Item)\b|\bNew-Item\b[^\r\n]*-Value\b|(?m)^[^#\r\n]*[^><]>>?(?!=|&)\S'

# Whether a script's own source text mentions any of the given guarded-path tokens (case-insensitive literal
# match; a crude but conservative signal, since the script is not tokenised the way a shell statement is).
#
# #3896: a token counts only as a whole path segment: a URL is blanked first (`https://host/tests/x` is not a
# repository path; a `file:` URL is kept, it names a local path) and the token must not continue a longer name
# on its left (`load-tests/`, `Foo.Tests/` and `mysrc/` are other names, `\src\`, `'src/'` and `$root/src/` are
# the folder).
#
# A text that names a drive-creating command (`New-PSDrive`, `ndr`, `mount`) outside a comment can name any scheme
# (`git://src/x` may be a drive path), so no URL is blanked in it. The word counts wherever it appears (an
# assignment, a string handed to `iex`, an alias definition); a whole-line comment is dropped first, so
# "# mount point" does not count (a trailing comment is kept: a `#` inside a string must not hide a drive command).
# Known limits: building the name from pieces, a wildcard command lookup (`gcm New-PSD*`) and the SessionState API;
# the words `mount`/`ndr` in prose also keep URLs (a fail-safe false positive).
function Remove-UrlText([string]$Text) {
    $code = [regex]::Replace($Text, '(?m)^[ \t]*#.*$', '')
    if ($code -match '(?i)(?<![\w-])(?:New-PSDrive|ndr|mount)(?![\w-])') { return $Text }
    return [regex]::Replace($Text, '(?i)(?<![a-z0-9+.\-])(?:https?|ftps?|wss?|ssh|git)://[^\s''"`<>(),;|&{}$]*', ' ')
}

# Whether a text names src or tests as a path segment (the word on its own, outside a URL and a longer name).
function Test-PathWordMention([string]$Text) {
    return (Remove-UrlText $Text) -match '(?i)(^|[^A-Za-z0-9_.-])(src|tests)($|[^A-Za-z0-9_-])'
}

function Test-ScriptReferencesPath([string]$Text, [string[]]$Tokens) {
    $clean = Remove-UrlText $Text
    foreach ($t in $Tokens) {
        $from = 0
        while ($from -lt $clean.Length) {
            $i = $clean.IndexOf($t, $from, [StringComparison]::OrdinalIgnoreCase)
            if ($i -lt 0) { break }
            if ($i -eq 0 -or $clean[$i - 1] -notmatch '[A-Za-z0-9_.-]') { return $true }
            $from = $i + 1
        }
    }
    return $false
}

function Test-ScriptHasWriteApi([string]$Text) {
    return $Text -match $script:ScriptWriteApiPattern
}

# #2892: judges where a PowerShell script writes instead of what its text mentions. Parses $Text and finds every
# write site (Set-Content, Add-Content, Out-File, New-Item, Copy-Item, ... with their path parameters, `>`
# redirections, [IO.File]:: and StreamWriter/FileStream calls), resolves each target against the literal
# variables, Join-Path, string concatenation and `foreach` over literal arrays of the script (and the literal
# arguments of the calls of its own functions), and answers:
#   Guarded  a target resolves under a checkout's src/ or tests/ (or is a relative path with a src or tests segment);
#   Safe     every write site was understood, every target resolved outside src/ and tests/, and no write API is
#            left in the text once strings, comments and the understood sites are removed;
#   Unknown  anything else (a command the analysis does not know, a dynamic call, an unresolved target, ...):
#            the caller keeps its text heuristic: an unresolvable target or anything else it could not analyse is
#            denied only when the script's text (for an unresolved target also the launching command, script path
#            removed, or a launching cwd under src/ or tests/) mentions src/ or tests/; an opaque construct or a
#            parameter-bound target with no such word is not analysed and is allowed (#2892 follow-ups B1, B3,
#            B4). A script parameter takes the literal the launching command passes or its literal default
#            ($LaunchArgs from Get-LaunchArguments, #3896, #3240). Two more rules resolve a target, and only under
#            artifacts/ of a checkout: a default that is an expression, or `if (-not $P) { $P = ... }`, also through
#            (Resolve-Path X).Path (#5996), and the fixed prefix of a target unresolved only in its last segment
#            (#5584, SwPrefix; a prefix under src/ or tests/ is Guarded). Evasions still open under B1: a wildcard in a parent segment, a target longer than 8192 characters built
#            without a literal src/tests word (unresolved and allowed; the cap extends to -f, Join-Path, Combine and
#            .Replace the exposure SwCross already had), 's'+'rc' built in the launching
#            command, splatting, an environment variable, a cwd that is a junction to src/. Every resolved value
#            longer than 8192 characters is unresolved (SwEval), so a doubling chain cannot stall the hook.
# A text mention of src/ or tests/ inside a string, comment or here-string is never a target by itself.
function Test-ScriptWritesAreSafe {
    param([string]$Text, [string]$ScriptFull, [string]$Base, $Layout, $LaunchArgs = $null)

    $opaque = [System.Collections.Generic.List[string]]::new()
    $guarded = [System.Collections.Generic.List[string]]::new()
    $sites = [System.Collections.Generic.List[object]]::new()
    $ranges = [System.Collections.Generic.List[object]]::new()
    $assign = @{}
    $typedArrays = @{}
    # Extended: a target was resolved through a default that is not a literal or through Resolve-Path (#5996), so a target
    # counts as resolved only under artifacts/ of a checkout. $scriptDefaults names the parameters that take such a default.
    $state = @{ CwdChanged = $false; LaunchDerived = $false; Extended = $false; DataFrozen = $null }
    $scriptDefaults = @{}
    $memo = @{}
    $visiting = @{}
    # $env:NAME resolves from the hook's own environment, and so does [IO.Path]::GetTempPath() (TMP/TEMP, #5518), so a
    # script that changes the environment is not analysable and its GetTempPath stays unresolved. A change is any
    # assignment to $env:X or ${env:X} (also `+=`, `??=`, ...), SetEnvironmentVariable, or a reference to the env: drive (a
    # bare `env:NAME`, `Set-Location env:`) anywhere in a script that has an item or content cmdlet that can set or
    # remove: a splat over several lines, a variable holding the path or a line continuation cannot hide it. Short aliases
    # (sc, sp, ac) are not counted, since they match ordinary words; the full cmdlet names and `si`/`ni`/`ri` are.
    $envChanged = ($Text -match '(?i)SetEnvironmentVariable|\$\{?env:\w+\}?\s*(?:[-+*/.%]|\?\?)?=|\[(?:System\.)?Environment\]::\w*Set\w*') -or
        (($Text -match '(?i)(?<![\w$])\{?env:') -and ($Text -match '(?i)(?<![\w$.-])(Set-Item|si|New-Item|ni|Set-Variable|sv|New-Variable|nv|Set-Content|Add-Content|Set-ItemProperty|New-ItemProperty|Clear-Item|Remove-Item|ri|Rename-Item|Copy-Item|Move-Item)(?![\w-])'))

    function SwR([string[]]$V) { return [pscustomobject]@{ V = $V } }
    function SwKind($Ast, [string]$Name) { return $null -ne $Ast -and $Ast.GetType().Name -eq $Name }
    function SwKey($VariableAst) { return (([string]$VariableAst.VariablePath.UserPath) -replace '^(?i)(script|global|local|private):', '').ToLowerInvariant() }
    function SwAdd([string]$Key, $Ast) {
        if (-not $assign.ContainsKey($Key)) { $assign[$Key] = [System.Collections.Generic.List[object]]::new() }
        $assign[$Key].Add($Ast)
    }
    function SwTaint($Ast) {
        if ($null -eq $Ast) { return }
        $found = if (SwKind $Ast 'VariableExpressionAst') { @($Ast) } else { @($Ast.FindAll({ param($a) $a.GetType().Name -eq 'VariableExpressionAst' }, $true)) }
        foreach ($v in $found) { SwAdd (SwKey $v) $null }
    }
    function SwCross($Parts) {
        $acc = @('')
        foreach ($p in $Parts) {
            $next = [System.Collections.Generic.List[string]]::new()
            foreach ($a in $acc) { foreach ($b in $p) { $next.Add($a + $b) } }
            if ($next.Count -gt 64) { return $null }
            # A string that doubles per assignment (2^n characters) would stall the hook: treat it as unresolved.
            foreach ($candidate in $next) { if ($candidate.Length -gt 8192) { return $null } }
            $acc = $next.ToArray()
        }
        return , $acc
    }
    function SwUnion($Asts) {
        $set = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
        foreach ($a in $Asts) {
            $r = SwEval $a
            if ($null -eq $r) { return $null }
            foreach ($v in $r.V) { [void]$set.Add($v) }
        }
        if ($set.Count -gt 64) { return $null }
        return (SwR ([string[]]@($set)))
    }
    function SwBaseKnown { return -not $state.CwdChanged -and -not [string]::IsNullOrWhiteSpace($Base) }
    function SwConst($Ast) {
        $r = SwEval $Ast
        if ($null -ne $r -and @($r.V).Count -eq 1) { return [string]$r.V[0] }
        return $null
    }

    function SwVar($Ast) {
        if ($Ast.Splatted) { return $null }
        $raw = [string]$Ast.VariablePath.UserPath
        if ($raw -match '^(?i)env:(?<n>.+)$') {
            $value = [Environment]::GetEnvironmentVariable($Matches['n'])
            if ([string]::IsNullOrEmpty($value)) { return $null }
            return (SwR @($value))
        }
        $key = SwKey $Ast
        switch ($key) {
            'psscriptroot' { if ([string]::IsNullOrEmpty($ScriptFull)) { return $null }; return (SwR @([IO.Path]::GetDirectoryName($ScriptFull))) }
            'pscommandpath' { if ([string]::IsNullOrEmpty($ScriptFull)) { return $null }; return (SwR @($ScriptFull)) }
            'home' { return (SwR @(Get-HomeDirectory)) }
            'pwd' { if (SwBaseKnown) { return (SwR @($Base)) }; return $null }
            'null' { return (SwR @('')) }
            'true' { return (SwR @('True')) }
            'false' { return (SwR @('False')) }
        }
        if ($key.Contains(':') -or -not $assign.ContainsKey($key)) { return $null }
        if ($scriptDefaults.ContainsKey($key)) { $state.Extended = $true }
        if ($memo.ContainsKey($key)) { return $memo[$key] }
        if ($visiting.ContainsKey($key)) { return $null }
        $visiting[$key] = $true
        $result = $null
        $entries = @($assign[$key])
        if ($entries.Count -gt 0 -and @($entries | Where-Object { $null -eq $_ }).Count -eq 0) { $result = SwUnion $entries }
        $visiting.Remove($key)
        $memo[$key] = $result
        return $result
    }

    # The pieces of an expandable string in order: literal text (string) and nested expressions (AST); $null when the
    # text holds an escape the hook does not expand.
    function SwExpandParts($Ast) {
        $raw = $Ast.Extent.Text
        if ($raw.Contains('`')) { return $null }
        $start = 0
        $end = $raw.Length
        switch ([string]$Ast.StringConstantType) {
            'DoubleQuoted' { $start = 1; $end = $raw.Length - 1; if ($raw.Contains('""')) { return $null } }
            'DoubleQuotedHereString' {
                $start = $raw.IndexOf("`n") + 1
                $end = $raw.LastIndexOf('"@')
                if ($start -le 0 -or $end -lt $start) { return $null }
                while ($end -gt $start -and $raw[$end - 1] -in "`n", "`r") { $end-- }
            }
            'BareWord' { }
            default { return $null }
        }
        $parts = [System.Collections.Generic.List[object]]::new()
        $cursor = $start
        foreach ($n in @($Ast.NestedExpressions | Sort-Object { $_.Extent.StartOffset })) {
            $s = $n.Extent.StartOffset - $Ast.Extent.StartOffset
            $e = $n.Extent.EndOffset - $Ast.Extent.StartOffset
            if ($s -lt $cursor -or $e -gt $end) { return $null }
            $parts.Add($raw.Substring($cursor, $s - $cursor))
            $parts.Add($n)
            $cursor = $e
        }
        $parts.Add($raw.Substring($cursor, $end - $cursor))
        return , $parts
    }
    function SwExpand($Ast) {
        $pieces = SwExpandParts $Ast
        if ($null -eq $pieces) { return $null }
        $parts = [System.Collections.Generic.List[object]]::new()
        foreach ($piece in $pieces) {
            if ($piece -is [string]) { $parts.Add([string[]]@($piece)); continue }
            $r = SwEval $piece
            if ($null -eq $r) { return $null }
            $parts.Add([string[]]@($r.V))
        }
        $crossed = SwCross $parts
        if ($null -eq $crossed) { return $null }
        return (SwR ([string[]]$crossed))
    }

    # #5584: the fixed prefix of a target that is unresolved only in its last segment. SwPrefix gives the folders the
    # target lands in ("$out\$($i.Id).md" gives the value of $out), or $null when the target has another shape: it reads
    # an expandable string, Join-Path, and a variable assigned once to one of them. The unresolved piece must be a plain
    # variable or property read, no separator may follow it, and every value it can hold must be visible in the script as
    # data without a separator (SwLeafData), so it can never carry `..\`: a computed, accumulated, read or passed value
    # leaves the target unresolved.
    function SwUnwrap($Ast) {
        while ($null -ne $Ast) {
            $inner = switch ($Ast.GetType().Name) {
                'ParenExpressionAst' { $Ast.Pipeline }
                'SubExpressionAst' { if ($Ast.SubExpression.Statements.Count -eq 1) { $Ast.SubExpression.Statements[0] } }
                'PipelineAst' { if ($Ast.PipelineElements.Count -eq 1) { $Ast.PipelineElements[0] } }
                'CommandExpressionAst' { if ($Ast.Redirections.Count -eq 0) { $Ast.Expression } }
            }
            if ($null -eq $inner) { return $Ast }
            $Ast = $inner
        }
        return $null
    }
    # Whether an expression is data written in the script whose value, after reading the properties $Members on it, has no
    # path separator: a literal, an array, a hashtable that holds the property under a literal key, or a variable every
    # assignment of which is such data. Anything else (an operator, a method, a command, $_, an environment variable, a
    # tainted variable or one the script never assigns) is not.
    function SwLeafData($Ast, [string[]]$Members) {
        $a = SwUnwrap $Ast
        if ($null -eq $a) { return $false }
        switch ($a.GetType().Name) {
            { $_ -in 'StringConstantExpressionAst', 'ConstantExpressionAst' } { return $Members.Count -eq 0 -and [string]$a.Value -notmatch '[\\/:]|^\.+$' }
            'ExpandableStringExpressionAst' {
                $pieces = SwExpandParts $a
                if ($null -eq $pieces -or $Members.Count -gt 0) { return $false }
                foreach ($piece in $pieces) {
                    if ($piece -is [string]) { if ($piece -match '[\\/:]|^\.+$') { return $false } }
                    elseif (-not (SwLeafData $piece @())) { return $false }
                }
                return $true
            }
            'MemberExpressionAst' {
                if ($a.Static -or -not (SwKind $a.Member 'StringConstantExpressionAst')) { return $false }
                return (SwLeafData $a.Expression (@([string]$a.Member.Value) + $Members))
            }
            'ArrayLiteralAst' { foreach ($e in $a.Elements) { if (-not (SwLeafData $e $Members)) { return $false } }; return $true }
            'ArrayExpressionAst' { foreach ($s in $a.SubExpression.Statements) { if (-not (SwLeafData $s $Members)) { return $false } }; return $true }
            'ConvertExpressionAst' { return ([string]$a.Type.TypeName.FullName) -in 'pscustomobject', 'ordered', 'hashtable', 'string' -and (SwLeafData $a.Child $Members) }
            'HashtableAst' {
                if ($Members.Count -eq 0) { return $false }
                $value = $null
                foreach ($pair in $a.KeyValuePairs) {
                    if (-not (SwKind $pair.Item1 'StringConstantExpressionAst')) { return $false }
                    if ([string]$pair.Item1.Value -ieq $Members[0]) { $value = $pair.Item2 }
                }
                return $null -ne $value -and (SwLeafData $value @($Members | Select-Object -Skip 1))
            }
            'VariableExpressionAst' {
                $key = SwKey $a
                if ($a.Splatted -or $key.Contains(':') -or $visiting.ContainsKey($key) -or -not $assign.ContainsKey($key)) { return $false }
                $visiting[$key] = $true
                $ok = $true
                foreach ($entry in @($assign[$key])) { if ($null -eq $entry -or -not (SwLeafData $entry $Members)) { $ok = $false; break } }
                $visiting.Remove($key)
                return $ok
            }
        }
        return $false
    }
    # Whether nothing in the script can change its data behind the variable table. An allowlist: the only method calls are
    # string methods that return a new value and static calls of types that hold no script data, so `$items.Add(...)`
    # is out; also out are an assignment to a property or element, a splat, a `data` section, Add-Member, the variable:
    # drive and a parameter that names a variable to write (-OutVariable, -Variable and their abbreviations).
    function SwDataFrozen {
        if ($null -ne $state.DataFrozen) { return $state.DataFrozen }
        $state.DataFrozen = $false
        if ($Text -match '(?i)variable:|Add-Member') { return $false }
        foreach ($n in $nodes) {
            switch ($n.GetType().Name) {
                'DataStatementAst' { return $false }
                'VariableExpressionAst' { if ($n.Splatted) { return $false } }
                'CommandParameterAst' { if ($n.ParameterName -match '^(?i)(va?|var\w*|ov|outv\w*|pv|pipelinev\w*|ev|errorv\w*|wv|warningv\w*|iv|informationv\w*)$') { return $false } }
                'AssignmentStatementAst' {
                    $left = $n.Left
                    while ((SwKind $left 'ConvertExpressionAst') -or (SwKind $left 'AttributedExpressionAst')) { $left = $left.Child }
                    if (-not (SwKind $left 'VariableExpressionAst')) { return $false }
                }
                'InvokeMemberExpressionAst' {
                    if ($n.Static) { if ((SwTypeName $n.Expression) -notmatch '^((io\.)?(path|file|directory)|math|string|guid|datetime|regex|(text\.)?regularexpressions\.regex|text\.\w*encoding)$') { return $false } }
                    elseif (-not (SwKind $n.Member 'StringConstantExpressionAst') -or [string]$n.Member.Value -notin 'ToString', 'Trim', 'TrimEnd', 'TrimStart', 'Replace', 'Substring', 'Split', 'ToLower', 'ToLowerInvariant', 'ToUpper', 'ToUpperInvariant', 'PadLeft', 'PadRight', 'Contains', 'StartsWith', 'EndsWith') { return $false }
                }
            }
        }
        $state.DataFrozen = $true
        return $true
    }
    # Whether an unresolved piece is a plain variable, or a chain of property reads on one, that holds such data.
    function SwPlainRead($Ast) {
        $a = SwUnwrap $Ast
        return ((SwKind $a 'VariableExpressionAst') -or (SwKind $a 'MemberExpressionAst')) -and (SwDataFrozen) -and (SwLeafData $a @())
    }
    # Splits a string at its first unresolved piece: Head (the resolved values before it) or $null when what follows may
    # hold another separator.
    function SwSplitLeaf($Ast) {
        $pieces = SwExpandParts $Ast
        if ($null -eq $pieces) { return $null }
        $head = [System.Collections.Generic.List[object]]::new()
        $open = $false
        foreach ($piece in $pieces) {
            $r = if ($piece -is [string]) { SwR @($piece) } else { SwEval $piece }
            if ($null -eq $r) { if (-not (SwPlainRead $piece)) { return $null }; $open = $true; continue }
            if (-not $open) { $head.Add([string[]]@($r.V)); continue }
            if (@($r.V | Where-Object { $_ -match '[\\/]' }).Count -gt 0) { return $null }
        }
        $crossed = SwCross $head
        if (-not $open -or $null -eq $crossed) { return $null }
        return [pscustomobject]@{ Head = [string[]]$crossed }
    }
    function SwPrefix($Ast) {
        $a = SwUnwrap $Ast
        if ($null -eq $a) { return $null }
        if (SwKind $a 'VariableExpressionAst') {
            $key = SwKey $a
            if ($a.Splatted -or -not $assign.ContainsKey($key) -or $assign[$key].Count -ne 1 -or $null -eq $assign[$key][0] -or $visiting.ContainsKey($key)) { return $null }
            $visiting[$key] = $true
            $result = SwPrefix $assign[$key][0]
            $visiting.Remove($key)
            return $result
        }
        if (SwKind $a 'ExpandableStringExpressionAst') {
            $split = SwSplitLeaf $a
            if ($null -eq $split) { return $null }
            # The text before the unresolved piece must hold a separator; a trailing dot could complete a `..`.
            if (@($split.Head | Where-Object { $_ -notmatch '[\\/][^\\/]*(?<!\.)$' }).Count -gt 0) { return $null }
            return [string[]]@($split.Head | ForEach-Object { $_.Substring(0, $_.LastIndexOfAny([char[]]'\/') + 1) })
        }
        if ((SwKind $a 'CommandAst') -and $a.InvocationOperator -eq 'Unknown' -and $a.GetCommandName() -ieq 'join-path') {
            $order = SwJoinPathOrder $a
            if ($null -eq $order -or $order.Count -ne 2) { return $null }
            $parent = SwEval $order[0]
            if ($null -eq $parent) { return $null }
            $child = SwUnwrap $order[1]
            $folders = if (SwPlainRead $child) { , '' } else { $null }
            if ($null -eq $folders -and (SwKind $child 'ExpandableStringExpressionAst')) {
                $split = SwSplitLeaf $child
                if ($null -ne $split -and @($split.Head | Where-Object { $_ -match '[\\/]|\.$' }).Count -eq 0) { $folders = , '' } else { $folders = SwPrefix $child }
            }
            if ($null -eq $folders) { return $null }
            return [string[]]@(foreach ($p in $parent.V) { if ([string]::IsNullOrEmpty($p)) { return $null }; foreach ($f in $folders) { $p.TrimEnd('\', '/') + [IO.Path]::DirectorySeparatorChar + $f.TrimStart('\', '/') } })
        }
        return $null
    }

    function SwTypeName($Ast) {
        if (-not (SwKind $Ast 'TypeExpressionAst')) { return $null }
        $name = ([string]$Ast.TypeName.FullName).ToLowerInvariant()
        return ($name -replace '^system\.', '')
    }

    function SwInvokeValue($Ast) {
        if (-not (SwKind $Ast.Member 'StringConstantExpressionAst')) { return $null }
        $member = ([string]$Ast.Member.Value).ToLowerInvariant()
        # A call without arguments has a null Arguments collection: @($null) would be one null argument and no
        # zero-argument call (`[IO.Path]::GetTempPath()`) would resolve (#5518).
        $argAsts = @($Ast.Arguments | Where-Object { $null -ne $_ })
        $type = SwTypeName $Ast.Expression
        if ($Ast.Static -and $type -in 'io.path', 'path') {
            $values = @(foreach ($a in $argAsts) { $r = SwEval $a; if ($null -eq $r) { return $null }; , @($r.V) })
            if ($member -in 'combine', 'join') {
                if ($values.Count -eq 0) { return $null }
                $acc = @($values[0])
                foreach ($next in @($values | Select-Object -Skip 1)) {
                    $list = [System.Collections.Generic.List[string]]::new()
                    foreach ($a in $acc) { foreach ($b in $next) { $list.Add([IO.Path]::Combine($a, $b)) } }
                    if ($list.Count -gt 64) { return $null }
                    $acc = $list.ToArray()
                }
                return (SwR ([string[]]$acc))
            }
            if ($member -eq 'gettemppath' -and $values.Count -eq 0 -and -not $envChanged) { return (SwR @([IO.Path]::GetTempPath())) }
            if ($member -in 'getdirectoryname', 'getfilename', 'getfullpath' -and $values.Count -eq 1) {
                if ($member -eq 'getfullpath' -and -not (SwBaseKnown)) { return $null }
                $out = foreach ($v in $values[0]) {
                    switch ($member) {
                        'getdirectoryname' { [IO.Path]::GetDirectoryName($v) }
                        'getfilename' { [IO.Path]::GetFileName($v) }
                        default { Get-FullPath $v $Base }
                    }
                }
                if (@($out | Where-Object { $null -eq $_ }).Count -gt 0) { return $null }
                return (SwR ([string[]]@($out)))
            }
            return $null
        }
        if ($Ast.Static -and $type -eq 'environment') {
            if ($member -eq 'getenvironmentvariable' -and $argAsts.Count -eq 1) {
                $name = SwConst $argAsts[0]
                $value = if ($null -ne $name) { [Environment]::GetEnvironmentVariable($name) } else { $null }
                if ([string]::IsNullOrEmpty($value)) { return $null }
                return (SwR @($value))
            }
            return $null
        }
        if (-not $Ast.Static) {
            $receiver = SwEval $Ast.Expression
            if ($null -eq $receiver) { return $null }
            $constants = @(foreach ($a in $argAsts) { $c = SwConst $a; if ($null -eq $c) { return $null }; $c })
            $out = foreach ($v in $receiver.V) {
                switch ($member) {
                    'tostring' { if ($constants.Count -eq 0) { $v } else { return $null } }
                    'trim' { if ($constants.Count -eq 0) { $v.Trim() } else { $v.Trim(([string]$constants[0]).ToCharArray()) } }
                    'trimend' { if ($constants.Count -eq 0) { $v.TrimEnd() } else { $v.TrimEnd(([string]$constants[0]).ToCharArray()) } }
                    'trimstart' { if ($constants.Count -eq 0) { $v.TrimStart() } else { $v.TrimStart(([string]$constants[0]).ToCharArray()) } }
                    'replace' { if ($constants.Count -eq 2) { $v.Replace([string]$constants[0], [string]$constants[1]) } else { return $null } }
                    default { return $null }
                }
            }
            return (SwR ([string[]]@($out)))
        }
        return $null
    }

    # Whether an expression is or may hold an array. Cycle-safe and linear: the variables that may hold an array are
    # computed once as a fixpoint over the assignment table (a variable may hold one when an assignment contains an
    # array literal/expression or reads a variable that may), then each expression is a direct scan.
    $arrayInfoMemo = @{}
    $arrayHolder = @{ Set = $null }
    function SwArrayInfo($Ast) {
        $memoKey = "$($Ast.Extent.StartOffset):$($Ast.Extent.EndOffset):$($Ast.GetType().Name)"
        if ($arrayInfoMemo.ContainsKey($memoKey)) { return $arrayInfoMemo[$memoKey] }
        $direct = $false
        $vars = [System.Collections.Generic.HashSet[string]]::new()
        foreach ($n in (@($Ast) + @($Ast.FindAll({ param($a) $true }, $true)))) {
            $t = $n.GetType().Name
            if ($t -in 'ArrayLiteralAst', 'ArrayExpressionAst') { $direct = $true }
            elseif ($t -eq 'VariableExpressionAst') { [void]$vars.Add((SwKey $n)) }
        }
        $info = [pscustomobject]@{ Direct = $direct; Vars = $vars }
        $arrayInfoMemo[$memoKey] = $info
        return $info
    }
    function SwMayBeArray($Ast) {
        if ($null -eq $Ast) { return $false }
        if ($null -eq $arrayHolder.Set) {
            $set = [System.Collections.Generic.HashSet[string]]::new()
            foreach ($k in @($typedArrays.Keys)) { [void]$set.Add([string]$k) }
            $changed = $true
            while ($changed) {
                $changed = $false
                foreach ($key in @($assign.Keys)) {
                    if ($set.Contains($key)) { continue }
                    foreach ($entry in @($assign[$key])) {
                        if ($null -eq $entry) { continue }
                        $i = SwArrayInfo $entry
                        $hit = $i.Direct
                        if (-not $hit) { foreach ($v in $i.Vars) { if ($set.Contains($v)) { $hit = $true; break } } }
                        if ($hit) { [void]$set.Add($key); $changed = $true; break }
                    }
                }
            }
            $arrayHolder.Set = $set
        }
        $info = SwArrayInfo $Ast
        if ($info.Direct) { return $true }
        foreach ($v in $info.Vars) { if ($arrayHolder.Set.Contains($v)) { return $true } }
        return $false
    }

    function SwBinary($Ast) {
        $op = [string]$Ast.Operator
        if ($op -eq 'Plus') {
            # Array + value appends in PowerShell; only a string concatenation can be modelled, so an operand that
            # is or may hold an array (or several values) is not evaluated.
            if ((SwMayBeArray $Ast.Left) -or (SwMayBeArray $Ast.Right)) { return $null }
            $l = SwEval $Ast.Left
            $r = SwEval $Ast.Right
            if ($null -eq $l -or $null -eq $r) { return $null }
            if (@($l.V).Count -gt 1 -or @($r.V).Count -gt 1) { return $null }
            $parts = [System.Collections.Generic.List[object]]::new()
            $parts.Add([string[]]@($l.V)); $parts.Add([string[]]@($r.V))
            $crossed = SwCross $parts
            if ($null -eq $crossed) { return $null }
            return (SwR ([string[]]$crossed))
        }
        if ($op -eq 'Format') {
            $format = SwConst $Ast.Left
            if ($null -eq $format) { return $null }
            $argAsts = if (SwKind $Ast.Right 'ArrayLiteralAst') { @($Ast.Right.Elements) } else { @($Ast.Right) }
            $values = @(foreach ($a in $argAsts) { $c = SwConst $a; if ($null -eq $c) { return $null }; $c })
            try { return (SwR @([string]::Format($format, [object[]]$values))) } catch { return $null }
        }
        return $null
    }

    # The path arguments of a Join-Path call in the order they are joined; $null when a parameter is unknown.
    function SwJoinPathOrder($Ast) {
        $named = @{}
        $positional = [System.Collections.Generic.List[object]]::new()
        $elements = @($Ast.CommandElements | Select-Object -Skip 1)
        for ($i = 0; $i -lt $elements.Count; $i++) {
            $e = $elements[$i]
            if (SwKind $e 'CommandParameterAst') {
                $p = $e.ParameterName.ToLowerInvariant()
                $slot = if ($p.Length -ge 2 -and 'path'.StartsWith($p)) { 'path' } elseif ($p.Length -ge 2 -and 'childpath'.StartsWith($p)) { 'childpath' } elseif ($p.Length -ge 2 -and 'additionalchildpath'.StartsWith($p)) { 'additional' } else { return $null }
                if ($null -ne $e.Argument) { $named[$slot] = $e.Argument }
                elseif ($i + 1 -lt $elements.Count) { $named[$slot] = $elements[$i + 1]; $i++ }
                else { return $null }
            }
            else { $positional.Add($e) }
        }
        $order = [System.Collections.Generic.List[object]]::new()
        $p = 0
        foreach ($slot in 'path', 'childpath') {
            if ($named.ContainsKey($slot)) { $order.Add($named[$slot]) }
            elseif ($p -lt $positional.Count) { $order.Add($positional[$p]); $p++ }
            else { return $null }
        }
        foreach ($extra in @($positional | Select-Object -Skip $p)) { $order.Add($extra) }
        if ($named.ContainsKey('additional')) { $order.Add($named['additional']) }
        return , $order
    }
    # #5996: the value of `(Resolve-Path X).Path` when X resolves to literal paths that exist ($Ast is the command).
    function SwResolvePath($Ast) {
        if ($Ast.InvocationOperator -ne 'Unknown' -or @($functions.Keys | Where-Object { $_ -match '(^|:)(resolve|join)-path$' }).Count -gt 0) { return $null }
        $elements = @($Ast.CommandElements | Select-Object -Skip 1)
        if ($elements.Count -eq 2 -and (SwKind $elements[0] 'CommandParameterAst') -and $null -eq $elements[0].Argument -and $elements[0].ParameterName -in 'Path', 'LiteralPath') { $elements = @($elements[1]) }
        if ($elements.Count -ne 1 -or (SwKind $elements[0] 'CommandParameterAst')) { return $null }
        $r = SwEval $elements[0]
        if ($null -eq $r) { return $null }
        $out = [System.Collections.Generic.List[string]]::new()
        foreach ($v in $r.V) {
            if ($v -match '[*?\[]|::|^[A-Za-z]:(?![\\/])' -or (-not [IO.Path]::IsPathRooted($v) -and -not (SwBaseKnown))) { return $null }
            $full = Get-FullPath $v $Base
            if ($null -eq $full -or -not (Test-Path -LiteralPath $full)) { return $null }
            $out.Add($full)
        }
        $state.Extended = $true
        return (SwR $out.ToArray())
    }

    function SwCommandValue($Ast) {
        $name = $Ast.GetCommandName()
        if ($null -eq $name -or $Ast.InvocationOperator -ne 'Unknown') { return $null }
        $lname = $name.ToLowerInvariant()
        if ($lname -eq 'join-path') {
            $order = SwJoinPathOrder $Ast
            if ($null -eq $order) { return $null }
            $acc = $null
            foreach ($o in $order) {
                $r = SwEval $o
                if ($null -eq $r) { return $null }
                if ($null -eq $acc) { $acc = @($r.V); continue }
                $list = [System.Collections.Generic.List[string]]::new()
                $sep = [string][IO.Path]::DirectorySeparatorChar
                foreach ($a in $acc) { foreach ($b in $r.V) { $list.Add($(if ($a -eq '') { $b } else { $a.TrimEnd('\', '/') + $sep + $b.TrimStart('\', '/') })) } }
                if ($list.Count -gt 64) { return $null }
                $acc = $list.ToArray()
            }
            return (SwR ([string[]]$acc))
        }
        return $null
    }

    # Every resolved value passes through here: a value longer than 8192 characters (a string that doubles per
    # assignment through -f, Join-Path, Combine, .Replace, ...) is unresolved, so no site can stall the hook.
    function SwEval($Ast) {
        $result = SwEvalCore $Ast
        if ($null -eq $result) { return $null }
        foreach ($v in $result.V) { if ($null -ne $v -and $v.Length -gt 8192) { return $null } }
        return $result
    }
    function SwEvalCore($Ast) {
        if ($null -eq $Ast) { return $null }
        switch ($Ast.GetType().Name) {
            'StringConstantExpressionAst' { return (SwR @([string]$Ast.Value)) }
            'ConstantExpressionAst' { return (SwR @([string]$Ast.Value)) }
            'ExpandableStringExpressionAst' { return (SwExpand $Ast) }
            'VariableExpressionAst' { return (SwVar $Ast) }
            'ParenExpressionAst' { return (SwEval $Ast.Pipeline) }
            'SubExpressionAst' { if ($Ast.SubExpression.Statements.Count -eq 1) { return (SwEval $Ast.SubExpression.Statements[0]) }; return $null }
            'PipelineAst' { if ($Ast.PipelineElements.Count -eq 1) { return (SwEval $Ast.PipelineElements[0]) }; return $null }
            'CommandExpressionAst' { if ($Ast.Redirections.Count -gt 0) { return $null }; return (SwEval $Ast.Expression) }
            'ArrayLiteralAst' { return (SwUnion @($Ast.Elements)) }
            'ArrayExpressionAst' { return (SwUnion @($Ast.SubExpression.Statements)) }
            'BinaryExpressionAst' { return (SwBinary $Ast) }
            'ConvertExpressionAst' { if (([string]$Ast.Type.TypeName.FullName) -in 'string', 'System.String') { return (SwEval $Ast.Child) }; return $null }
            'InvokeMemberExpressionAst' {
                if ($Ast.Static -and (SwTypeName $Ast.Expression) -in 'io.directory', 'directory' -and ([string]$Ast.Member.Value) -ieq 'GetCurrentDirectory' -and (SwBaseKnown)) { return (SwR @($Base)) }
                return (SwInvokeValue $Ast)
            }
            'MemberExpressionAst' {
                if (-not (SwKind $Ast.Member 'StringConstantExpressionAst')) { return $null }
                $member = ([string]$Ast.Member.Value).ToLowerInvariant()
                if ($member -eq 'path' -and -not $Ast.Static) {
                    $cmd = SwUnwrap $Ast.Expression
                    if ((SwKind $cmd 'CommandAst') -and $cmd.GetCommandName() -ieq 'Resolve-Path') { return (SwResolvePath $cmd) }
                }
                if ($member -eq 'path' -and (SwBaseKnown)) {
                    $inner = $Ast.Expression
                    if (SwKind $inner 'ParenExpressionAst') {
                        $cmd = $inner.Pipeline.PipelineElements | Select-Object -First 1
                        if ($inner.Pipeline.PipelineElements.Count -eq 1 -and (SwKind $cmd 'CommandAst') -and $cmd.GetCommandName() -in 'Get-Location', 'pwd', 'gl') { return (SwR @($Base)) }
                    }
                    if ((SwKind $inner 'VariableExpressionAst') -and (SwKey $inner) -eq 'pwd') { return (SwR @($Base)) }
                }
                if ($member -eq 'currentdirectory' -and $Ast.Static -and (SwTypeName $Ast.Expression) -eq 'environment' -and (SwBaseKnown)) { return (SwR @($Base)) }
                return $null
            }
            'CommandAst' { return (SwCommandValue $Ast) }
            default { return $null }
        }
    }

    # Cmdlet parameters: the ones that take a value and the switches, so a value is never taken for a path.
    $valueParams = 'path', 'literalpath', 'pspath', 'lp', 'filepath', 'destination', 'destinationpath', 'outfile', 'value', 'encoding', 'inputobject', 'itemtype', 'type', 'name', 'stream', 'filter', 'include', 'exclude', 'width', 'newname', 'credential', 'delimiter', 'erroraction', 'ea', 'warningaction', 'wa', 'informationaction', 'ia', 'errorvariable', 'ev', 'outvariable', 'ov', 'pipelinevariable', 'pv', 'outbuffer', 'ob', 'uri', 'method', 'body', 'contenttype', 'headers', 'totalcount', 'tail', 'compressionlevel', 'variable', 'depth', 'property', 'typename', 'argumentlist', 'comobject'
    $switchParams = 'force', 'nonewline', 'passthru', 'whatif', 'confirm', 'append', 'noclobber', 'recurse', 'verbose', 'debug', 'usebasicparsing', 'noheader', 'notypeinformation', 'raw', 'update', 'quotefields'
    $allParams = @($valueParams) + @($switchParams)
    $aliases = @{ sc = 'set-content'; ac = 'add-content'; clc = 'clear-content'; tee = 'tee-object'; ni = 'new-item'; mkdir = 'new-item'; md = 'new-item'; cpi = 'copy-item'; copy = 'copy-item'; cp = 'copy-item'; mi = 'move-item'; move = 'move-item'; mv = 'move-item'; ren = 'rename-item'; rni = 'rename-item'; iwr = 'invoke-webrequest'; irm = 'invoke-restmethod' }
    $pathSlot = @('path', 'literalpath', 'pspath', 'lp')
    $specs = @{
        'set-content'        = @{ Slots = @($pathSlot, @('value')); Want = 0 }
        'add-content'        = @{ Slots = @($pathSlot, @('value')); Want = 0 }
        'clear-content'      = @{ Slots = @(, $pathSlot); Want = 0 }
        'out-file'           = @{ Slots = @((@('filepath') + $pathSlot), @('encoding')); Want = 0 }
        'tee-object'         = @{ Slots = @(, @('filepath', 'literalpath', 'lp')); Want = 0; OptionalWhenNamed = 'variable' }
        'export-csv'         = @{ Slots = @(, $pathSlot); Want = 0 }
        'export-clixml'      = @{ Slots = @(, $pathSlot); Want = 0 }
        'new-item'           = @{ Slots = @(@('path'), @('name')); Want = 0; Join = 'name' }
        'copy-item'          = @{ Slots = @($pathSlot, @('destination')); Want = 1 }
        'move-item'          = @{ Slots = @($pathSlot, @('destination')); Want = 1 }
        'rename-item'        = @{ Slots = @($pathSlot, @('newname')); Want = 0; Rename = $true }
        'invoke-webrequest'  = @{ Slots = @(, @('uri')); Named = 'outfile' }
        'invoke-restmethod'  = @{ Slots = @(, @('uri')); Named = 'outfile' }
        'expand-archive'     = @{ Slots = @($pathSlot, @('destinationpath')); Want = 1; DefaultCurrent = $true }
        'compress-archive'   = @{ Slots = @($pathSlot, @('destinationpath')); Want = 1 }
    }
    $cwdCommands = 'set-location', 'cd', 'sl', 'chdir', 'push-location', 'pushd', 'pop-location', 'popd'
    $safeNames = 'foreach-object', '%', 'where-object', '?', 'resolve-path', 'convert-path', 'start-sleep', 'sleep', 'set-strictmode', 'add-member', 'remove-item', 'ri', 'rm', 'del', 'erase', 'rd', 'rmdir', 'read-host', 'clear-host', 'cls', 'clear', 'new-guid', 'new-timespan', 'import-csv', 'import-clixml', 'echo', 'cat', 'type', 'ls', 'dir', 'gci', 'gc', 'gi', 'gl', 'pwd', 'select', 'where', 'sort', 'measure', 'ft', 'fl', 'fw', 'gm', 'group', 'compare-object', 'join-path', 'split-path'
    $safePattern = '^(get|test|write|select|where|format|measure|sort|group|compare|convertto|convertfrom)-|^out-(string|null|host|default)$'
    $safeNew = '^(system\.)?(management\.automation\.)?(psobject|pscustomobject)$|stringbuilder|^(system\.)?collections\.|^hashtable$|^(system\.)?(version|datetime|timespan|uri)$|stringreader|stringwriter|memorystream|utf8encoding|cryptography\.'
    $safeStatic = '^(io\.path|path|math|string|convert|guid|datetime|datetimeoffset|environment|(text\.)?regularexpressions\.regex|regex|text\..+|uri|array|char|int|int32|int64|double|bitconverter|console|timespan|version|globalization\..+|collections\..+|linq\..+|security\.cryptography\..+|io\.streamreader|io\.stringreader|io\.stringwriter|io\.memorystream|pscustomobject|psobject|hashtable|ordered|bool|byte|decimal|stringcomparison)$'
    $safeInstance = 'append', 'appendline', 'appendformat', 'add', 'addrange', 'contains', 'containskey', 'containsvalue', 'startswith', 'endswith', 'trim', 'trimend', 'trimstart', 'split', 'substring', 'replace', 'tostring', 'tolower', 'tolowerinvariant', 'toupper', 'toupperinvariant', 'indexof', 'lastindexof', 'insert', 'remove', 'removeat', 'padleft', 'padright', 'normalize', 'equals', 'gettype', 'getenumerator', 'clone', 'toarray', 'tolist', 'where', 'foreach', 'first', 'match', 'ismatch', 'matches', 'gethashcode', 'compareto', 'sort', 'reverse', 'join', 'write', 'writeline', 'flush', 'close', 'dispose', 'getbytes', 'getstring', 'tochararray', 'elementat', 'select', 'any', 'all', 'readtoend', 'readline', 'read', 'peek', 'getvalue'

    # Whether an expression reads no variable but $PSScriptRoot, $PSCommandPath and the script parameters $Known: the
    # variable table ignores order, so any other variable could still be empty when the expression runs (#5996).
    function SwReadsOnly($Ast, [string[]]$Known) {
        return @($Ast.FindAll({ param($x) $x -is [System.Management.Automation.Language.VariableExpressionAst] }, $true) | Where-Object { (SwKey $_) -notin (@('psscriptroot', 'pscommandpath') + $Known) }).Count -eq 0
    }
    # Whether the first thing a script does with parameter $Parameter is a top-level `if (-not $P) { $P = ... }` (no else,
    # one statement, no begin or process block that could run first): a parameter the command does not pass is empty
    # until then, so nothing reads the empty value.
    function SwFilledWhenEmpty($Parameter) {
        $key = SwKey $Parameter.Name
        if ($null -ne $root.BeginBlock -or $null -ne $root.ProcessBlock) { return $false }
        $first = $nodes | Where-Object { (SwKind $_ 'VariableExpressionAst') -and -not [object]::ReferenceEquals($_, $Parameter.Name) -and (SwKey $_) -eq $key } | Sort-Object { $_.Extent.StartOffset } | Select-Object -First 1
        if ($null -eq $first -or $null -eq $root.EndBlock) { return $false }
        foreach ($statement in $root.EndBlock.Statements) {
            if (-not (SwKind $statement 'IfStatementAst') -or $statement.Clauses.Count -ne 1 -or $null -ne $statement.ElseClause) { continue }
            $condition = SwUnwrap $statement.Clauses[0].Item1
            if (-not (SwKind $condition 'UnaryExpressionAst') -or [string]$condition.TokenKind -notin 'Not', 'Exclaim' -or -not [object]::ReferenceEquals($condition.Child, $first)) { continue }
            $body = @($statement.Clauses[0].Item2.Statements)
            return $body.Count -eq 1 -and (SwKind $body[0] 'AssignmentStatementAst') -and [string]$body[0].Operator -eq 'Equals' -and (SwKind $body[0].Left 'VariableExpressionAst') -and (SwKey $body[0].Left) -eq $key -and
                (SwReadsOnly $body[0].Right @($scriptParams | ForEach-Object { SwKey $_.Name }))
        }
        return $false
    }

    # The bound arguments of a cmdlet call: named parameters (canonical, unique prefixes) and positional ones.
    function SwBind($Command) {
        $b = @{ Ok = $true; Named = @{}; Pos = [System.Collections.Generic.List[object]]::new() }
        $elements = @($Command.CommandElements | Select-Object -Skip 1)
        for ($i = 0; $i -lt $elements.Count; $i++) {
            $e = $elements[$i]
            if (SwKind $e 'VariableExpressionAst') { if ($e.Splatted) { $b.Ok = $false; continue } }
            if (-not (SwKind $e 'CommandParameterAst')) { $b.Pos.Add($e); continue }
            $p = $e.ParameterName.ToLowerInvariant()
            $matched = @($allParams | Where-Object { $_ -eq $p })
            if ($matched.Count -eq 0 -and $p.Length -ge 2) { $matched = @($allParams | Where-Object { $_.StartsWith($p) }) }
            if ($matched.Count -ne 1) { $b.Ok = $false; continue }
            $canonical = [string]$matched[0]
            if ($null -ne $e.Argument) { $b.Named[$canonical] = $e.Argument }
            elseif ($canonical -in $switchParams) { $b.Named[$canonical] = $true }
            elseif ($i + 1 -lt $elements.Count -and -not (SwKind $elements[$i + 1] 'CommandParameterAst')) { $b.Named[$canonical] = $elements[$i + 1]; $i++ }
            else { $b.Ok = $false }
        }
        return $b
    }
    function SwSlot($Bound, $Slots, [int]$Want) {
        $p = 0
        for ($i = 0; $i -lt $Slots.Count; $i++) {
            $named = $null
            foreach ($alias in $Slots[$i]) { if ($Bound.Named.ContainsKey($alias)) { $named = $Bound.Named[$alias]; break } }
            if ($null -ne $named) { if ($i -eq $Want) { return $named }; continue }
            if ($p -lt $Bound.Pos.Count) { if ($i -eq $Want) { return $Bound.Pos[$p] }; $p++ }
        }
        return $null
    }
    function SwAddSite($Extent, $Candidates, [string]$What, $Prefix = $null) {
        $sites.Add([pscustomobject]@{ Candidates = $Candidates; What = $What; Prefix = $Prefix })
        $ranges.Add($Extent)
    }
    function SwJoinLeaf($Parents, $Leaves) {
        $list = [System.Collections.Generic.List[string]]::new()
        foreach ($a in $Parents) { foreach ($b in $Leaves) { $list.Add($(if ($a -eq '') { $b } else { $a.TrimEnd('\', '/') + [IO.Path]::DirectorySeparatorChar + $b.TrimStart('\', '/') })) } }
        if ($list.Count -gt 64) { return $null }
        return $list.ToArray()
    }

    try {
        $parseErrors = $null
        $parseTokens = $null
        $root = [System.Management.Automation.Language.Parser]::ParseInput($Text, [ref]$parseTokens, [ref]$parseErrors)
        if ($null -eq $root -or $parseErrors.Count -gt 0) { return [pscustomobject]@{ Verdict = 'Unknown'; Detail = 'the script does not parse' } }
        $nodes = @($root.FindAll({ param($a) $true }, $true))
        $commands = @($nodes | Where-Object { $_.GetType().Name -eq 'CommandAst' })
        # The environment is also changed by an assignment whose target list holds `$env:X` (`$env:TMP, $y = ...`), by a
        # foreach variable `foreach ($env:TMP in ...)` and by `[ref]$env:X`, none of which the text patterns above see (#5518).
        $holdsEnvVariable = { param($Ast) @($Ast.FindAll({ param($x) $x -is [System.Management.Automation.Language.VariableExpressionAst] -and ([string]$x.VariablePath.UserPath) -match '^(?i)env:' }, $true)).Count -gt 0 }
        foreach ($n in $nodes) {
            if ($n -is [System.Management.Automation.Language.AssignmentStatementAst] -and (& $holdsEnvVariable $n.Left)) { $envChanged = $true; break }
            if ($n -is [System.Management.Automation.Language.ForEachStatementAst] -and (& $holdsEnvVariable $n.Variable)) { $envChanged = $true; break }
            if ($n -is [System.Management.Automation.Language.ConvertExpressionAst] -and ([string]$n.Type.TypeName.FullName) -ieq 'ref' -and (& $holdsEnvVariable $n.Child)) { $envChanged = $true; break }
        }
        $functions = @{}
        foreach ($f in @($nodes | Where-Object { $_.GetType().Name -eq 'FunctionDefinitionAst' })) { $functions[$f.Name.ToLowerInvariant()] = $f }

        if (@($nodes | Where-Object { $_.GetType().Name -in 'UsingStatementAst', 'TypeDefinitionAst' }).Count -gt 0) { $opaque.Add('a using statement or a class') }
        if ($Text -match '(?i)\bCurrentDirectory\b') { $state.CwdChanged = $true }
        if ($envChanged) { $opaque.Add('a script that changes the environment') }
        # A function that shadows a command the analysis models (Join-Path) makes its value rules wrong.
        if ($functions.ContainsKey('join-path')) { $opaque.Add('a function named Join-Path') }
        if ($functions.Keys | Where-Object { $_ -in $aliases.Keys -or $_ -in $specs.Keys }) { $opaque.Add('a function that shadows a cmdlet') }
        foreach ($c in $commands) {
            $n = $c.GetCommandName()
            if ($null -ne $n -and $n.ToLowerInvariant() -in $cwdCommands) { $state.CwdChanged = $true }
        }

        # Variable table: every assignment, flow-insensitive; a variable the analysis cannot follow is tainted ($null entry).
        foreach ($a in @($nodes | Where-Object { $_.GetType().Name -eq 'AssignmentStatementAst' })) {
            $left = $a.Left
            while ((SwKind $left 'ConvertExpressionAst') -or (SwKind $left 'AttributedExpressionAst')) { $left = $left.Child }
            if (SwKind $left 'VariableExpressionAst') {
                # A variable declared with an array type ([string[]]$a = ...) holds an array whatever its value looks like.
                $declared = $a.Left
                while ((SwKind $declared 'ConvertExpressionAst') -or (SwKind $declared 'AttributedExpressionAst')) {
                    if ((SwKind $declared 'ConvertExpressionAst') -and ([string]$declared.Type.TypeName.FullName) -match '\[\]$|^(?i)array$|collection|list') { $typedArrays[(SwKey $left)] = $true }
                    $declared = $declared.Child
                }
                if ([string]$a.Operator -eq 'Equals') {
                    $right = $a.Right
                    SwAdd (SwKey $left) $right
                }
                else { SwAdd (SwKey $left) $null }
            }
            else { SwTaint $left }
        }
        foreach ($f in @($nodes | Where-Object { $_.GetType().Name -eq 'ForEachStatementAst' })) { SwAdd (SwKey $f.Variable) $f.Condition }
        foreach ($u in @($nodes | Where-Object { $_.GetType().Name -eq 'UnaryExpressionAst' -and [string]$_.TokenKind -in 'PlusPlus', 'MinusMinus', 'PostfixPlusPlus', 'PostfixMinusMinus' })) { SwTaint $u.Child }
        foreach ($r in @($nodes | Where-Object { $_.GetType().Name -eq 'ConvertExpressionAst' -and $_.StaticType -eq [ref] })) { SwTaint $r.Child }
        foreach ($c in $commands) {
            $elements = @($c.CommandElements)
            for ($i = 0; $i -lt $elements.Count; $i++) {
                if ((SwKind $elements[$i] 'CommandParameterAst') -and $elements[$i].ParameterName -match '^(?i)(ov|ev|wv|iv|pv|outv\w*|errorv\w*|warningv\w*|informationv\w*|pipelinev\w*|variable)$') {
                    $target = if ($null -ne $elements[$i].Argument) { $elements[$i].Argument } elseif ($i + 1 -lt $elements.Count) { $elements[$i + 1] } else { $null }
                    if ($null -ne $target) { SwAdd (([string]$target.Extent.Text).Trim('''"$ ').ToLowerInvariant()) $null }
                }
            }
        }

        # Parameters: a function's come from the literal arguments of its calls in this script (and their defaults);
        # every other parameter (script or script-block param block, class method) is tainted.
        $functionParams = [System.Collections.Generic.HashSet[object]]::new()
        $tainted = @{}
        foreach ($name in $functions.Keys) {
            $fn = $functions[$name]
            $params = @(if ($null -ne $fn.Parameters) { $fn.Parameters } elseif ($null -ne $fn.Body.ParamBlock) { $fn.Body.ParamBlock.Parameters })
            foreach ($p in $params) { [void]$functionParams.Add($p) }
            $fnText = $fn.Extent.Text
            $pipeline = $fnText -match '(?i)ValueFromPipeline|\$input\b|\$args\b|\bprocess\s*\{|\bdynamicparam\b|PSBoundParameters'
            foreach ($p in $params) {
                if ($pipeline) { SwAdd (SwKey $p.Name) $null }
                elseif ($null -ne $p.DefaultValue) { SwAdd (SwKey $p.Name) $p.DefaultValue }
            }
            foreach ($call in @($commands | Where-Object { $null -ne $_.GetCommandName() -and $_.GetCommandName().ToLowerInvariant() -eq $name -and $_.InvocationOperator -eq 'Unknown' })) {
                $elements = @($call.CommandElements | Select-Object -Skip 1)
                $positionalParams = @($params)
                $bound = [System.Collections.Generic.HashSet[object]]::new()
                $ok = $true
                $position = 0
                for ($i = 0; $i -lt $elements.Count -and $ok; $i++) {
                    $e = $elements[$i]
                    if ((SwKind $e 'VariableExpressionAst') -and $e.Splatted) { $ok = $false; break }
                    if (SwKind $e 'CommandParameterAst') {
                        $found = @($params | Where-Object { (SwKey $_.Name) -eq $e.ParameterName.ToLowerInvariant() })
                        if ($found.Count -eq 0) { $found = @($params | Where-Object { (SwKey $_.Name).StartsWith($e.ParameterName.ToLowerInvariant()) }) }
                        if ($found.Count -ne 1) { $ok = $false; break }
                        $param = $found[0]
                        [void]$bound.Add($param)
                        if ($null -ne $e.Argument) { SwAdd (SwKey $param.Name) $e.Argument }
                        elseif ($param.StaticType -eq [switch]) { SwAdd (SwKey $param.Name) $null }
                        elseif ($i + 1 -lt $elements.Count -and -not (SwKind $elements[$i + 1] 'CommandParameterAst')) { SwAdd (SwKey $param.Name) $elements[$i + 1]; $i++ }
                        else { $ok = $false }
                        continue
                    }
                    while ($position -lt $positionalParams.Count -and $bound.Contains($positionalParams[$position])) { $position++ }
                    if ($position -ge $positionalParams.Count) { $ok = $false; break }
                    [void]$bound.Add($positionalParams[$position])
                    SwAdd (SwKey $positionalParams[$position].Name) $e
                    $position++
                }
                if (-not $ok) { foreach ($p in $params) { SwAdd (SwKey $p.Name) $null } }
            }
        }
        # #3896: a parameter of the script itself that the launching command passes a literal (`-Sp 'D:\x'`) takes
        # that literal; a non-literal or ambiguous one stays tainted, and an unsupplied one too unless its literal
        # default applies (#3240, below). Only a string or untyped parameter is bound (a switch or an array does not
        # hold one literal).
        $scriptParams = @(if ($null -ne $root.ParamBlock) { $root.ParamBlock.Parameters })
        # An [Alias()] changes which parameter a name or prefix binds (aliases win before prefixes): bind nothing then.
        $anyAlias = @($scriptParams | Where-Object { @($_.Attributes | Where-Object { $_.TypeName.FullName -match '(?i)(^|\.)Alias(Attribute)?$' }).Count -gt 0 }).Count -gt 0
        # #3240: bind the launching command's arguments the way PowerShell does, conservatively. Named arguments bind
        # by exact name (a prefix could be a common parameter or one PowerShell binds instead); a switch takes no
        # value (`-Name:value` only); a value parameter takes the next argument. Positional arguments then fill the
        # value parameters not named, in declaration order (switches are never positional), but only when every
        # argument was placed (Complete) and the param() block has no explicit Position, parameter set, remaining-
        # arguments parameter or PositionalBinding setting. A parameter the command does not pass takes its default
        # only when that default is a string literal, every argument was placed, the host ran with -NoProfile (a
        # profile could set $PSDefaultParameterValues), the parameter is not Mandatory and the script has no
        # dynamicparam block. Anything else
        # leaves the parameter tainted (unresolved), as before.
        $boundLiteral = @{}
        $boundCount = @{}
        $defaultsAllowed = $false
        # `${variable:Path} = ...` (the variable: drive) reassigns a parameter without an assignment the table tracks,
        # so a script that names the drive binds nothing from the launch (second review of #3240).
        if ($null -ne $LaunchArgs -and $LaunchArgs.PSObject.Properties['Items'] -and -not $anyAlias -and $Text -notmatch '(?i)variable:') {
            $placed = [bool]$LaunchArgs.Complete
            $ownerOf = { param([string]$n) @($scriptParams | Where-Object { (SwKey $_.Name) -eq $n }) }
            $positional = [System.Collections.Generic.List[object]]::new()
            $items = @($LaunchArgs.Items)
            for ($i = 0; $i -lt $items.Count; $i++) {
                $item = $items[$i]
                if (-not $item.IsName) { $positional.Add($item); continue }
                $owners = @(& $ownerOf $item.Name)
                if ($item.Name -eq '' -or $owners.Count -ne 1) { $placed = $false; continue }
                $owner = $owners[0]
                $boundCount[$owner] = 1 + $(if ($boundCount.ContainsKey($owner)) { $boundCount[$owner] } else { 0 })
                if ($owner.StaticType -eq [switch]) { continue }
                $value = $null
                if ($item.HasInline) { $value = $item.Inline }
                elseif ($i + 1 -lt $items.Count -and -not $items[$i + 1].IsName) { $value = $items[$i + 1].Value; $i++ }
                else { $placed = $false }
                $boundLiteral[$owner] = $value
            }
            # [CmdletBinding(PositionalBinding=$false)] is an attribute of the param block that its Extent leaves out.
            $paramBlockText = if ($null -ne $root.ParamBlock) { (@($root.ParamBlock.Attributes | ForEach-Object { [string]$_.Extent.Text }) + [string]$root.ParamBlock.Extent.Text) -join "`n" } else { '' }
            $positionsKnown = $paramBlockText -notmatch '(?i)\b(Position|ParameterSetName|ValueFromRemainingArguments|PositionalBinding)\b'
            if ($positional.Count -gt 0) {
                if (-not $placed -or -not $positionsKnown) { $placed = $false }
                else {
                    $slots = @($scriptParams | Where-Object { $_.StaticType -ne [switch] -and -not $boundCount.ContainsKey($_) })
                    if ($positional.Count -gt $slots.Count) { $placed = $false }
                    else {
                        for ($j = 0; $j -lt $positional.Count; $j++) { $boundCount[$slots[$j]] = 1; $boundLiteral[$slots[$j]] = $positional[$j].Value; $state.LaunchDerived = $true }
                    }
                }
            }
            # Positional bindings stand only when every argument was placed; named literals stand regardless (#3896).
            if (-not $placed) {
                foreach ($sp in $scriptParams) {
                    $named = @($items | Where-Object { $_.IsName -and $_.Name -eq (SwKey $sp.Name) }).Count -gt 0
                    if (-not $named) { $boundLiteral.Remove($sp); $boundCount.Remove($sp) }
                }
            }
            $defaultsAllowed = $placed -and [bool]$LaunchArgs.NoProfile -and ($null -eq $root.DynamicParamBlock)
        }
        foreach ($p in @($nodes | Where-Object { $_.GetType().Name -eq 'ParameterAst' })) {
            if ($functionParams.Contains($p)) { continue }
            $literal = $null
            $bindings = 0
            $isScriptParam = $scriptParams -contains $p
            if ($isScriptParam -and $p.StaticType -in [string], [object]) {
                if ($boundCount.ContainsKey($p)) { $bindings = $boundCount[$p]; $literal = $boundLiteral[$p] }
                # A Mandatory parameter ignores its default and prompts, and the prompt reads redirected stdin (review
                # of #3240), so its default is never its value.
                # ValueFromPipeline(ByPropertyName) binds input piped into pwsh over the default (second review).
                elseif ($defaultsAllowed -and (SwKind $p.DefaultValue 'StringConstantExpressionAst') -and [string]$p.DefaultValue.StringConstantType -ne 'BareWord' -and [string]$p.Extent.Text -notmatch '(?i)\b(Mandatory|ValueFromPipeline\w*)\b') {
                    # #3240 decision 2: a literal default is the value of a parameter the command does not pass.
                    SwAdd (SwKey $p.Name) $p.DefaultValue
                    $state.LaunchDerived = $true
                    continue
                }
                # #5996: under the same conditions, a default that is an expression (`= (Join-Path $PSScriptRoot '..')`) is
                # evaluated like any assignment when it reads only earlier parameters, and a parameter without a default that the script fills with
                # `if (-not $P) { $P = ... }` has the value of that assignment, already in the table.
                elseif ($defaultsAllowed -and [string]$p.Extent.Text -notmatch '(?i)\b(Mandatory|ValueFromPipeline\w*)\b' -and $(if ($null -ne $p.DefaultValue) { SwReadsOnly $p.DefaultValue @($scriptParams | Where-Object { $_.Extent.EndOffset -lt $p.Extent.StartOffset } | ForEach-Object { SwKey $_.Name }) } else { SwFilledWhenEmpty $p })) {
                    if ($null -ne $p.DefaultValue) { SwAdd (SwKey $p.Name) $p.DefaultValue }
                    $scriptDefaults[(SwKey $p.Name)] = $true
                    continue
                }
            }
            # The literal becomes a string node through the parser; any mismatch (a Unicode quote that ends the string
            # early, a control character) means the value is not what the command line carries: unresolved.
            $literalAst = $null
            if ($bindings -eq 1 -and $null -ne $literal -and [string]$literal -ne '' -and -not $anyAlias) {
                $parseErr = $null
                $literalRoot = [System.Management.Automation.Language.Parser]::ParseInput("'" + ([string]$literal).Replace("'", "''") + "'", [ref]$null, [ref]$parseErr)
                $stmts = @($literalRoot.EndBlock.Statements)
                if ($parseErr.Count -eq 0 -and $stmts.Count -eq 1 -and $stmts[0].PipelineElements.Count -eq 1) {
                    $candidateAst = $stmts[0].PipelineElements[0].Expression
                    if ((SwKind $candidateAst 'StringConstantExpressionAst') -and [string]::Equals([string]$candidateAst.Value, [string]$literal, [StringComparison]::Ordinal)) { $literalAst = $candidateAst }
                }
            }
            SwAdd (SwKey $p.Name) $literalAst
        }

        # Write sites.
        foreach ($c in $commands) {
            if ($c.InvocationOperator -ne 'Unknown') { $opaque.Add('a call-operator or dot-source launch'); continue }
            $name = $c.GetCommandName()
            if ($null -eq $name) { $opaque.Add('a command named by an expression'); continue }
            $lname = $name.ToLowerInvariant()
            $canonical = if ($aliases.ContainsKey($lname)) { $aliases[$lname] } else { $lname }
            if ($specs.ContainsKey($canonical)) {
                $spec = $specs[$canonical]
                $bound = SwBind $c
                if ($canonical -eq 'new-item' -and $bound.Named.ContainsKey('itemtype')) {
                    $itemType = if ($bound.Named['itemtype'] -is [bool]) { $null } else { SwConst $bound.Named['itemtype'] }
                    # A link's -Value is its target, so later writes through it land elsewhere.
                    if ($null -eq $itemType -or $itemType -notmatch '^(?i)(file|directory)$') { $opaque.Add('New-Item of a link or an unknown item type') }
                }
                $targetAst = $null
                if ($spec.ContainsKey('Named')) { if ($bound.Named.ContainsKey($spec.Named)) { $targetAst = $bound.Named[$spec.Named] } else { continue } }
                else { $targetAst = SwSlot $bound $spec.Slots $spec.Want }
                if ($spec.ContainsKey('OptionalWhenNamed') -and $null -eq $targetAst -and $bound.Named.ContainsKey($spec.OptionalWhenNamed)) { continue }
                $candidates = $null
                if ($bound.Ok) {
                    if ($null -eq $targetAst -and $spec.ContainsKey('DefaultCurrent')) { $candidates = [string[]]@('.') }
                    elseif ($null -eq $targetAst -and $spec.ContainsKey('Join')) { $candidates = [string[]]@('.') }
                    elseif ($null -ne $targetAst -and $targetAst -isnot [bool]) { $r = SwEval $targetAst; if ($null -ne $r) { $candidates = [string[]]@($r.V) } }
                    if ($null -ne $candidates -and $spec.ContainsKey('Join') -and $bound.Named.ContainsKey($spec.Join)) {
                        $leaf = SwEval $bound.Named[$spec.Join]
                        $candidates = if ($null -eq $leaf) { $null } else { SwJoinLeaf $candidates $leaf.V }
                    }
                    if ($null -ne $candidates -and $canonical -eq 'move-item') {
                        # The source is removed by the move, so a source under src/ or tests/ is a write there too.
                        $sourceAst = SwSlot $bound $spec.Slots 0
                        $sourceValue = if ($null -ne $sourceAst -and $sourceAst -isnot [bool]) { SwEval $sourceAst } else { $null }
                        $candidates = if ($null -eq $sourceValue) { $null } else { [string[]]@($candidates) + [string[]]@($sourceValue.V) }
                    }
                    if ($null -ne $candidates -and $spec.ContainsKey('Rename')) {
                        $newName = SwSlot $bound $spec.Slots 1
                        $leaf = if ($null -ne $newName) { SwEval $newName } else { $null }
                        if ($null -eq $leaf) { $candidates = $null }
                        else {
                            $moved = foreach ($old in $candidates) { $dir = [IO.Path]::GetDirectoryName($old); SwJoinLeaf @($(if ($null -eq $dir) { '' } else { $dir })) $leaf.V }
                            $candidates = [string[]]@($candidates) + [string[]]@($moved)
                        }
                    }
                }
                # A move, a rename and New-Item -Name have a second path that decides too, so no prefix is read for them.
                $prefix = if ($null -eq $candidates -and $bound.Ok -and $null -ne $targetAst -and $targetAst -isnot [bool] -and $canonical -notin 'move-item', 'rename-item' -and -not ($spec.ContainsKey('Join') -and $bound.Named.ContainsKey($spec.Join))) { SwPrefix $targetAst } else { $null }
                SwAddSite $c.Extent $candidates $canonical $prefix
                continue
            }
            if ($lname -eq 'new-object') {
                $bound = SwBind $c
                if ($bound.Named.ContainsKey('comobject') -or -not $bound.Ok) { $opaque.Add('New-Object with an unknown shape'); continue }
                $typeAst = if ($bound.Named.ContainsKey('typename')) { $bound.Named['typename'] } elseif ($bound.Pos.Count -gt 0) { $bound.Pos[0] } else { $null }
                $typeName = if ($null -ne $typeAst) { SwConst $typeAst } else { $null }
                if ($null -eq $typeName) { $opaque.Add('New-Object of an unknown type'); continue }
                $tl = ($typeName.ToLowerInvariant() -replace '^system\.', '')
                if ($tl -match 'streamwriter|filestream|binarywriter') {
                    $argList = if ($bound.Named.ContainsKey('argumentlist')) { $bound.Named['argumentlist'] } elseif ($bound.Pos.Count -gt 1) { $bound.Pos[1] } else { $null }
                    $first = if (SwKind $argList 'ArrayLiteralAst') { $argList.Elements[0] } else { $argList }
                    $r = if ($null -ne $first) { SwEval $first } else { $null }
                    SwAddSite $c.Extent $(if ($null -ne $r) { [string[]]@($r.V) } else { $null }) 'New-Object'
                }
                elseif ($tl -match $safeNew) { }
                else { $opaque.Add("New-Object $typeName") }
                continue
            }
            if ($lname -in $cwdCommands) { continue }
            if ($lname -in 'foreach-object', '%') {
                $elements = @($c.CommandElements | Select-Object -Skip 1)
                $firstValue = @($elements | Where-Object { -not (SwKind $_ 'CommandParameterAst') } | Select-Object -First 1)
                if ($firstValue.Count -gt 0 -and -not (SwKind $firstValue[0] 'ScriptBlockExpressionAst') -and @($elements | Where-Object { (SwKind $_ 'CommandParameterAst') -and $_.ParameterName -match '^(?i)(b|begin|p|process|e|end|r|remaining)' }).Count -eq 0) { $opaque.Add('ForEach-Object with a member name') }
                continue
            }
            if ($lname -in $safeNames -or $lname -match $safePattern -or $functions.ContainsKey($lname)) {
                if ($lname -in 'get-variable', 'gv') { $opaque.Add('Get-Variable') }
                continue
            }
            $opaque.Add("a command the analysis does not know ($name)")
        }

        # Redirections.
        foreach ($r in @($nodes | Where-Object { $_.GetType().Name -in 'FileRedirectionAst', 'MergingRedirectionAst' })) {
            $ranges.Add($r.Extent)
            if ($r.GetType().Name -ne 'FileRedirectionAst') { continue }
            $loc = $r.Location
            if ((SwKind $loc 'VariableExpressionAst') -and (SwKey $loc) -eq 'null') { continue }
            $value = SwConst $loc
            if ($null -ne $value -and $value -in 'nul', '/dev/null', '$null') { continue }
            $candidates = $null
            $resolved = SwEval $loc
            if ($null -ne $resolved) { $candidates = [string[]]@($resolved.V) }
            $sites.Add([pscustomobject]@{ Candidates = $candidates; What = 'redirection'; Prefix = $(if ($null -eq $candidates) { SwPrefix $loc }) })
        }

        # Static and instance method calls.
        foreach ($m in @($nodes | Where-Object { $_.GetType().Name -eq 'InvokeMemberExpressionAst' })) {
            if (-not (SwKind $m.Member 'StringConstantExpressionAst')) { $opaque.Add('a method named by an expression'); continue }
            $member = ([string]$m.Member.Value).ToLowerInvariant()
            $callArgs = @($m.Arguments)
            $type = SwTypeName $m.Expression
            if (-not $m.Static) {
                if ($member -notin $safeInstance) { $opaque.Add("the method .$($m.Member.Value)()") }
                continue
            }
            if ($null -eq $type) { $opaque.Add("a static call through $($m.Expression.Extent.Text)"); continue }
            $indexes = $null
            if ($type -in 'io.file', 'file') {
                if ($member -match '^(exists|readall\w*|readlines\w*|openread|opentext|getlastwritetime\w*|getcreationtime\w*|getlastaccesstime\w*|getattributes|delete|setattributes|setlastwritetime\w*|setlastaccesstime\w*|setcreationtime\w*|resolvelinktarget|getunixfilemode)$') { }
                elseif ($member -eq 'copy') { $indexes = @(1) }
                # A move removes its source, so a source under src/ or tests/ is a write there too.
                elseif ($member -eq 'move') { $indexes = @(0, 1) }
                elseif ($member -eq 'replace') { $indexes = @(1, 2) }
                elseif ($member -eq 'open') {
                    # File.Open(path, mode, FileAccess.Read[, share]) only reads; any other shape may write.
                    $openRest = @($callArgs | Select-Object -Skip 1)
                    $readOnlyOpen = $openRest.Count -gt 0 -and @($openRest | Where-Object { $_.Extent.Text -match '^(\[(System\.)?(IO\.)?FileAccess\]::|(System\.)?(IO\.)?FileAccess\.)Read$' }).Count -gt 0 -and @($openRest | Where-Object { $_.Extent.Text -notmatch '^(\[(System\.)?(IO\.)?(FileMode\]::Open|FileAccess\]::Read|FileShare\]::\w+)|(System\.)?(IO\.)?(FileMode\.Open|FileAccess\.Read|FileShare\.\w+))$' }).Count -eq 0
                    if (-not $readOnlyOpen) { $indexes = @(0) }
                }
                elseif ($member -match '^(write\w*|appendall\w*|appendtext|create\w*|openwrite|openhandle|encrypt|decrypt|setunixfilemode)$') { $indexes = @(0) }
                else { $opaque.Add("[IO.File]::$($m.Member.Value)") }
            }
            elseif ($type -in 'io.directory', 'directory') {
                if ($member -eq 'setcurrentdirectory') { $state.CwdChanged = $true }
                elseif ($member -in 'createdirectory') { $indexes = @(0) }
                elseif ($member -eq 'move') { $indexes = @(0, 1) }
                elseif ($member -match '^(exists|get\w*|enumerate\w*|delete|createtempsubdirectory)$') { }
                else { $opaque.Add("[IO.Directory]::$($m.Member.Value)") }
            }
            elseif ($type -in 'io.streamwriter', 'streamwriter', 'io.filestream', 'filestream', 'io.binarywriter') {
                if ($member -eq 'new') {
                    $readOnly = $type -match 'filestream' -and $callArgs.Count -gt 1 -and @($callArgs | Select-Object -Skip 1 | Where-Object { $_.Extent.Text -notmatch '^\[?(System\.)?(IO\.)?(FileMode\.Open|FileAccess\.Read|FileShare\.\w+)\]?$' }).Count -eq 0
                    if (-not $readOnly) { $indexes = @(0) }
                }
                else { $opaque.Add("[$type]::$($m.Member.Value)") }
            }
            elseif ($type -notmatch $safeStatic) { $opaque.Add("[$type]::$($m.Member.Value)") }
            if ($null -ne $indexes) {
                $candidates = [System.Collections.Generic.List[string]]::new()
                $resolvedAll = $true
                foreach ($ix in $indexes) {
                    $r = if ($ix -lt $callArgs.Count) { SwEval $callArgs[$ix] } else { $null }
                    if ($null -eq $r) { $resolvedAll = $false; break }
                    foreach ($v in $r.V) { $candidates.Add($v) }
                }
                $prefix = if (-not $resolvedAll -and $indexes.Count -eq 1 -and $indexes[0] -lt $callArgs.Count) { SwPrefix $callArgs[$indexes[0]] } else { $null }
                SwAddSite $m.Extent $(if ($resolvedAll) { $candidates.ToArray() } else { $null }) "[$type]::$($m.Member.Value)" $prefix
            }
        }

        # Judge the targets.
        $unresolved = $false
        $layoutGuarded = {
            param([string]$Full)
            $location = Get-RepoLocation $Full $Layout
            if ($null -ne $location -and $location.Relative -match '^(src|tests)(/|$)') { return $true }
            $dir = [IO.Path]::GetDirectoryName($Full)
            while (-not [string]::IsNullOrEmpty($dir)) {
                if (Test-Path -LiteralPath (Join-Path $dir '.git')) {
                    $relative = $Full.Substring([Math]::Min($dir.TrimEnd('\', '/').Length, $Full.Length)).TrimStart('\', '/').Replace('\', '/')
                    if ($relative -match '^(src|tests)(/|$)') { return $true }
                }
                $dir = [IO.Path]::GetDirectoryName($dir)
            }
            return $false
        }
        # #5584, #5996: a target known only by its folder, or through the extended rules, is resolved only under artifacts/
        # of a checkout; anywhere else outside src/ and tests/ it stays unresolved.
        if (@($sites | Where-Object { $null -eq $_.Candidates -and $null -ne $_.Prefix }).Count -gt 0) { $state.Extended = $true }
        foreach ($site in $sites) {
            $values = if ($null -eq $site.Candidates) { $site.Prefix } else { $site.Candidates }
            if ($null -eq $values) { $unresolved = $true; continue }
            foreach ($value in $values) {
                if ([string]::IsNullOrWhiteSpace($value) -or $value -match '::|^\\\\|^[A-Za-z0-9_.]{2,}:|[*?\[]') { $unresolved = $true; continue }
                $native = ConvertTo-NativePath $value
                $rooted = [IO.Path]::IsPathRooted($native) -or $value.StartsWith('~')
                # #3242: a relative value is resolved against the working directory first when it is known, so
                # `artifacts\src\x.md` is judged by where it lands; only with no known base does a src or tests
                # segment in the text count as guarded (the fail-closed fallback).
                if (-not $rooted -and -not (SwBaseKnown)) {
                    if ($value -match '(^|[\\/])(src|tests)([\\/]|$)') { $guarded.Add("$($site.What) -> $value") } else { $unresolved = $true }
                    continue
                }
                $full = Get-FullPath $value $Base
                if ($null -eq $full) { $unresolved = $true; continue }
                if (& $layoutGuarded $full) { $guarded.Add("$($site.What) -> $full"); continue }
                if ($state.Extended) {
                    $location = Get-RepoLocation $full $Layout
                    if ($null -eq $location -or $location.Relative -notmatch '^artifacts(/|$)') { $unresolved = $true }
                }
            }
        }
        if ($guarded.Count -gt 0) { return [pscustomobject]@{ Verdict = 'Guarded'; Detail = $guarded[0] } }
        # A target resolved through a positional or a default (#3240) is still treated as unresolved when the analysis
        # is unfinished: an opaque construct may move it, so the caller's cwd and command fallback keeps applying
        # (third review of #3240).
        if ($opaque.Count -gt 0) { return [pscustomobject]@{ Verdict = 'Unknown'; Detail = $opaque[0]; Unresolved = ($unresolved -or [bool]$state.LaunchDerived -or [bool]$state.Extended) } }
        if ($unresolved) { return [pscustomobject]@{ Verdict = 'Unknown'; Detail = 'a write target the hook cannot resolve'; Unresolved = $true } }

        # Residual: no write API may be left once the strings, comments and understood sites are removed.
        $chars = $Text.ToCharArray()
        $blank = {
            param($Start, $End)
            for ($i = [Math]::Max(0, $Start); $i -lt [Math]::Min($chars.Length, $End); $i++) { $chars[$i] = ' ' }
        }
        foreach ($r in $ranges) { & $blank $r.StartOffset $r.EndOffset }
        foreach ($s in @($nodes | Where-Object { $_.GetType().Name -in 'StringConstantExpressionAst', 'ExpandableStringExpressionAst' -and [string]$_.StringConstantType -ne 'BareWord' })) { & $blank $s.Extent.StartOffset $s.Extent.EndOffset }
        foreach ($t in @($parseTokens | Where-Object { [string]$_.Kind -eq 'Comment' })) { & $blank $t.Extent.StartOffset $t.Extent.EndOffset }
        if (Test-ScriptHasWriteApi (-join $chars)) { return [pscustomobject]@{ Verdict = 'Unknown'; Detail = 'a write API the analysis did not account for'; Unresolved = ([bool]$state.LaunchDerived -or [bool]$state.Extended) } }
        return [pscustomobject]@{ Verdict = 'Safe'; Detail = '' }
    }
    catch {
        return [pscustomobject]@{ Verdict = 'Unknown'; Detail = "the analysis failed ($($_.Exception.GetType().Name))" }
    }
}

# Sanctioned scripts (#1368, #1380): the audit pipeline's and the test suite's own tooling legitimately
# mentions src/ and tests/ (in template guidance, search regexes, or test-case fixtures) while writing only
# under artifacts/ or its own temp workspace, so it never trips Test-ScriptHasWriteApi/Test-ScriptReferencesPath
# together on its own text. This is a narrow repository-relative path allowlist, not an analysis of what the
# script actually writes: it deliberately trades precision for being auditable in one place, so a new sanctioned
# script is an explicit addition here, never a broader heuristic.
$script:SanctionedScriptPatterns = @(
    '^\.claude/hooks/tests/Test-Hooks\.ps1$'   # the hook regression suite: the orchestrator's own verification tool, and a worker's per #1368
    '^tools/ai/audit/[^/]+\.ps1$'              # the SPEC-003 audit pipeline stage scripts, run by the orchestrator by design (#1345, #1380)
    '^tools/ai/[^/]+\.ps1$'                    # the rest of the local-AI/tooling scripts the orchestrator runs directly
    '^\.github/scripts/[^/]+\.cs$'             # CI/build scripts (changelog fragments, coverage, ...) the orchestrator runs directly
)

# Whether $Full is one of the pipeline's sanctioned scripts: it must first resolve inside $RepoRoot (the main
# checkout or the worktree the launching statement's own Base belongs to — see Get-RepoLocation), then its
# repository-relative path (forward slashes, case-insensitive) must match one of $SanctionedScriptPatterns. A
# script placed outside the repository under a name that matches one of the patterns (a fixture, a temp copy)
# never matches, since it fails the $RepoRoot containment check first.
function Test-ScriptIsSanctioned([string]$Full, [string]$RepoRoot) {
    if ([string]::IsNullOrEmpty($Full) -or [string]::IsNullOrEmpty($RepoRoot)) { return $false }
    if (-not (Test-Under $Full $RepoRoot)) { return $false }
    $relative = $Full.Substring([Math]::Min($RepoRoot.TrimEnd('\', '/').Length, $Full.Length)).TrimStart('\', '/').Replace('\', '/')
    foreach ($pattern in $script:SanctionedScriptPatterns) { if ($relative -imatch $pattern) { return $true } }
    return $false
}

# Argument-restricted sanction for the routine runs of tools/ai/priority/score-issues.ps1 (#4001). Its writes go
# to artifacts/priority/ (and, through local-ai-ask.cs, the fixed ledgers under artifacts/local-ai/) only while
# no path, -Root or -Repo parameter is passed, so unlike the patterns above this one reads the whole PowerShell
# command and fails closed: every statement is a Set-Location to a literal path, or
# `pwsh [-NoProfile|-NoLogo|-NonInteractive] -File <script> [allowed parameters]`, optionally piped into
# `Select-Object -First/-Last <n>`, and nothing else (no variables, no other statement that could change the
# environment git and the script read). The script is exactly <checkout root>/tools/ai/priority/score-issues.ps1
# and runs with that root as the working directory, since its -Root default is the cwd's git top level.
# Parameters are spelled in full: switches -All, -FullCollect, -NoCollect, -DryRun; -Issue/-Limit with one integer.
# -RejudgeAll and -Force are not sanctioned (#5040): a full re-judge keeps the text rule.
function Test-RoutineScoreRun([string]$Command, [string]$Cwd, [string]$ScriptFull, $Layout) {
    # Printable ASCII only: the culture comparisons below ignore soft hyphens and zero-width characters, which the
    # shell and the file system do not.
    if ([string]::IsNullOrEmpty($Cwd) -or $Command.Contains('`') -or $Command -cmatch '[^\x20-\x7E\t\r\n]') { return $false }
    $errors = $null
    $ast = [System.Management.Automation.Language.Parser]::ParseInput($Command, [ref]$null, [ref]$errors)
    if ($errors.Count -gt 0 -or $ast.ParamBlock -or $ast.UsingStatements.Count -gt 0 -or $ast.BeginBlock -or
        $ast.ProcessBlock -or $ast.DynamicParamBlock -or $ast.CleanBlock -or $ast.ScriptRequirements -or $null -eq $ast.EndBlock -or $ast.EndBlock.Traps) { return $false }
    # A path counts only when its written text is already the resolved path (bar the separator style): Get-FullPath
    # also rewrites `/d/...`, trailing dots or spaces and `X:\..`, which the shell does not, so a Set-Location that
    # fails would leave another file of the same relative name to run.
    $native = { param([string]$p) $p.Replace('\', [IO.Path]::DirectorySeparatorChar).Replace('/', [IO.Path]::DirectorySeparatorChar) }
    $literal = { param($e) $e -is [System.Management.Automation.Language.StringConstantExpressionAst] -and $e.Value -notmatch '[*?\[]' }
    $parameter = { param($e, [string[]]$Names) $e -is [System.Management.Automation.Language.CommandParameterAst] -and
        $null -eq $e.Argument -and $e.ParameterName -in $Names -and $e.Extent.Text -ieq "-$($e.ParameterName)" }
    $integer = { param($e) $e -is [System.Management.Automation.Language.ConstantExpressionAst] -and
        $e.Value -is [int] -and $e.Extent.Text -match '^\d+$' }
    $location = $Cwd
    $runs = 0
    foreach ($statement in $ast.EndBlock.Statements) {
        if ($statement -isnot [System.Management.Automation.Language.PipelineAst] -or $statement.Background) { return $false }
        foreach ($c in $statement.PipelineElements) {
            if ($c -isnot [System.Management.Automation.Language.CommandAst] -or [string]$c.InvocationOperator -ne 'Unknown') { return $false }
            if (@($c.Redirections | Where-Object { $_ -isnot [System.Management.Automation.Language.MergingRedirectionAst] }).Count -gt 0) { return $false }
        }
        $elements = $statement.PipelineElements[0].CommandElements
        $name = [string]$statement.PipelineElements[0].GetCommandName()
        if ($name -in 'Set-Location', 'cd', 'sl') {
            if ($statement.PipelineElements.Count -ne 1) { return $false }
            $named = $elements.Count -eq 3 -and (& $parameter $elements[1] @('Path', 'LiteralPath'))
            if (-not ($elements.Count -eq 2 -or $named) -or -not (& $literal $elements[-1])) { return $false }
            $location = Get-FullPath $elements[-1].Value $location
            if ([string]::IsNullOrEmpty($location) -or -not (Test-Path -LiteralPath $location -PathType Container)) { return $false }
            if ((& $native $elements[-1].Value).TrimEnd('\', '/') -ine $location.TrimEnd('\', '/')) { return $false }
            continue
        }
        if ($name -notin 'pwsh', 'pwsh.exe') { return $false }
        $i = 1
        while ($i -lt $elements.Count -and (& $parameter $elements[$i] @('NoProfile', 'NoLogo', 'NonInteractive'))) { $i++ }
        if ($i + 1 -ge $elements.Count -or -not (& $parameter $elements[$i] @('File')) -or -not (& $literal $elements[$i + 1])) { return $false }
        $full = Get-FullPath $elements[$i + 1].Value $location
        $written = & $native $elements[$i + 1].Value
        $relative = & $native 'tools/ai/priority/score-issues.ps1'
        if ($written -ine $full -and $written -ine $relative -and $written -ine (& $native "./$relative")) { return $false }
        $script = Get-RepoLocation $full $Layout
        if ($null -eq $script -or $script.Relative -ine 'tools/ai/priority/score-issues.ps1') { return $false }
        if (-not [string]::Equals($location.TrimEnd('\', '/'), $script.Root.TrimEnd('\', '/'), [StringComparison]::OrdinalIgnoreCase)) { return $false }
        if (-not (Test-Path -LiteralPath (Join-Path $script.Root '.git'))) { return $false }
        if (-not [string]::Equals($full, $ScriptFull, [StringComparison]::OrdinalIgnoreCase)) { return $false }
        for ($i += 2; $i -lt $elements.Count; $i++) {
            if (& $parameter $elements[$i] @('All', 'FullCollect', 'NoCollect', 'DryRun')) { continue }
            if (-not (& $parameter $elements[$i] @('Issue', 'Limit')) -or $i + 1 -ge $elements.Count -or -not (& $integer $elements[$i + 1])) { return $false }
            $i++
        }
        for ($p = 1; $p -lt $statement.PipelineElements.Count; $p++) {
            $filter = $statement.PipelineElements[$p].CommandElements
            if ([string]$statement.PipelineElements[$p].GetCommandName() -ine 'Select-Object' -or $filter.Count -ne 3 -or
                -not (& $parameter $filter[1] @('First', 'Last')) -or -not (& $integer $filter[2])) { return $false }
        }
        $runs++
    }
    return $runs -gt 0
}

# Absolute path of a target token, or $null when it cannot be computed.
function Resolve-TargetPath($Token, [string]$Base, [bool]$Bash) {
    if ($null -eq $Token -or $Token.Subexpression) { return $null }
    $value = $Token.Value
    if ($Token.Dynamic) {
        $value = Expand-KnownVariables $value $Bash $Base
        if ($null -eq $value) { return $null }
    }
    return Get-FullPath $value $Base
}

# Splits the argument text of a .NET call at top-level commas.
function Split-CallArguments([string]$Text) {
    $parts = [System.Collections.Generic.List[string]]::new()
    $depth = 0
    $start = 0
    $i = 0
    while ($i -lt $Text.Length) {
        $c = $Text[$i]
        if ($c -eq "'" -or $c -eq '"') {
            $close = $Text.IndexOf($c, $i + 1)
            $i = if ($close -lt 0) { $Text.Length } else { $close + 1 }
            continue
        }
        if ($c -in '(', '[', '{') { $depth++ }
        elseif ($c -in ')', ']', '}') { $depth-- }
        elseif ($c -eq ',' -and $depth -eq 0) { $parts.Add($Text.Substring($start, $i - $start).Trim()); $start = $i + 1 }
        $i++
    }
    $parts.Add($Text.Substring($start).Trim())
    return , $parts
}

# A .NET call argument as a token: a quoted literal without variables is literal; anything else is dynamic.
function ConvertTo-ArgumentToken([string]$Argument) {
    $m = [regex]::Match($Argument, '^(?<q>[''"])(?<p>[^''"]*)\k<q>$')
    if ($m.Success -and -not ($m.Groups['q'].Value -eq '"' -and $m.Groups['p'].Value.Contains('$'))) { return New-CommandToken $m.Groups['p'].Value $true $false }
    if ($m.Success) { return New-CommandToken $m.Groups['p'].Value $true $true }
    return New-CommandToken $Argument $false $true ($Argument -match '[(\[]')
}

# Whether a redirection operand is a stream merge (`2>&1`, `>&2`, `*>&1`, `>&-`): it writes nothing. Only
# `&<digits>` and `&-` merge; any other target after `&` (`>&file`, `&>file` in Bash) is a file (#2009).
function Test-StreamMerge([string]$Target) {
    return $Target -match '^&(\d+|-)$'
}

# The tokens of a git command without its shell redirections (#2009): `2>&1`, `2>$null`, `>&2` and the target
# of a bare `>` / `2>` / `>>` are not pathspecs or patches. Quoted tokens are arguments and stay. The write a
# redirection itself makes is judged by the redirection branch of Get-ShellWrites.
function Remove-RedirectionTokens($Tokens) {
    $kept = [System.Collections.Generic.List[object]]::new()
    for ($i = 0; $i -lt @($Tokens).Count; $i++) {
        $t = @($Tokens)[$i]
        if (-not $t.Quoted) {
            $m = [regex]::Match($t.Value, '^(\d|\*|&)?>>?(?<t>.*)$')
            if ($m.Success) {
                # A bare operator takes the next token as its target, unless it already carries a stream merge.
                if ($m.Groups['t'].Value -in '', '&' -and $i + 1 -lt @($Tokens).Count) { $i++ }
                continue
            }
        }
        $kept.Add($t)
    }
    return $kept.ToArray()
}

# The output file tokens of `git archive` (tokens after the verb at $From): `-o <file>`, `-o<file>`, `-vo <file>`,
# `--output <file>`, `--output=<file>` and git's unambiguous abbreviations of --output (`--o`, `--out`, ...).
# Scanning stops at `--` (the pathspecs). Each is a file git writes, so it is a write target (#2009).
function Get-GitArchiveOutputs($Tokens, [int]$From) {
    $outputs = [System.Collections.Generic.List[object]]::new()
    $arguments = @($Tokens | Select-Object -Skip $From)
    for ($i = 0; $i -lt $arguments.Count; $i++) {
        $a = $arguments[$i]
        if ($a.Value -eq '--') { break }
        if (-not $a.Value.StartsWith('-') -or $a.Value.Length -lt 2) { continue }
        if ($a.Value.StartsWith('--')) {
            $name = $a.Value.Substring(2)
            $inline = $null
            $eq = $name.IndexOf('=')
            if ($eq -ge 0) { $inline = $name.Substring($eq + 1); $name = $name.Substring(0, $eq) }
            if ($name.Length -ge 1 -and 'output'.StartsWith($name, [StringComparison]::Ordinal)) {
                if ($eq -ge 0) { if ($inline.Length -gt 0) { $outputs.Add((New-CommandToken $inline $a.Quoted $a.Dynamic $a.Subexpression $a.Bash)) } }
                elseif ($i + 1 -lt $arguments.Count) { $outputs.Add($arguments[$i + 1]); $i++ }
            }
            continue
        }
        # Short options: `o` takes the rest of the cluster, or the next token when it is the last letter.
        $cluster = $a.Value.Substring(1)
        $o = $cluster.IndexOf('o')
        if ($o -ge 0) {
            $rest = $cluster.Substring($o + 1)
            if ($rest.Length -gt 0) { $outputs.Add((New-CommandToken $rest $a.Quoted $a.Dynamic $a.Subexpression $a.Bash)) }
            elseif ($i + 1 -lt $arguments.Count) { $outputs.Add($arguments[$i + 1]); $i++ }
        }
    }
    return , @($outputs)
}

# The pathspecs of `git checkout` / `git restore` (tokens after the verb at $From) that write the working
# tree, as tokens; empty when the command only switches branches or only touches the index.
function Get-GitPathspecs($Tokens, [int]$From, [string]$Verb) {
    $arguments = @(Remove-RedirectionTokens @($Tokens | Select-Object -Skip $From))
    $dashDash = -1
    for ($i = 0; $i -lt $arguments.Count; $i++) { if (-not $arguments[$i].Quoted -and $arguments[$i].Value -eq '--') { $dashDash = $i; break } }
    $valueOptions = if ($Verb -eq 'restore') { @('-s', '--source', '--pathspec-from-file') } else { @('-b', '-B', '--orphan', '--conflict', '--pathspec-from-file') }
    $operands = [System.Collections.Generic.List[object]]::new()
    $flags = [System.Collections.Generic.List[string]]::new()
    $end = if ($dashDash -ge 0) { $dashDash } else { $arguments.Count }
    for ($i = 0; $i -lt $end; $i++) {
        $a = $arguments[$i]
        if (-not $a.Quoted -and $a.Value.StartsWith('-') -and $a.Value.Length -gt 1) {
            $flags.Add($a.Value)
            if ($valueOptions -ccontains $a.Value) { $i++ }
            continue
        }
        $operands.Add($a)
    }
    $after = @(if ($dashDash -ge 0) { $arguments | Select-Object -Skip ($dashDash + 1) })

    if ($Verb -eq 'restore') {
        $staged = @($flags | Where-Object { $_ -ceq '--staged' -or $_ -cmatch '^-[A-Za-z]*S' }).Count -gt 0
        $worktree = @($flags | Where-Object { $_ -ceq '--worktree' -or $_ -cmatch '^-[A-Za-z]*W' }).Count -gt 0
        if ($staged -and -not $worktree) { return , @() }
        return , @(@($operands) + @($after))
    }
    # checkout: `-- <paths>` restores paths; without `--`, `<rev> <paths>` does, `<branch>` alone switches.
    if (@($flags | Where-Object { $_ -in '-b', '-B', '--orphan' }).Count -gt 0) { return , @() }
    if ($dashDash -ge 0) { return , @($after) }
    if ($operands.Count -ge 2) { return , @($operands | Select-Object -Skip 1) }
    return , @()
}

# Returns Writes (Content, Target token, Base, Full, What, Directory), Git (Verb, Dir, Paths, Patches,
# PatchUnresolved), Mentions (Full, Explicit) of every path-like token, which the source-edit rule uses to
# tell whether a command names repository files, and Scripts (Full, Raw, Kind) for each `dotnet run <file>.cs`
# / `pwsh -File <file>.ps1` invocation found.
function Get-ShellWrites {
    param([string]$Command, [switch]$Bash, [string]$Cwd)

    $writes = [System.Collections.Generic.List[object]]::new()
    $git = [System.Collections.Generic.List[object]]::new()
    $mentions = [System.Collections.Generic.List[object]]::new()
    $scripts = [System.Collections.Generic.List[object]]::new()
    $executables = [System.Collections.Generic.List[string]]::new()
    $stack = [System.Collections.Generic.Stack[object]]::new()
    $current = $Cwd
    $baseUnsure = $false

    # Literal: the exact text the statement writes when it is a quoted or here-string literal in the command
    # (no variable, subexpression or other command feeding it), else $null. Append: the write keeps the old text.
    function Add-Write([bool]$Content, $Target, [string]$Base, [string]$What, [bool]$IsBash, [bool]$Directory = $false, $Literal = $null, [bool]$Append = $false) {
        if ($null -eq $Target) { return }
        $writes.Add([pscustomobject]@{ Content = $Content; Target = $Target; Base = $Base; Full = (Resolve-TargetPath $Target $Base $IsBash); What = $What; Directory = $Directory; Literal = $Literal; Append = $Append })
    }

    # The literal text of a value token (Literal marks one quoted segment), or $null.
    function Get-LiteralText($Token) {
        if ($null -ne $Token -and $Token.Literal) { return [string]$Token.Value }
        return $null
    }

    # The literal fed through a pipe: the statement is `'literal' | <cmd>`, the source a lone quoted literal that
    # starts its own pipeline. Anything else feeding the pipe (another command, a script block) gives $null.
    function Get-PipedLiteral($Tokens) {
        $source = $Tokens[0].PipeSource
        if ($null -eq $source -or $source.Count -ne 1) { return $null }
        if ($source[0].Literal -and $null -eq $source[0].PipeSource) { return [string]$source[0].Value }
        return $null
    }

    # The text a Set-Content / Add-Content / Out-File / Tee-Object / New-Item statement writes when it is a
    # literal: the explicit value token when there is one (a non-literal one is not a literal), else the piped literal.
    function Get-WrittenLiteral($Tokens, $ValueToken) {
        if ($null -ne $ValueToken) { return (Get-LiteralText $ValueToken) }
        return (Get-PipedLiteral $Tokens)
    }

    foreach ($tokens in (Split-CommandStatements -Text $Command -Bash:$Bash)) {
        # The second reading of the command starts again where the command starts (#5105).
        if ($tokens[0].NewReading) { $current = $Cwd; $stack.Clear(); $baseUnsure = $false }
        # The shell of this statement (a wrapper's statements run in the wrapper's shell).
        $Bash = [bool]$tokens[0].Bash
        $k = Resolve-Executable $tokens
        $name = if ($k -ge 0 -and -not $tokens[$k].Dynamic) { (Get-ExecutableName $tokens[$k].Value) } else { '' }

        # PowerShell call operator (`& '<file>.ps1'`) / dot-source (`. '<file>.ps1'`): the operator is the
        # statement's first token and Resolve-Executable skips it, so $k lands on the script token (#1345).
        if (-not $Bash -and $k -gt 0 -and $k -lt $tokens.Count -and -not $tokens[0].Quoted -and ($tokens[$k].Dynamic -or $tokens[$k].Value -match '\.ps1$')) {
            $opKind = if ($tokens[0].Value -eq '&') { 'call operator' } elseif ($tokens[0].Value -eq '.') { 'dot-source' } else { $null }
            if ($null -ne $opKind) {
                # A script path that depends on a variable is launched too: it resolves when the hook knows every
                # variable in it ($env:X, $HOME), and stays unresolved (Full = $null) otherwise (#1854).
                $scriptFull = Resolve-TargetPath $tokens[$k] $current $Bash
                if ($null -eq $scriptFull -or $scriptFull -match '\.ps1$') {
                    $scripts.Add([pscustomobject]@{ Full = $scriptFull; Raw = $tokens[$k].Value; Kind = $opKind; Base = $(if ($baseUnsure) { $null } else { $current }); Dynamic = [bool]$tokens[$k].Dynamic })
                }
            }
        }
        # The program each statement runs, for a caller that allows only statements it knows (#1854): 'script' is
        # a call-operator or dot-source launch of a .ps1, 'variable' a lone variable (its value is only output),
        # 'unknown-program' a program the hook cannot name (dynamic, a subexpression, a method call).
        $executables.Add($(
                if ($k -lt 0) { 'unknown-program' }
                elseif ($tokens[$k].Quoted -and -not ($k -gt 0 -and $tokens[0].Value -in '&', '.')) { 'variable' }
                elseif ($k -gt 0 -and -not $tokens[0].Quoted -and $tokens[0].Value -in '&', '.' -and $tokens[$k].Value -match '\.ps1$') { 'script' }
                elseif ($tokens[$k].Dynamic -or $tokens[$k].Subexpression) { if (-not $tokens[$k].Quoted -and $tokens[$k].Value -match '^\$[\w:?]+$' -and $tokens.Count -eq $k + 1) { 'variable' } else { 'unknown-program' } }
                else { $name }))

        foreach ($t in $tokens) {
            if ((-not $t.Quoted -and $t.Value.StartsWith('-')) -or $t.Value.Length -lt 2) { continue }
            $full = Resolve-TargetPath $t $current $Bash
            if ($null -eq $full) { continue }
            $explicit = [IO.Path]::IsPathRooted((ConvertTo-NativePath $t.Value)) -or $t.Value.Contains('/') -or $t.Value.Contains('\') -or $t.Value.StartsWith('~')
            if (-not $explicit) { try { $explicit = Test-Path -LiteralPath $full } catch { $explicit = $false } }
            $mentions.Add([pscustomobject]@{ Full = $full; Explicit = $explicit })
        }

        # Directory changes. A variable target makes the directory unknown.
        if ($name -in 'cd', 'set-location', 'sl', 'chdir', 'push-location', 'pushd') {
            $target = Get-BoundArgument $tokens ($k + 1) @(, @('-path', '-literalpath', '-lp', '-pspath')) 0
            if ($name -in 'push-location', 'pushd') { $stack.Push($current) }
            # `cd -` (the previous location) and a wildcard target do not name a directory the hook can compute:
            # the base becomes unknown instead of a wrong one (the #3242 relative resolution trusts the base).
            $current = if ($null -eq $target) { if ($Bash -and $name -eq 'cd') { Get-HomeDirectory } else { $current } }
            elseif ($target.Value -eq '-' -or $target.Value -match '[*?\[]') { $null }
            else { Resolve-TargetPath $target $current $Bash }
            # A directory that does not exist (yet) may leave the shell where it was. Only a launched script becomes
            # stricter: it is analysed with an unknown base. A direct write after an unsure base is still judged
            # with the computed base (the real shell may be elsewhere): a known gap, tracked as a follow-up.
            $baseUnsure = $baseUnsure -or ($null -ne $current -and -not (Test-Path -LiteralPath $current -PathType Container -ErrorAction SilentlyContinue))
            continue
        }
        if ($name -in 'pop-location', 'popd') {
            $current = if ($stack.Count -gt 0) { $stack.Pop() } else { $null }
            continue
        }

        if ($name -in 'get-childitem', 'gci', 'dir', 'ls', 'get-item', 'gi') {
            $pathArgument = Get-BoundArgument $tokens ($k + 1) @(, @('-path', '-literalpath', '-lp', '-pspath')) 0
            if ($null -eq $pathArgument -and $null -ne $current) { $mentions.Add([pscustomobject]@{ Full = $current; Explicit = $true }) }
        }

        $pathAliases = @('-path', '-literalpath', '-lp', '-pspath')
        if (-not $Bash -and $name -in 'set-content', 'add-content', 'ac') {
            $valueToken = Get-BoundArgument $tokens ($k + 1) @($pathAliases, @('-value')) 1
            Add-Write $true (Get-BoundArgument $tokens ($k + 1) @($pathAliases, @('-value')) 0) $current $name $Bash $false (Get-WrittenLiteral $tokens $valueToken) ($name -in 'add-content', 'ac')
        }
        elseif (-not $Bash -and $name -in 'out-file', 'tee-object', 'tee') {
            $valueToken = Get-NamedArgument $tokens ($k + 1) @('-inputobject')
            $append = Test-NamedArgument $tokens ($k + 1) @('-append', '-appen', '-appe', '-app', '-ap')
            Add-Write $true (Get-BoundArgument $tokens ($k + 1) @(, (@('-filepath') + $pathAliases)) 0) $current $name $Bash $false (Get-WrittenLiteral $tokens $valueToken) $append
        }
        elseif (-not $Bash -and $name -in 'new-item', 'ni') {
            $target = Get-BoundArgument $tokens ($k + 1) @(, $pathAliases) 0
            $leaf = Get-BoundArgument $tokens ($k + 1) @(, @('-name')) 0
            if ($null -ne $leaf -and (Test-NamedArgument $tokens ($k + 1) @('-name'))) {
                $dir = if ($null -eq $target) { New-CommandToken '.' $false $false } else { $target }
                $target = New-CommandToken ([IO.Path]::Combine($dir.Value, $leaf.Value)) $false ($dir.Dynamic -or $leaf.Dynamic) ($dir.Subexpression -or $leaf.Subexpression)
            }
            $valueToken = Get-NamedArgument $tokens ($k + 1) @('-value')
            # -Value is the file content only for a file: for a link type it is the link target.
            # (any abbreviation of -ItemType counts, down to two letters, and -Type)
            $itemType = $null
            for ($q = $k + 1; $q -lt $tokens.Count -and $null -eq $itemType; $q++) {
                $named = [regex]::Match($tokens[$q].Value, '^-(?<n>[A-Za-z]+)(?::(?<v>.*))?$')
                if ($tokens[$q].Quoted -or -not $named.Success) { continue }
                $parameter = $named.Groups['n'].Value.ToLowerInvariant()
                if (($parameter.Length -ge 2 -and 'itemtype'.StartsWith($parameter)) -or $parameter -eq 'type') {
                    $itemType = if ($named.Groups['v'].Success) { New-CommandToken $named.Groups['v'].Value $false $false } elseif ($q + 1 -lt $tokens.Count) { $tokens[$q + 1] } else { New-CommandToken '?' $false $true }
                }
            }
            $literal = if ($null -ne $itemType -and -not (-not $itemType.Dynamic -and $itemType.Value -in 'File', 'Directory')) { $null } else { Get-LiteralText $valueToken }
            Add-Write (Test-NamedArgument $tokens ($k + 1) @('-value')) $target $current $name $Bash $false $literal $false
        }
        elseif (-not $Bash -and $name -in 'rename-item', 'ren', 'rni') {
            # The new path is the old path's folder plus -NewName; its content is a file the hook cannot see.
            $old = Get-BoundArgument $tokens ($k + 1) @($pathAliases, @('-newname')) 0
            $new = Get-BoundArgument $tokens ($k + 1) @($pathAliases, @('-newname')) 1
            if ($null -ne $old -and $null -ne $new) {
                $folder = [IO.Path]::GetDirectoryName($old.Value)
                if ($null -eq $folder) { $folder = '' }
                $renamed = New-CommandToken ([IO.Path]::Combine($folder, $new.Value)) $false ($old.Dynamic -or $new.Dynamic) ($old.Subexpression -or $new.Subexpression)
                Add-Write $false $renamed $current $name $Bash
            }
        }
        elseif (-not $Bash -and $name -in 'copy-item', 'move-item', 'cpi', 'mi', 'copy', 'move', 'cp', 'mv') {
            Add-Write $false (Get-BoundArgument $tokens ($k + 1) @($pathAliases, @('-destination')) 1) $current $name $Bash
        }
        elseif (-not $Bash -and $name -in 'invoke-webrequest', 'iwr', 'invoke-restmethod', 'irm') {
            Add-Write $true (Get-NamedArgument $tokens ($k + 1) @('-outfile')) $current $name $Bash
        }
        elseif (-not $Bash -and $name -in 'start-process', 'saps', 'start') {
            foreach ($stream in '-redirectstandardoutput', '-redirectstandarderror') {
                Add-Write $true (Get-NamedArgument $tokens ($k + 1) @($stream)) $current "$name $stream" $Bash
            }
        }
        elseif (-not $Bash -and $name -eq 'expand-archive') {
            $destination = Get-BoundArgument $tokens ($k + 1) @($pathAliases, @('-destinationpath')) 1
            if ($null -eq $destination) { $destination = New-CommandToken '.' $false $false }
            Add-Write $false $destination $current $name $Bash $true
        }
        elseif ($Bash -and $name -in 'cp', 'mv', 'touch', 'tee') {
            $operands = @($tokens | Select-Object -Skip ($k + 1) | Where-Object { $_.Quoted -or -not $_.Value.StartsWith('-') })
            if ($name -in 'touch', 'tee') { foreach ($o in $operands) { Add-Write ($name -eq 'tee') $o $current $name $Bash } }
            elseif ($operands.Count -ge 2) { Add-Write $false $operands[-1] $current $name $Bash }
        }
        elseif ($name -eq 'dotnet') {
            $rest = @($tokens | Select-Object -Skip ($k + 1))
            if ($rest.Count -gt 0 -and -not $rest[0].Quoted -and $rest[0].Value -ieq 'run') {
                $fileToken = $null
                for ($i = 1; $i -lt $rest.Count; $i++) {
                    $t = $rest[$i]
                    if (-not $t.Quoted -and $t.Value -eq '--') { break }
                    if (-not $t.Quoted -and $t.Value -in '--file', '-f') { if ($i + 1 -lt $rest.Count) { $fileToken = $rest[$i + 1] }; break }
                    if (-not $t.Quoted -and $t.Value.StartsWith('-')) { continue }
                    if ($t.Value -match '\.cs$') { $fileToken = $t; break }
                    break
                }
                if ($null -ne $fileToken) { $scripts.Add([pscustomobject]@{ Full = (Resolve-TargetPath $fileToken $current $Bash); Raw = $fileToken.Value; Kind = 'dotnet run'; Base = $(if ($baseUnsure) { $null } else { $current }) }) }
            }
        }
        elseif ($name -in 'pwsh', 'powershell', 'pwsh-preview') {
            # One scan of the host options, in order, up to the script: what follows the script (or the value of -File) is
            # handed to the script, never read as an option of pwsh (#5518). `-File x`, `-File:x`, `/f:x` and the first
            # positional `.ps1` are the script; -Command / -CommandWithArgs / -EncodedCommand by any prefix (`-co`, `-comm`,
            # `-enc`) make the rest of the line a command text, which Get-WrappedCommand reads.
            $fileToken = $null
            $hasCommandSwitch = $false
            $fileAtIndex = -1
            if ($true) {
                # `pwsh [options] script.ps1`: the first positional argument is the script (skip the values of the options that
                # take one). pwsh accepts an option by any unique prefix, with `-` or `/`, and as `-opt:value` (#5518). An
                # option that is not one of pwsh's, or an ambiguous prefix, cannot be skipped safely: the script that follows
                # it is then reported as unresolved (the call is denied), never silently left out of the analysis.
                $valueOptions = 'configurationname', 'custompipename', 'encodedarguments', 'executionpolicy', 'inputformat', 'outputformat', 'settingsfile', 'version', 'windowstyle', 'workingdirectory'
                $switchOptions = 'command', 'commandwithargs', 'encodedcommand', 'file', 'help', 'interactive', 'login', 'mta', 'noexit', 'nologo', 'noninteractive', 'noprofile', 'noprofileloadtime', 'sshservermode', 'sta'
                $optionAliases = @{ ep = 'executionpolicy'; wd = 'workingdirectory'; w = 'windowstyle'; 'if' = 'inputformat'; of = 'outputformat'; f = 'file'; c = 'command'; ec = 'encodedcommand'; config = 'configurationname'; settings = 'settingsfile'; l = 'login'; i = 'interactive'; h = 'help'; '?' = 'help'; nop = 'noprofile'; nol = 'nologo'; noni = 'noninteractive'; v = 'version' }
                $badOption = $null
                for ($pi = $k + 1; $pi -lt $tokens.Count; $pi++) {
                    $pt = $tokens[$pi]
                    # The dash may be an en dash, an em dash or a horizontal bar, and may be doubled (`--version`).
                    $ptValue = [string]$pt.Value -replace '^[\u2013\u2014\u2015]', '-'
                    $isOption = -not $pt.Quoted -and -not $pt.Dynamic -and ($ptValue -match '^-' -or $ptValue -match '^/[A-Za-z?][\w?]*(:.*)?$')
                    if ($isOption) {
                        $optName = $ptValue.Substring(1).TrimStart('-').ToLowerInvariant()
                        $inlineValue = $optName.Contains(':')
                        $inlineText = $null
                        if ($inlineValue) { $inlineText = $ptValue.Substring($ptValue.IndexOf(':') + 1); $optName = $optName.Substring(0, $optName.IndexOf(':')) }
                        # The command family ends the host options: the rest of the line is the command text.
                        if ($optName.Length -ge 1 -and ('command'.StartsWith($optName) -or ($optName.Length -ge 2 -and ('commandwithargs'.StartsWith($optName) -or 'encodedcommand'.StartsWith($optName))) -or $optName -in 'cwa', 'ec', 'e')) { $hasCommandSwitch = $true; break }
                        $resolved = $optionAliases[$optName]
                        if ($null -eq $resolved) {
                            $candidates = @(($valueOptions + $switchOptions) | Where-Object { $_.StartsWith($optName) })
                            if ($optName -in $valueOptions + $switchOptions) { $resolved = $optName }
                            elseif ($optName.Length -ge 1 -and $candidates.Count -eq 1) { $resolved = $candidates[0] }
                        }
                        if ($null -eq $resolved) { $badOption = $pt; break }
                        # `/f:x.ps1`, `/file:x.ps1`: the inline value is the script; `-File x.ps1`: the next token is.
                        if ($resolved -eq 'file') {
                            if ($inlineValue) { $fileToken = New-CommandToken $inlineText $false $false $false $Bash; $fileAtIndex = $pi + 1 }
                            elseif ($pi + 1 -lt $tokens.Count) { $fileToken = $tokens[$pi + 1]; $fileAtIndex = $pi + 1 }
                            else { $badOption = $pt }
                            break
                        }
                        if ($resolved -in $valueOptions -and -not $inlineValue) { $pi++ }
                        continue
                    }
                    if ($pt.Value -match '(?i)\.ps1$') { $fileToken = $pt; $fileAtIndex = $pi; break }
                    # A first positional that is not a .ps1 and may still be an option or a script path the hook cannot read
                    # (quoted, a variable, or starting with a dash): the script behind it is not seen, so fail closed.
                    if ($pt.Quoted -or $pt.Dynamic -or $pt.Subexpression -or $ptValue -match '^-') { $badOption = $pt }
                    break
                }
                if ($null -eq $fileToken -and $null -ne $badOption) {
                    $scripts.Add([pscustomobject]@{ Full = $null; Raw = $badOption.Value; Kind = 'pwsh'; Base = $(if ($baseUnsure) { $null } else { $current }); Dynamic = $false })
                }
            }
            if ($null -ne $fileToken) {
                # #2892: -WorkingDirectory changes where the script's relative targets resolve; an unresolvable one leaves Base unknown.
                $scriptBase = if ($baseUnsure) { $null } else { $current }
                # Only the host options before the script file count: what follows is handed to the script.
                $hostTokens = @($tokens | Select-Object -First $fileAtIndex)
                $wdToken = Get-NamedArgument $hostTokens ($k + 1) @(foreach ($lead in '-', '/') { "${lead}wd"; foreach ($n in 2..16) { $lead + 'workingdirectory'.Substring(0, $n) } }) -Last
                if ($null -ne $wdToken) {
                    # A working directory moves the base only when it is an existing directory: pwsh fails the change otherwise
                    # and runs where it was, so the relative targets are still judged against the original base. A value the
                    # hook cannot resolve leaves the base unknown.
                    $wdFull = Resolve-TargetPath $wdToken $current $Bash
                    if ([string]::IsNullOrEmpty($wdFull)) { $scriptBase = $null }
                    elseif (Test-Path -LiteralPath $wdFull -PathType Container) { $scriptBase = $wdFull }
                }
                # #3240: -NoProfile (or -nop) before the file: no profile runs, so no $PSDefaultParameterValues can
                # change the script's parameter defaults.
                # Every other host token must be a flag that takes no value, so -NoProfile cannot be the value of an
                # option such as -CustomPipeName or -WorkingDirectory (second review of #3240).
                $hostArgs = @($hostTokens | Select-Object -Skip ($k + 1))
                $hostFlags = @($hostArgs | Where-Object { -not $_.Dynamic -and [string]$_.Value -match '\A(?i)-(noprofile|nop|nologo|nol|noninteractive|noni|file|f|fi|fil)\z' })
                $noProfile = $hostFlags.Count -eq $hostArgs.Count -and @($hostFlags | Where-Object { [string]$_.Value -match '\A(?i)-(noprofile|nop)\z' }).Count -gt 0
                # Known usability cost (PR 5317 review): this test reads the whole command, not only the launching
                # statement, so a brace or an exotic space in ANOTHER statement of the same command also voids the
                # bindings of this launch (it stays denied when its text names src/ or tests/). Narrowing it to the
                # statement is not safe: the tokenizer ends a statement at a brace and splits Unicode white space
                # differently from Bash, so the statement's tokens cannot show what the shell expanded.
                # Unicode white space other than space, tab and line breaks splits a token here but not in Bash.
                # A brace ends the statement for this tokenizer, but Bash expands `{a,b}` into several arguments and
                # PowerShell passes a script block as more arguments (third review of #3240).
                $untrustedArgs = ([string]$Command -match '(?i)PSNativeCommandArgumentPassing|[{}]') -or [regex]::IsMatch([string]$Command, '[\p{Z}\u0085\u000B\u000C\u001C-\u001F-[ ]]')
                $scripts.Add([pscustomobject]@{ Full = (Resolve-TargetPath $fileToken $current $Bash); Raw = $fileToken.Value; Kind = 'pwsh -File'; Base = $scriptBase; LaunchArgs = (Get-LaunchArguments $tokens $fileToken $noProfile $untrustedArgs) })
            }
        }
        elseif ($name -eq 'git') {
            $dir = $current
            $j = $k + 1
            while ($j -lt $tokens.Count -and -not $tokens[$j].Quoted -and $tokens[$j].Value.StartsWith('-')) {
                $opt = $tokens[$j].Value
                if ($opt -ceq '-C' -and $j + 1 -lt $tokens.Count) { $dir = Resolve-TargetPath $tokens[$j + 1] $dir $Bash; $j += 2; continue }
                if ($opt -ceq '-c' -or $opt -in '--git-dir', '--work-tree', '--namespace', '--exec-path') { $j += 2; continue }
                $j++
            }
            $verb = if ($j -lt $tokens.Count) { $tokens[$j].Value } else { $null }
            # `git archive --output <file>` writes the file even though archive does not change the working tree.
            if ($verb -ceq 'archive') {
                foreach ($output in (Get-GitArchiveOutputs $tokens ($j + 1))) { Add-Write $true $output $dir 'git archive --output' $Bash }
            }
            $readOnlyStash = $verb -eq 'stash' -and $j + 1 -lt $tokens.Count -and $tokens[$j + 1].Value -in 'list', 'show'
            if ($script:GitMutatingVerbs -ccontains $verb -and -not $readOnlyStash) {
                $paths = [System.Collections.Generic.List[string]]::new()
                $patches = [System.Collections.Generic.List[string]]::new()
                $patchUnresolved = $false
                if ($verb -in 'checkout', 'restore') {
                    foreach ($p in (Get-GitPathspecs $tokens ($j + 1) $verb)) {
                        $full = Resolve-TargetPath $p $dir $Bash
                        # A pathspec that cannot be resolved (a variable, a :(magic) pathspec) counts as the whole checkout.
                        if ($null -eq $full -or $p.Value.StartsWith(':')) { $full = $dir }
                        if ($null -ne $full) { $paths.Add($full) }
                    }
                }
                elseif ($verb -in 'apply', 'am') {
                    foreach ($a in @(Remove-RedirectionTokens @($tokens | Select-Object -Skip ($j + 1)))) {
                        if (-not $a.Quoted -and $a.Value.StartsWith('-')) { continue }
                        $full = Resolve-TargetPath $a $dir $Bash
                        $isFile = $false
                        if ($null -ne $full) { try { $isFile = Test-Path -LiteralPath $full -PathType Leaf } catch { } }
                        if ($isFile) { $patches.Add($full) } else { $patchUnresolved = $true }
                    }
                    if ($patches.Count -eq 0) { $patchUnresolved = $true }
                }
                $git.Add([pscustomobject]@{ Verb = $verb; Dir = $dir; Paths = $paths; Patches = $patches; PatchUnresolved = $patchUnresolved })
            }
        }

        foreach ($t in $tokens) {
            if ($t.Quoted) { continue }
            # [IO.File]::WriteAllText('path', ...): the tokenizer keeps the call's argument text in the token.
            $io = [regex]::Match($t.Value, '^\[(System\.)?IO\.(?<type>File|StreamWriter)\]::(?<method>\w+)\s*(?<args>.*)$', 'IgnoreCase')
            if ($io.Success) {
                $method = $io.Groups['method'].Value
                $arguments = Split-CallArguments $io.Groups['args'].Value
                $index = -1
                if ($io.Groups['type'].Value -ieq 'StreamWriter') { if ($method -ieq 'new') { $index = 0 } }
                elseif ($method -match '^(Write|Append|Create|OpenWrite)') { $index = 0 }
                elseif ($method -in 'Copy', 'Move', 'Replace') { $index = 1 }
                if ($index -ge 0 -and $index -lt $arguments.Count) { Add-Write ($method -notin 'Copy', 'Move', 'Replace') (ConvertTo-ArgumentToken $arguments[$index]) $Cwd "[IO.$($io.Groups['type'].Value)]::$method" $Bash }
                # A move removes its source: MoveSource (full path, or $null when unresolved) lets a caller that guards
                # removals (guard-orchestrator-writes) judge it; callers that only judge destinations ignore it.
                if ($method -ieq 'Move' -and $io.Groups['type'].Value -ieq 'File' -and $arguments.Count -gt 0 -and $index -ge 0 -and $index -lt $arguments.Count) {
                    $writes[$writes.Count - 1] | Add-Member -NotePropertyName MoveSource -NotePropertyValue (Resolve-TargetPath (ConvertTo-ArgumentToken $arguments[0]) $Cwd $Bash) -Force
                }
                continue
            }
            # > file, >> file, 2> file, *> file, >&file and &>file (Bash); not 2>&1 / >&2 / >&- (stream merges),
            # > $null, > /dev/null, > nul (#2009: only `&<digits>` and `&-` are merges, `>&file` writes `file`).
            $redirect = [regex]::Match($t.Value, '^(\d|\*|&)?>>?(?<t>.*)$')
            if ($redirect.Success) {
                $value = $redirect.Groups['t'].Value
                # `>&file` attached, or `>& file` / `&> file` with the file in the next token.
                if ($value.StartsWith('&') -and -not (Test-StreamMerge $value)) { $value = $value.Substring(1) }
                $target = if ($value -and -not (Test-StreamMerge $value)) { New-CommandToken $value $false $t.Dynamic $t.Subexpression } elseif (Test-StreamMerge $redirect.Groups['t'].Value) { $null } else {
                    $index = $tokens.IndexOf($t)
                    # `2>& 1` (Bash, with a space): the next token is the descriptor, not a file.
                    if ($index + 1 -lt $tokens.Count -and -not ($redirect.Groups['t'].Value -eq '&' -and (Test-StreamMerge ('&' + $tokens[$index + 1].Value)))) { $tokens[$index + 1] } else { $null }
                }
                if ($null -ne $target -and $target.Value -notin '$null', '/dev/null', 'nul') {
                    # A literal only for `'literal' > file`: the lone quoted token starts the statement, the
                    # redirect is the success stream (no 2> or *>) and nothing else is on the statement.
                    $redirectIndex = $tokens.IndexOf($t)
                    $statementLength = if ($value) { 2 } else { 3 }
                    $literal = $null
                    if (-not $Bash -and $redirectIndex -eq 1 -and $tokens.Count -eq $statementLength -and $null -eq $tokens[0].PipeSource -and $redirect.Groups[1].Value -in '', '1') { $literal = Get-LiteralText $tokens[0] }
                    Add-Write $true $target $current 'redirection' $Bash $false $literal ($t.Value -match '^(\d|\*)?>>')
                }
            }
        }
    }

    return [pscustomobject]@{ Writes = $writes; Git = $git; Mentions = $mentions; Scripts = $scripts; Executables = $executables; FinalDirectory = $current }
}
