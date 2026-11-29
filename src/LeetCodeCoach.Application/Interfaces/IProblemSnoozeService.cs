using LeetCodeCoach.Domain.Entities;

namespace LeetCodeCoach.Application.Interfaces;

public interface IProblemSnoozeService
{
    Task<ProblemSnooze> SnoozeAsync(int problemId, int days, CancellationToken cancellationToken = default);

    /// <summary>Clears any snooze/due-reminder on this problem, so it stops being specially
    /// resurfaced and goes back to being scored like any other candidate.</summary>
    Task IgnoreAsync(int problemId, CancellationToken cancellationToken = default);
}
