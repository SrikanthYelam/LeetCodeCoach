using LeetCodeCoach.Domain.Enums;

namespace LeetCodeCoach.Domain.Entities;

public class Problem
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public required string Slug { get; set; }
    public Difficulty Difficulty { get; set; }
    public required string Url { get; set; }
    public List<string> Patterns { get; set; } = new();
    public string? Description { get; set; }
}
