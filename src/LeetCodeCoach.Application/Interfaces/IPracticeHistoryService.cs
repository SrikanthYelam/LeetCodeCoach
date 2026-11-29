using LeetCodeCoach.Application.Models;
using LeetCodeCoach.Domain.Entities;

namespace LeetCodeCoach.Application.Interfaces;

public interface IPracticeHistoryService
{
    Task<PracticeAttempt> RecordAttemptAsync(RecordAttemptRequest request, CancellationToken cancellationToken = default);
    Task<PracticeAttempt> UpdateAttemptAsync(int attemptId, UpdatePracticeAttemptRequest request, CancellationToken cancellationToken = default);
    Task DeleteAttemptAsync(int attemptId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PracticeAttempt>> GetHistoryAsync(int? problemId = null, CancellationToken cancellationToken = default);
    Task<PracticeStatsSummary> GetStatsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PatternStats>> GetPatternStatsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyDictionary<int, ProblemPracticeState>> GetProblemStatesAsync(CancellationToken cancellationToken = default);
}
