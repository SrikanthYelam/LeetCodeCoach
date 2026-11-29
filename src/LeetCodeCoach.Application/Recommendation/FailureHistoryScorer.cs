using LeetCodeCoach.Application.Models;
using LeetCodeCoach.Domain.Entities;

namespace LeetCodeCoach.Application.Recommendation;

public class FailureHistoryScorer : IRecommendationScorer
{
    private const double RevisitScore = 15;
    private const double PreviouslyFailedScore = 5;

    public ScoreContribution Score(Problem candidate, RecommendationContext context)
    {
        if (!context.ProblemStatesById.TryGetValue(candidate.Id, out var state) || state.Solved)
        {
            return new ScoreContribution(0);
        }

        return state.ShouldRevisit
            ? new ScoreContribution(RevisitScore, "you marked this to revisit")
            : new ScoreContribution(PreviouslyFailedScore, "you didn't solve this last time");
    }
}
