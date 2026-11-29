using LeetCodeCoach.Application.Models;
using LeetCodeCoach.Application.Recommendation;
using Xunit;

namespace LeetCodeCoach.Tests;

public class PatternMatchScorerTests
{
    private readonly PatternMatchScorer _scorer = new();

    [Fact]
    public void Score_WhenProblemMatchesRequestedPattern_ReturnsPositiveScore()
    {
        var request = new RecommendationRequest { Pattern = "Sliding Window" };

        var result = _scorer.Score(TestProblems.SlidingWindowMedium, TestContextFactory.Empty(request));

        Assert.True(result.Score > 0);
        Assert.Contains("Sliding Window", result.ReasonFragment);
    }

    [Fact]
    public void Score_IsCaseInsensitive()
    {
        var request = new RecommendationRequest { Pattern = "sliding window" };

        var result = _scorer.Score(TestProblems.SlidingWindowMedium, TestContextFactory.Empty(request));

        Assert.True(result.Score > 0);
    }

    [Fact]
    public void Score_WhenProblemDoesNotMatchPattern_ReturnsZero()
    {
        var request = new RecommendationRequest { Pattern = "Sliding Window" };

        var result = _scorer.Score(TestProblems.TwoPointersEasy, TestContextFactory.Empty(request));

        Assert.Equal(0, result.Score);
    }

    [Fact]
    public void Score_WhenNoPatternRequested_ReturnsZero()
    {
        var request = new RecommendationRequest();

        var result = _scorer.Score(TestProblems.SlidingWindowMedium, TestContextFactory.Empty(request));

        Assert.Equal(0, result.Score);
    }
}
