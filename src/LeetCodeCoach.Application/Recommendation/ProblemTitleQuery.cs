using System.Text.RegularExpressions;

namespace LeetCodeCoach.Application.Recommendation;

public static class ProblemTitleQuery
{
    // A number followed by optional "." ":" ")" "-" and then whitespace - so "31. Next Permutation"
    // and "#31 Next Permutation" are stripped, but titles like "3Sum" are left alone.
    private static readonly Regex LeadingProblemNumber = new(@"^\s*#?\d+\s*[.:)\-]?\s+");

    /// <summary>
    /// Strips a leading LeetCode problem number, as in the "31. Next Permutation" form LeetCode
    /// lists problems in. Callers should still try the raw input too, since a few real titles
    /// start with a number ("2 Keys Keyboard").
    /// </summary>
    public static string StripProblemNumber(string input) => LeadingProblemNumber.Replace(input, "").Trim();
}
