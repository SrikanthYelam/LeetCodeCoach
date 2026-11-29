<#
.SYNOPSIS
  Handler for the leetcodecoach-next:// link behind a toast's "Next recommendation" button
  (registered per-user by register-reminder-task.ps1, same mechanism as the snooze links). Lets
  you cycle through today's recommendation and its alternatives from the toast itself - the same
  thing the web UI's own "Next recommendation" button does, but since each click here is a fresh,
  stateless process (no server session to hold "what have I already seen" in), that list travels
  in the link itself, same as the snooze links carry problemId/days.

  Expected URI: leetcodecoach-next://<comma-separated problem ids already shown today>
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

if (-not (Get-Module -ListAvailable -Name BurntToast)) {
    Write-Log "Next-recommendation click ignored: BurntToast not installed."
    exit 1
}
Import-Module BurntToast

# Any web page can launch a registered link handler, so accept only the exact expected shape.
if ($Uri -notmatch '^leetcodecoach-next://(\d+(,\d+)*)/?$') {
    Write-Log "Rejected malformed URI: $Uri"
    exit 1
}
$shownIds = $Matches[1].Split(',') | ForEach-Object { [int]$_ }

try {
    $recommendation = Invoke-RestMethod -Uri "$ApiBaseUrl/api/recommendations/today" -Method Get -TimeoutSec 15
}
catch {
    Write-Log "Next-recommendation lookup failed: $($_.Exception.Message)"
    New-BurntToastNotification -Text "Couldn't load the next recommendation", 'Is the LeetCode Coach service running?' | Out-Null
    exit 1
}

# A due reminder bypasses normal scoring and otherwise never resolves itself - it would just come
# back as today's pick again tomorrow regardless of how many times you click past it today. If
# you're explicitly moving past it (its id is already in the skip list), clear it outright instead
# of just skipping it for now, then re-fetch so the candidate list reflects that.
if ($recommendation.isDueReminder -and ($shownIds -contains $recommendation.problem.id)) {
    try {
        Invoke-RestMethod -Uri "$ApiBaseUrl/api/problems/$($recommendation.problem.id)/snooze" -Method Delete -TimeoutSec 15 | Out-Null
        Write-Log "Ignored the due reminder for problem $($recommendation.problem.id)."
        $recommendation = Invoke-RestMethod -Uri "$ApiBaseUrl/api/recommendations/today" -Method Get -TimeoutSec 15
    }
    catch {
        Write-Log "Failed to ignore due reminder for problem $($recommendation.problem.id): $($_.Exception.Message)"
    }
}

# Today's pick is deterministic (same inputs -> same answer), so re-asking for "today" and
# filtering out what's already been shown is enough to walk through the list - no need to track
# position, just what's been seen.
$candidates = @($recommendation.problem) + @($recommendation.alternatives)
$next = $candidates | Where-Object { $shownIds -notcontains $_.id } | Select-Object -First 1

if (-not $next) {
    Write-Log "No more alternatives after skipping $($shownIds -join ',')."
    New-BurntToastNotification -Text 'No more alternatives for today', 'Open LeetCode Coach to search for something else.' `
        -Button (New-BTButton -Content 'Open LeetCode Coach' -Arguments $ApiBaseUrl) `
        -UniqueIdentifier "LeetCodeCoachNext-$(Get-Date -Format 'yyyyMMddHHmmss')" | Out-Null
    exit 0
}

Write-Log "Showed next alternative: problem $($next.id) (after skipping $($shownIds -join ','))."

$newShownIds = ($shownIds + $next.id) -join ','
$openProblemButton = New-BTButton -Content 'Solve on LeetCode' -Arguments $next.url
$openCoachButton = New-BTButton -Content 'Open LeetCode Coach' -Arguments $ApiBaseUrl
$snooze3Button = New-BTButton -Content 'Remind in 3 days' -Arguments "leetcodecoach-snooze://$($next.id)/3"
$snooze7Button = New-BTButton -Content 'Remind in 1 week' -Arguments "leetcodecoach-snooze://$($next.id)/7"
$nextButton = New-BTButton -Content 'Next recommendation' -Arguments "leetcodecoach-next://$newShownIds"

New-BurntToastNotification `
    -Text "Instead: $($next.title)", "$($next.difficulty) - $($next.patterns -join ', ')", $recommendation.reason `
    -Button $openProblemButton, $openCoachButton, $snooze3Button, $snooze7Button, $nextButton `
    -UniqueIdentifier "LeetCodeCoachNext-$(Get-Date -Format 'yyyyMMddHHmmss')"
