using LeetCodeCoach.Application.Models;
using LeetCodeCoach.Domain.Entities;

namespace LeetCodeCoach.Application.Recommendation;

public class DifficultyMatchScorer : IRecommendationScorer
{
    private const double DifficultyMatchScore = 5;

    public ScoreContribution Score(Problem candidate, RecommendationContext context)
    {
        var difficulty = context.Request.Difficulty;
        if (difficulty is null)
        {
            return new ScoreContribution(0);
        }

        return candidate.Difficulty == difficulty
            ? new ScoreContribution(DifficultyMatchScore, $"is {difficulty} difficulty as requested")
            : new ScoreContribution(0);
    }
}
