# Running as a Windows Service (with a daily reminder)

To keep LeetCode Coach running in the background permanently, plus get a toast notification with
today's problem whenever you open your laptop, from an **Administrator** PowerShell:

```powershell
scripts\install-service.ps1
```

This publishes the app to `C:\ProgramData\LeetCodeCoach\app`, installs it as a Windows Service
(`LeetCodeCoach`, auto-start, auto-restart on crash), and copies `OPENAI_API_KEY` to machine scope
if you have it set as a user variable — a service running as LocalSystem can't see a user-scope
environment variable. Safe to re-run after pulling code changes; it republishes and restarts the
existing service rather than requiring a manual uninstall first.

Then, from a normal (non-admin) PowerShell, register the daily reminder:

```powershell
scripts\register-reminder-task.ps1
```

This installs the [BurntToast](https://github.com/Windos/BurntToast) module if needed and creates
a per-user Scheduled Task ("LeetCodeCoach Daily Reminder") that checks in at logon, on workstation
unlock, and every 15 minutes after that. Laptops mostly resume from sleep rather than triggering a
fresh sign-in, so a logon-only trigger would rarely fire; the unlock trigger catches "opening the
laptop" immediately, and the 15-minute repeat is a backstop. (The `ScheduledTasks` cmdlets have no
parameter for the unlock trigger, so `register-reminder-task.ps1` builds it from the
`MSFT_TaskSessionStateChangeTrigger` CIM class.) The reminder script only shows the notification
once per calendar day (tracked in `%LOCALAPPDATA%\LeetCodeCoach\last-notified.txt`) and **skips
while the screen is locked** (`LogonUI.exe` running) without writing that marker: the task's
catch-up run fires seconds after waking from sleep, before you've unlocked, and a toast raised
then is never seen yet would still use up the day's one notification — that was a real bug here.
Test it immediately with `Start-ScheduledTask -TaskName 'LeetCodeCoach Daily Reminder'`.

> Each day's toast uses a `-UniqueIdentifier` scoped to that date and problem. Windows treats a
> repeated identifier as a silent update to the existing Action Center entry rather than a new
> notification, and doesn't necessarily pop a fresh banner for that — so a fixed identifier here
> previously meant the reminder could run successfully, and still mark itself as shown for the day,
> without a banner ever appearing. That was a real bug here too.

The toast has five buttons: open the problem, open LeetCode Coach, **Remind in 3 days / 1 week**,
and **Next recommendation**. The snooze buttons open a custom
`leetcodecoach-snooze://<problemId>/<days>` link that `register-reminder-task.ps1` registers for
your Windows account only (HKCU, no admin). It runs `snooze-problem.ps1` hidden — no browser tab —
which calls the snooze API and shows a small confirmation toast. Because a click on a toast button
otherwise fails invisibly, every outcome is also logged to
`%LOCALAPPDATA%\LeetCodeCoach\snooze.log`. Any web page can launch a registered link handler, so
the script accepts only the exact `leetcodecoach-snooze://<digits>/<digits>` shape.

**Next recommendation** works the same way, via a second registered link,
`leetcodecoach-next://<comma-separated problem ids already shown today>`, handled by
`show-next-recommendation.ps1`. There's no server-side session behind a toast click — each one is
a fresh process — so the ids you've already been shown today travel in the link itself rather than
being tracked anywhere; clicking it re-asks for today's (deterministic) recommendation, skips past
those ids, and shows a new toast for the next one with the same five buttons, or says there's
nothing left once you've cycled through every alternative. Same shape-validation as the snooze
link, and same `snooze.log`.

When today's pick is a **due reminder** (an overdue snooze — see
[design-notes.md](design-notes.md)), that button is labeled **"Ignore - show next"** instead, and
clicking it does one extra thing first: it clears that snooze via `DELETE
/api/problems/{id}/snooze`, then re-fetches "today" before picking the next candidate. A due
reminder bypasses normal scoring and never resolves on its own, so without this, clicking past it
would still show the exact same reminder again tomorrow regardless of how many times you'd
dismissed it today — this is what actually stops it, as opposed to "Remind in 3 days / 1 week",
which only pushes it further out.

To remove either piece later: `scripts\uninstall-service.ps1` (as Administrator) and
`scripts\unregister-reminder-task.ps1` (which also removes both link handlers).

## Two real gotchas found and fixed while building this

In case you're troubleshooting a similar setup elsewhere:

- A Windows Service's working directory defaults to `C:\Windows\System32`, not the app's own
  folder, which silently breaks any content-root-relative lookup (`wwwroot`, etc.) unless
  `ContentRootPath` is explicitly pinned to `AppContext.BaseDirectory` (already done in
  `Program.cs`).
- .NET's Windows Event Log logger throws *mid-request* rather than failing quietly if its event
  source isn't pre-registered, which crash-loops the whole service with no useful diagnostic
  anywhere — `install-service.ps1` registers the `LeetCodeCoach.Api` event source before first
  start to avoid this.
