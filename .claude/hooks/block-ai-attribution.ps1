# PreToolUse hook (Bash|PowerShell): blocks AI attribution in commits and pull requests.
#
# CLAUDE.md, Git Workflow: commits are authored solely by the repository owner, with no AI signatures,
# co-author trailers or "generated with" lines. The Claude Code environment injects such lines by default,
# so this hook enforces the project rule mechanically.
#
# Inspected: the arguments of every `git [global options] commit` statement (-m, --message, --trailer, ...)
# plus its message or template file (-F/--file, -t/--template), and of every `gh pr create|edit|merge`
# statement plus its body file (-F/--body-file). Relative files resolve against `git -C <dir>` or the last
# `cd`/`Set-Location` of the command. A message read from stdin (`-F -`) is not inspected. A commit message that
# quotes the forbidden trailer literally (for example one that describes this hook) is blocked too.
# Exit code 2 blocks the call and shows stderr to Claude; any failure of the hook itself allows the call.

$ErrorActionPreference = 'Stop'

try {
    . (Join-Path $PSScriptRoot '_command-text.ps1')

    . (Join-Path $PSScriptRoot '_read-payload.ps1')
    $payload = Read-HookStdin | ConvertFrom-Json
    $command = [string]$payload.tool_input.command
    if ([string]::IsNullOrWhiteSpace($command)) { exit 0 }
    if ($command -notmatch '\bgit\b|\bgh\b') { exit 0 }

    $cwd = if ($payload.cwd) { [string]$payload.cwd } else { (Get-Location).Path }
    $statements = Split-CommandStatements -Text $command -Bash:($payload.tool_name -eq 'Bash')

    $patterns = @(
        'Co-Authored-By\s*[:=]\s*[^\r\n]*(Claude|Anthropic|Copilot|GPT|OpenAI|Gemini)',
        '(Assisted|Generated|Written)-by\s*[:=]\s*[^\r\n]*(Claude|Anthropic|Copilot|GPT|OpenAI|Gemini)',
        'noreply@anthropic\.com',
        'Generated (with|by) \[?(Claude|Copilot|ChatGPT)',
        '🤖\s*Generated'
    )

    # Options that take a value, so their values are never parsed as options.
    $commitValueOptions = @('-m', '--message', '-F', '--file', '-t', '--template', '-C', '--reuse-message', '-c', '--reedit-message', '--fixup', '--squash', '--author', '--date', '--trailer', '--cleanup', '--pathspec-from-file')
    $prValueOptions = @('-t', '--title', '-b', '--body', '-F', '--body-file', '-R', '--repo', '-B', '--base', '-H', '--head', '-l', '--label', '-a', '--assignee', '-r', '--reviewer', '-m', '--milestone', '-p', '--project', '-T', '--template', '--add-label', '--remove-label', '--add-reviewer', '--remove-reviewer', '--add-assignee', '--remove-assignee', '--add-project', '--remove-project', '--subject', '--match-head-commit', '--author-email')
    # `gh pr merge` has its own letters: -m and -r are switches there (merge, rebase), so `-dm -F x` reads x (#5104).
    $prMergeValueOptions = @('-t', '--subject', '-b', '--body', '-F', '--body-file', '-R', '--repo', '-A', '--author-email', '--match-head-commit')

    $findings = [System.Collections.Generic.List[string]]::new()
    function Test-Text([string]$Text, [string]$Source, [string]$What) {
        foreach ($p in $patterns) {
            $m = [regex]::Match($Text, $p, 'IgnoreCase')
            if ($m.Success) { $findings.Add("the $What contains '$($m.Value)' ($Source)"); return }
        }
    }

    $startCwd = $cwd
    foreach ($tokens in $statements) {
        if ($tokens[0].NewReading) { $cwd = $startCwd }
        $cwd = Update-WorkingDirectory $tokens $cwd

        # git [-C dir] [-c k=v] [--opt[=v]] ... commit
        $k = Resolve-Executable $tokens
        if ($k -ge 0 -and (Get-ExecutableName $tokens[$k].Value) -eq 'git') {
            $dir = $cwd
            $j = $k + 1
            while ($j -lt $tokens.Count -and -not $tokens[$j].Quoted -and $tokens[$j].Value.StartsWith('-')) {
                $opt = $tokens[$j].Value
                if ($opt -ceq '-C' -and $j + 1 -lt $tokens.Count) {
                    $target = $tokens[$j + 1].Value
                    try { $dir = [IO.Path]::GetFullPath($(if ([IO.Path]::IsPathRooted($target)) { $target } else { Join-Path $dir $target })) } catch { }
                    $j += 2; continue
                }
                if ($opt -ceq '-c' -or ($opt -in '--git-dir', '--work-tree', '--namespace', '--exec-path' -and -not $opt.Contains('='))) { $j += 2; continue }
                $j++
            }
            if ($j -lt $tokens.Count -and $tokens[$j].Value -eq 'commit') {
                $commitArgs = $tokens | Select-Object -Skip ($j + 1)
                foreach ($t in $commitArgs) { Test-Text $t.Value 'command' 'commit message' }
                $options = Get-CommandOptions $tokens ($j + 1) $commitValueOptions -Git
                foreach ($f in (Get-OptionValues $options @('-F', '--file', '-t', '--template'))) {
                    if ($f.Dynamic -or $f.Value -eq '-') { continue }
                    $path = Resolve-CommandPath $f.Value $dir
                    if ($path) { Test-Text ([IO.File]::ReadAllText($path)) $f.Value 'commit message' }
                }
            }
        }

        # gh pr create|edit|merge
        $at = Find-Invocation $tokens 'gh' @('pr', 'create|edit|merge')
        if ($at -ge 0) {
            foreach ($t in ($tokens | Select-Object -Skip $at)) { Test-Text $t.Value 'command' 'pull request text' }
            $valueOptions = if ($tokens[$at - 1].Value -eq 'merge') { $prMergeValueOptions } else { $prValueOptions }
            $options = Get-CommandOptions $tokens $at $valueOptions
            foreach ($f in (Get-OptionValues $options @('-F', '--body-file'))) {
                if ($f.Dynamic -or $f.Value -eq '-') { continue }
                $path = Resolve-CommandPath $f.Value $cwd
                if ($path) { Test-Text ([IO.File]::ReadAllText($path)) $f.Value 'pull request text' }
            }
        }
    }

    if ($findings.Count -gt 0) {
        [Console]::Error.WriteLine("Blocked: $($findings[0]). CLAUDE.md (Git Workflow) forbids AI signatures, co-author trailers and 'generated with' lines in commits and PRs. Remove the line and retry.")
        exit 2
    }
    exit 0
}
catch {
    # The analysis budget (#3984) denies; every other failure of the hook allows the call.
    if ("$($_.Exception.Message)".StartsWith('ENCINA_HOOK_BUDGET_EXCEEDED', [StringComparison]::Ordinal)) {
        [Console]::Error.WriteLine('Blocked: block-ai-attribution analysis budget exceeded, so this command cannot be checked. Split it into smaller commands (#3984).')
        exit 2
    }
    exit 0
}
