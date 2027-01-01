# Heartbeat helper of the long-running watchers (#5169). Dot-source it: . "$PSScriptRoot\session\_heartbeat.ps1".
#
# A watcher calls Write-Heartbeat once per loop iteration and Remove-Heartbeat when it stops normally. The file
# artifacts/session/heartbeat/<name>.json holds { name, pid, startedUtc, heartbeatUtc, lastSuccessUtc }; session-start-check.ps1
# reads it. heartbeatUtc says the loop turns; lastSuccessUtc (absent until the first success) says a poll succeeded.
# A watcher killed by the harness leaves its file behind: the check then sees a stale heartbeat or a dead process id.
#
# Both functions emit nothing on the output stream (the watchers' output lines are parsed by other sessions) and never
# throw (a heartbeat failure must not stop a watcher; the check reports the watcher as dead).

$script:HeartbeatLibRoot = $PSScriptRoot
$script:HeartbeatStartedUtc = $null
$script:HeartbeatLastSuccessUtc = $null

function Get-HeartbeatDirectory {
    # The heartbeat folder of the MAIN checkout (a watcher started from a worktree writes to the same place).
    # ENCINA_HEARTBEAT_DIR overrides it (tests). Falls back to the folder of this checkout when git cannot answer.
    param([string]$Root = (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $script:HeartbeatLibRoot))))
    if ($env:ENCINA_HEARTBEAT_DIR) { return $env:ENCINA_HEARTBEAT_DIR }
    $base = $Root
    try {
        $common = & git -C $Root rev-parse --path-format=absolute --git-common-dir 2>$null
        if ($LASTEXITCODE -eq 0 -and $common) {
            $base = Split-Path -Parent ([string]($common | Select-Object -First 1)).TrimEnd('\', '/')
        }
    }
    catch { $base = $Root }
    return (Join-Path $base 'artifacts/session/heartbeat')
}

function Write-Heartbeat {
    # -Success marks the end of a successful poll: lastSuccessUtc is set to now. Without it the previous
    # lastSuccessUtc is kept (absent until the first success), so a watcher whose polls always fail is not "alive".
    param(
        [Parameter(Mandatory)][string]$Name,
        [string]$Directory,
        [switch]$Success
    )
    try {
        if (-not $Directory) { $Directory = Get-HeartbeatDirectory }
        $now = [DateTime]::UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'")
        if (-not $script:HeartbeatStartedUtc) { $script:HeartbeatStartedUtc = $now }
        if ($Success) { $script:HeartbeatLastSuccessUtc = $now }
        New-Item -ItemType Directory -Force -Path $Directory -ErrorAction Stop | Out-Null
        $path = Join-Path $Directory "$Name.json"
        $tmp = "$path.$PID.tmp"
        $doc = [ordered]@{ name = $Name; pid = $PID; startedUtc = $script:HeartbeatStartedUtc; heartbeatUtc = $now }
        if ($script:HeartbeatLastSuccessUtc) { $doc['lastSuccessUtc'] = $script:HeartbeatLastSuccessUtc }
        $body = $doc | ConvertTo-Json -Compress
        Set-Content -LiteralPath $tmp -Value $body -Encoding utf8 -ErrorAction Stop
        Move-Item -LiteralPath $tmp -Destination $path -Force -ErrorAction Stop
    }
    catch { }
}

function Remove-Heartbeat {
    # Removes the file only when this process wrote it, so a second watcher of the same name is never unplugged.
    param(
        [Parameter(Mandatory)][string]$Name,
        [string]$Directory
    )
    try {
        if (-not $Directory) { $Directory = Get-HeartbeatDirectory }
        $path = Join-Path $Directory "$Name.json"
        if (-not (Test-Path -LiteralPath $path)) { return }
        $doc = Get-Content -LiteralPath $path -Raw -ErrorAction Stop | ConvertFrom-Json
        if ([int]$doc.pid -eq $PID) { Remove-Item -LiteralPath $path -Force -ErrorAction Stop }
    }
    catch { }
}
