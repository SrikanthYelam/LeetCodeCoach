using LeetCodeCoach.Application.Exceptions;
using LeetCodeCoach.Application.Interfaces;
using LeetCodeCoach.Application.Models;
using LeetCodeCoach.Domain.Entities;
using LeetCodeCoach.Domain.Enums;

namespace LeetCodeCoach.Application.Recommendation;

public class ProblemRecommendationService : IProblemRecommendationService
{
    private const int MaxAlternatives = 3;

    private readonly IProblemRepository _problemRepository;
    private readonly IPracticeHistoryService _practiceHistoryService;
    private readonly IProblemUnderstandingService _problemUnderstandingService;
    private readonly ILiveProblemSearchService _liveProblemSearchService;
    private readonly IProblemSnoozeRepository _snoozeRepository;
    private readonly IReadOnlyList<IRecommendationScorer> _scorers;

    public ProblemRecommendationService(
        IProblemRepository problemRepository,
        IPracticeHistoryService practiceHistoryService,
        IProblemUnderstandingService problemUnderstandingService,
        ILiveProblemSearchService liveProblemSearchService,
        IProblemSnoozeRepository snoozeRepository,
        IEnumerable<IRecommendationScorer> scorers)
    {
        _problemRepository = problemRepository;
        _practiceHistoryService = practiceHistoryService;
        _problemUnderstandingService = problemUnderstandingService;
        _liveProblemSearchService = liveProblemSearchService;
        _snoozeRepository = snoozeRepository;
        _scorers = scorers.ToList();
    }

    public async Task<ProblemRecommendation> RecommendAsync(RecommendationRequest request, CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(request.Input))
        {
            return await RecommendFromNaturalLanguageAsync(request, cancellationToken);
        }

        return await RecommendFromPatternAsync(request, intent: null, fallbackNote: null, cancellationToken);
    }

    public async Task<ProblemRecommendation> RecommendForTodayAsync(CancellationToken cancellationToken = default)
    {
        var regular = await RecommendTodayFromHistoryAsync(cancellationToken);

        var due = await FindDueReminderAsync(cancellationToken);
        if (due is null)
        {
            return regular;
        }

        // The regular pick (and its alternatives) stay one "skip" away instead of being lost.
        var alternatives = regular.Alternatives
            .Prepend(regular.Problem)
            .Where(p => p.Id != due.Id)
            .Take(MaxAlternatives)
            .ToList();

        return new ProblemRecommendation
        {
            Problem = due,
            Reason = $"You asked to be reminded about {due.Title} today.",
            Alternatives = alternatives,
            IsDueReminder = true
        };
    }

    /// <summary>
    /// A snoozed problem is due once its remind date has passed, and stays due until you log an
    /// attempt on it (or snooze it again, which replaces the snooze) - so a reminder you ignore
    /// keeps coming back rather than silently disappearing.
    /// </summary>
    private async Task<Problem?> FindDueReminderAsync(CancellationToken cancellationToken)
    {
        var snoozes = await _snoozeRepository.GetAllAsync(cancellationToken);
        var now = DateTime.UtcNow;
        var dueCandidates = snoozes.Where(s => s.RemindAtUtc <= now).OrderBy(s => s.RemindAtUtc).ToList();
        if (dueCandidates.Count == 0)
        {
            return null;
        }

        var states = await _practiceHistoryService.GetProblemStatesAsync(cancellationToken);
        foreach (var snooze in dueCandidates)
        {
            var handledSinceSnooze = states.TryGetValue(snooze.ProblemId, out var state) && state.LastAttemptedUtc >= snooze.SnoozedAtUtc;
            if (handledSinceSnooze)
            {
                continue;
            }

            var problem = await _problemRepository.GetProblemByIdAsync(snooze.ProblemId, cancellationToken);
            if (problem is not null)
            {
                return problem;
            }
        }

        return null;
    }

    private async Task<ProblemRecommendation> RecommendTodayFromHistoryAsync(CancellationToken cancellationToken)
    {
        var context = await BuildContextAsync(new RecommendationRequest(), intent: null, cancellationToken);

        var hasAnyHistory = context.PatternStatsByPattern.Values.Any(s => s.TotalAttempts > 0);
        if (!hasAnyHistory)
        {
            return await RecommendUsingRotationAsync(cancellationToken);
        }

        var targetPattern = SelectWeakestOrStalePattern(context.PatternStatsByPattern.Values);
        var targetDifficulty = DifficultyProgression.DetermineTargetDifficulty(context.PatternStatsByPattern[targetPattern]);

        var request = new RecommendationRequest { Pattern = targetPattern, Difficulty = targetDifficulty };
        return await RecommendAsync(request, cancellationToken);
    }

    /// <summary>
    /// Natural-language path. First tries a direct local title match (e.g. "Task Scheduler") -
    /// fast, free, and exact, so there's no reason to route a literal problem name through the
    /// LLM/live-search machinery built for algorithmic-pattern descriptions. Failing that, OpenAI
    /// extracts intent and LeetCode's live catalog is searched for real candidates matching it
    /// (falling back to a live title/keyword search on the raw input if the pattern search comes
    /// up empty), cached locally so practice logging keeps working, then scored through the same
    /// pipeline as everything else. Any failure at any step falls back to the plain pattern-based
    /// local flow, with a short note prefixed to the explanation.
    /// </summary>
    private async Task<ProblemRecommendation> RecommendFromNaturalLanguageAsync(RecommendationRequest request, CancellationToken cancellationToken)
    {
        var titleMatches = await FindLocalTitleMatchesAsync(request.Input!, cancellationToken);
        if (titleMatches.Count > 0)
        {
            return await BuildRecommendationAsync(titleMatches, request, intent: null, fallbackNote: null, titleSearchQuery: request.Input, cancellationToken);
        }

        ProblemIntent? intent = null;
        string? fallbackNote = null;

        try
        {
            intent = await _problemUnderstandingService.AnalyzeAsync(request.Input!, cancellationToken);
        }
        catch (Exception)
        {
            fallbackNote = "Couldn't interpret that request right now, so this falls back to a plain pattern search. ";
        }

        var effectiveRequest = new RecommendationRequest
        {
            Pattern = request.Pattern ?? intent?.Patterns.FirstOrDefault(),
            Difficulty = request.Difficulty ?? intent?.Difficulty,
            Input = request.Input
        };

        if (intent is not null)
        {
            IReadOnlyList<Problem> liveResults = Array.Empty<Problem>();
            try
            {
                liveResults = await _liveProblemSearchService.SearchAsync(intent, request.Input!, cancellationToken);
            }
            catch (Exception)
            {
                fallbackNote = "Live LeetCode search was unavailable, so this falls back to the local dataset. ";
            }

            if (liveResults.Count > 0)
            {
                var cached = new List<Problem>(liveResults.Count);
                foreach (var problem in liveResults)
                {
                    cached.Add(await _problemRepository.UpsertProblemAsync(problem, cancellationToken));
                }

                return await BuildRecommendationAsync(cached, effectiveRequest, intent, fallbackNote, titleSearchQuery: null, cancellationToken);
            }

            fallbackNote ??= "No live matches found for that request, so this falls back to the local dataset. ";
        }

        return await RecommendFromPatternAsync(effectiveRequest, intent, fallbackNote, cancellationToken);
    }

    private async Task<IReadOnlyList<Problem>> FindLocalTitleMatchesAsync(string input, CancellationToken cancellationToken)
    {
        var all = await _problemRepository.GetAllProblemsAsync(cancellationToken);
        var withoutNumber = ProblemTitleQuery.StripProblemNumber(input);
        return all.Where(p => p.Title.Contains(input, StringComparison.OrdinalIgnoreCase)
            || p.Title.Contains(withoutNumber, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    private async Task<ProblemRecommendation> RecommendFromPatternAsync(
        RecommendationRequest request, ProblemIntent? intent, string? fallbackNote, CancellationToken cancellationToken)
    {
        var candidates = string.IsNullOrWhiteSpace(request.Pattern)
            ? await _problemRepository.GetAllProblemsAsync(cancellationToken)
            : await _problemRepository.GetProblemsByPatternAsync(request.Pattern, cancellationToken);

        if (candidates.Count == 0)
        {
            throw new PatternNotFoundException(request.Pattern!);
        }

        return await BuildRecommendationAsync(candidates, request, intent, fallbackNote, titleSearchQuery: null, cancellationToken);
    }

    private async Task<ProblemRecommendation> BuildRecommendationAsync(
        IReadOnlyList<Problem> candidates,
        RecommendationRequest request,
        ProblemIntent? intent,
        string? fallbackNote,
        string? titleSearchQuery,
        CancellationToken cancellationToken)
    {
        var context = await BuildContextAsync(request, intent, cancellationToken);
        var snoozes = await _snoozeRepository.GetAllAsync(cancellationToken);
        var now = DateTime.UtcNow;
        var snoozedIds = snoozes.Where(s => s.RemindAtUtc > now).Select(s => s.ProblemId).ToHashSet();
        var filtered = ExcludeSolved(ExcludeSnoozed(candidates, snoozedIds), context);

        var ranked = RankCandidates(filtered, context);
        var best = ranked[0];

        var alternatives = ranked
            .Skip(1)
            .Take(MaxAlternatives)
            .Select(r => r.Problem)
            .ToList();

        return new ProblemRecommendation
        {
            Problem = best.Problem,
            Reason = fallbackNote + BuildReason(best, request, titleSearchQuery),
            Alternatives = alternatives
        };
    }

    private async Task<ProblemRecommendation> RecommendUsingRotationAsync(CancellationToken cancellationToken)
    {
        var allProblems = await _problemRepository.GetAllProblemsAsync(cancellationToken);

        var patterns = allProblems
            .SelectMany(p => p.Patterns)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var difficulties = new[] { Difficulty.Easy, Difficulty.Medium, Difficulty.Hard };

        var dayIndex = DateTime.UtcNow.DayOfYear;
        var pattern = patterns[dayIndex % patterns.Count];
        var difficulty = difficulties[dayIndex % difficulties.Length];

        var request = new RecommendationRequest { Pattern = pattern, Difficulty = difficulty };
        var recommendation = await RecommendAsync(request, cancellationToken);

        recommendation.Reason = "No practice history is available yet, so today's problem was chosen by rotating " +
            $"through patterns and difficulties ({pattern}, {difficulty}). Once you log some practice attempts, this " +
            "will be replaced by a recommendation based on your weak areas.";

        return recommendation;
    }

    private static string SelectWeakestOrStalePattern(IEnumerable<PatternStats> patternStats)
    {
        var withEnoughHistory = patternStats
            .Where(s => s.TotalAttempts >= RecommendationConstants.MinAttemptsForWeaknessSignal)
            .ToList();

        if (withEnoughHistory.Count > 0)
        {
            return withEnoughHistory
                .OrderBy(s => s.SuccessRate)
                .ThenByDescending(s => s.Failed)
                .ThenBy(s => s.Pattern, StringComparer.OrdinalIgnoreCase)
                .First()
                .Pattern;
        }

        return patternStats
            .OrderBy(s => s.LastAttemptedUtc ?? DateTime.MinValue)
            .ThenBy(s => s.Pattern, StringComparer.OrdinalIgnoreCase)
            .First()
            .Pattern;
    }

    private async Task<RecommendationContext> BuildContextAsync(RecommendationRequest request, ProblemIntent? intent, CancellationToken cancellationToken)
    {
        var patternStats = await _practiceHistoryService.GetPatternStatsAsync(cancellationToken);
        var problemStates = await _practiceHistoryService.GetProblemStatesAsync(cancellationToken);

        return new RecommendationContext(
            request,
            patternStats.ToDictionary(s => s.Pattern, StringComparer.OrdinalIgnoreCase),
            problemStates,
            intent);
    }

    // Same "never leave zero candidates" fallback as ExcludeSolved - e.g. searching for one
    // specific snoozed problem by title should still find it.
    private static IReadOnlyList<Problem> ExcludeSnoozed(IReadOnlyList<Problem> candidates, HashSet<int> snoozedIds)
    {
        var awake = candidates.Where(p => !snoozedIds.Contains(p.Id)).ToList();
        return awake.Count > 0 ? awake : candidates;
    }

    private static IReadOnlyList<Problem> ExcludeSolved(IReadOnlyList<Problem> candidates, RecommendationContext context)
    {
        var unsolved = candidates
            .Where(p => !context.ProblemStatesById.TryGetValue(p.Id, out var state) || !state.Solved || state.ShouldRevisit)
            .ToList();

        return unsolved.Count > 0 ? unsolved : candidates;
    }

    private List<RankedProblem> RankCandidates(IReadOnlyList<Problem> candidates, RecommendationContext context)
    {
        var scored = candidates
            .Select(problem =>
            {
                var contributions = _scorers.Select(scorer => scorer.Score(problem, context)).ToList();
                var totalScore = contributions.Sum(c => c.Score);
                var reasonFragments = contributions
                    .Where(c => !string.IsNullOrWhiteSpace(c.ReasonFragment))
                    .Select(c => c.ReasonFragment!)
                    .ToList();

                return new RankedProblem(problem, totalScore, reasonFragments);
            })
            .ToList();

        var topScore = scored.Max(r => r.Score);
        var tiedForTop = scored.Where(r => r.Score == topScore).OrderBy(r => r.Problem.Id).ToList();

        // Every per-problem scorer (chiefly FailureHistoryScorer) has nothing to go on until
        // you've logged an attempt on that specific problem, so on a pattern you haven't touched
        // individually, every candidate routinely ties for the top score. Always breaking that tie
        // by the lowest problem id meant the exact same problem came up forever on a day you
        // didn't log anything. Rotate through the tied group by calendar day instead - stable
        // within a day (so RecommendForTodayAsync called twice today still agrees), varies across
        // days - so a skipped day surfaces a different, still-top-ranked candidate.
        var picked = tiedForTop.Count > 1
            ? tiedForTop[DateTime.UtcNow.DayOfYear % tiedForTop.Count]
            : tiedForTop[0];

        var rest = scored
            .Where(r => r.Problem.Id != picked.Problem.Id)
            .OrderByDescending(r => r.Score)
            .ThenBy(r => r.Problem.Id)
            .ToList();

        return new List<RankedProblem> { picked }.Concat(rest).ToList();
    }

    private static string BuildReason(RankedProblem best, RecommendationRequest request, string? titleSearchQuery)
    {
        if (titleSearchQuery is not null)
        {
            return $"Found \"{best.Problem.Title}\" matching your search for \"{titleSearchQuery}\".";
        }

        if (best.ReasonFragments.Count == 0)
        {
            return string.IsNullOrWhiteSpace(request.Pattern)
                ? $"Selected {best.Problem.Title} from the full problem set."
                : $"Selected {best.Problem.Title} as a {best.Problem.Difficulty} {request.Pattern} problem.";
        }

        return $"Recommended because it {string.Join(" and ", best.ReasonFragments)}.";
    }

    private record RankedProblem(Problem Problem, double Score, List<string> ReasonFragments);
}
