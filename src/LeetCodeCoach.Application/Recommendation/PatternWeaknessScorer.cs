using LeetCodeCoach.Application.Models;
using LeetCodeCoach.Domain.Entities;

namespace LeetCodeCoach.Application.Recommendation;

public class PatternWeaknessScorer : IRecommendationScorer
{
    private const double WeaknessWeight = 20;
    private const double NoticeableWeaknessSuccessRate = 0.6;

    public ScoreContribution Score(Problem candidate, RecommendationContext context)
    {
        var best = candidate.Patterns
            .Select(p => context.PatternStatsByPattern.GetValueOrDefault(p))
            .Where(s => s is not null && s.TotalAttempts >= RecommendationConstants.MinAttemptsForWeaknessSignal)
            .OrderByDescending(s => s!.TotalAttempts)
            .FirstOrDefault();

        if (best is null)
        {
            return new ScoreContribution(0);
        }

        var weakness = 1 - best.SuccessRate;
        var score = weakness * WeaknessWeight;

        if (best.SuccessRate < NoticeableWeaknessSuccessRate)
        {
            var ratePercent = (int)Math.Round(best.SuccessRate * 100);
            return new ScoreContribution(score, $"targets your weak {best.Pattern} pattern ({ratePercent}% success)");
        }

        return new ScoreContribution(score);
    }
}
