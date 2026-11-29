<#
.SYNOPSIS
  Publishes LeetCode Coach and installs/updates it as a Windows Service (LocalSystem, auto-start,
  auto-restart on crash). Run as Administrator. Safe to re-run after code changes - it stops,
  republishes, and restarts the existing service rather than requiring a manual uninstall first.
#>

$ErrorActionPreference = 'Stop'

$serviceName = 'LeetCodeCoach'
$installDir = 'C:\ProgramData\LeetCodeCoach\app'
$port = 5299
$eventSourceName = 'LeetCodeCoach.Api'
$repoRoot = Split-Path -Parent $PSScriptRoot
$apiProject = Join-Path $repoRoot 'src\LeetCodeCoach.Api'

$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    throw "Run this script as Administrator (installing a Windows Service requires elevation)."
}

if (Get-Service -Name $serviceName -ErrorAction SilentlyContinue) {
    Write-Host "Stopping existing '$serviceName' service..."
    Stop-Service -Name $serviceName -Force -ErrorAction SilentlyContinue
    Start-Sleep -Seconds 2
}

Write-Host "Publishing to $installDir..."
dotnet publish $apiProject -c Release -o $installDir
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed." }

# A Windows Service (LocalSystem) doesn't see a User-scope environment variable - copy it to
# Machine scope so the natural-language feature works under the service, not just interactively.
$userKey = [Environment]::GetEnvironmentVariable('OPENAI_API_KEY', 'User')
$machineKey = [Environment]::GetEnvironmentVariable('OPENAI_API_KEY', 'Machine')
if ($userKey -and -not $machineKey) {
    [Environment]::SetEnvironmentVariable('OPENAI_API_KEY', $userKey, 'Machine')
    Write-Host "Copied OPENAI_API_KEY to Machine scope so the service can see it."
} elseif (-not $userKey -and -not $machineKey) {
    Write-Warning "OPENAI_API_KEY isn't set at User or Machine scope - natural-language requests will fall back to the local dataset until you set one and re-run this script."
}

# The Windows Event Log source must exist before the app's first log write under SCM - if it
# doesn't, .NET's EventLog logger provider throws mid-request instead of just failing to log,
# which crash-loops the whole service with no useful diagnostic (this bit us during setup).
if (-not [System.Diagnostics.EventLog]::SourceExists($eventSourceName)) {
    New-EventLog -LogName Application -Source $eventSourceName
    Write-Host "Registered Windows Event Log source '$eventSourceName'."
}

$exePath = Join-Path $installDir 'LeetCodeCoach.Api.exe'
$binPath = "`"$exePath`" --urls http://localhost:$port"

if (-not (Get-Service -Name $serviceName -ErrorAction SilentlyContinue)) {
    New-Service -Name $serviceName `
        -BinaryPathName $binPath `
        -DisplayName 'LeetCode Coach' `
        -Description 'Personalized LeetCode practice recommender - local API and web UI.' `
        -StartupType Automatic | Out-Null

    # Auto-restart on crash: wait 60s, retry up to 3 times, reset the failure count after a day.
    sc.exe failure $serviceName reset= 86400 actions= restart/60000/restart/60000/restart/60000 | Out-Null
    Write-Host "Created service '$serviceName'."
} else {
    # binPath may have changed (e.g. a different port) - keep it in sync.
    sc.exe config $serviceName binPath= $binPath | Out-Null
}

Start-Service -Name $serviceName
Write-Host "Waiting for the service to respond..."
$ready = $false
for ($i = 0; $i -lt 15; $i++) {
    Start-Sleep -Seconds 1
    try {
        Invoke-WebRequest -Uri "http://localhost:$port/api/problems" -UseBasicParsing -TimeoutSec 3 | Out-Null
        $ready = $true
        break
    } catch { }
}

if ($ready) {
    Write-Host "LeetCode Coach is running at http://localhost:$port/"
} else {
    Write-Warning "Service started but didn't respond within 15s - check Get-Service '$serviceName' and Event Viewer > Application log (source '$eventSourceName')."
}
