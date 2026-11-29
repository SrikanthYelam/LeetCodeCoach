using LeetCodeCoach.Application.Exceptions;
using LeetCodeCoach.Application.Interfaces;
using LeetCodeCoach.Application.Models;
using LeetCodeCoach.Domain.Entities;
using LeetCodeCoach.Domain.Enums;

namespace LeetCodeCoach.Application.Services;

public class PracticeHistoryService : IPracticeHistoryService
{
    private readonly IPracticeHistoryRepository _practiceHistoryRepository;
    private readonly IProblemRepository _problemRepository;

    public PracticeHistoryService(IPracticeHistoryRepository practiceHistoryRepository, IProblemRepository problemRepository)
    {
        _practiceHistoryRepository = practiceHistoryRepository;
        _problemRepository = problemRepository;
    }

    public async Task<PracticeAttempt> RecordAttemptAsync(RecordAttemptRequest request, CancellationToken cancellationToken = default)
    {
        var problem = await _problemRepository.GetProblemByIdAsync(request.ProblemId, cancellationToken)
            ?? throw new ProblemNotFoundException(request.ProblemId);

        ValidateOutcomeFields(request.Confidence, request.Attempts);

        var attempt = new PracticeAttempt
        {
            ProblemId = problem.Id,
            AttemptedAtUtc = DateTime.UtcNow,
            Solved = request.Solved,
            Attempts = request.Attempts,
            TimeTakenMinutes = request.TimeTakenMinutes,
            UsedHint = request.UsedHint,
            Confidence = request.Confidence,
            Notes = request.Notes,
            ShouldRevisit = request.ShouldRevisit
        };

        var saved = await _practiceHistoryRepository.AddAttemptAsync(attempt, cancellationToken);
        // Assigned after the save (not before) so a change-tracking repository implementation
        // doesn't mistake this already-existing Problem for a new entity to insert.
        saved.Problem = problem;
        return saved;
    }

    public async Task<PracticeAttempt> UpdateAttemptAsync(int attemptId, UpdatePracticeAttemptRequest request, CancellationToken cancellationToken = default)
    {
        var attempt = await _practiceHistoryRepository.GetAttemptByIdAsync(attemptId, cancellationToken)
            ?? throw new PracticeAttemptNotFoundException(attemptId);

        ValidateOutcomeFields(request.Confidence, request.Attempts);

        attempt.Solved = request.Solved;
        attempt.Attempts = request.Attempts;
        attempt.TimeTakenMinutes = request.TimeTakenMinutes;
        attempt.UsedHint = request.UsedHint;
        attempt.Confidence = request.Confidence;
        attempt.Notes = request.Notes;
        attempt.ShouldRevisit = request.ShouldRevisit;

        await _practiceHistoryRepository.UpdateAttemptAsync(attempt, cancellationToken);
        return attempt;
    }

    public async Task DeleteAttemptAsync(int attemptId, CancellationToken cancellationToken = default)
    {
        var deleted = await _practiceHistoryRepository.DeleteAttemptAsync(attemptId, cancellationToken);
        if (!deleted)
        {
            throw new PracticeAttemptNotFoundException(attemptId);
        }
    }

    private static void ValidateOutcomeFields(int? confidence, int attempts)
    {
        if (confidence is < 1 or > 5)
        {
            throw new ArgumentException("Confidence must be between 1 and 5.", nameof(confidence));
        }

        if (attempts < 1)
        {
            throw new ArgumentException("Attempts must be at least 1.", nameof(attempts));
        }
    }

    public async Task<IReadOnlyList<PracticeAttempt>> GetHistoryAsync(int? problemId = null, CancellationToken cancellationToken = default)
    {
        var all = await _practiceHistoryRepository.GetAllAttemptsAsync(cancellationToken);
        return problemId is null
            ? all
            : all.Where(a => a.ProblemId == problemId).ToList();
    }

    public async Task<PracticeStatsSummary> GetStatsAsync(CancellationToken cancellationToken = default)
    {
        var attempts = await _practiceHistoryRepository.GetAllAttemptsAsync(cancellationToken);
        var patternStats = await GetPatternStatsAsync(cancellationToken);

        return new PracticeStatsSummary(
            TotalAttempts: attempts.Count,
            TotalSolved: attempts.Count(a => a.Solved),
            TotalFailed: attempts.Count(a => !a.Solved),
            DistinctProblemsAttempted: attempts.Select(a => a.ProblemId).Distinct().Count(),
            DistinctProblemsSolved: attempts.Where(a => a.Solved).Select(a => a.ProblemId).Distinct().Count(),
            PatternBreakdown: patternStats);
    }

    public async Task<IReadOnlyList<PatternStats>> GetPatternStatsAsync(CancellationToken cancellationToken = default)
    {
        var attempts = await _practiceHistoryRepository.GetAllAttemptsAsync(cancellationToken);
        var allProblems = await _problemRepository.GetAllProblemsAsync(cancellationToken);
        var allPatterns = allProblems.SelectMany(p => p.Patterns).Distinct(StringComparer.OrdinalIgnoreCase);

        var attemptsByPattern = new Dictionary<string, List<PracticeAttempt>>(StringComparer.OrdinalIgnoreCase);
        foreach (var attempt in attempts)
        {
            foreach (var pattern in attempt.Problem.Patterns)
            {
                if (!attemptsByPattern.TryGetValue(pattern, out var list))
                {
                    list = new List<PracticeAttempt>();
                    attemptsByPattern[pattern] = list;
                }
                list.Add(attempt);
            }
        }

        return allPatterns
            .Select(pattern =>
            {
                var patternAttempts = attemptsByPattern.GetValueOrDefault(pattern, new List<PracticeAttempt>());
                var byDifficulty = patternAttempts
                    .GroupBy(a => a.Problem.Difficulty)
                    .ToDictionary(
                        g => g.Key,
                        g => new DifficultyBucketStats(g.Count(a => a.Solved), g.Count(a => !a.Solved)));

                return new PatternStats(
                    Pattern: pattern,
                    Solved: patternAttempts.Count(a => a.Solved),
                    Failed: patternAttempts.Count(a => !a.Solved),
                    LastAttemptedUtc: patternAttempts.Count == 0 ? null : patternAttempts.Max(a => a.AttemptedAtUtc),
                    ByDifficulty: (IReadOnlyDictionary<Difficulty, DifficultyBucketStats>)byDifficulty);
            })
            .OrderBy(s => s.Pattern, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public async Task<IReadOnlyDictionary<int, ProblemPracticeState>> GetProblemStatesAsync(CancellationToken cancellationToken = default)
    {
        var attempts = await _practiceHistoryRepository.GetAllAttemptsAsync(cancellationToken);

        return attempts
            .GroupBy(a => a.ProblemId)
            .ToDictionary(
                g => g.Key,
                g =>
                {
                    var latest = g.OrderByDescending(a => a.AttemptedAtUtc).First();
                    return new ProblemPracticeState(
                        ProblemId: g.Key,
                        Solved: g.Any(a => a.Solved),
                        ShouldRevisit: latest.ShouldRevisit,
                        SessionCount: g.Count(),
                        LastAttemptedUtc: g.Max(a => a.AttemptedAtUtc));
                });
    }
}
