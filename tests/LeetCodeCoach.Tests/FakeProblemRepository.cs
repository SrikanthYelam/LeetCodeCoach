using LeetCodeCoach.Application.Interfaces;
using LeetCodeCoach.Domain.Entities;
using LeetCodeCoach.Domain.Enums;

namespace LeetCodeCoach.Tests;

public class FakeProblemRepository : IProblemRepository
{
    private readonly List<Problem> _problems;

    public FakeProblemRepository(IEnumerable<Problem> problems)
    {
        _problems = problems.ToList();
    }

    public Task<IReadOnlyList<Problem>> GetAllProblemsAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Problem>>(_problems);

    public Task<Problem?> GetProblemByIdAsync(int id, CancellationToken cancellationToken = default)
        => Task.FromResult(_problems.FirstOrDefault(p => p.Id == id));

    public Task<IReadOnlyList<Problem>> SearchProblemsAsync(string query, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Problem>>(_problems
            .Where(p => p.Title.Contains(query, StringComparison.OrdinalIgnoreCase))
            .ToList());

    public Task<IReadOnlyList<Problem>> GetProblemsByPatternAsync(string pattern, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Problem>>(_problems
            .Where(p => p.Patterns.Any(pt => string.Equals(pt, pattern, StringComparison.OrdinalIgnoreCase)))
            .ToList());

    public Task<IReadOnlyList<Problem>> GetProblemsByDifficultyAsync(Difficulty difficulty, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Problem>>(_problems.Where(p => p.Difficulty == difficulty).ToList());

    public Task<Problem> UpsertProblemAsync(Problem problem, CancellationToken cancellationToken = default)
    {
        var existing = _problems.FirstOrDefault(p => p.Id == problem.Id);
        if (existing is not null)
        {
            return Task.FromResult(existing);
        }

        _problems.Add(problem);
        return Task.FromResult(problem);
    }
}
