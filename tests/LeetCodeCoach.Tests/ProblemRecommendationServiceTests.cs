using LeetCodeCoach.Application.Exceptions;
using LeetCodeCoach.Application.Interfaces;
using LeetCodeCoach.Application.Models;
using LeetCodeCoach.Application.Recommendation;
using LeetCodeCoach.Application.Services;
using LeetCodeCoach.Domain.Enums;
using Xunit;

namespace LeetCodeCoach.Tests;

public class ProblemRecommendationServiceTests
{
    private static readonly IRecommendationScorer[] AllScorers =
    {
        new PatternMatchScorer(),
        new DifficultyMatchScorer(),
        new PatternWeaknessScorer(),
        new RecencyScorer(),
        new FailureHistoryScorer(),
        new DifficultyProgressionScorer()
    };

    private static (ProblemRecommendationService Recommender, IPracticeHistoryService History) CreateService(
        IProblemUnderstandingService? understandingService = null,
        ILiveProblemSearchService? liveSearchService = null,
        FakeProblemRepository? problemRepositoryOverride = null,
        FakeProblemSnoozeRepository? snoozeRepository = null)
    {
        var problemRepository = problemRepositoryOverride ?? new FakeProblemRepository(TestProblems.All);
        var history = new PracticeHistoryService(new FakePracticeHistoryRepository(), problemRepository);
        var recommender = new ProblemRecommendationService(
            problemRepository,
            history,
            understandingService ?? FakeProblemUnderstandingService.ThrowingWith(new InvalidOperationException("not expected to be called in this test")),
            liveSearchService ?? FakeLiveProblemSearchService.ThrowingWith(new InvalidOperationException("not expected to be called in this test")),
            snoozeRepository ?? new FakeProblemSnoozeRepository(),
            AllScorers);
        return (recommender, history);
    }

    [Fact]
    public async Task RecommendAsync_WithPattern_ReturnsProblemMatchingPattern()
    {
        var (service, _) = CreateService();
        var request = new RecommendationRequest { Pattern = "Two Pointers" };

        var result = await service.RecommendAsync(request);

        Assert.Contains("Two Pointers", result.Problem.Patterns);
    }

    [Fact]
    public async Task RecommendAsync_WithPatternAndDifficulty_PrefersExactDifficultyMatch()
    {
        var (service, _) = CreateService();
        var request = new RecommendationRequest { Pattern = "Sliding Window", Difficulty = Difficulty.Hard };

        var result = await service.RecommendAsync(request);

        Assert.Equal(TestProblems.SlidingWindowHard.Id, result.Problem.Id);
    }

    [Fact]
    public async Task RecommendAsync_UnknownPattern_ThrowsPatternNotFoundException()
    {
        var (service, _) = CreateService();
        var request = new RecommendationRequest { Pattern = "Not A Real Pattern" };

        await Assert.ThrowsAsync<PatternNotFoundException>(() => service.RecommendAsync(request));
    }

    [Fact]
    public async Task RecommendAsync_ReturnsAlternatives_ExcludingTheChosenProblem()
    {
        var (service, _) = CreateService();
        var request = new RecommendationRequest { Pattern = "Sliding Window" };

        var result = await service.RecommendAsync(request);

        Assert.DoesNotContain(result.Alternatives, p => p.Id == result.Problem.Id);
        Assert.All(result.Alternatives, p => Assert.Contains("Sliding Window", p.Patterns));
    }

    [Fact]
    public async Task RecommendAsync_RotatesThroughFullyTiedCandidatesByDayOfYear()
    {
        // Two candidates identical in every way a scorer looks at - same single pattern, same
        // difficulty, no logged history on either - so they're guaranteed to tie completely on
        // score. (The existing Sliding Window fixtures don't do this: DifficultyProgressionScorer
        // defaults an unexplored pattern's target to Medium, which alone breaks the tie in favor
        // of whichever fixture is Medium-difficulty, regardless of this rotation logic.)
        var tiedA = new Domain.Entities.Problem
        {
            Id = 100, Title = "Tied A", Slug = "tied-a", Difficulty = Difficulty.Medium, Url = "u",
            Patterns = new List<string> { "Sliding Window" }
        };
        var tiedB = new Domain.Entities.Problem
        {
            Id = 200, Title = "Tied B", Slug = "tied-b", Difficulty = Difficulty.Medium, Url = "u",
            Patterns = new List<string> { "Sliding Window" }
        };
        var repository = new FakeProblemRepository(new[] { tiedA, tiedB });

        // Captured once, before the call, so this can't straddle a UTC-midnight rollover against
        // production's own DateTime.UtcNow read (same reasoning as the Snooze() helper above).
        var dayOfYear = DateTime.UtcNow.DayOfYear;
        var (service, _) = CreateService(problemRepositoryOverride: repository);

        var result = await service.RecommendAsync(new RecommendationRequest { Pattern = "Sliding Window" });

        // The tie is broken by rotating through the tied candidates (sorted by id) based on the
        // day of year, instead of always picking the lowest id (which would mean the exact same
        // recommendation forever on a day you don't log anything).
        var tiedIdsSortedById = new[] { tiedA.Id, tiedB.Id }.OrderBy(id => id).ToArray();
        var expectedId = tiedIdsSortedById[dayOfYear % tiedIdsSortedById.Length];

        Assert.Equal(expectedId, result.Problem.Id);
    }

    [Fact]
    public async Task RecommendForTodayAsync_IsDeterministicForTheSameDay()
    {
        var (service, _) = CreateService();

        var first = await service.RecommendForTodayAsync();
        var second = await service.RecommendForTodayAsync();

        Assert.Equal(first.Problem.Id, second.Problem.Id);
    }

    [Fact]
    public async Task RecommendAsync_ExcludesAlreadySolvedProblemsNotFlaggedForRevisit()
    {
        var (service, history) = CreateService();
        await history.RecordAttemptAsync(new RecordAttemptRequest
        {
            ProblemId = TestProblems.SlidingWindowEasy.Id,
            Solved = true
        });

        var result = await service.RecommendAsync(new RecommendationRequest { Pattern = "Sliding Window" });

        Assert.NotEqual(TestProblems.SlidingWindowEasy.Id, result.Problem.Id);
        Assert.DoesNotContain(result.Alternatives, p => p.Id == TestProblems.SlidingWindowEasy.Id);
    }

    [Fact]
    public async Task RecommendAsync_IncludesSolvedProblemFlaggedForRevisit()
    {
        var (service, history) = CreateService();
        // Solve every Two Pointers problem in the dataset except mark it for revisit.
        await history.RecordAttemptAsync(new RecordAttemptRequest
        {
            ProblemId = TestProblems.TwoPointersEasy.Id,
            Solved = true,
            ShouldRevisit = true
        });

        var result = await service.RecommendAsync(new RecommendationRequest { Pattern = "Two Pointers" });

        Assert.Equal(TestProblems.TwoPointersEasy.Id, result.Problem.Id);
    }

    [Fact]
    public async Task RecommendAsync_FallsBackToFullListWhenEveryCandidateIsSolved()
    {
        var (service, history) = CreateService();
        await history.RecordAttemptAsync(new RecordAttemptRequest { ProblemId = TestProblems.TwoPointersEasy.Id, Solved = true });

        // Two Pointers only has one problem in the test dataset, so excluding it would leave zero candidates.
        var result = await service.RecommendAsync(new RecommendationRequest { Pattern = "Two Pointers" });

        Assert.Equal(TestProblems.TwoPointersEasy.Id, result.Problem.Id);
    }

    [Fact]
    public async Task RecommendForTodayAsync_PicksWeakestPatternWhenHistoryExists()
    {
        var (service, history) = CreateService();
        // Sliding Window: 1 solved / 3 failed -> weak. Two Pointers: solved outright -> strong.
        await history.RecordAttemptAsync(new RecordAttemptRequest { ProblemId = TestProblems.SlidingWindowMedium.Id, Solved = false });
        await history.RecordAttemptAsync(new RecordAttemptRequest { ProblemId = TestProblems.SlidingWindowHard.Id, Solved = false });
        await history.RecordAttemptAsync(new RecordAttemptRequest { ProblemId = TestProblems.SlidingWindowEasy.Id, Solved = true });
        await history.RecordAttemptAsync(new RecordAttemptRequest { ProblemId = TestProblems.TwoPointersEasy.Id, Solved = true });

        var result = await service.RecommendForTodayAsync();

        Assert.Contains("Sliding Window", result.Problem.Patterns);
    }

    private static Domain.Entities.ProblemSnooze Snooze(int problemId, TimeSpan snoozedAgo, TimeSpan remindIn) => new()
    {
        ProblemId = problemId,
        SnoozedAtUtc = DateTime.UtcNow - snoozedAgo,
        RemindAtUtc = DateTime.UtcNow + remindIn
    };

    [Fact]
    public async Task RecommendAsync_ExcludesProblemsWhoseSnoozeHasNotExpired()
    {
        var snoozes = new FakeProblemSnoozeRepository();
        await snoozes.UpsertAsync(Snooze(TestProblems.SlidingWindowMedium.Id, TimeSpan.FromHours(1), TimeSpan.FromDays(3)));
        var (service, _) = CreateService(snoozeRepository: snoozes);

        var result = await service.RecommendAsync(new RecommendationRequest { Pattern = "Sliding Window", Difficulty = Difficulty.Medium });

        Assert.NotEqual(TestProblems.SlidingWindowMedium.Id, result.Problem.Id);
        Assert.DoesNotContain(result.Alternatives, p => p.Id == TestProblems.SlidingWindowMedium.Id);
    }

    [Fact]
    public async Task RecommendAsync_StillReturnsSnoozedProblemWhenItIsTheOnlyCandidate()
    {
        var snoozes = new FakeProblemSnoozeRepository();
        await snoozes.UpsertAsync(Snooze(TestProblems.TwoPointersEasy.Id, TimeSpan.FromHours(1), TimeSpan.FromDays(3)));
        var (service, _) = CreateService(snoozeRepository: snoozes);

        var result = await service.RecommendAsync(new RecommendationRequest { Pattern = "Two Pointers" });

        Assert.Equal(TestProblems.TwoPointersEasy.Id, result.Problem.Id);
    }

    [Fact]
    public async Task RecommendForTodayAsync_ReturnsDueReminderAsThePickAndKeepsRegularPickAsAlternative()
    {
        var snoozes = new FakeProblemSnoozeRepository();
        await snoozes.UpsertAsync(Snooze(TestProblems.TwoPointersEasy.Id, TimeSpan.FromDays(3), TimeSpan.FromHours(-1)));
        var (service, _) = CreateService(snoozeRepository: snoozes);

        var regular = (await CreateService().Recommender.RecommendForTodayAsync()).Problem;
        var result = await service.RecommendForTodayAsync();

        Assert.Equal(TestProblems.TwoPointersEasy.Id, result.Problem.Id);
        Assert.Contains("reminded", result.Reason);
        Assert.True(result.IsDueReminder);
        Assert.Contains(result.Alternatives, p => p.Id == regular.Id);
    }

    [Fact]
    public async Task RecommendForTodayAsync_DoesNotReturnReminderBeforeItIsDue()
    {
        var snoozes = new FakeProblemSnoozeRepository();
        await snoozes.UpsertAsync(Snooze(TestProblems.TwoPointersEasy.Id, TimeSpan.FromHours(1), TimeSpan.FromDays(3)));
        var (service, _) = CreateService(snoozeRepository: snoozes);

        var result = await service.RecommendForTodayAsync();

        Assert.DoesNotContain("reminded", result.Reason);
        Assert.False(result.IsDueReminder);
    }

    [Fact]
    public async Task RecommendForTodayAsync_DueReminderStopsOnceAnAttemptIsLoggedAfterTheSnooze()
    {
        var snoozes = new FakeProblemSnoozeRepository();
        await snoozes.UpsertAsync(Snooze(TestProblems.TwoPointersEasy.Id, TimeSpan.FromDays(3), TimeSpan.FromHours(-1)));
        var (service, history) = CreateService(snoozeRepository: snoozes);
        // Logged now, i.e. after the snooze was created 3 days ago.
        await history.RecordAttemptAsync(new RecordAttemptRequest { ProblemId = TestProblems.TwoPointersEasy.Id, Solved = false });

        var result = await service.RecommendForTodayAsync();

        Assert.DoesNotContain("reminded", result.Reason);
    }

    [Fact]
    public async Task RecommendForTodayAsync_DueReminderStopsOnceIgnored()
    {
        // Ignoring (DELETE /api/problems/{id}/snooze) is the other way a due reminder can stop
        // resurfacing - unlike logging an attempt, it doesn't require pretending you solved or
        // failed it, and unlike re-snoozing, it doesn't just push the same nag further out.
        var snoozes = new FakeProblemSnoozeRepository();
        await snoozes.UpsertAsync(Snooze(TestProblems.TwoPointersEasy.Id, TimeSpan.FromDays(3), TimeSpan.FromHours(-1)));
        var (service, _) = CreateService(snoozeRepository: snoozes);

        await snoozes.DeleteAsync(TestProblems.TwoPointersEasy.Id);
        var result = await service.RecommendForTodayAsync();

        Assert.DoesNotContain("reminded", result.Reason);
        Assert.False(result.IsDueReminder);
    }

    [Fact]
    public async Task RecommendAsync_WithInput_UsesIntentPatternAndDifficultyAsDefaults()
    {
        var understanding = FakeProblemUnderstandingService.Returning(
            new ProblemIntent(["Sliding Window"], [], [], Difficulty.Hard));
        var liveSearch = FakeLiveProblemSearchService.Returning(TestProblems.SlidingWindowHard);
        var (service, _) = CreateService(understanding, liveSearch);

        var result = await service.RecommendAsync(new RecommendationRequest { Input = "hard sliding window problem" });

        Assert.Equal(TestProblems.SlidingWindowHard.Id, result.Problem.Id);
    }

    [Fact]
    public async Task RecommendAsync_WithInput_UpsertsLiveResultsIntoLocalRepository()
    {
        var newProblem = new Domain.Entities.Problem
        {
            Id = 99999,
            Title = "Live Discovered Problem",
            Slug = "live-discovered-problem",
            Difficulty = Difficulty.Medium,
            Url = "https://leetcode.com/problems/live-discovered-problem/",
            Patterns = ["Sliding Window"]
        };
        var understanding = FakeProblemUnderstandingService.Returning(
            new ProblemIntent(["Sliding Window"], [], [], null));
        var liveSearch = FakeLiveProblemSearchService.Returning(newProblem);
        var repository = new FakeProblemRepository(TestProblems.All);
        var (service, _) = CreateService(understanding, liveSearch, repository);

        var result = await service.RecommendAsync(new RecommendationRequest { Input = "sliding window" });

        Assert.Equal(newProblem.Id, result.Problem.Id);
        var cached = await repository.GetProblemByIdAsync(newProblem.Id);
        Assert.NotNull(cached);
    }

    [Fact]
    public async Task RecommendAsync_WithInput_FallsBackToLocalWhenUnderstandingFails()
    {
        var understanding = FakeProblemUnderstandingService.ThrowingWith(new InvalidOperationException("LLM unavailable"));
        var liveSearch = FakeLiveProblemSearchService.ThrowingWith(new InvalidOperationException("should not be called"));
        var (service, _) = CreateService(understanding, liveSearch);

        var result = await service.RecommendAsync(new RecommendationRequest { Pattern = "Two Pointers", Input = "two pointers problem" });

        Assert.Contains("Two Pointers", result.Problem.Patterns);
        Assert.Contains("Couldn't interpret", result.Reason);
    }

    [Fact]
    public async Task RecommendAsync_WithInput_FallsBackToLocalWhenLiveSearchFails()
    {
        var understanding = FakeProblemUnderstandingService.Returning(
            new ProblemIntent(["Sliding Window"], [], [], null));
        var liveSearch = FakeLiveProblemSearchService.ThrowingWith(new InvalidOperationException("network error"));
        var (service, _) = CreateService(understanding, liveSearch);

        var result = await service.RecommendAsync(new RecommendationRequest { Input = "sliding window problem" });

        Assert.Contains("Sliding Window", result.Problem.Patterns);
        Assert.Contains("Live LeetCode search was unavailable", result.Reason);
    }

    [Fact]
    public async Task RecommendAsync_WithInput_FallsBackToLocalWhenLiveSearchReturnsNoResults()
    {
        var understanding = FakeProblemUnderstandingService.Returning(
            new ProblemIntent(["Sliding Window"], [], [], null));
        var liveSearch = FakeLiveProblemSearchService.Returning();
        var (service, _) = CreateService(understanding, liveSearch);

        var result = await service.RecommendAsync(new RecommendationRequest { Input = "sliding window problem" });

        Assert.Contains("Sliding Window", result.Problem.Patterns);
        Assert.Contains("No live matches found", result.Reason);
    }

    [Fact]
    public async Task RecommendAsync_WithInput_MatchingLocalTitle_ReturnsThatProblemWithoutCallingLlmOrLiveSearch()
    {
        // No understanding/live-search fakes supplied - CreateService defaults them to
        // throwing, so this only passes if the title match short-circuits before either is called.
        var (service, _) = CreateService();

        var result = await service.RecommendAsync(new RecommendationRequest { Input = "Minimum Window Substring" });

        Assert.Equal(TestProblems.SlidingWindowHard.Id, result.Problem.Id);
        Assert.Contains("Minimum Window Substring", result.Reason);
    }

    [Fact]
    public async Task RecommendAsync_WithInput_TitleMatchIsCaseInsensitiveAndPartial()
    {
        var (service, _) = CreateService();

        var result = await service.RecommendAsync(new RecommendationRequest { Input = "minimum window" });

        Assert.Equal(TestProblems.SlidingWindowHard.Id, result.Problem.Id);
    }

    [Fact]
    public async Task RecommendAsync_WithInput_TitleMatchIgnoresLeadingProblemNumber()
    {
        // LeetCode lists problems as "76. Minimum Window Substring"; pasting that should still be
        // a local title match (understanding/live-search fakes throw if reached).
        var (service, _) = CreateService();

        var result = await service.RecommendAsync(new RecommendationRequest { Input = "76. Minimum Window Substring" });

        Assert.Equal(TestProblems.SlidingWindowHard.Id, result.Problem.Id);
    }

    [Fact]
    public async Task RecommendAsync_WithInput_NoTitleMatch_FallsThroughToUnderstandingService()
    {
        var understanding = FakeProblemUnderstandingService.Returning(
            new ProblemIntent(["Two Pointers"], [], [], null));
        var liveSearch = FakeLiveProblemSearchService.Returning();
        var (service, _) = CreateService(understanding, liveSearch);

        var result = await service.RecommendAsync(new RecommendationRequest { Input = "Task Scheduler" });

        // Not a local title match, so it goes through the normal intent-driven path instead.
        Assert.Contains("Two Pointers", result.Problem.Patterns);
    }
}
