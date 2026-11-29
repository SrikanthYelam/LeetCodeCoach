namespace LeetCodeCoach.Api.DTOs;

public class RecommendationResponseDto
{
    public required ProblemDto Problem { get; set; }
    public required string Reason { get; set; }
    public required List<ProblemDto> Alternatives { get; set; }
    public required bool IsDueReminder { get; set; }
}
