using LeetCodeCoach.Application.Models;
using LeetCodeCoach.Domain.Entities;

namespace LeetCodeCoach.Application.Recommendation;

/// <summary>
/// Scores a candidate against the keyword/exclude-keyword hints parsed from a natural-language
/// query (e.g. "counting subarrays, not length"). No-ops when there's no parsed intent, so
/// plain pattern/difficulty requests (Intent is null) are entirely unaffected by this scorer.
/// </summary>
public class KeywordRelevanceScorer : IRecommendationScorer
{
    private const double PerKeywordMatchScore = 10;
    private const double PerExcludeKeywordPenalty = 15;

    public ScoreContribution Score(Problem candidate, RecommendationContext context)
    {
        var intent = context.Intent;
        if (intent is null || (intent.Keywords.Count == 0 && intent.ExcludeKeywords.Count == 0))
        {
            return new ScoreContribution(0);
        }

        var text = candidate.Description ?? string.Empty;

        var matchedKeywords = intent.Keywords
            .Where(k => text.Contains(k, StringComparison.OrdinalIgnoreCase))
            .ToList();
        var matchedExcludes = intent.ExcludeKeywords
            .Where(k => text.Contains(k, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var score = matchedKeywords.Count * PerKeywordMatchScore - matchedExcludes.Count * PerExcludeKeywordPenalty;

        if (matchedKeywords.Count > 0)
        {
            return new ScoreContribution(score, $"matches your query about {string.Join(", ", matchedKeywords)}");
        }

        return new ScoreContribution(score);
    }
}
