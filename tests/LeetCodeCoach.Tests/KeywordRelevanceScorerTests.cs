using LeetCodeCoach.Application.Models;
using LeetCodeCoach.Application.Recommendation;
using LeetCodeCoach.Domain.Entities;
using LeetCodeCoach.Domain.Enums;
using Xunit;

namespace LeetCodeCoach.Tests;

public class KeywordRelevanceScorerTests
{
    private readonly KeywordRelevanceScorer _scorer = new();

    private static Problem ProblemWithDescription(string description) => new()
    {
        Id = 1,
        Title = "Test Problem",
        Slug = "test-problem",
        Difficulty = Difficulty.Medium,
        Url = "https://leetcode.com/problems/test-problem/",
        Patterns = ["Sliding Window"],
        Description = description
    };

    [Fact]
    public void Score_WhenNoIntent_ReturnsZero()
    {
        var context = TestContextFactory.Empty(new RecommendationRequest());

        var result = _scorer.Score(ProblemWithDescription("Count the number of subarrays."), context);

        Assert.Equal(0, result.Score);
        Assert.Null(result.ReasonFragment);
    }

    [Fact]
    public void Score_WhenIntentHasNoKeywords_ReturnsZero()
    {
        var intent = new ProblemIntent(["Sliding Window"], [], [], null);
        var context = TestContextFactory.With(new RecommendationRequest(), intent: intent);

        var result = _scorer.Score(ProblemWithDescription("Count the number of subarrays."), context);

        Assert.Equal(0, result.Score);
    }

    [Fact]
    public void Score_WhenDescriptionMatchesKeyword_ReturnsPositiveScoreAndReason()
    {
        var intent = new ProblemIntent(["Sliding Window"], ["count", "subarray"], [], null);
        var context = TestContextFactory.With(new RecommendationRequest(), intent: intent);

        var result = _scorer.Score(ProblemWithDescription("Count the number of subarrays whose sum equals a target."), context);

        Assert.True(result.Score > 0);
        Assert.Contains("count", result.ReasonFragment);
    }

    [Fact]
    public void Score_WhenDescriptionMatchesExcludeKeyword_ReducesScore()
    {
        var intent = new ProblemIntent(["Sliding Window"], [], ["length"], null);
        var context = TestContextFactory.With(new RecommendationRequest(), intent: intent);

        var result = _scorer.Score(ProblemWithDescription("Find the length of the longest subarray."), context);

        Assert.True(result.Score < 0);
    }

    [Fact]
    public void Score_WithNullDescription_DoesNotThrow()
    {
        var intent = new ProblemIntent(["Sliding Window"], ["count"], [], null);
        var context = TestContextFactory.With(new RecommendationRequest(), intent: intent);
        var problem = ProblemWithDescription(null!);

        var result = _scorer.Score(problem, context);

        Assert.Equal(0, result.Score);
    }
}
