using LeetCodeCoach.Application.Models;
using LeetCodeCoach.Application.Recommendation;
using LeetCodeCoach.Domain.Enums;
using Xunit;

namespace LeetCodeCoach.Tests;

public class DifficultyMatchScorerTests
{
    private readonly DifficultyMatchScorer _scorer = new();

    [Fact]
    public void Score_WhenDifficultyMatches_ReturnsPositiveScore()
    {
        var request = new RecommendationRequest { Difficulty = Difficulty.Medium };

        var result = _scorer.Score(TestProblems.SlidingWindowMedium, TestContextFactory.Empty(request));

        Assert.True(result.Score > 0);
    }

    [Fact]
    public void Score_WhenDifficultyDoesNotMatch_ReturnsZero()
    {
        var request = new RecommendationRequest { Difficulty = Difficulty.Hard };

        var result = _scorer.Score(TestProblems.SlidingWindowMedium, TestContextFactory.Empty(request));

        Assert.Equal(0, result.Score);
    }

    [Fact]
    public void Score_WhenNoDifficultyRequested_ReturnsZero()
    {
        var request = new RecommendationRequest();

        var result = _scorer.Score(TestProblems.SlidingWindowMedium, TestContextFactory.Empty(request));

        Assert.Equal(0, result.Score);
    }
}
