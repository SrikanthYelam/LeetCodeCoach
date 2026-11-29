namespace LeetCodeCoach.Api.DTOs;

public class SnoozeRequestDto
{
    public int Days { get; set; }
}

public class SnoozeResponseDto
{
    public int ProblemId { get; set; }
    public DateTime RemindAtUtc { get; set; }
}
