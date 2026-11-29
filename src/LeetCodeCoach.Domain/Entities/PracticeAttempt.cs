namespace LeetCodeCoach.Domain.Entities;

public class PracticeAttempt
{
    public int Id { get; set; }
    public int ProblemId { get; set; }
    public Problem Problem { get; set; } = null!;
    public DateTime AttemptedAtUtc { get; set; }
    public bool Solved { get; set; }
    public int Attempts { get; set; } = 1;
    public int? TimeTakenMinutes { get; set; }
    public bool UsedHint { get; set; }
    public int? Confidence { get; set; }
    public string? Notes { get; set; }
    public bool ShouldRevisit { get; set; }
}
