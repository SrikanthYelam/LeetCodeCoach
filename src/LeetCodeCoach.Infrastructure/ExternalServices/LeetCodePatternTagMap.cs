namespace LeetCodeCoach.Infrastructure.ExternalServices;

/// <summary>
/// Maps this app's pattern vocabulary to LeetCode's actual topic tag slugs. Verified directly
/// against https://leetcode.com/graphql before writing this - each slug below was confirmed to
/// return a distinct, plausible result count for its tag (an unrecognized/wrong slug silently
/// returns the platform's unfiltered total instead of erroring, so guessing here would fail
/// silently rather than loudly).
///
/// "Intervals" has no real LeetCode tag (confirmed: "Merge Intervals" is tagged Array/Sorting/
/// Quicksort there, not "Interval") and is deliberately absent - callers should treat a pattern
/// with no entry here as "live search unavailable for this pattern, fall back to local".
/// </summary>
public static class LeetCodePatternTagMap
{
    private static readonly IReadOnlyDictionary<string, string> Map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["Sliding Window"] = "sliding-window",
        ["Two Pointers"] = "two-pointers",
        ["Binary Search"] = "binary-search",
        ["DFS"] = "depth-first-search",
        ["BFS"] = "breadth-first-search",
        ["Backtracking"] = "backtracking",
        ["Dynamic Programming"] = "dynamic-programming",
        ["Greedy"] = "greedy",
        ["Monotonic Stack"] = "monotonic-stack",
        ["Monotonic Queue"] = "monotonic-queue",
        ["Heap"] = "heap-priority-queue",
        ["Union Find"] = "union-find",
        ["Trie"] = "trie",
        ["Graph"] = "graph",
        ["Prefix Sum"] = "prefix-sum",
        ["Hash Map"] = "hash-table",
        ["Linked List"] = "linked-list",
        ["Binary Tree"] = "binary-tree",
        ["BST"] = "binary-search-tree"
    };

    private static readonly IReadOnlyDictionary<string, string> ReverseMap =
        Map.ToDictionary(kvp => kvp.Value, kvp => kvp.Key, StringComparer.OrdinalIgnoreCase);

    public static string? TryGetTagSlug(string pattern) => Map.GetValueOrDefault(pattern);

    /// <summary>
    /// Maps a LeetCode topic tag slug back to our pattern vocabulary, e.g. "hash-table" -> "Hash
    /// Map". Returns null for LeetCode tags we don't track as a pattern (e.g. "array", "string",
    /// "sorting", "math") - live-discovered problems should only carry patterns we understand,
    /// not LeetCode's full raw tag set, or every scorer/stat keyed on our vocabulary breaks.
    /// </summary>
    public static string? TryGetPatternName(string tagSlug) => ReverseMap.GetValueOrDefault(tagSlug);
}
