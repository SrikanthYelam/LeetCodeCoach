using LeetCodeCoach.Application.Interfaces;
using LeetCodeCoach.Application.Models;
using LeetCodeCoach.Domain.Entities;

namespace LeetCodeCoach.Tests;

public class FakeLiveProblemSearchService : ILiveProblemSearchService
{
    private readonly IReadOnlyList<Problem> _results;
    private readonly Exception? _throws;

    private FakeLiveProblemSearchService(IReadOnlyList<Problem> results, Exception? throws)
    {
        _results = results;
        _throws = throws;
    }

    public static FakeLiveProblemSearchService Returning(params Problem[] results) => new(results, null);

    public static FakeLiveProblemSearchService ThrowingWith(Exception exception) => new([], exception);

    public Task<IReadOnlyList<Problem>> SearchAsync(ProblemIntent intent, string rawInput, CancellationToken cancellationToken = default)
    {
        if (_throws is not null)
        {
            throw _throws;
        }

        return Task.FromResult(_results);
    }
}
