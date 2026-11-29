namespace LeetCodeCoach.Api.DTOs;

public class PatternStatsDto
{
    public required string Pattern { get; set; }
    public int Solved { get; set; }
    public int Failed { get; set; }
    public double SuccessRate { get; set; }
    public DateTime? LastAttemptedUtc { get; set; }
}
