# tools/ai/gh-post-selftest.ps1 [-Script <path>] (#5079)
#
# Runs gh-post.ps1 (or the script named by -Script) in a child session with gh replaced by a stub function, so nothing
# touches GitHub. The stub records every call and the JSON given to --input; label 'bug' and 'help wanted' exist, any
# other label lookup fails. Asserts the requests of the three actions, -WhatIf, and every refused input (no call made).
# Exit code: 0 when every assertion passes, 1 otherwise.

param([string]$Script = (Join-Path $PSScriptRoot 'gh-post.ps1'))

$ErrorActionPreference = 'Stop'
$tmp = Join-Path ([IO.Path]::GetTempPath()) ("gh-post-selftest-" + [guid]::NewGuid().ToString('N').Substring(0, 8))
New-Item -ItemType Directory -Force $tmp | Out-Null
$log = Join-Path $tmp 'gh.log'
$failures = [System.Collections.Generic.List[string]]::new()
function Assert-That([string]$Name, [bool]$Condition, [string]$Detail = '') {
    if ($Condition) { Write-Host "PASS  $Name" } else { Write-Host "FAIL  $Name $Detail"; $failures.Add($Name) }
}

Set-Content -LiteralPath (Join-Path $tmp 'gh-stub.ps1') -Encoding utf8 @'
$line = $args -join ' '
$at = [array]::IndexOf($args, '--input')
if ($at -ge 0) { $line += ' BODY ' + [IO.File]::ReadAllText($args[$at + 1]) }
Add-Content -LiteralPath $env:GHPOST_LOG -Value $line
if ($env:GHPOST_FAIL -and $line -like "*$env:GHPOST_FAIL*") { 'gh: boom (HTTP 500)'; $global:LASTEXITCODE = 1; return }
if ($line -match 'repos/dlrivada/Encina/labels/(\S+)') {
    $name = [uri]::UnescapeDataString($Matches[1])
    if ($name -in 'bug', 'help wanted') { $name; $global:LASTEXITCODE = 0; return }
    'gh: Not Found (HTTP 404)'; $global:LASTEXITCODE = 1; return
}
'{}'
$global:LASTEXITCODE = 0
'@

$body = Join-Path $tmp 'body.md'
$text = "Approved comment with 'quotes', `"double`" and `$dollar; & | ñ"
[IO.File]::WriteAllText($body, $text)
$empty = Join-Path $tmp 'empty.md'
[IO.File]::WriteAllText($empty, "  `n")

function ConvertTo-Literal([string]$Value) { "'" + $Value.Replace("'", "''") + "'" }

function Invoke-Post([string]$Arguments, [string]$Fail = '') {
    if (Test-Path $log) { Remove-Item $log -Force }
    $env:GHPOST_LOG = $log
    $env:GHPOST_FAIL = $Fail
    $cmd = "`$env:GH_REPO = 'someone/else'; function gh { & $(ConvertTo-Literal (Join-Path $tmp 'gh-stub.ps1')) @args }; & $(ConvertTo-Literal $Script) $Arguments; if (-not `$?) { exit 1 }; exit `$LASTEXITCODE"
    $out = & pwsh -NoProfile -NonInteractive -Command $cmd 2>&1 | ForEach-Object { "$_" }
    $code = $LASTEXITCODE
    $calls = @(if (Test-Path $log) { Get-Content $log })
    return @{ Exit = $code; Text = ($out -join "`n"); Calls = $calls }
}

try {
    $b = ConvertTo-Literal $body

    $r = Invoke-Post "-Action comment -Number 12 -BodyFile $b"
    Assert-That 'comment: one POST to the fixed repository' ($r.Exit -eq 0 -and $r.Calls.Count -eq 1 -and $r.Calls[0] -like 'api --hostname github.com -X POST repos/dlrivada/Encina/issues/12/comments --input *') "$($r.Exit) $($r.Text) $($r.Calls -join ' | ')"
    $sent = ($r.Calls[0] -replace '^.*? BODY ', '') | ConvertFrom-Json
    Assert-That 'comment: the body is the file content, unchanged' ($sent.body -ceq $text) $sent.body

    $r = Invoke-Post "-Action add-label -Number 12 -Label bug"
    Assert-That 'add-label: checks the label exists, then POSTs it' ($r.Exit -eq 0 -and $r.Calls.Count -eq 2 -and $r.Calls[0] -like '*repos/dlrivada/Encina/labels/bug --jq .name' -and $r.Calls[1] -like '*-X POST repos/dlrivada/Encina/issues/12/labels* BODY {"labels":`["bug"]}') ($r.Calls -join ' | ')
    $r = Invoke-Post "-Action add-label -Number 12 -Label 'help wanted'"
    Assert-That 'add-label: a label with a space is URL-encoded in the lookup' ($r.Exit -eq 0 -and $r.Calls[0] -like '*labels/help%20wanted*') ($r.Calls -join ' | ')
    $r = Invoke-Post "-Action add-label -Number 12 -Label not-a-label"
    Assert-That 'add-label: a label that does not exist is not created' ($r.Exit -eq 1 -and @($r.Calls | Where-Object { $_ -match '-X POST' }).Count -eq 0) ($r.Calls -join ' | ')

    $r = Invoke-Post "-Action close-with-comment -Number 12 -BodyFile $b"
    Assert-That 'close-with-comment: comment first, then PATCH closed' ($r.Exit -eq 0 -and $r.Calls.Count -eq 2 -and $r.Calls[0] -like '*issues/12/comments*' -and $r.Calls[1] -like '*-X PATCH repos/dlrivada/Encina/issues/12 --input * BODY {"state":"closed"}') ($r.Calls -join ' | ')
    $r = Invoke-Post "-Action close-with-comment -Number 12 -BodyFile $b" 'issues/12/comments'
    Assert-That 'close-with-comment: a failed comment does not close' ($r.Exit -eq 1 -and $r.Calls.Count -eq 1) "$($r.Exit) $($r.Calls -join ' | ')"
    $r = Invoke-Post "-Action close-with-comment -Number 12 -BodyFile $b" '-X PATCH'
    Assert-That 'close-with-comment: a failed close says the comment WAS posted' ($r.Exit -eq 1 -and $r.Calls.Count -eq 2 -and $r.Text -match 'comment WAS posted' -and $r.Text -match 'exit 1') "$($r.Exit) $($r.Text)"
    $repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
    $r = Invoke-Post "-Action comment -Number 12 -BodyFile $(ConvertTo-Literal (Join-Path $repoRoot 'AGENTS.md'))"
    Assert-That 'refused: a tracked repository file as body file' ($r.Exit -eq 1 -and $r.Calls.Count -eq 0 -and $r.Text -match 'must be under artifacts/') "$($r.Exit) $($r.Text)"
    $r = Invoke-Post "-Action comment -Number 12 -BodyFile $(ConvertTo-Literal (Join-Path $repoRoot 'tools\ai\gh-post.ps1'))"
    Assert-That 'refused: the script itself as body file' ($r.Exit -eq 1 -and $r.Calls.Count -eq 0) "$($r.Exit) $($r.Text)"
    $r = Invoke-Post "-Action comment -Number 12 -BodyFile $(ConvertTo-Literal ('\\localhost\' + ($repoRoot.Substring(0, 1)) + '$' + $repoRoot.Substring(2) + '\AGENTS.md'))"
    Assert-That 'refused: a UNC path to a repository file' ($r.Exit -eq 1 -and $r.Calls.Count -eq 0) "$($r.Exit) $($r.Text)"
    $r = Invoke-Post "-Action comment -Number 12 -BodyFile $(ConvertTo-Literal (Join-Path $repoRoot 'tools\..\AGENTS.md'))"
    Assert-That 'refused: a .. path to a repository file' ($r.Exit -eq 1 -and $r.Calls.Count -eq 0) "$($r.Exit) $($r.Text)"
    $r = Invoke-Post "-Action comment -Number 12 -BodyFile $(ConvertTo-Literal (Join-Path $repoRoot '.claude\settings.json'))"
    Assert-That 'refused: an untracked-or-tracked file of the checkout outside artifacts/' ($r.Exit -eq 1 -and $r.Calls.Count -eq 0) "$($r.Exit) $($r.Text)"
    if ($IsWindows) {
        $junction = Join-Path $tmp 'jx'
        New-Item -ItemType Junction -Path $junction -Target (Join-Path $repoRoot 'docs') | Out-Null
        $r = Invoke-Post "-Action comment -Number 12 -BodyFile $(ConvertTo-Literal (Join-Path $junction 'knowledge\issues\5079.md'))"
        Assert-That 'refused: a junction in the temp folder pointing into the repository' ($r.Exit -eq 1 -and $r.Calls.Count -eq 0 -and $r.Text -match 'junction') "$($r.Exit) $($r.Text)"
        [IO.Directory]::Delete($junction)
    }
    $artifacts = Join-Path $repoRoot 'artifacts\gh-post-selftest'
    New-Item -ItemType Directory -Force $artifacts | Out-Null
    try {
        $inArtifacts = Join-Path $artifacts 'body.md'
        [IO.File]::WriteAllText($inArtifacts, 'ok')
        $r = Invoke-Post "-Action comment -Number 12 -BodyFile $(ConvertTo-Literal $inArtifacts)"
        Assert-That 'a body file under artifacts/ is accepted' ($r.Exit -eq 0 -and $r.Calls.Count -eq 1) "$($r.Exit) $($r.Text)"
    }
    finally { Remove-Item -LiteralPath $artifacts -Recurse -Force -ErrorAction SilentlyContinue }
    $tempRoot = [IO.Path]::GetTempPath()
    $guid = [guid]::NewGuid().ToString('N').Substring(0, 8)
    foreach ($private in @('handoff', 'design')) {
        $privateDir = Join-Path $repoRoot "artifacts\$private"
        New-Item -ItemType Directory -Force $privateDir | Out-Null
        $privateFile = Join-Path $privateDir "gh-post-selftest-$guid.md"
        try {
            [IO.File]::WriteAllText($privateFile, 'private note')
            $r = Invoke-Post "-Action comment -Number 12 -BodyFile $(ConvertTo-Literal $privateFile)"
            Assert-That "refused: a private note under artifacts/$private" ($r.Exit -eq 1 -and $r.Calls.Count -eq 0) "$($r.Exit) $($r.Text)"
        }
        finally { Remove-Item -LiteralPath $privateFile -Force -ErrorAction SilentlyContinue }
    }
    $directInTemp = Join-Path $tempRoot "gh-post-selftest-direct-$guid.md"
    try {
        [IO.File]::WriteAllText($directInTemp, 'ok')
        $r = Invoke-Post "-Action comment -Number 12 -BodyFile $(ConvertTo-Literal $directInTemp)"
        Assert-That 'refused: a file directly in the temp folder' ($r.Exit -eq 1 -and $r.Calls.Count -eq 0) "$($r.Exit) $($r.Text)"
    }
    finally { Remove-Item -LiteralPath $directInTemp -Force -ErrorAction SilentlyContinue }
    $claudeScratch = Join-Path $tempRoot "claude\gh-post-selftest-$guid"
    New-Item -ItemType Directory -Force $claudeScratch | Out-Null
    try {
        $inClaude = Join-Path $claudeScratch 'body.md'
        [IO.File]::WriteAllText($inClaude, 'ok')
        $r = Invoke-Post "-Action comment -Number 12 -BodyFile $(ConvertTo-Literal $inClaude)"
        Assert-That 'a body file under temp\claude is accepted' ($r.Exit -eq 0 -and $r.Calls.Count -eq 1) "$($r.Exit) $($r.Text)"
    }
    finally { Remove-Item -LiteralPath $claudeScratch -Recurse -Force -ErrorAction SilentlyContinue }
    $r = Invoke-Post "-Action comment -Number 12 -BodyFile $b" 'issues/12/comments'
    Assert-That 'a failed gh call exits 1' ($r.Exit -eq 1 -and $r.Text -match 'failed') $r.Text

    foreach ($case in @(
            "-Action comment -Number 12 -BodyFile $b -WhatIf",
            "-Action add-label -Number 12 -Label bug -WhatIf",
            "-Action close-with-comment -Number 12 -BodyFile $b -WhatIf")) {
        $r = Invoke-Post $case
        Assert-That "-WhatIf sends nothing: $case" ($r.Exit -eq 0 -and $r.Calls.Count -eq 0 -and $r.Text -match 'WHATIF (POST|PATCH) repos/dlrivada/Encina/issues/12') "$($r.Exit) $($r.Text)"
    }

    $refused = [ordered]@{
        'reserved label size-exception-approved'        = '-Action add-label -Number 12 -Label size-exception-approved'
        'reserved label in another case'                = '-Action add-label -Number 12 -Label SIZE-Exception-Approved'
        'reserved label target-change-approved'         = '-Action add-label -Number 12 -Label target-change-approved'
        'reserved label needs-decision'                 = '-Action add-label -Number 12 -Label needs-decision'
        'reserved label status:approved'                = '-Action add-label -Number 12 -Label status:approved'
        'reserved label status:ready'                   = '-Action add-label -Number 12 -Label status:ready'
        'any approval label'                            = '-Action add-label -Number 12 -Label release-approval'
        'reserved label under -WhatIf'                  = '-Action add-label -Number 12 -Label size-exception-approved -WhatIf'
        'reserved label with a trailing space'          = "-Action add-label -Number 12 -Label 'size-exception-approved '"
        'label with a trailing newline'                 = "-Action add-label -Number 12 -Label `"bug``n`""
        'label list'                                    = "-Action add-label -Number 12 -Label bug,size-exception-approved"
        'label with a slash'                            = "-Action add-label -Number 12 -Label '../x'"
        'empty label'                                   = "-Action add-label -Number 12 -Label ''"
        'number zero'                                   = "-Action comment -Number 0 -BodyFile $b"
        'negative number'                               = "-Action comment -Number -5 -BodyFile $b"
        'number with a path'                            = "-Action comment -Number '1/../../../other/repo/issues/1' -BodyFile $b"
        'number with a query'                           = "-Action comment -Number '1?x=1' -BodyFile $b"
        'number with a newline'                         = "-Action comment -Number `"1``n`" -BodyFile $b"
        'unknown action'                                = "-Action delete -Number 1 -BodyFile $b"
        'action in another case'                        = "-Action COMMENT -Number 1 -BodyFile $b"
        'missing body file'                             = "-Action comment -Number 1 -BodyFile $(ConvertTo-Literal (Join-Path $tmp 'nope.md'))"
        'empty body file'                               = "-Action comment -Number 1 -BodyFile $(ConvertTo-Literal $empty)"
        'a folder as body file'                         = "-Action comment -Number 1 -BodyFile $(ConvertTo-Literal $tmp)"
        'a non-file provider as body file'              = '-Action comment -Number 1 -BodyFile Env:\GHPOST_LOG'
        'no body file'                                  = '-Action close-with-comment -Number 1'
        'a label on a comment'                          = "-Action comment -Number 1 -BodyFile $b -Label bug"
        'a body file on add-label'                      = "-Action add-label -Number 1 -Label bug -BodyFile $b"
        'a pass-through gh argument'                    = "-Action comment -Number 1 -BodyFile $b --repo other/repo"
        'a positional argument'                         = "comment 1 $b"
        'a repository parameter'                        = "-Action comment -Number 1 -BodyFile $b -Repository other/repo"
    }
    foreach ($name in $refused.Keys) {
        $r = Invoke-Post $refused[$name]
        Assert-That "refused: $name" ($r.Exit -ne 0 -and $r.Calls.Count -eq 0) "$($r.Exit) $($r.Calls -join ' | ')"
    }
}
finally {
    $env:GHPOST_LOG = $null
    $env:GHPOST_FAIL = $null
    Remove-Item -LiteralPath $tmp -Recurse -Force -ErrorAction SilentlyContinue
}

if ($failures.Count -gt 0) { Write-Host "`n$($failures.Count) assertion(s) failed."; exit 1 }
Write-Host "`nAll gh-post assertions passed."
exit 0
