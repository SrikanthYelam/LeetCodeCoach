using LeetCodeCoach.Domain.Enums;

namespace LeetCodeCoach.Application.Models;

public class RecommendationRequest
{
    public string? Pattern { get; set; }
    public Difficulty? Difficulty { get; set; }

    /// <summary>
    /// Free-text natural-language request (e.g. "sliding window for counting subarrays").
    /// When set, the recommendation engine derives Pattern/Difficulty defaults from it via
    /// IProblemUnderstandingService and searches beyond the local dataset via
    /// ILiveProblemSearchService. Explicit Pattern/Difficulty values above still take priority.
    /// </summary>
    public string? Input { get; set; }
}
