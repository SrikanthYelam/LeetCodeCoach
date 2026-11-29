using LeetCodeCoach.Application.Interfaces;
using LeetCodeCoach.Domain.Entities;
using LeetCodeCoach.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace LeetCodeCoach.Infrastructure.Repositories;

public class EfPracticeHistoryRepository : IPracticeHistoryRepository
{
    private readonly LeetCodeCoachDbContext _dbContext;

    public EfPracticeHistoryRepository(LeetCodeCoachDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PracticeAttempt> AddAttemptAsync(PracticeAttempt attempt, CancellationToken cancellationToken = default)
    {
        _dbContext.PracticeAttempts.Add(attempt);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return attempt;
    }

    public async Task<IReadOnlyList<PracticeAttempt>> GetAllAttemptsAsync(CancellationToken cancellationToken = default)
        => await _dbContext.PracticeAttempts
            .AsNoTracking()
            .Include(a => a.Problem)
            .OrderBy(a => a.AttemptedAtUtc)
            .ToListAsync(cancellationToken);

    public async Task<PracticeAttempt?> GetAttemptByIdAsync(int id, CancellationToken cancellationToken = default)
        // Tracked (no AsNoTracking) so the service can mutate the returned entity directly and
        // UpdateAttemptAsync just needs to save - same pattern EF expects for a fetch-then-edit flow.
        => await _dbContext.PracticeAttempts
            .Include(a => a.Problem)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

    public async Task UpdateAttemptAsync(PracticeAttempt attempt, CancellationToken cancellationToken = default)
    {
        _dbContext.PracticeAttempts.Update(attempt);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> DeleteAttemptAsync(int id, CancellationToken cancellationToken = default)
    {
        var attempt = await _dbContext.PracticeAttempts.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
        if (attempt is null)
        {
            return false;
        }

        _dbContext.PracticeAttempts.Remove(attempt);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
