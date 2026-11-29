using LeetCodeCoach.Application.Models;
using LeetCodeCoach.Application.Recommendation;
using LeetCodeCoach.Domain.Enums;
using Xunit;

namespace LeetCodeCoach.Tests;

public class DifficultyProgressionTests
{
    private static PatternStats Stats(
        DifficultyBucketStats? easy = null,
        DifficultyBucketStats? medium = null,
        DifficultyBucketStats? hard = null)
    {
        var byDifficulty = new Dictionary<Difficulty, DifficultyBucketStats>();
        if (easy is not null) byDifficulty[Difficulty.Easy] = easy;
        if (medium is not null) byDifficulty[Difficulty.Medium] = medium;
        if (hard is not null) byDifficulty[Difficulty.Hard] = hard;

        var solved = (easy?.Solved ?? 0) + (medium?.Solved ?? 0) + (hard?.Solved ?? 0);
        var failed = (easy?.Failed ?? 0) + (medium?.Failed ?? 0) + (hard?.Failed ?? 0);

        return new PatternStats("Sliding Window", solved, failed, null, byDifficulty);
    }

    [Fact]
    public void DetermineTargetDifficulty_WithRepeatedHardFailures_StepsBackToMedium()
    {
        var stats = Stats(hard: new DifficultyBucketStats(Solved: 0, Failed: 3));

        Assert.Equal(Difficulty.Medium, DifficultyProgression.DetermineTargetDifficulty(stats));
    }

    [Fact]
    public void DetermineTargetDifficulty_WithStrongMediumPerformance_PushesToHard()
    {
        var stats = Stats(medium: new DifficultyBucketStats(Solved: 4, Failed: 1));

        Assert.Equal(Difficulty.Hard, DifficultyProgression.DetermineTargetDifficulty(stats));
    }

    [Fact]
    public void DetermineTargetDifficulty_WithStrongEasyPerformance_PushesToMedium()
    {
        var stats = Stats(easy: new DifficultyBucketStats(Solved: 4, Failed: 1));

        Assert.Equal(Difficulty.Medium, DifficultyProgression.DetermineTargetDifficulty(stats));
    }

    [Fact]
    public void DetermineTargetDifficulty_WithInsufficientData_DefaultsToMedium()
    {
        var stats = Stats();

        Assert.Equal(Difficulty.Medium, DifficultyProgression.DetermineTargetDifficulty(stats));
    }
}
