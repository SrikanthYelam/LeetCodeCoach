using LeetCodeCoach.Application.Models;
using LeetCodeCoach.Application.Recommendation;
using Xunit;

namespace LeetCodeCoach.Tests;

public class FailureHistoryScorerTests
{
    private readonly FailureHistoryScorer _scorer = new();

    [Fact]
    public void Score_WhenUnsolvedAndFlaggedForRevisit_ReturnsHighestScore()
    {
        var problem = TestProblems.SlidingWindowMedium;
        var state = new ProblemPracticeState(problem.Id, Solved: false, ShouldRevisit: true, SessionCount: 2, LastAttemptedUtc: DateTime.UtcNow);
        var context = TestContextFactory.With(
            new RecommendationRequest(),
            problemStates: new Dictionary<int, ProblemPracticeState> { [problem.Id] = state });

        var result = _scorer.Score(problem, context);

        Assert.Equal(15, result.Score);
        Assert.Contains("revisit", result.ReasonFragment);
    }

    [Fact]
    public void Score_WhenUnsolvedWithoutRevisitFlag_ReturnsModerateScore()
    {
        var problem = TestProblems.SlidingWindowMedium;
        var state = new ProblemPracticeState(problem.Id, Solved: false, ShouldRevisit: false, SessionCount: 1, LastAttemptedUtc: DateTime.UtcNow);
        var context = TestContextFactory.With(
            new RecommendationRequest(),
            problemStates: new Dictionary<int, ProblemPracticeState> { [problem.Id] = state });

        var result = _scorer.Score(problem, context);

        Assert.Equal(5, result.Score);
    }

    [Fact]
    public void Score_WhenAlreadySolved_ReturnsZero()
    {
        var problem = TestProblems.SlidingWindowMedium;
        var state = new ProblemPracticeState(problem.Id, Solved: true, ShouldRevisit: false, SessionCount: 1, LastAttemptedUtc: DateTime.UtcNow);
        var context = TestContextFactory.With(
            new RecommendationRequest(),
            problemStates: new Dictionary<int, ProblemPracticeState> { [problem.Id] = state });

        var result = _scorer.Score(problem, context);

        Assert.Equal(0, result.Score);
    }

    [Fact]
    public void Score_WhenNeverAttempted_ReturnsZero()
    {
        var context = TestContextFactory.Empty(new RecommendationRequest());

        var result = _scorer.Score(TestProblems.SlidingWindowMedium, context);

        Assert.Equal(0, result.Score);
    }
}
