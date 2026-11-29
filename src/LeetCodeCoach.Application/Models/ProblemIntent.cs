using LeetCodeCoach.Domain.Enums;

namespace LeetCodeCoach.Application.Models;

public record ProblemIntent(
    List<string> Patterns,
    List<string> Keywords,
    List<string> ExcludeKeywords,
    Difficulty? Difficulty);
