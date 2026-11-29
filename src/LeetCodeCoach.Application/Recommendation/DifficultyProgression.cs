using LeetCodeCoach.Application.Models;
using LeetCodeCoach.Domain.Enums;

namespace LeetCodeCoach.Application.Recommendation;

/// <summary>
/// Rule-based (not statistical) implementation of difficulty progression: step back from
/// repeated Hard failures, push up from strong Medium/Easy performance, default to Medium
/// when there isn't enough data yet to judge.
/// </summary>
public static class DifficultyProgression
{
    private const int MinAttemptsForProgression = 2;
    private const double StrongSuccessRate = 0.7;
    private const double WeakSuccessRate = 0.5;

    public static Difficulty DetermineTargetDifficulty(PatternStats stats)
    {
        var hard = stats.ByDifficulty.GetValueOrDefault(Difficulty.Hard);
        var medium = stats.ByDifficulty.GetValueOrDefault(Difficulty.Medium);
        var easy = stats.ByDifficulty.GetValueOrDefault(Difficulty.Easy);

        if (hard is not null && hard.TotalAttempts >= MinAttemptsForProgression && hard.SuccessRate < WeakSuccessRate)
        {
            return Difficulty.Medium;
        }

        if (medium is not null && medium.TotalAttempts >= MinAttemptsForProgression && medium.SuccessRate >= StrongSuccessRate)
        {
            return Difficulty.Hard;
        }

        if (easy is not null && easy.TotalAttempts >= MinAttemptsForProgression && easy.SuccessRate >= StrongSuccessRate)
        {
            return Difficulty.Medium;
        }

        return Difficulty.Medium;
    }
}
