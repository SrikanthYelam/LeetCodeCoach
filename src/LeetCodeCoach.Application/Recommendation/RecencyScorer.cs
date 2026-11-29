using LeetCodeCoach.Application.Models;
using LeetCodeCoach.Domain.Entities;

namespace LeetCodeCoach.Application.Recommendation;

public class RecencyScorer : IRecommendationScorer
{
    private const double RecencyWeight = 2;
    private const double MaxScore = 8;
    private const double NoticeableScore = 4;
    private const double NeverPracticedDays = 30;

    public ScoreContribution Score(Problem candidate, RecommendationContext context)
    {
        var now = DateTime.UtcNow;

        var daysSinceLastPractice = candidate.Patterns
            .Select(p => context.PatternStatsByPattern.GetValueOrDefault(p))
            .Select(s => s?.LastAttemptedUtc is { } last ? (now - last).TotalDays : NeverPracticedDays)
            .DefaultIfEmpty(0)
            .Max();

        var score = Math.Min(daysSinceLastPractice / 7 * RecencyWeight, MaxScore);

        if (score >= NoticeableScore)
        {
            var stalestPattern = candidate.Patterns
                .OrderByDescending(p => context.PatternStatsByPattern.GetValueOrDefault(p)?.LastAttemptedUtc is { } last
                    ? (now - last).TotalDays
                    : NeverPracticedDays)
                .First();

            return new ScoreContribution(score, $"you haven't practiced {stalestPattern} recently");
        }

        return new ScoreContribution(score);
    }
}
