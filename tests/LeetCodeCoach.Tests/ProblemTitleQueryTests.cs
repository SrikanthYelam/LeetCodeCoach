using LeetCodeCoach.Application.Recommendation;
using Xunit;

namespace LeetCodeCoach.Tests;

public class ProblemTitleQueryTests
{
    [Theory]
    [InlineData("31. Next Permutation", "Next Permutation")]
    [InlineData("31 Next Permutation", "Next Permutation")]
    [InlineData("#31 Next Permutation", "Next Permutation")]
    [InlineData("31 - Next Permutation", "Next Permutation")]
    [InlineData("  31.  Next Permutation  ", "Next Permutation")]
    public void StripProblemNumber_RemovesLeadingNumber(string input, string expected)
    {
        Assert.Equal(expected, ProblemTitleQuery.StripProblemNumber(input));
    }

    [Theory]
    [InlineData("Next Permutation")]
    [InlineData("3Sum")]
    [InlineData("31")]
    public void StripProblemNumber_LeavesInputWithoutNumberPrefixUnchanged(string input)
    {
        Assert.Equal(input, ProblemTitleQuery.StripProblemNumber(input));
    }
}
