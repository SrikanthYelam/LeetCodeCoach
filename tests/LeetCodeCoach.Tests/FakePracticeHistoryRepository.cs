using LeetCodeCoach.Application.Interfaces;
using LeetCodeCoach.Domain.Entities;

namespace LeetCodeCoach.Tests;

public class FakePracticeHistoryRepository : IPracticeHistoryRepository
{
    private readonly List<PracticeAttempt> _attempts = new();
    private int _nextId = 1;

    public Task<PracticeAttempt> AddAttemptAsync(PracticeAttempt attempt, CancellationToken cancellationToken = default)
    {
        attempt.Id = _nextId++;
        _attempts.Add(attempt);
        return Task.FromResult(attempt);
    }

    public Task<IReadOnlyList<PracticeAttempt>> GetAllAttemptsAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<PracticeAttempt>>(_attempts.OrderBy(a => a.AttemptedAtUtc).ToList());

    public Task<PracticeAttempt?> GetAttemptByIdAsync(int id, CancellationToken cancellationToken = default)
        => Task.FromResult(_attempts.FirstOrDefault(a => a.Id == id));

    public Task UpdateAttemptAsync(PracticeAttempt attempt, CancellationToken cancellationToken = default)
    {
        var index = _attempts.FindIndex(a => a.Id == attempt.Id);
        if (index >= 0)
        {
            _attempts[index] = attempt;
        }
        return Task.CompletedTask;
    }

    public Task<bool> DeleteAttemptAsync(int id, CancellationToken cancellationToken = default)
    {
        var attempt = _attempts.FirstOrDefault(a => a.Id == id);
        if (attempt is null)
        {
            return Task.FromResult(false);
        }

        _attempts.Remove(attempt);
        return Task.FromResult(true);
    }
}
