using LeetCodeCoach.Application.Interfaces;
using LeetCodeCoach.Domain.Entities;

namespace LeetCodeCoach.Tests;

public class FakeProblemSnoozeRepository : IProblemSnoozeRepository
{
    private readonly List<ProblemSnooze> _snoozes = new();

    public Task<IReadOnlyList<ProblemSnooze>> GetAllAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<ProblemSnooze>>(_snoozes.ToList());

    public Task UpsertAsync(ProblemSnooze snooze, CancellationToken cancellationToken = default)
    {
        _snoozes.RemoveAll(s => s.ProblemId == snooze.ProblemId);
        _snoozes.Add(snooze);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(int problemId, CancellationToken cancellationToken = default)
    {
        _snoozes.RemoveAll(s => s.ProblemId == problemId);
        return Task.CompletedTask;
    }
}
