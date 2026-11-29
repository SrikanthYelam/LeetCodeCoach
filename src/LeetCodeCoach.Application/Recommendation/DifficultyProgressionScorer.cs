using LeetCodeCoach.Application.Models;
using LeetCodeCoach.Domain.Entities;

namespace LeetCodeCoach.Application.Recommendation;

public class DifficultyProgressionScorer : IRecommendationScorer
{
    private const double ProgressionScore = 8;

    public ScoreContribution Score(Problem candidate, RecommendationContext context)
    {
        if (context.Request.Difficulty is not null)
        {
            return new ScoreContribution(0);
        }

        var mostSampled = candidate.Patterns
            .Select(p => context.PatternStatsByPattern.GetValueOrDefault(p))
            .Where(s => s is not null)
            .OrderByDescending(s => s!.TotalAttempts)
            .FirstOrDefault();

        if (mostSampled is null)
        {
            return new ScoreContribution(0);
        }

        var target = DifficultyProgression.DetermineTargetDifficulty(mostSampled);

        return candidate.Difficulty == target
            ? new ScoreContribution(ProgressionScore, $"fits your difficulty progression ({target})")
            : new ScoreContribution(0);
    }
}
