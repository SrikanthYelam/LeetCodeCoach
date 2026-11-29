using LeetCodeCoach.Application.Models;
using LeetCodeCoach.Domain.Entities;

namespace LeetCodeCoach.Application.Interfaces;

/// <summary>
/// Searches a live problem source (e.g. LeetCode's own catalog) for problems matching a parsed
/// intent. Implementations must only ever return real, verified problems - never anything
/// invented by an LLM - so the recommendation engine's "no hallucinated URLs" guarantee holds
/// regardless of where candidates come from. An empty result (unmapped pattern, call failure,
/// no matches) signals the caller to fall back to the local dataset.
/// </summary>
public interface ILiveProblemSearchService
{
    /// <summary>
    /// rawInput is the user's original free-text request, used as a title/keyword search
    /// fallback when the parsed intent's pattern doesn't match anything (e.g. naming a specific
    /// problem like "Task Scheduler" rather than describing an algorithmic pattern).
    /// </summary>
    Task<IReadOnlyList<Problem>> SearchAsync(ProblemIntent intent, string rawInput, CancellationToken cancellationToken = default);
}
