using LeetCodeCoach.Domain.Entities;
using LeetCodeCoach.Domain.Enums;

namespace LeetCodeCoach.Tests;

public static class TestProblems
{
    public static Problem SlidingWindowMedium => new()
    {
        Id = 3,
        Title = "Longest Substring Without Repeating Characters",
        Slug = "longest-substring-without-repeating-characters",
        Difficulty = Difficulty.Medium,
        Url = "https://leetcode.com/problems/longest-substring-without-repeating-characters/",
        Patterns = new List<string> { "Sliding Window", "Hash Map" }
    };

    public static Problem SlidingWindowHard => new()
    {
        Id = 76,
        Title = "Minimum Window Substring",
        Slug = "minimum-window-substring",
        Difficulty = Difficulty.Hard,
        Url = "https://leetcode.com/problems/minimum-window-substring/",
        Patterns = new List<string> { "Sliding Window", "Hash Map" }
    };

    public static Problem SlidingWindowEasy => new()
    {
        Id = 643,
        Title = "Maximum Average Subarray I",
        Slug = "maximum-average-subarray-i",
        Difficulty = Difficulty.Easy,
        Url = "https://leetcode.com/problems/maximum-average-subarray-i/",
        Patterns = new List<string> { "Sliding Window" }
    };

    public static Problem TwoPointersEasy => new()
    {
        Id = 167,
        Title = "Two Sum II - Input Array Is Sorted",
        Slug = "two-sum-ii-input-array-is-sorted",
        Difficulty = Difficulty.Easy,
        Url = "https://leetcode.com/problems/two-sum-ii-input-array-is-sorted/",
        Patterns = new List<string> { "Two Pointers" }
    };

    public static List<Problem> All => new()
    {
        SlidingWindowMedium, SlidingWindowHard, SlidingWindowEasy, TwoPointersEasy
    };
}
