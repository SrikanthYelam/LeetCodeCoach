using LeetCodeCoach.Application.Exceptions;
using LeetCodeCoach.Application.Models;
using LeetCodeCoach.Application.Services;
using Xunit;

namespace LeetCodeCoach.Tests;

public class PracticeHistoryServiceTests
{
    private static PracticeHistoryService CreateService(out FakePracticeHistoryRepository repository)
    {
        repository = new FakePracticeHistoryRepository();
        var problemRepository = new FakeProblemRepository(TestProblems.All);
        return new PracticeHistoryService(repository, problemRepository);
    }

    [Fact]
    public async Task RecordAttemptAsync_WithUnknownProblemId_ThrowsProblemNotFoundException()
    {
        var service = CreateService(out _);
        var request = new RecordAttemptRequest { ProblemId = 999999, Solved = true };

        await Assert.ThrowsAsync<ProblemNotFoundException>(() => service.RecordAttemptAsync(request));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public async Task RecordAttemptAsync_WithOutOfRangeConfidence_ThrowsArgumentException(int confidence)
    {
        var service = CreateService(out _);
        var request = new RecordAttemptRequest { ProblemId = TestProblems.SlidingWindowMedium.Id, Confidence = confidence };

        await Assert.ThrowsAsync<ArgumentException>(() => service.RecordAttemptAsync(request));
    }

    [Fact]
    public async Task RecordAttemptAsync_SetsProblemNavigationOnReturnedAttempt()
    {
        var service = CreateService(out _);
        var request = new RecordAttemptRequest { ProblemId = TestProblems.SlidingWindowMedium.Id, Solved = true };

        var attempt = await service.RecordAttemptAsync(request);

        Assert.Equal(TestProblems.SlidingWindowMedium.Title, attempt.Problem.Title);
    }

    [Fact]
    public async Task GetPatternStatsAsync_ComputesSolvedFailedAndSuccessRate()
    {
        var service = CreateService(out _);
        await service.RecordAttemptAsync(new RecordAttemptRequest { ProblemId = TestProblems.SlidingWindowMedium.Id, Solved = true });
        await service.RecordAttemptAsync(new RecordAttemptRequest { ProblemId = TestProblems.SlidingWindowHard.Id, Solved = false });
        await service.RecordAttemptAsync(new RecordAttemptRequest { ProblemId = TestProblems.SlidingWindowEasy.Id, Solved = false });

        var stats = await service.GetPatternStatsAsync();
        var slidingWindow = stats.Single(s => s.Pattern == "Sliding Window");

        Assert.Equal(1, slidingWindow.Solved);
        Assert.Equal(2, slidingWindow.Failed);
        Assert.Equal(1.0 / 3.0, slidingWindow.SuccessRate, precision: 3);
    }

    [Fact]
    public async Task GetPatternStatsAsync_IncludesPatternsWithZeroAttempts()
    {
        var service = CreateService(out _);

        var stats = await service.GetPatternStatsAsync();

        var twoPointers = stats.Single(s => s.Pattern == "Two Pointers");
        Assert.Equal(0, twoPointers.TotalAttempts);
        Assert.Null(twoPointers.LastAttemptedUtc);
    }

    [Fact]
    public async Task GetProblemStatesAsync_MarksProblemSolvedIfEverSolved()
    {
        var service = CreateService(out _);
        var problemId = TestProblems.SlidingWindowMedium.Id;
        await service.RecordAttemptAsync(new RecordAttemptRequest { ProblemId = problemId, Solved = false });
        await service.RecordAttemptAsync(new RecordAttemptRequest { ProblemId = problemId, Solved = true });

        var states = await service.GetProblemStatesAsync();

        Assert.True(states[problemId].Solved);
        Assert.Equal(2, states[problemId].SessionCount);
    }

    [Fact]
    public async Task GetProblemStatesAsync_UsesShouldRevisitFromMostRecentAttempt()
    {
        var service = CreateService(out _);
        var problemId = TestProblems.SlidingWindowMedium.Id;
        await service.RecordAttemptAsync(new RecordAttemptRequest { ProblemId = problemId, Solved = false, ShouldRevisit = true });
        await service.RecordAttemptAsync(new RecordAttemptRequest { ProblemId = problemId, Solved = false, ShouldRevisit = false });

        var states = await service.GetProblemStatesAsync();

        Assert.False(states[problemId].ShouldRevisit);
    }

    [Fact]
    public async Task UpdateAttemptAsync_WithUnknownId_ThrowsPracticeAttemptNotFoundException()
    {
        var service = CreateService(out _);
        var request = new UpdatePracticeAttemptRequest { Solved = true };

        await Assert.ThrowsAsync<PracticeAttemptNotFoundException>(() => service.UpdateAttemptAsync(999999, request));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public async Task UpdateAttemptAsync_WithOutOfRangeConfidence_ThrowsArgumentException(int confidence)
    {
        var service = CreateService(out _);
        var attempt = await service.RecordAttemptAsync(new RecordAttemptRequest { ProblemId = TestProblems.SlidingWindowMedium.Id });
        var request = new UpdatePracticeAttemptRequest { Confidence = confidence };

        await Assert.ThrowsAsync<ArgumentException>(() => service.UpdateAttemptAsync(attempt.Id, request));
    }

    [Fact]
    public async Task UpdateAttemptAsync_UpdatesFieldsAndIsReflectedInHistory()
    {
        var service = CreateService(out _);
        var attempt = await service.RecordAttemptAsync(new RecordAttemptRequest
        {
            ProblemId = TestProblems.SlidingWindowMedium.Id,
            Solved = false,
            Notes = "first try, stuck on the window shrink condition"
        });

        var updated = await service.UpdateAttemptAsync(attempt.Id, new UpdatePracticeAttemptRequest
        {
            Solved = true,
            Attempts = 2,
            Confidence = 4,
            Notes = "solved it with a hash map approach"
        });

        Assert.True(updated.Solved);
        Assert.Equal("solved it with a hash map approach", updated.Notes);

        var history = await service.GetHistoryAsync(TestProblems.SlidingWindowMedium.Id);
        Assert.Single(history);
        Assert.True(history[0].Solved);
    }

    [Fact]
    public async Task UpdateAttemptAsync_AffectsPatternStats()
    {
        var service = CreateService(out _);
        var attempt = await service.RecordAttemptAsync(new RecordAttemptRequest
        {
            ProblemId = TestProblems.SlidingWindowMedium.Id,
            Solved = false
        });

        await service.UpdateAttemptAsync(attempt.Id, new UpdatePracticeAttemptRequest { Solved = true });

        var stats = await service.GetPatternStatsAsync();
        var slidingWindow = stats.Single(s => s.Pattern == "Sliding Window");
        Assert.Equal(1, slidingWindow.Solved);
        Assert.Equal(0, slidingWindow.Failed);
    }

    [Fact]
    public async Task DeleteAttemptAsync_WithUnknownId_ThrowsPracticeAttemptNotFoundException()
    {
        var service = CreateService(out _);

        await Assert.ThrowsAsync<PracticeAttemptNotFoundException>(() => service.DeleteAttemptAsync(999999));
    }

    [Fact]
    public async Task DeleteAttemptAsync_RemovesItFromHistory()
    {
        var service = CreateService(out _);
        var attempt = await service.RecordAttemptAsync(new RecordAttemptRequest { ProblemId = TestProblems.SlidingWindowMedium.Id });

        await service.DeleteAttemptAsync(attempt.Id);

        var history = await service.GetHistoryAsync(TestProblems.SlidingWindowMedium.Id);
        Assert.Empty(history);
    }

    [Fact]
    public async Task RecordAttemptAsync_SameProblemMultipleTimes_KeepsAllAsSeparateHistoryEntries()
    {
        // Supports logging different approaches (e.g. Heap vs. Binary Search) on the same problem.
        var service = CreateService(out _);
        var problemId = TestProblems.SlidingWindowMedium.Id;

        await service.RecordAttemptAsync(new RecordAttemptRequest { ProblemId = problemId, Solved = true, Notes = "Heap approach" });
        await service.RecordAttemptAsync(new RecordAttemptRequest { ProblemId = problemId, Solved = true, Notes = "Binary search approach" });

        var history = await service.GetHistoryAsync(problemId);

        Assert.Equal(2, history.Count);
        Assert.Contains(history, a => a.Notes == "Heap approach");
        Assert.Contains(history, a => a.Notes == "Binary search approach");
    }

    [Fact]
    public async Task GetStatsAsync_ComputesOverallSummary()
    {
        var service = CreateService(out _);
        await service.RecordAttemptAsync(new RecordAttemptRequest { ProblemId = TestProblems.SlidingWindowMedium.Id, Solved = true });
        await service.RecordAttemptAsync(new RecordAttemptRequest { ProblemId = TestProblems.SlidingWindowHard.Id, Solved = false });

        var summary = await service.GetStatsAsync();

        Assert.Equal(2, summary.TotalAttempts);
        Assert.Equal(1, summary.TotalSolved);
        Assert.Equal(1, summary.TotalFailed);
        Assert.Equal(2, summary.DistinctProblemsAttempted);
        Assert.Equal(1, summary.DistinctProblemsSolved);
    }
}
