<#
.SYNOPSIS
  Stops and removes the LeetCode Coach Windows Service. Run as Administrator. Leaves the
  published files and database in C:\ProgramData\LeetCodeCoach untouched - delete that folder
  manually if you want to remove them too.
#>

$ErrorActionPreference = 'Stop'
$serviceName = 'LeetCodeCoach'

$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    throw "Run this script as Administrator."
}

if (Get-Service -Name $serviceName -ErrorAction SilentlyContinue) {
    Stop-Service -Name $serviceName -Force -ErrorAction SilentlyContinue
    sc.exe delete $serviceName | Out-Null
    Write-Host "Removed service '$serviceName'."
} else {
    Write-Host "Service '$serviceName' isn't installed."
}
