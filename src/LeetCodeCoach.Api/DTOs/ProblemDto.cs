namespace LeetCodeCoach.Api.DTOs;

public class ProblemDto
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public required string Difficulty { get; set; }
    public required List<string> Patterns { get; set; }
    public required string Url { get; set; }
}
