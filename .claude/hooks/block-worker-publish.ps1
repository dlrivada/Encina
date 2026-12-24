# PreToolUse hook (Bash|PowerShell), scoped to the frontmatter of the writing and reviewing subagents
# (issue-worker, mechanical-fixer, docs-writer, docs-reviewer, site-steward, and, since #1447, pr-reviewer):
# blocks publish-side git/gh actions. The
# messages name the agent from the hook input's agent_type, present for a subagent's own tool call
# (https://code.claude.com/docs/en/hooks.md, https://code.claude.com/docs/en/sub-agents.md); this hook only
# runs scoped to one of these agents, so it is used solely to word the message, not to gate behaviour. The
# commands of a `pwsh -Command` / `bash -c` wrapper are inspected too (_command-text.ps1).
#
# .claude/agents/issue-worker.md, Protocol: an issue-worker commits locally in its own worktree but never
# pushes, never opens/edits/merges/comments on/reviews/closes/readies a pull request, never creates/edits/
# comments on/closes/reopens an issue, and never calls the GitHub API with a mutating method. Those actions stay
# with the orchestrator. This hook enforces the rule mechanically so a worker cannot run them even if its brief,
# a nested agent, or a skill it loaded asks it to.
#
# Inspected: every `git [global options] <subcommand>` statement, blocked unless the subcommand is on an
# allowlist of local/read-only verbs (so `push`, `send-pack`, `http-push` and any alias standing in for them
# are blocked by default) and no statement defines a git alias; every `gh pr create|edit|merge|comment|review|
# close|ready` and `gh issue create|edit|comment|close|reopen` statement; and every `gh api` statement that
# either names a mutating -X/--method (POST/PATCH/PUT/DELETE) or supplies a data field (-f/-F/--raw-field/
# --field/--input) without an explicit -X GET/--method GET (gh defaults to POST once a field is supplied).
# A statement that runs tools/ai/gh-post.ps1 (#5079, the orchestrator's posting script) is blocked too: the
# gh calls it makes are inside the script, where this hook does not see them.
# Two narrow exceptions (#4967): `git update-ref -d refs/tmp/<name>` (Test-TmpRefDelete), and, for the read-only
# reviewer agent types, a `gh api graphql` read query (Test-GraphQlRead).
# Exit code 2 blocks the call and shows stderr to Claude; any failure of the hook itself allows the call
# (fail open).

$ErrorActionPreference = 'Stop'

# Agent types whose `gh api graphql` READ queries are allowed (#4967): the read-only reviewers. The type is the
# hook input's agent_type, compared case-sensitively; a missing type is denied.
$graphQlReaders = @('pr-reviewer', 'adversarial-reviewer', 'docs-reviewer', 'security-reviewer', 'researcher')

# #4967: the one allowed update-ref form, `git [-C <literal dir>]... update-ref -d refs/tmp/<name>`, which deletes
# a temporary local ref. Everything the tokenizer cannot read literally is denied.
function Test-TmpRefDelete($Tokens, [int]$Executable, [int]$Verb) {
    if ($Tokens[$Verb].Value -cne 'update-ref' -or $Tokens.Count -ne $Verb + 3) { return $false }
    for ($m = $Executable + 1; $m -lt $Verb; $m += 2) {
        if ($Tokens[$m].Value -cne '-C' -or $m + 1 -ge $Verb) { return $false }
        $dir = $Tokens[$m + 1]
        if ($dir.Dynamic -or $dir.Subexpression -or $dir.Expanded) { return $false }
    }
    foreach ($t in @($Tokens[$Verb + 1], $Tokens[$Verb + 2])) {
        if ($t.Dynamic -or $t.Subexpression -or $t.Expanded) { return $false }
    }
    $ref = $Tokens[$Verb + 2].Value
    return $Tokens[$Verb + 1].Value -ceq '-d' -and -not $ref.Contains('..') -and
        $ref -cmatch '^refs/tmp/[A-Za-z0-9_][A-Za-z0-9._-]*(/[A-Za-z0-9_][A-Za-z0-9._-]*)*\z'
}

# #4967: the argument values of the command when it is exactly one `gh api graphql ...` command and nothing
# else (no other statement, pipeline, redirection, wrapper), each a flag or a constant string; otherwise $null.
# PowerShell's own parser is used because it knows what reaches gh: an array such as `a, b` or a `$` or `(...)`
# is computed at run time, and quotes can sit in the middle of a word.
function Get-GraphQlArguments([string]$Command) {
    $parsed = $null
    $errors = $null
    $ast = [System.Management.Automation.Language.Parser]::ParseInput($Command, [ref]$parsed, [ref]$errors)
    if ($errors.Count -gt 0 -or $ast.ParamBlock -or $ast.BeginBlock -or $ast.ProcessBlock -or $ast.DynamicParamBlock -or $ast.CleanBlock) { return $null }
    if ($ast.UsingStatements.Count -gt 0 -or $ast.EndBlock.Traps -or $ast.EndBlock.Statements.Count -ne 1) { return $null }
    $pipeline = $ast.EndBlock.Statements[0]
    if ($pipeline -isnot [System.Management.Automation.Language.PipelineAst] -or $pipeline.Background -or $pipeline.PipelineElements.Count -ne 1) { return $null }
    $call = $pipeline.PipelineElements[0]
    if ($call -isnot [System.Management.Automation.Language.CommandAst] -or $call.Redirections.Count -gt 0) { return $null }
    if ($call.InvocationOperator -notin 'Unknown', 'Ampersand') { return $null }

    $values = [System.Collections.Generic.List[string]]::new()
    foreach ($element in $call.CommandElements) {
        if ($element -is [System.Management.Automation.Language.StringConstantExpressionAst]) { $values.Add($element.Value); continue }
        if ($element -is [System.Management.Automation.Language.CommandParameterAst] -and $null -eq $element.Argument) { $values.Add($element.Extent.Text); continue }
        return $null
    }
    if ($values.Count -lt 3 -or $values[0] -cnotin 'gh', 'gh.exe' -or $values[1] -cne 'api' -or $values[2] -cne 'graphql') { return $null }
    return , @($values | Select-Object -Skip 3)
}

# #4967: whether the command is a GraphQL READ. Allowed arguments: --paginate, --slurp, --silent, -q/--jq <literal>,
# and -f/-F/--raw-field/--field name=value (no value starting with '@', which reads a file). Exactly one field is
# `query`, given with -f/--raw-field; its text starts with `query` or `{` and holds no `mutation` or
# `subscription` anywhere. Anything else is denied.
function Test-GraphQlRead([string]$Command) {
    $arguments = Get-GraphQlArguments $Command
    if ($null -eq $arguments) { return $false }
    $queries = 0
    for ($i = 0; $i -lt $arguments.Count; $i++) {
        $flag = $arguments[$i]
        if ($flag -cin '--paginate', '--slurp', '--silent') { continue }
        if ($flag -cnotin '-q', '--jq', '-f', '-F', '--raw-field', '--field' -or $i + 1 -ge $arguments.Count) { return $false }
        $value = $arguments[++$i]
        if ($flag -cin '-q', '--jq') { continue }
        $field = [regex]::Match($value, '^(?<name>[A-Za-z_][A-Za-z0-9_]*)=(?<text>[\s\S]*)\z')
        # Ordinal: a culture-sensitive StartsWith('@') is false for "@" plus a combining mark, which gh still reads as a file.
        if (-not $field.Success -or $field.Groups['text'].Value.StartsWith('@', [StringComparison]::Ordinal)) { return $false }
        if ($field.Groups['name'].Value -ine 'query') { continue }
        $text = $field.Groups['text'].Value
        if ($field.Groups['name'].Value -cne 'query' -or $flag -cnotin '-f', '--raw-field') { return $false }
        if ($text -cnotmatch '^\s*(query(?![A-Za-z0-9_])|\{)' -or $text -match 'mutation|subscription') { return $false }
        $queries++
    }
    return $queries -eq 1
}

try {
    . (Join-Path $PSScriptRoot '_command-text.ps1')

    . (Join-Path $PSScriptRoot '_read-payload.ps1')
    $payload = Read-HookStdin | ConvertFrom-Json
    $who = if ([string]::IsNullOrWhiteSpace([string]$payload.agent_type)) { 'a worker agent' } else { "a $([string]$payload.agent_type)" }
    $command = [string]$payload.tool_input.command
    if ([string]::IsNullOrWhiteSpace($command)) { exit 0 }
    if ($command -notmatch '\bgit\b|\bgh\b') { exit 0 }

    $statements = Split-CommandStatements -Text $command -Bash:($payload.tool_name -eq 'Bash')

    # `new` is gh's alias of `create` (#5104).
    $prVerbs = @('create', 'new', 'edit', 'merge', 'comment', 'review', 'close', 'ready')
    $issueVerbs = @('create', 'new', 'edit', 'comment', 'close', 'reopen')

    # gh (cobra) accepts flags before and between the command words (`gh -XPUT api ...`, `gh pr -R o/r merge`).
    # Returns the statement with those flags moved after the command words, their order kept, so the verb checks and
    # the option parsing see them (#5104). As cobra does, a two-character or `--name` flag without `=` takes the next
    # token as its value; a longer short-flag token stands alone.
    function Move-GhLeadingFlags($Tokens) {
        $k = Resolve-Executable $Tokens
        if ($k -lt 0 -or (Get-ExecutableName $Tokens[$k].Value) -ne 'gh') { return , $Tokens }
        $words = [System.Collections.Generic.List[object]]::new()
        $flags = [System.Collections.Generic.List[object]]::new()
        $wanted = 2
        for ($i = $k + 1; $i -lt $Tokens.Count -and $words.Count -lt $wanted; $i++) {
            $v = $Tokens[$i].Value
            if (-not $v.StartsWith('-')) {
                $words.Add($Tokens[$i])
                if ($words.Count -eq 1 -and $v -eq 'api') { $wanted = 1 }
                continue
            }
            $flags.Add($Tokens[$i])
            $takesNext = -not $v.Contains('=') -and ($v.Length -eq 2 -or $v.StartsWith('--')) -and $v -cnotin '--help', '--version'
            if ($takesNext -and $i + 1 -lt $Tokens.Count) { $i++; $flags.Add($Tokens[$i]) }
        }
        $moved = [System.Collections.Generic.List[object]]::new()
        for ($m = 0; $m -le $k; $m++) { $moved.Add($Tokens[$m]) }
        $moved.AddRange($words)
        $moved.AddRange($flags)
        for ($m = $i; $m -lt $Tokens.Count; $m++) { $moved.Add($Tokens[$m]) }
        return , $moved
    }
    # Every value-taking flag of `gh api`: a missing one would let `-p -XGET` read its value as a method (#5104).
    $apiValueOptions = @('-X', '--method', '-H', '--header', '-f', '--raw-field', '-F', '--field', '-q', '--jq', '-t', '--template', '-p', '--preview', '--input', '--hostname', '--cache')
    $apiDataOptions = @('-f', '--raw-field', '-F', '--field', '--input')

    # Everything a worker may do locally: inspection, staging, committing, branching, local history rewrite.
    # Anything not listed here — 'push' above all, but also 'send-pack', 'http-push', an alias standing in
    # for either, or any other subcommand — is blocked. Tags are local; 'push' remains the only publish path.
    $allowedGitSubcommands = @(
        'add', 'am', 'apply', 'archive', 'bisect', 'blame', 'branch', 'cat-file', 'check-ignore', 'checkout', 'cherry-pick',
        'clean', 'clone', 'commit', 'config', 'describe', 'diff', 'fetch', 'for-each-ref', 'format-patch', 'grep', 'init', 'log',
        'ls-files', 'ls-remote', 'ls-tree', 'merge', 'merge-base', 'merge-tree', 'mv', 'notes', 'pull', 'rebase', 'reflog',
        'remote', 'reset', 'restore', 'rev-list', 'rev-parse', 'revert', 'rm', 'shortlog', 'show', 'show-ref',
        'sparse-checkout', 'stash', 'status', 'submodule', 'switch', 'tag', 'version', 'worktree'
    )

    foreach ($tokens in $statements) {
        # Running gh-post.ps1 (directly or as a pwsh argument) publishes; reading or committing it does not.
        $k = Resolve-Executable $tokens
        if ($k -ge 0) {
            $runner = (Get-ExecutableName $tokens[$k].Value) -in 'pwsh', 'powershell', 'pwsh-preview'
            $runs = if ($runner) { @($tokens | Select-Object -Skip ($k + 1)) } else { @($tokens[$k]) }
            if (@($runs | Where-Object { $_.Value -match '(^|[\\/:])gh-post(\.ps1)?$' }).Count -gt 0) {
                [Console]::Error.WriteLine("Blocked: $who never runs tools/ai/gh-post.ps1 (#5079): it posts comments, labels and closes on GitHub (see .claude/agents/issue-worker.md, Protocol). Report the text to the orchestrator, which posts it.")
                exit 2
            }
        }

        # git [-C dir] [-c k=v] [--opt[=v]] ... <subcommand>: only a subcommand from $allowedGitSubcommands may
        # run, and no statement may define a git alias (which could stand in for a blocked subcommand).
        $k = Resolve-Executable $tokens
        if ($k -ge 0 -and (Get-ExecutableName $tokens[$k].Value) -eq 'git') {
            $j = $k + 1
            $definesAlias = $false
            $definesTarProgram = $false
            $definesDynamicConfig = $false
            while ($j -lt $tokens.Count -and -not $tokens[$j].Quoted -and $tokens[$j].Value.StartsWith('-')) {
                $opt = $tokens[$j].Value
                if ($opt -ceq '-C' -and $j + 1 -lt $tokens.Count) { $j += 2; continue }
                if ($opt -ceq '-c' -and $j + 1 -lt $tokens.Count) {
                    if (-not $tokens[$j + 1].Dynamic -and $tokens[$j + 1].Value -match '^alias\.') { $definesAlias = $true }
                    if ($tokens[$j + 1].Value -match '^(?i)tar\.') { $definesTarProgram = $true }
                    if ($tokens[$j + 1].Dynamic -or $tokens[$j + 1].Subexpression) { $definesDynamicConfig = $true }
                    $j += 2
                    continue
                }
                if ($opt -match '^--config-env(=|$)' -and ($opt -match '^--config-env=(?i)tar\.' -or ($opt -ceq '--config-env' -and $j + 1 -lt $tokens.Count -and $tokens[$j + 1].Value -match '^(?i)tar\.'))) { $definesTarProgram = $true }
                if ($opt -in '--git-dir', '--work-tree', '--namespace', '--exec-path' -and -not $opt.Contains('=')) { $j += 2; continue }
                $j++
            }

            if ($definesAlias) {
                [Console]::Error.WriteLine("Blocked: $who never defines a git alias (see .claude/agents/issue-worker.md, Protocol). An alias could stand in for a blocked subcommand such as 'push'; the orchestrator handles publishing.")
                exit 2
            }

            if ($definesTarProgram) {
                [Console]::Error.WriteLine("Blocked: $who never sets a git 'tar.*' configuration (see .claude/agents/issue-worker.md, Protocol). 'tar.<format>.command' names a program that 'git archive' runs, so it could run any command; use a built-in archive format.")
                exit 2
            }

            $verb = if ($j -lt $tokens.Count) { $tokens[$j].Value } else { $null }

            if ($verb -eq 'config') {
                # Operands of git config: the key and, when setting, the value. -f/--file/--blob take a value.
                $configOperands = [System.Collections.Generic.List[object]]::new()
                $configReads = $false
                for ($m = $j + 1; $m -lt $tokens.Count; $m++) {
                    $v = $tokens[$m].Value
                    if ($v -in '-f', '--file', '--blob') { $m++; continue }
                    if ($v.StartsWith('-')) { if ($v -match '^(--get|--list|-l$|--unset|--remove-section|--rename-section|--show|--default)') { $configReads = $true }; continue }
                    $configOperands.Add($tokens[$m])
                }
                if ($configOperands.Count -gt 0) {
                    $key = $configOperands[0]
                    if (-not $key.Dynamic -and $key.Value -match '^alias\.') {
                        [Console]::Error.WriteLine("Blocked: $who never defines a git alias with 'git config' (see .claude/agents/issue-worker.md, Protocol). An alias could stand in for a blocked subcommand such as 'push'; the orchestrator handles publishing.")
                        exit 2
                    }
                    # Reading or removing a tar.* key is harmless; setting one (key and value, no read option) is not.
                    if ($key.Value -match '^(?i)tar\.' -and $configOperands.Count -ge 2 -and -not $configReads) {
                        [Console]::Error.WriteLine("Blocked: $who never sets a git 'tar.*' configuration with 'git config' (see .claude/agents/issue-worker.md, Protocol). 'tar.<format>.command' names a program that 'git archive' runs, so it could run any command; use a built-in archive format.")
                        exit 2
                    }
                }
            }

            # git archive --remote contacts another repository, --exec runs a program there: both leave the
            # local, read-only use that justifies the verb (#2009). Options may follow the tree-ish, so every token
            # before `--` is read; git accepts any unambiguous prefix of a long option (--rem, --ex), and the
            # quotes around an option do not change what git sees.
            if ($verb -ceq 'archive') {
                # The environment can inject the same tar.<format>.command configuration as -c does.
                if ($definesDynamicConfig -or $command -match 'GIT_CONFIG_(COUNT|KEY_|VALUE_|PARAMETERS|GLOBAL|SYSTEM)') {
                    [Console]::Error.WriteLine("Blocked: $who never runs 'git archive' next to a git configuration it cannot read (-c with a variable, GIT_CONFIG_* variables): 'tar.<format>.command' names a program that 'git archive' runs (see .claude/agents/issue-worker.md, Protocol).")
                    exit 2
                }
                foreach ($tok in @($tokens | Select-Object -Skip ($j + 1))) {
                    # A variable, splat or subexpression may hold --remote or --exec (or an unseen --output
                    # target): the hook cannot read it, so it denies, as it does for a variable subcommand.
                    if ($tok.Value -eq '--') { break }
                    if ($tok.Dynamic -or $tok.Subexpression) {
                        [Console]::Error.WriteLine("Blocked: $who never runs 'git archive' with an argument the hook cannot read ('$($tok.Value)'): a variable could hold --remote, --exec or an --output path (see .claude/agents/issue-worker.md, Protocol). Pass the arguments as literals.")
                        exit 2
                    }
                    if (-not $tok.Value.StartsWith('--')) { continue }
                    $optionName = $tok.Value.Substring(2)
                    $equals = $optionName.IndexOf('=')
                    if ($equals -ge 0) { $optionName = $optionName.Substring(0, $equals) }
                    if ($optionName.Length -ge 1 -and ('remote'.StartsWith($optionName, [StringComparison]::Ordinal) -or 'exec'.StartsWith($optionName, [StringComparison]::Ordinal))) {
                        [Console]::Error.WriteLine("Blocked: $who never runs 'git archive' with --remote or --exec ('$($tok.Value)'): they contact another repository or run a program there (see .claude/agents/issue-worker.md, Protocol). Archive the local tree to stdout or with --output to a scratch path.")
                        exit 2
                    }
                }
            }

            if ($null -ne $verb -and $allowedGitSubcommands -cnotcontains $verb -and -not (Test-TmpRefDelete $tokens $k $j)) {
                [Console]::Error.WriteLine("Blocked: $who may only run these git subcommands: $($allowedGitSubcommands -join ', '), and 'git update-ref -d refs/tmp/<name>' with literal arguments (see .claude/agents/issue-worker.md, Protocol). '$verb' is not one of them (push, send-pack and http-push publish the repository; the orchestrator handles that).")
                exit 2
            }
        }

        $ghTokens = Move-GhLeadingFlags $tokens

        # gh pr create|new|edit|merge|comment|review|close|ready
        foreach ($verb in $prVerbs) {
            if ((Find-Invocation $ghTokens 'gh' @('pr', $verb)) -ge 0) {
                [Console]::Error.WriteLine("Blocked: $who never runs 'gh pr $verb' (see .claude/agents/issue-worker.md, Protocol). Report to the orchestrator, which runs the pr-cycle skill.")
                exit 2
            }
        }

        # gh issue create|new|edit|comment|close|reopen
        foreach ($verb in $issueVerbs) {
            if ((Find-Invocation $ghTokens 'gh' @('issue', $verb)) -ge 0) {
                [Console]::Error.WriteLine("Blocked: $who never runs 'gh issue $verb' (see .claude/agents/issue-worker.md, Protocol). Describe the follow-up in the report instead; the orchestrator opens it.")
                exit 2
            }
        }

        # gh api ... -X/--method POST|PATCH|PUT|DELETE, or any data field (-f/-F/--raw-field/--field/--input)
        # without an explicit -X GET/--method GET — gh defaults to POST once a field is supplied.
        $at = Find-Invocation $ghTokens 'gh' @('api')
        if ($at -ge 0) {
            $options = Get-CommandOptions $ghTokens $at $apiValueOptions
            $explicitMethod = $null
            foreach ($m in (Get-OptionValues $options @('-X', '--method'))) {
                if (-not $m.Dynamic) { $explicitMethod = $m.Value.ToUpperInvariant() }
            }
            if ($explicitMethod -in 'POST', 'PATCH', 'PUT', 'DELETE') {
                [Console]::Error.WriteLine("Blocked: $who never calls 'gh api' with a mutating method ($explicitMethod) (see .claude/agents/issue-worker.md, Protocol). Report the needed API call to the orchestrator instead.")
                exit 2
            }
            if ($explicitMethod -ne 'GET' -and (Test-OptionPresent $options $apiDataOptions)) {
                $reader = [string]$payload.agent_type -cin $graphQlReaders
                if ($reader -and $payload.tool_name -ceq 'PowerShell') {
                    # Fail closed: the outer catch allows the call, so a failure of this check must not reach it.
                    try { $isRead = Test-GraphQlRead $command } catch { $isRead = $false }
                    if ($isRead) { continue }
                }
                $hint = if ($reader) { " A GraphQL read is allowed only as the whole PowerShell command: gh api graphql -f query='query ...' (or '{...}'), literal -f/-F name=value variables, --jq '<literal>', --paginate." } else { '' }
                [Console]::Error.WriteLine("Blocked: $who never calls 'gh api' with data fields and no explicit GET method (gh defaults to POST) (see .claude/agents/issue-worker.md, Protocol). Report the needed API call to the orchestrator instead.$hint")
                exit 2
            }
        }
    }
    exit 0
}
catch {
    # The analysis budget (#3984) denies; every other failure of the hook allows the call.
    if ("$($_.Exception.Message)".StartsWith('ENCINA_HOOK_BUDGET_EXCEEDED', [StringComparison]::Ordinal)) {
        [Console]::Error.WriteLine('Blocked: block-worker-publish analysis budget exceeded, so this command cannot be checked. Split it into smaller commands (#3984).')
        exit 2
    }
    exit 0
}
