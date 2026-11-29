using LeetCodeCoach.Application.Models;
using LeetCodeCoach.Domain.Entities;

namespace LeetCodeCoach.Api.DTOs;

public static class DtoMapping
{
    public static ProblemDto ToDto(this Problem problem) => new()
    {
        Id = problem.Id,
        Title = problem.Title,
        Difficulty = problem.Difficulty.ToString(),
        Patterns = problem.Patterns,
        Url = problem.Url
    };

    public static RecommendationResponseDto ToDto(this ProblemRecommendation recommendation) => new()
    {
        Problem = recommendation.Problem.ToDto(),
        Reason = recommendation.Reason,
        Alternatives = recommendation.Alternatives.Select(ToDto).ToList(),
        IsDueReminder = recommendation.IsDueReminder
    };

    public static RecordAttemptRequest ToModel(this RecordAttemptRequestDto dto) => new()
    {
        ProblemId = dto.ProblemId,
        Solved = dto.Solved,
        Attempts = dto.Attempts,
        TimeTakenMinutes = dto.TimeTakenMinutes,
        UsedHint = dto.UsedHint,
        Confidence = dto.Confidence,
        Notes = dto.Notes,
        ShouldRevisit = dto.ShouldRevisit
    };

    public static UpdatePracticeAttemptRequest ToModel(this UpdateAttemptRequestDto dto) => new()
    {
        Solved = dto.Solved,
        Attempts = dto.Attempts,
        TimeTakenMinutes = dto.TimeTakenMinutes,
        UsedHint = dto.UsedHint,
        Confidence = dto.Confidence,
        Notes = dto.Notes,
        ShouldRevisit = dto.ShouldRevisit
    };

    public static PracticeAttemptDto ToDto(this PracticeAttempt attempt) => new()
    {
        Id = attempt.Id,
        ProblemId = attempt.ProblemId,
        ProblemTitle = attempt.Problem.Title,
        AttemptedAtUtc = attempt.AttemptedAtUtc,
        Solved = attempt.Solved,
        Attempts = attempt.Attempts,
        TimeTakenMinutes = attempt.TimeTakenMinutes,
        UsedHint = attempt.UsedHint,
        Confidence = attempt.Confidence,
        Notes = attempt.Notes,
        ShouldRevisit = attempt.ShouldRevisit
    };

    public static PatternStatsDto ToDto(this PatternStats stats) => new()
    {
        Pattern = stats.Pattern,
        Solved = stats.Solved,
        Failed = stats.Failed,
        SuccessRate = stats.SuccessRate,
        LastAttemptedUtc = stats.LastAttemptedUtc
    };

    public static PracticeStatsSummaryDto ToDto(this PracticeStatsSummary summary) => new()
    {
        TotalAttempts = summary.TotalAttempts,
        TotalSolved = summary.TotalSolved,
        TotalFailed = summary.TotalFailed,
        DistinctProblemsAttempted = summary.DistinctProblemsAttempted,
        DistinctProblemsSolved = summary.DistinctProblemsSolved,
        PatternBreakdown = summary.PatternBreakdown.Select(ToDto).ToList()
    };
}
