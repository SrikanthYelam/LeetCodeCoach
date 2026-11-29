<#
.SYNOPSIS
  Sets up the daily "today's problem" toast notification: a Scheduled Task that runs
  show-daily-reminder.ps1 at logon, on workstation unlock, and every 15 minutes thereafter. The 15-minute repeat
  (rather than relying on a logon-only trigger) is what actually catches "opening the laptop"
  reliably, since laptops mostly resume from sleep rather than triggering a fresh logon;
  show-daily-reminder.ps1 itself guards so the toast only actually appears once per day.
#>

$ErrorActionPreference = 'Stop'

$reminderScript = Join-Path $PSScriptRoot 'show-daily-reminder.ps1'
$taskName = 'LeetCodeCoach Daily Reminder'
$powershellPath = (Get-Command powershell.exe).Source

if (-not (Get-Module -ListAvailable -Name BurntToast)) {
    Install-PackageProvider -Name NuGet -MinimumVersion 2.8.5.201 -Force -Scope CurrentUser | Out-Null
    Install-Module -Name BurntToast -Scope CurrentUser -Force -SkipPublisherCheck
}

# Custom link scheme behind the toast's "Remind in ..." buttons: clicking one launches
# snooze-problem.ps1 hidden, so snoozing needs no browser tab. Per-user (HKCU), no admin needed.
$snoozeScript = Join-Path $PSScriptRoot 'snooze-problem.ps1'
$protocolKey = 'HKCU:\Software\Classes\leetcodecoach-snooze'
New-Item -Path "$protocolKey\shell\open\command" -Force | Out-Null
Set-ItemProperty -Path $protocolKey -Name '(Default)' -Value 'URL:LeetCode Coach snooze'
Set-ItemProperty -Path $protocolKey -Name 'URL Protocol' -Value ''
Set-ItemProperty -Path "$protocolKey\shell\open\command" -Name '(Default)' `
    -Value "`"$powershellPath`" -NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File `"$snoozeScript`" `"%1`""

# Same idea, behind the toast's "Next recommendation" button: launches show-next-recommendation.ps1
# hidden, which shows a fresh toast with the next alternative.
$nextScript = Join-Path $PSScriptRoot 'show-next-recommendation.ps1'
$nextProtocolKey = 'HKCU:\Software\Classes\leetcodecoach-next'
New-Item -Path "$nextProtocolKey\shell\open\command" -Force | Out-Null
Set-ItemProperty -Path $nextProtocolKey -Name '(Default)' -Value 'URL:LeetCode Coach next recommendation'
Set-ItemProperty -Path $nextProtocolKey -Name 'URL Protocol' -Value ''
Set-ItemProperty -Path "$nextProtocolKey\shell\open\command" -Name '(Default)' `
    -Value "`"$powershellPath`" -NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File `"$nextScript`" `"%1`""

# Trigger at logon, then every 15 minutes indefinitely (StartWhenAvailable catches up shortly
# after resuming from sleep even if the exact 15-minute mark was missed while asleep).
$logonTrigger = New-ScheduledTaskTrigger -AtLogOn
$repeatingTrigger = New-ScheduledTaskTrigger -Once -At (Get-Date) -RepetitionInterval (New-TimeSpan -Minutes 15) -RepetitionDuration (New-TimeSpan -Days 3650)

# Also fire the moment the workstation is unlocked (StateChange 8 = TASK_SESSION_UNLOCK). The
# cmdlets have no parameter for this trigger type, so it's built directly from the CIM class.
# show-daily-reminder.ps1 skips while locked, so unlock is when the toast can first be seen.
$unlockTrigger = New-CimInstance -ClientOnly `
    -CimClass (Get-CimClass -Namespace Root/Microsoft/Windows/TaskScheduler -ClassName MSFT_TaskSessionStateChangeTrigger) `
    -Property @{ StateChange = 8; Enabled = $true }

$action = New-ScheduledTaskAction -Execute $powershellPath `
    -Argument "-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File `"$reminderScript`""

$settings = New-ScheduledTaskSettingsSet -StartWhenAvailable -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -MultipleInstances IgnoreNew

if (Get-ScheduledTask -TaskName $taskName -ErrorAction SilentlyContinue) {
    Unregister-ScheduledTask -TaskName $taskName -Confirm:$false
}

Register-ScheduledTask -TaskName $taskName `
    -Trigger $logonTrigger, $repeatingTrigger, $unlockTrigger `
    -Action $action `
    -Settings $settings `
    -Description "Shows a toast with today's LeetCode Coach recommendation, once per day." | Out-Null

Write-Host "Registered scheduled task '$taskName'."
Write-Host "Test it now with: Start-ScheduledTask -TaskName '$taskName'"
