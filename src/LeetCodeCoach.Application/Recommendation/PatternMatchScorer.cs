using LeetCodeCoach.Application.Models;
using LeetCodeCoach.Domain.Entities;

namespace LeetCodeCoach.Application.Recommendation;

public class PatternMatchScorer : IRecommendationScorer
{
    private const double PatternMatchScore = 10;

    public ScoreContribution Score(Problem candidate, RecommendationContext context)
    {
        var pattern = context.Request.Pattern;
        if (string.IsNullOrWhiteSpace(pattern))
        {
            return new ScoreContribution(0);
        }

        var matches = candidate.Patterns.Any(p => string.Equals(p, pattern, StringComparison.OrdinalIgnoreCase));
        return matches
            ? new ScoreContribution(PatternMatchScore, $"matches the requested {pattern} pattern")
            : new ScoreContribution(0);
    }
}
