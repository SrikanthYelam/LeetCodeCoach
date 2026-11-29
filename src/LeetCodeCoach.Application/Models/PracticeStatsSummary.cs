namespace LeetCodeCoach.Application.Models;

public record PracticeStatsSummary(
    int TotalAttempts,
    int TotalSolved,
    int TotalFailed,
    int DistinctProblemsAttempted,
    int DistinctProblemsSolved,
    IReadOnlyList<PatternStats> PatternBreakdown);
