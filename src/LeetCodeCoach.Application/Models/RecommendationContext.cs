namespace LeetCodeCoach.Application.Models;

public record RecommendationContext(
    RecommendationRequest Request,
    IReadOnlyDictionary<string, PatternStats> PatternStatsByPattern,
    IReadOnlyDictionary<int, ProblemPracticeState> ProblemStatesById,
    ProblemIntent? Intent = null);
