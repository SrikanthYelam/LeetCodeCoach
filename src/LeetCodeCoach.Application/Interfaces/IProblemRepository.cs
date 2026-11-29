using LeetCodeCoach.Domain.Entities;
using LeetCodeCoach.Domain.Enums;

namespace LeetCodeCoach.Application.Interfaces;

public interface IProblemRepository
{
    Task<IReadOnlyList<Problem>> GetAllProblemsAsync(CancellationToken cancellationToken = default);
    Task<Problem?> GetProblemByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Problem>> SearchProblemsAsync(string query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Problem>> GetProblemsByPatternAsync(string pattern, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Problem>> GetProblemsByDifficultyAsync(Difficulty difficulty, CancellationToken cancellationToken = default);

    /// <summary>
    /// Inserts the problem if its id isn't already known locally, otherwise leaves the existing
    /// local row untouched and returns that instead. Used to cache live-discovered problems so
    /// PracticeAttempt's foreign key to Problem stays satisfiable regardless of where a
    /// recommended problem originally came from.
    /// </summary>
    Task<Problem> UpsertProblemAsync(Problem problem, CancellationToken cancellationToken = default);
}
