using LeetCodeCoach.Application.Models;
using LeetCodeCoach.Application.Recommendation;
using LeetCodeCoach.Domain.Enums;
using Xunit;

namespace LeetCodeCoach.Tests;

public class DifficultyProgressionScorerTests
{
    private readonly DifficultyProgressionScorer _scorer = new();

    [Fact]
    public void Score_WhenExplicitDifficultyRequested_ReturnsZero()
    {
        var stats = new PatternStats("Sliding Window", Solved: 0, Failed: 3, LastAttemptedUtc: DateTime.UtcNow,
            ByDifficulty: new Dictionary<Difficulty, DifficultyBucketStats>
            {
                [Difficulty.Hard] = new DifficultyBucketStats(Solved: 0, Failed: 3)
            });
        var context = TestContextFactory.With(
            new RecommendationRequest { Difficulty = Difficulty.Hard },
            patternStats: new Dictionary<string, PatternStats>(StringComparer.OrdinalIgnoreCase) { ["Sliding Window"] = stats });

        var result = _scorer.Score(TestProblems.SlidingWindowHard, context);

        Assert.Equal(0, result.Score);
    }

    [Fact]
    public void Score_WhenCandidateMatchesProgressionTarget_ReturnsPositiveScore()
    {
        var stats = new PatternStats("Sliding Window", Solved: 0, Failed: 3, LastAttemptedUtc: DateTime.UtcNow,
            ByDifficulty: new Dictionary<Difficulty, DifficultyBucketStats>
            {
                [Difficulty.Hard] = new DifficultyBucketStats(Solved: 0, Failed: 3)
            });
        var context = TestContextFactory.With(
            new RecommendationRequest(),
            patternStats: new Dictionary<string, PatternStats>(StringComparer.OrdinalIgnoreCase) { ["Sliding Window"] = stats });

        var result = _scorer.Score(TestProblems.SlidingWindowMedium, context);

        Assert.True(result.Score > 0);
    }

    [Fact]
    public void Score_WhenNoHistoryForCandidatePatterns_ReturnsZero()
    {
        var context = TestContextFactory.Empty(new RecommendationRequest());

        var result = _scorer.Score(TestProblems.SlidingWindowMedium, context);

        Assert.Equal(0, result.Score);
    }
}
