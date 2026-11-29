namespace LeetCodeCoach.Domain.Entities;

public class ProblemSnooze
{
    public int ProblemId { get; set; }
    public DateTime SnoozedAtUtc { get; set; }
    public DateTime RemindAtUtc { get; set; }
}
