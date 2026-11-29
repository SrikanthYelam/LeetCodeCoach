using LeetCodeCoach.Application.Interfaces;
using LeetCodeCoach.Domain.Entities;
using LeetCodeCoach.Domain.Enums;
using LeetCodeCoach.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace LeetCodeCoach.Infrastructure.Repositories;

/// <summary>
/// EF Core/SQLite-backed repository. Patterns are stored as a serialized list on each
/// row (see LeetCodeCoachDbContext), so pattern/search filtering is done in-memory over
/// the full problem set. The dataset is small (tens of rows), so this is simple and fast;
/// it can move to SQL-side filtering behind a normalized Pattern table if the dataset grows.
/// </summary>
public class EfProblemRepository : IProblemRepository
{
    private readonly LeetCodeCoachDbContext _dbContext;

    public EfProblemRepository(LeetCodeCoachDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Problem>> GetAllProblemsAsync(CancellationToken cancellationToken = default)
        => await _dbContext.Problems.AsNoTracking().OrderBy(p => p.Id).ToListAsync(cancellationToken);

    public async Task<Problem?> GetProblemByIdAsync(int id, CancellationToken cancellationToken = default)
        => await _dbContext.Problems.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Problem>> SearchProblemsAsync(string query, CancellationToken cancellationToken = default)
    {
        var all = await GetAllProblemsAsync(cancellationToken);
        return all
            .Where(p => p.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
                        || p.Patterns.Any(pattern => pattern.Contains(query, StringComparison.OrdinalIgnoreCase)))
            .ToList();
    }

    public async Task<IReadOnlyList<Problem>> GetProblemsByPatternAsync(string pattern, CancellationToken cancellationToken = default)
    {
        var all = await GetAllProblemsAsync(cancellationToken);
        return all
            .Where(p => p.Patterns.Any(pt => string.Equals(pt, pattern, StringComparison.OrdinalIgnoreCase)))
            .ToList();
    }

    public async Task<IReadOnlyList<Problem>> GetProblemsByDifficultyAsync(Difficulty difficulty, CancellationToken cancellationToken = default)
    {
        var all = await GetAllProblemsAsync(cancellationToken);
        return all.Where(p => p.Difficulty == difficulty).ToList();
    }

    public async Task<Problem> UpsertProblemAsync(Problem problem, CancellationToken cancellationToken = default)
    {
        var existing = await _dbContext.Problems.AsNoTracking().FirstOrDefaultAsync(p => p.Id == problem.Id, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        _dbContext.Problems.Add(problem);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return problem;
    }
}
