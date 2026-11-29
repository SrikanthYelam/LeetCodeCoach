namespace LeetCodeCoach.Application.Recommendation;

/// <summary>
/// The fixed vocabulary of patterns this app understands - matches CLAUDE.md's documented
/// pattern-based input list. Anything outside this list (from an LLM or otherwise) is not a
/// pattern the local dataset or live search can act on.
/// </summary>
public static class SupportedPatterns
{
    public static readonly IReadOnlyList<string> All = new[]
    {
        "Sliding Window", "Two Pointers", "Binary Search", "DFS", "BFS", "Backtracking",
        "Dynamic Programming", "Greedy", "Monotonic Stack", "Monotonic Queue", "Heap",
        "Union Find", "Trie", "Graph", "Intervals", "Prefix Sum", "Hash Map",
        "Linked List", "Binary Tree", "BST"
    };
}
