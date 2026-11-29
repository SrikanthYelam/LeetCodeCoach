using LeetCodeCoach.Domain.Enums;

namespace LeetCodeCoach.Application.Models;

public record DifficultyBucketStats(int Solved, int Failed)
{
    public int TotalAttempts => Solved + Failed;
    public double SuccessRate => TotalAttempts == 0 ? 0 : (double)Solved / TotalAttempts;
}

public record PatternStats(
    string Pattern,
    int Solved,
    int Failed,
    DateTime? LastAttemptedUtc,
    IReadOnlyDictionary<Difficulty, DifficultyBucketStats> ByDifficulty)
{
    public int TotalAttempts => Solved + Failed;
    public double SuccessRate => TotalAttempts == 0 ? 0 : (double)Solved / TotalAttempts;
}
