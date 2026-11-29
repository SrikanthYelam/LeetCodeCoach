using LeetCodeCoach.Application.Models;

namespace LeetCodeCoach.Application.Interfaces;

public interface IProblemUnderstandingService
{
    Task<ProblemIntent> AnalyzeAsync(string userInput, CancellationToken cancellationToken = default);
}
