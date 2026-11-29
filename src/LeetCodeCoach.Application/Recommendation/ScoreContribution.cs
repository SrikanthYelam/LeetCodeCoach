namespace LeetCodeCoach.Application.Recommendation;

/// <summary>
/// One term of the overall recommendation score, plus the human-readable reason
/// fragment that explains why it applied. Individual scorers only ever produce these;
/// the recommendation service is responsible for summing scores and composing reasons.
/// </summary>
public record ScoreContribution(double Score, string? ReasonFragment = null);
