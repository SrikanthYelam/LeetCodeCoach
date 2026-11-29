using LeetCodeCoach.Domain.Entities;

namespace LeetCodeCoach.Application.Interfaces;

public interface IProblemSnoozeRepository
{
    Task<IReadOnlyList<ProblemSnooze>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>One snooze per problem: replaces the existing row if there is one.</summary>
    Task UpsertAsync(ProblemSnooze snooze, CancellationToken cancellationToken = default);

    /// <summary>No-op if there is no snooze for this problem.</summary>
    Task DeleteAsync(int problemId, CancellationToken cancellationToken = default);
}
