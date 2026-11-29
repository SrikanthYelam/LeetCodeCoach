using LeetCodeCoach.Application.Models;

namespace LeetCodeCoach.Tests;

public static class TestContextFactory
{
    public static RecommendationContext Empty(RecommendationRequest request) => new(
        request,
        new Dictionary<string, PatternStats>(StringComparer.OrdinalIgnoreCase),
        new Dictionary<int, ProblemPracticeState>());

    public static RecommendationContext With(
        RecommendationRequest request,
        IReadOnlyDictionary<string, PatternStats>? patternStats = null,
        IReadOnlyDictionary<int, ProblemPracticeState>? problemStates = null,
        ProblemIntent? intent = null) => new(
        request,
        patternStats ?? new Dictionary<string, PatternStats>(StringComparer.OrdinalIgnoreCase),
        problemStates ?? new Dictionary<int, ProblemPracticeState>(),
        intent);
}
