namespace LeetCodeCoach.Api.DTOs;

public class PracticeAttemptDto
{
    public int Id { get; set; }
    public int ProblemId { get; set; }
    public required string ProblemTitle { get; set; }
    public DateTime AttemptedAtUtc { get; set; }
    public bool Solved { get; set; }
    public int Attempts { get; set; }
    public int? TimeTakenMinutes { get; set; }
    public bool UsedHint { get; set; }
    public int? Confidence { get; set; }
    public string? Notes { get; set; }
    public bool ShouldRevisit { get; set; }
}
