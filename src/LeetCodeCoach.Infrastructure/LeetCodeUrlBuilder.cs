namespace LeetCodeCoach.Infrastructure;

public static class LeetCodeUrlBuilder
{
    public static string Build(string slug) => $"https://leetcode.com/problems/{slug}/";
}
