using LeetCodeCoach.Application.Models;
using LeetCodeCoach.Domain.Entities;

namespace LeetCodeCoach.Application.Recommendation;

/// <summary>
/// A single, independent term of the recommendation score (e.g. pattern match,
/// difficulty fit). Additional scorers (weak-pattern weight, failure history,
/// recency, similarity) can be registered later without changing existing ones.
/// </summary>
public interface IRecommendationScorer
{
    ScoreContribution Score(Problem candidate, RecommendationContext context);
}
