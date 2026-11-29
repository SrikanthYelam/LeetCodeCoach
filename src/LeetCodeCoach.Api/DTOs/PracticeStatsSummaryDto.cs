namespace LeetCodeCoach.Api.DTOs;

public class PracticeStatsSummaryDto
{
    public int TotalAttempts { get; set; }
    public int TotalSolved { get; set; }
    public int TotalFailed { get; set; }
    public int DistinctProblemsAttempted { get; set; }
    public int DistinctProblemsSolved { get; set; }
    public required List<PatternStatsDto> PatternBreakdown { get; set; }
}
