<#
.SYNOPSIS
  Removes the daily reminder Scheduled Task. No admin rights needed (it's a per-user task).
#>

$taskName = 'LeetCodeCoach Daily Reminder'

$protocolKey = 'HKCU:\Software\Classes\leetcodecoach-snooze'
if (Test-Path $protocolKey) {
    Remove-Item -Path $protocolKey -Recurse -Force
    Write-Host "Removed the leetcodecoach-snooze link handler."
}

$nextProtocolKey = 'HKCU:\Software\Classes\leetcodecoach-next'
if (Test-Path $nextProtocolKey) {
    Remove-Item -Path $nextProtocolKey -Recurse -Force
    Write-Host "Removed the leetcodecoach-next link handler."
}

if (Get-ScheduledTask -TaskName $taskName -ErrorAction SilentlyContinue) {
    Unregister-ScheduledTask -TaskName $taskName -Confirm:$false
    Write-Host "Removed scheduled task '$taskName'."
} else {
    Write-Host "Scheduled task '$taskName' isn't registered."
}
