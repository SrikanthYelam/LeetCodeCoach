using LeetCodeCoach.Domain.Entities;

namespace LeetCodeCoach.Application.Models;

public class ProblemRecommendation
{
    public required Problem Problem { get; set; }
    public required string Reason { get; set; }
    public List<Problem> Alternatives { get; set; } = new();

    /// <summary>True when Problem is showing because a snooze on it is overdue, rather than from
    /// the regular scoring pipeline. A due reminder bypasses normal scoring and keeps coming back
    /// until you log an attempt or snooze it again - callers (the web UI, the toast) use this to
    /// offer dismissing it via DELETE /api/problems/{id}/snooze instead of just skipping past it
    /// for now, which would otherwise show the exact same reminder again next time.</summary>
    public bool IsDueReminder { get; set; }
}
