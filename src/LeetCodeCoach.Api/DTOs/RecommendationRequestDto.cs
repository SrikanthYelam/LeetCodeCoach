namespace LeetCodeCoach.Api.DTOs;

public class RecommendationRequestDto
{
    public string? Pattern { get; set; }
    public string? Difficulty { get; set; }

    /// <summary>
    /// Free-text natural-language request, e.g. "sliding window problem for counting subarrays
    /// instead of length". When set, patterns/keywords are inferred and LeetCode's live catalog
    /// is searched in addition to the local dataset.
    /// </summary>
    public string? Input { get; set; }
}
