using LeetCodeCoach.Application.Exceptions;
using LeetCodeCoach.Application.Services;
using Xunit;

namespace LeetCodeCoach.Tests;

public class ProblemSnoozeServiceTests
{
    private static ProblemSnoozeService CreateService(out FakeProblemSnoozeRepository repository)
    {
        repository = new FakeProblemSnoozeRepository();
        return new ProblemSnoozeService(repository, new FakeProblemRepository(TestProblems.All));
    }

    [Fact]
    public async Task SnoozeAsync_SetsRemindDateTheRequestedNumberOfDaysAhead()
    {
        var service = CreateService(out var repository);

        var snooze = await service.SnoozeAsync(TestProblems.SlidingWindowMedium.Id, 7);

        var remindIn = snooze.RemindAtUtc - snooze.SnoozedAtUtc;
        Assert.Equal(TimeSpan.FromDays(7), remindIn);
        Assert.Single(await repository.GetAllAsync());
    }

    [Fact]
    public async Task SnoozeAsync_SnoozingAgainReplacesTheExistingSnooze()
    {
        var service = CreateService(out var repository);
        var problemId = TestProblems.SlidingWindowMedium.Id;

        await service.SnoozeAsync(problemId, 3);
        await service.SnoozeAsync(problemId, 7);

        var all = await repository.GetAllAsync();
        Assert.Single(all);
        Assert.Equal(TimeSpan.FromDays(7), all[0].RemindAtUtc - all[0].SnoozedAtUtc);
    }

    [Fact]
    public async Task SnoozeAsync_UnknownProblem_ThrowsProblemNotFoundException()
    {
        var service = CreateService(out _);

        await Assert.ThrowsAsync<ProblemNotFoundException>(() => service.SnoozeAsync(999999, 3));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(ProblemSnoozeService.MaxSnoozeDays + 1)]
    public async Task SnoozeAsync_DaysOutOfRange_ThrowsArgumentException(int days)
    {
        var service = CreateService(out _);

        await Assert.ThrowsAsync<ArgumentException>(() => service.SnoozeAsync(TestProblems.SlidingWindowMedium.Id, days));
    }

    [Fact]
    public async Task IgnoreAsync_RemovesTheSnooze()
    {
        var service = CreateService(out var repository);
        var problemId = TestProblems.SlidingWindowMedium.Id;
        await service.SnoozeAsync(problemId, 7);

        await service.IgnoreAsync(problemId);

        Assert.Empty(await repository.GetAllAsync());
    }

    [Fact]
    public async Task IgnoreAsync_NoExistingSnooze_IsANoOp()
    {
        var service = CreateService(out var repository);

        await service.IgnoreAsync(TestProblems.SlidingWindowMedium.Id);

        Assert.Empty(await repository.GetAllAsync());
    }

    [Fact]
    public async Task IgnoreAsync_UnknownProblem_ThrowsProblemNotFoundException()
    {
        var service = CreateService(out _);

        await Assert.ThrowsAsync<ProblemNotFoundException>(() => service.IgnoreAsync(999999));
    }
}
