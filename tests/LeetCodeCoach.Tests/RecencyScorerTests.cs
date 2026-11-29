using LeetCodeCoach.Application.Models;
using LeetCodeCoach.Application.Recommendation;
using LeetCodeCoach.Domain.Enums;
using Xunit;

namespace LeetCodeCoach.Tests;

public class RecencyScorerTests
{
    private readonly RecencyScorer _scorer = new();

    private static Dictionary<string, PatternStats> PatternStatsDict(string pattern, DateTime? lastAttemptedUtc)
        => new(StringComparer.OrdinalIgnoreCase)
        {
            [pattern] = new PatternStats(pattern, Solved: 1, Failed: 1, LastAttemptedUtc: lastAttemptedUtc,
                ByDifficulty: new Dictionary<Difficulty, DifficultyBucketStats>())
        };

    [Fact]
    public void Score_WhenNeverPracticed_ReturnsHighScoreAndReason()
    {
        var context = TestContextFactory.With(
            new RecommendationRequest(),
            patternStats: PatternStatsDict("Sliding Window", lastAttemptedUtc: null));

        var result = _scorer.Score(TestProblems.SlidingWindowEasy, context);

        Assert.True(result.Score > 0);
        Assert.Contains("Sliding Window", result.ReasonFragment);
    }

    [Fact]
    public void Score_WhenRecentlyPracticed_ReturnsLowScoreAndNoReason()
    {
        var context = TestContextFactory.With(
            new RecommendationRequest(),
            patternStats: PatternStatsDict("Sliding Window", lastAttemptedUtc: DateTime.UtcNow));

        var result = _scorer.Score(TestProblems.SlidingWindowEasy, context);

        Assert.True(result.Score < 1);
        Assert.Null(result.ReasonFragment);
    }

    [Fact]
    public void Score_WhenPracticedWeeksAgo_ReturnsModerateScore()
    {
        var context = TestContextFactory.With(
            new RecommendationRequest(),
            patternStats: PatternStatsDict("Sliding Window", lastAttemptedUtc: DateTime.UtcNow.AddDays(-21)));

        var result = _scorer.Score(TestProblems.SlidingWindowEasy, context);

        Assert.True(result.Score > 0);
    }
}
