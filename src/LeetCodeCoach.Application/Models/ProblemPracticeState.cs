namespace LeetCodeCoach.Application.Models;

public record ProblemPracticeState(
    int ProblemId,
    bool Solved,
    bool ShouldRevisit,
    int SessionCount,
    DateTime LastAttemptedUtc);
