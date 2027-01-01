# PreToolUse hook (Bash|PowerShell, wired unconditionally in the project .claude/settings.json) (#5721): denies a
# compiling `dotnet build|test|publish|pack|run` that carries no explicit `-maxcpucount:N` with N from 1 to 4.
#
# Why: the dotnet CLI passes `-maxcpucount` with no number (all cores) to MSBuild and that argument wins over the
# `-maxcpucount:1` of Directory.Build.rsp (measured 2026-12-24 with SDK 11.0.101: the forwarded MSBuild command
# line is `MSBuild.exe -maxcpucount ... <args>`, and four 3 s targets ran in 4.6 s, not 12 s). A build without the
# flag opened 31 MSBuild nodes on 2026-12-24 and left the machine with 2 GB of free memory.
#
# Each statement is analysed with the tokenizer of _command-text.ps1 (chains, pipes, `if`/`foreach` bodies and
# `pwsh -Command` / `bash -c` wrappers are statements of their own). A statement is denied when it runs `dotnet`
# with the verb build, test, publish, pack or run and, among the arguments before a standalone `--` (a quoted
# `"--"` or `'--'` is the same separator), has:
#   - no `-maxcpucount:N`, `-m:N`, `/maxcpucount:N`, `--maxcpucount:N` (only the colon form: MSBuild rejects `-m=2` and `-maxcpucount=2` as unknown switches, MSB1001) with N in 1..4, and
#   - no `--no-build` (nothing is compiled), and
#   - no help switch (-h, --help, -?, /?), and
#   - no file-based app: `dotnet run --file x.cs`, `dotnet run --file=x.cs`, `dotnet run --file:x.cs`, `dotnet run x.cs`,
#     `dotnet build x.cs` (the first positional argument ends in .cs; a slash MSBuild switch such as `/p:A=b.cs` is
#     not a positional argument; the file-based app build rejects the flag).
# `-maxcpucount:8`, `-maxcpucount:0`, `-m:0` and a bare `-m` / `-maxcpucount` (all cores) are denied. The space
# forms `-m 2` and `-maxcpucount 2` are denied too: MSBuild reads the 2 as a second project (MSB1008, measured),
# and so is an equals form (`-m=8`) even next to a valid switch.
# A flag whose value has a variable part (`-m:$n`) cannot be read and is accepted, unless its literal numeric prefix
# is already out of range (`-m:16$x`, `-m:5$x`): then it is denied.
#
# Out of scope, never denied: `dotnet --version`, `format`, `new`, `restore`, `tool`, `nuget`, `clean`, `exec`,
# `watch`, `vstest` and `dotnet msbuild`/`dotnet build-server` (their own flags are the caller's business; the
# verbs above are the ones the 2026-12-24 rule names).
# Exit code 2 blocks the call and shows stderr to Claude; any failure of the hook itself allows the call
# (fail open), except the analysis budget (#3984), which denies.

$ErrorActionPreference = 'Stop'

try {
    . (Join-Path $PSScriptRoot '_command-text.ps1')
    . (Join-Path $PSScriptRoot '_read-payload.ps1')
    $payload = Read-HookStdin | ConvertFrom-Json
    $command = [string]$payload.tool_input.command
    if ([string]::IsNullOrWhiteSpace($command)) { exit 0 }
    $bash = $payload.tool_name -eq 'Bash'

    $verbs = 'build', 'test', 'publish', 'pack', 'run'
    # Options of dotnet build/test/publish/pack/run that take a value in the next token; that value is never the
    # file-based app (`-c Release`, `--project x.csproj`, `--filter "Name~a.cs"`).
    $valueOptions = '--project', '-p', '--launch-profile', '-lp', '--configuration', '-c', '--framework', '-f',
        '--runtime', '-r', '--arch', '-a', '--os', '--verbosity', '-v', '--filter', '--logger', '-l',
        '--results-directory', '--settings', '-s', '--output', '-o', '--property', '--diag', '-d', '--collect',
        '--test-adapter-path', '--version-suffix', '--artifacts-path', '--source', '--environment', '-e',
        '--runsettings', '--blame-hang-timeout', '--blame-crash-dump-type', '--blame-hang-dump-type'

    # One argument of the corrected command, quoted for the shell of the payload so it stays one argument (a filter
    # with `|`, a path with a space). A dynamic token keeps its raw text so a variable still expands.
    function Format-CommandArg($Token, [bool]$ForBash) {
        $text = [string]$Token.Value
        if ($Token.Dynamic) { return $text }
        $plain = if ($ForBash) { '^[A-Za-z0-9_\-./:=+,@]+$' } else { '^[A-Za-z0-9_\-./:=+\\]+$' }
        if ($text -match $plain) { return $text }
        if ($ForBash) { return "'" + $text.Replace("'", "'\''") + "'" }
        return "'" + $text.Replace("'", "''") + "'"
    }

    foreach ($tokens in (Split-CommandStatements -Text $command -Bash:$bash)) {
        $k = Resolve-Executable $tokens
        if ($k -lt 0 -or $tokens[$k].Dynamic) { continue }
        if ((Get-ExecutableName $tokens[$k].Value) -ne 'dotnet') { continue }

        # The verb: the first argument that is not an option (`dotnet -d build` is not a thing, but be tolerant).
        $v = -1
        for ($i = $k + 1; $i -lt $tokens.Count; $i++) {
            if ($tokens[$i].Quoted -or -not $tokens[$i].Value.StartsWith('-')) { $v = $i; break }
        }
        if ($v -lt 0 -or $tokens[$v].Dynamic -or $tokens[$v].Value -cnotin $verbs) { continue }
        $verb = $tokens[$v].Value

        # Arguments of the verb up to a standalone `--` (what follows belongs to the program or the test host).
        $args5721 = [System.Collections.Generic.List[object]]::new()
        $rest = [System.Collections.Generic.List[object]]::new()
        $afterSeparator = $false
        for ($i = $v + 1; $i -lt $tokens.Count; $i++) {
            if (-not $afterSeparator -and -not $tokens[$i].Dynamic -and $tokens[$i].Value -ceq '--') { $afterSeparator = $true; continue }
            if ($afterSeparator) { $rest.Add($tokens[$i]) } else { $args5721.Add($tokens[$i]) }
        }

        $allowed = $false
        $hasFlag = $false
        $badTokens = [System.Collections.Generic.HashSet[object]]::new()
        $firstPositional = $true
        $skipNext = $false
        $digitNext = $false
        foreach ($t in $args5721) {
            $value = $t.Value
            if ($digitNext) {
                $digitNext = $false
                # The N of the space form (`-m 2`) is part of the wrong switch, not a positional argument.
                if ($value -match '^[0-9]+$') { [void]$badTokens.Add($t); continue }
            }
            if ($skipNext) { $skipNext = $false; continue }
            $isOption = $value.StartsWith('-')
            # The equals form is an unknown switch for MSBuild (MSB1001): wrong whatever stands next to it.
            if ($value -match '^[-/]{1,2}(maxcpucount|m)=') { [void]$badTokens.Add($t); continue }
            if ($value -match '^[-/]{1,2}(maxcpucount|m)(?::(.*))?$') {
                $number = $Matches[2]
                if ($null -ne $number -and ($t.Dynamic -and $number -match '[\$@%]')) {
                    # The variable part cannot be read, but a literal numeric prefix already fixes the magnitude: after
                    # the leading zeros, two or more digits or a single digit above 4 is out of range whatever follows
                    # (string checks only, so a huge prefix cannot overflow).
                    $prefix = ([regex]::Match($number, '^[0-9]*')).Value.TrimStart('0')
                    if ($prefix.Length -gt 1 -or ($prefix.Length -eq 1 -and $prefix -gt '4')) { [void]$badTokens.Add($t) } else { $hasFlag = $true }
                    continue
                }
                # [long]::TryParse: a huge N must not throw (the hook would fail open).
                $n = 0L
                if ($null -ne $number -and $number -match '^[0-9]{1,9}$' -and [long]::TryParse($number, [ref]$n) -and $n -ge 1 -and $n -le 4) { $hasFlag = $true }
                else { [void]$badTokens.Add($t); if ($null -eq $number) { $digitNext = $true } }
                continue
            }
            if ($value -in '--no-build', '-h', '--help', '-?', '/?') { $allowed = $true; continue }
            if ($value -ceq '--file' -or $value -cmatch '^--file[=:].+\.cs$') { $allowed = $true; continue }
            if ($value -cin $valueOptions) { $skipNext = $true; continue }
            if ($isOption) { continue }
            # An MSBuild slash switch (`/p:A=b.cs`, `/nologo`) is an option, not the first positional argument; a path
            # such as `/abs/app.cs` has a `/` or `.` after its first name and is not a switch.
            if ($value -match '^/[A-Za-z?][\w-]*(?:[:=].*)?$') { continue }
            if ($firstPositional) {
                $firstPositional = $false
                if ($value -match '\.cs$') { $allowed = $true }
            }
        }
        # MSBuild honours the last switch, so one wrong switch denies even next to a valid one (`-m:2 -m:8`).
        if ($allowed -or ($hasFlag -and $badTokens.Count -eq 0)) { continue }

        $kept = @($args5721 | Where-Object { -not $badTokens.Contains($_) } | ForEach-Object { Format-CommandArg $_ $bash })
        $corrected = (@('dotnet', $verb) + $kept + '-maxcpucount:2' + $(if ($rest.Count) { @('--') + @($rest | ForEach-Object { Format-CommandArg $_ $bash }) } else { @() })) -join ' '
        $found = if ($badTokens.Count) { "its -maxcpucount/-m switch ('$((@($badTokens) | ForEach-Object { $_.Value }) -join "', '")') is not '-maxcpucount:N' with N from 1 to 4" } else { 'it has no -maxcpucount:N' }
        [Console]::Error.WriteLine("Blocked: 'dotnet $verb' must carry an explicit -maxcpucount:N with N from 1 to 4 (#5721, orchestration rule of 2026-12-24); $found. The dotnet CLI ignores the -maxcpucount:1 of Directory.Build.rsp (it forwards -maxcpucount with no number, all cores) and opened 31 MSBuild nodes on 2026-12-24. Run: $corrected . Use the colon form (-m 2 / -maxcpucount 2 with a space is read by MSBuild as a second project, MSB1008); a command that compiles nothing says so with --no-build, and a file-based app is run with 'dotnet run --file x.cs'.")
        exit 2
    }
    exit 0
}
catch {
    if ("$($_.Exception.Message)".StartsWith('ENCINA_HOOK_BUDGET_EXCEEDED', [StringComparison]::Ordinal)) {
        [Console]::Error.WriteLine('Blocked: require-maxcpucount analysis budget exceeded, so this command cannot be checked. Split it into smaller commands (#3984).')
        exit 2
    }
    exit 0
}
