using LeetCodeCoach.Application.Models;

namespace LeetCodeCoach.Application.Interfaces;

public interface IProblemRecommendationService
{
    Task<ProblemRecommendation> RecommendAsync(RecommendationRequest request, CancellationToken cancellationToken = default);
    Task<ProblemRecommendation> RecommendForTodayAsync(CancellationToken cancellationToken = default);
}
