# tools/ai/gh-post.ps1 (#5079): post an approved comment, add a label, or close an issue/PR with a comment.
#
#   pwsh -File tools/ai/gh-post.ps1 -Action comment            -Number <n> -BodyFile <file> [-WhatIf]
#   pwsh -File tools/ai/gh-post.ps1 -Action add-label          -Number <n> -Label <name>    [-WhatIf]
#   pwsh -File tools/ai/gh-post.ps1 -Action close-with-comment -Number <n> -BodyFile <file> [-WhatIf]
#
# Deterministic: no model, REST only (`gh api`), the repository is fixed to dlrivada/Encina on github.com and the
# only parameters are an action, a positive issue/PR number, a body file and a label name. There are no
# pass-through gh arguments. `add-label` only applies a label that already exists and refuses the labels the
# repository reserves for the maintainer. `-WhatIf` prints the requests and sends nothing.
# -BodyFile must live under artifacts/ of this checkout, under the temp folder, or outside this checkout and not
# tracked by git; any other repository file is refused. When close-with-comment posts the comment and the close then
# fails, the message says the comment was posted.
# Exit code: 0 on success, 1 on a refused input or a failed gh call.

[CmdletBinding(PositionalBinding = $false)]
param(
    [string]$Action,
    [string]$Number,
    [string]$BodyFile,
    [string]$Label,
    [switch]$WhatIf
)

$ErrorActionPreference = 'Stop'
$repository = 'dlrivada/Encina'
$maxBodyLength = 65536

# Labels only the maintainer applies (the pr-size and target-ratchet gates, AGENTS.md sections 9 and 11), the
# label that needs a Dilemma in the body (check-issue-template, which cannot see a call made here) and the
# contributor design gates. Any other name containing "approv" is refused too. GitHub compares label names
# case-insensitively, and so does this list.
$reservedLabels = @('size-exception-approved', 'target-change-approved', 'needs-decision', 'status:approved', 'status:ready')

function Stop-Post([string]$Message) {
    [Console]::Error.WriteLine("gh-post: $Message")
    exit 1
}

function Test-UnderFolder([string]$Path, [string]$Folder) {
    $prefix = [IO.Path]::GetFullPath($Folder).TrimEnd('\', '/') + [IO.Path]::DirectorySeparatorChar
    return [IO.Path]::GetFullPath($Path).StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)
}

# A body file is accepted only when it lives under artifacts/ of this checkout, under the temp folder, or outside
# this checkout and not tracked by the git repository that holds it (another worktree, the main checkout).
function Test-BodyFileAllowed([string]$FullPath) {
    $repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
    if (Test-UnderFolder $FullPath (Join-Path $repoRoot 'artifacts')) { return $true }
    if (Test-UnderFolder $FullPath ([IO.Path]::GetTempPath())) { return $true }
    if (Test-UnderFolder $FullPath $repoRoot) { return $false }
    $global:LASTEXITCODE = 0
    $null = & git -C ([IO.Path]::GetDirectoryName($FullPath)) ls-files --error-unmatch -- ([IO.Path]::GetFileName($FullPath)) 2>&1
    $tracked = ($LASTEXITCODE -eq 0)
    $global:LASTEXITCODE = 0
    return -not $tracked
}

function Read-Body([string]$Path) {
    if ([string]::IsNullOrWhiteSpace($Path)) { Stop-Post '-BodyFile is required for this action.' }
    $provider = $null
    $drive = $null
    try { $full = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Path, [ref]$provider, [ref]$drive) }
    catch { Stop-Post "the body file path is not valid: $Path" }
    # Env:, Variable: and the other providers are not files: reading one could post a secret.
    if ($provider.Name -ne 'FileSystem' -or -not [IO.File]::Exists($full)) { Stop-Post "the body file does not exist: $Path" }
    if (-not (Test-BodyFileAllowed $full)) { Stop-Post "the body file must be outside the repository's tracked folders, under artifacts/ or under the temp folder, so a wrong path cannot publish a repository file: $Path" }
    $text = [IO.File]::ReadAllText($full)
    if ([string]::IsNullOrWhiteSpace($text)) { Stop-Post "the body file is empty: $Path" }
    if ($text.Length -gt $maxBodyLength) { Stop-Post "the body file is longer than $maxBodyLength characters: $Path" }
    return $text
}

# One REST call. $Body is sent as a JSON file (--input), never as gh arguments.
function Invoke-Api([string]$Method, [string]$Path, $Body, [string]$FailurePrefix = '') {
    $json = if ($null -ne $Body) { $Body | ConvertTo-Json -Compress -Depth 4 } else { $null }
    if ($WhatIf) {
        Write-Output "WHATIF $Method $Path"
        if ($json) { Write-Output "WHATIF body $json" }
        return
    }
    $arguments = @('api', '--hostname', 'github.com', '-X', $Method, $Path)
    $payloadFile = $null
    try {
        if ($json) {
            $payloadFile = [IO.Path]::GetTempFileName()
            [IO.File]::WriteAllText($payloadFile, $json)
            $arguments += @('--input', $payloadFile)
        }
        $global:LASTEXITCODE = 0
        $response = & gh @arguments
        if ($LASTEXITCODE -ne 0) { Stop-Post "${FailurePrefix}gh api $Method $Path failed (exit $LASTEXITCODE): $response" }
        Write-Output "OK $Method $Path"
    }
    finally {
        if ($payloadFile) { Remove-Item -LiteralPath $payloadFile -Force -ErrorAction SilentlyContinue }
    }
}

if ($Action -cnotin 'comment', 'add-label', 'close-with-comment') { Stop-Post "-Action must be comment, add-label or close-with-comment (got '$Action')." }
if ($Number -cnotmatch '\A[1-9][0-9]{0,6}\z') { Stop-Post "-Number must be a positive issue or pull request number (got '$Number')." }
$issue = "repos/$repository/issues/$Number"

if ($Action -ceq 'add-label') {
    if ($PSBoundParameters.ContainsKey('BodyFile')) { Stop-Post '-BodyFile does not apply to add-label.' }
    # ASCII only, no leading or trailing space or punctuation: GitHub would trim it into another label.
    if ($Label -cnotmatch '\A[A-Za-z0-9](?:[A-Za-z0-9 :._-]{0,48}[A-Za-z0-9])?\z') { Stop-Post "-Label is not a valid label name (got '$Label')." }
    if ($reservedLabels -icontains $Label -or $Label -imatch 'approv') { Stop-Post "the label '$Label' is reserved for the maintainer (or guarded by a hook) and is never applied here." }
    if (-not $WhatIf) {
        # POST .../labels creates a label that does not exist, so a typo would add a new one.
        $global:LASTEXITCODE = 0
        $found = & gh api --hostname github.com "repos/$repository/labels/$([uri]::EscapeDataString($Label))" --jq .name
        if ($LASTEXITCODE -ne 0) { Stop-Post "the label '$Label' does not exist in $repository." }
        if ($reservedLabels -icontains "$found" -or "$found" -imatch 'approv') { Stop-Post "the label '$found' is reserved for the maintainer and is never applied here." }
    }
    Invoke-Api 'POST' "$issue/labels" @{ labels = @($Label) }
    exit 0
}

if ($PSBoundParameters.ContainsKey('Label')) { Stop-Post "-Label does not apply to $Action." }
$text = Read-Body $BodyFile
Invoke-Api 'POST' "$issue/comments" @{ body = $text }
if ($Action -ceq 'close-with-comment') {
    # The comment is already public when this call fails: say so, so nobody posts it again.
    Invoke-Api 'PATCH' $issue @{ state = 'closed' } "the comment WAS posted but closing #$Number FAILED (do not post the comment again, only close): "
}
exit 0
