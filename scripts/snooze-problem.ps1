<#
.SYNOPSIS
  Handler for the leetcodecoach-snooze:// link that the toast's "Remind in ..." buttons open
  (registered per-user by register-reminder-task.ps1). Snoozes the problem via the API without
  opening a browser, then shows a small confirmation toast. Every outcome is also appended to
  %LOCALAPPDATA%\LeetCodeCoach\snooze.log, since a click on a toast button otherwise fails
  invisibly.

  Expected URI: leetcodecoach-snooze://<problemId>/<days>
#>

param(
    [Parameter(Mandatory)][string]$Uri,
    [string]$ApiBaseUrl = 'http://localhost:5299'
)

$logDir = Join-Path $env:LOCALAPPDATA 'LeetCodeCoach'
$logFile = Join-Path $logDir 'snooze.log'
if (-not (Test-Path $logDir)) { New-Item -ItemType Directory -Path $logDir -Force | Out-Null }

function Write-Log([string]$message) {
    Add-Content -Path $logFile -Value "$(Get-Date -Format s) $message"
}

function Show-Toast([string]$title, [string]$text) {
    if (Get-Module -ListAvailable -Name BurntToast) {
        Import-Module BurntToast
        New-BurntToastNotification -Text $title, $text | Out-Null
    }
}

# Any web page can launch a registered protocol handler, so accept only the exact expected shape.
if ($Uri -notmatch '^leetcodecoach-snooze://(\d{1,9})/(\d{1,3})/?$') {
    Write-Log "Rejected malformed URI: $Uri"
    exit 1
}
$problemId = [int]$Matches[1]
$days = [int]$Matches[2]

try {
    $result = Invoke-RestMethod -Method Post -Uri "$ApiBaseUrl/api/problems/$problemId/snooze" `
        -ContentType 'application/json' -Body (@{ days = $days } | ConvertTo-Json) -TimeoutSec 15

    $remindAt = if ($result.remindAtUtc -is [DateTime]) { $result.remindAtUtc.ToLocalTime() }
                else { [DateTimeOffset]::Parse([string]$result.remindAtUtc).LocalDateTime }

    Write-Log "Snoozed problem $problemId for $days day(s); reminder due $($remindAt.ToString('s'))"
    Show-Toast 'Reminder set' "You'll be reminded about this on $($remindAt.ToString('dddd, MMM d'))."
}
catch {
    Write-Log "Snooze of problem $problemId failed: $($_.Exception.Message)"
    Show-Toast "Couldn't set the reminder" 'Is the LeetCode Coach service running?'
    exit 1
}
