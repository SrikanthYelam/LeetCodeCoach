using LeetCodeCoach.Application.Models;
using LeetCodeCoach.Application.Recommendation;
using Xunit;

namespace LeetCodeCoach.Tests;

public class PatternWeaknessScorerTests
{
    private readonly PatternWeaknessScorer _scorer = new();

    [Fact]
    public void Score_WithEnoughAttemptsAndLowSuccessRate_ReturnsHighScoreAndReason()
    {
        var stats = new PatternStats("Sliding Window", Solved: 1, Failed: 4, LastAttemptedUtc: DateTime.UtcNow,
            ByDifficulty: new Dictionary<Domain.Enums.Difficulty, DifficultyBucketStats>());
        var context = TestContextFactory.With(
            new RecommendationRequest(),
            patternStats: new Dictionary<string, PatternStats>(StringComparer.OrdinalIgnoreCase) { ["Sliding Window"] = stats });

        var result = _scorer.Score(TestProblems.SlidingWindowMedium, context);

        Assert.True(result.Score > 0);
        Assert.Contains("weak", result.ReasonFragment);
    }

    [Fact]
    public void Score_WithFewerAttemptsThanThreshold_ReturnsZero()
    {
        var stats = new PatternStats("Sliding Window", Solved: 0, Failed: 1, LastAttemptedUtc: DateTime.UtcNow,
            ByDifficulty: new Dictionary<Domain.Enums.Difficulty, DifficultyBucketStats>());
        var context = TestContextFactory.With(
            new RecommendationRequest(),
            patternStats: new Dictionary<string, PatternStats>(StringComparer.OrdinalIgnoreCase) { ["Sliding Window"] = stats });

        var result = _scorer.Score(TestProblems.SlidingWindowMedium, context);

        Assert.Equal(0, result.Score);
    }

    [Fact]
    public void Score_WithNoHistory_ReturnsZero()
    {
        var context = TestContextFactory.Empty(new RecommendationRequest());

        var result = _scorer.Score(TestProblems.SlidingWindowMedium, context);

        Assert.Equal(0, result.Score);
    }

    [Fact]
    public void Score_WithStrongSuccessRate_ReturnsLowScoreAndNoReason()
    {
        var stats = new PatternStats("Sliding Window", Solved: 9, Failed: 1, LastAttemptedUtc: DateTime.UtcNow,
            ByDifficulty: new Dictionary<Domain.Enums.Difficulty, DifficultyBucketStats>());
        var context = TestContextFactory.With(
            new RecommendationRequest(),
            patternStats: new Dictionary<string, PatternStats>(StringComparer.OrdinalIgnoreCase) { ["Sliding Window"] = stats });

        var result = _scorer.Score(TestProblems.SlidingWindowMedium, context);

        Assert.True(result.Score < 3);
        Assert.Null(result.ReasonFragment);
    }
}
