using LeetCodeCoach.Application.Exceptions;
using LeetCodeCoach.Application.Interfaces;
using LeetCodeCoach.Domain.Entities;

namespace LeetCodeCoach.Application.Services;

public class ProblemSnoozeService : IProblemSnoozeService
{
    public const int MaxSnoozeDays = 90;

    private readonly IProblemSnoozeRepository _snoozeRepository;
    private readonly IProblemRepository _problemRepository;

    public ProblemSnoozeService(IProblemSnoozeRepository snoozeRepository, IProblemRepository problemRepository)
    {
        _snoozeRepository = snoozeRepository;
        _problemRepository = problemRepository;
    }

    public async Task<ProblemSnooze> SnoozeAsync(int problemId, int days, CancellationToken cancellationToken = default)
    {
        if (days is < 1 or > MaxSnoozeDays)
        {
            throw new ArgumentException($"Days must be between 1 and {MaxSnoozeDays}.", nameof(days));
        }

        _ = await _problemRepository.GetProblemByIdAsync(problemId, cancellationToken)
            ?? throw new ProblemNotFoundException(problemId);

        var now = DateTime.UtcNow;
        var snooze = new ProblemSnooze
        {
            ProblemId = problemId,
            SnoozedAtUtc = now,
            RemindAtUtc = now.AddDays(days)
        };

        await _snoozeRepository.UpsertAsync(snooze, cancellationToken);
        return snooze;
    }

    public async Task IgnoreAsync(int problemId, CancellationToken cancellationToken = default)
    {
        _ = await _problemRepository.GetProblemByIdAsync(problemId, cancellationToken)
            ?? throw new ProblemNotFoundException(problemId);

        await _snoozeRepository.DeleteAsync(problemId, cancellationToken);
    }
}
