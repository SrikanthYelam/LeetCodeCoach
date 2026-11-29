using LeetCodeCoach.Application.Interfaces;
using LeetCodeCoach.Domain.Entities;
using LeetCodeCoach.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace LeetCodeCoach.Infrastructure.Repositories;

public class EfProblemSnoozeRepository : IProblemSnoozeRepository
{
    private readonly LeetCodeCoachDbContext _dbContext;

    public EfProblemSnoozeRepository(LeetCodeCoachDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<ProblemSnooze>> GetAllAsync(CancellationToken cancellationToken = default)
        => await _dbContext.ProblemSnoozes.AsNoTracking().ToListAsync(cancellationToken);

    public async Task UpsertAsync(ProblemSnooze snooze, CancellationToken cancellationToken = default)
    {
        var existing = await _dbContext.ProblemSnoozes.FirstOrDefaultAsync(s => s.ProblemId == snooze.ProblemId, cancellationToken);
        if (existing is null)
        {
            _dbContext.ProblemSnoozes.Add(snooze);
        }
        else
        {
            existing.SnoozedAtUtc = snooze.SnoozedAtUtc;
            existing.RemindAtUtc = snooze.RemindAtUtc;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(int problemId, CancellationToken cancellationToken = default)
    {
        var existing = await _dbContext.ProblemSnoozes.FirstOrDefaultAsync(s => s.ProblemId == problemId, cancellationToken);
        if (existing is null)
        {
            return;
        }

        _dbContext.ProblemSnoozes.Remove(existing);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
