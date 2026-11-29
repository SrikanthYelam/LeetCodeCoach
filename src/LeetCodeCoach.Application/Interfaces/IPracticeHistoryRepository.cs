using LeetCodeCoach.Domain.Entities;

namespace LeetCodeCoach.Application.Interfaces;

public interface IPracticeHistoryRepository
{
    Task<PracticeAttempt> AddAttemptAsync(PracticeAttempt attempt, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PracticeAttempt>> GetAllAttemptsAsync(CancellationToken cancellationToken = default);
    Task<PracticeAttempt?> GetAttemptByIdAsync(int id, CancellationToken cancellationToken = default);
    Task UpdateAttemptAsync(PracticeAttempt attempt, CancellationToken cancellationToken = default);
    Task<bool> DeleteAttemptAsync(int id, CancellationToken cancellationToken = default);
}
