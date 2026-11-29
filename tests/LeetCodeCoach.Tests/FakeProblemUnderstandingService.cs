using LeetCodeCoach.Application.Interfaces;
using LeetCodeCoach.Application.Models;

namespace LeetCodeCoach.Tests;

public class FakeProblemUnderstandingService : IProblemUnderstandingService
{
    private readonly ProblemIntent? _intent;
    private readonly Exception? _throws;

    private FakeProblemUnderstandingService(ProblemIntent? intent, Exception? throws)
    {
        _intent = intent;
        _throws = throws;
    }

    public static FakeProblemUnderstandingService Returning(ProblemIntent intent) => new(intent, null);

    public static FakeProblemUnderstandingService ThrowingWith(Exception exception) => new(null, exception);

    public Task<ProblemIntent> AnalyzeAsync(string userInput, CancellationToken cancellationToken = default)
    {
        if (_throws is not null)
        {
            throw _throws;
        }

        return Task.FromResult(_intent!);
    }
}
