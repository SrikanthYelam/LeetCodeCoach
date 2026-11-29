using System.Net;
using System.Text.RegularExpressions;
using LeetCodeCoach.Application.Interfaces;
using LeetCodeCoach.Application.Models;
using LeetCodeCoach.Application.Recommendation;
using LeetCodeCoach.Domain.Entities;
using LeetCodeCoach.Domain.Enums;

namespace LeetCodeCoach.Infrastructure.ExternalServices;

/// <summary>
/// Searches LeetCode's live catalog for problems matching a parsed intent, or for a specific
/// problem named directly in the raw input (an exact title match always wins over pattern-tag
/// search - see SearchAsync). Only ever returns real problems LeetCode itself reports -
/// descriptions come from LeetCode's own problem statement text, never generated. Returns an
/// empty list (rather than throwing) whenever nothing matches - callers treat that the same as a
/// live-call failure and fall back to the local dataset.
/// </summary>
public class LeetCodeLiveProblemSearchService : ILiveProblemSearchService
{
    private const int MetadataCandidateLimit = 20;
    private const int TitleSearchCandidateLimit = 5;
    private const int ContentFetchConcurrency = 5;
    private const int DescriptionSnippetLength = 800;

    private readonly LeetCodeGraphQlClient _client;

    public LeetCodeLiveProblemSearchService(LeetCodeGraphQlClient client)
    {
        _client = client;
    }

    public async Task<IReadOnlyList<Problem>> SearchAsync(ProblemIntent intent, string rawInput, CancellationToken cancellationToken = default)
    {
        // Checked first, and only trusted on an exact (case-insensitive) title hit: LeetCode's
        // searchKeywords is a loose content search, not just titles, so a nuanced sentence like
        // "sliding window for counting subarrays" returns hundreds of loosely-related results -
        // using those unconditionally would replace the more precise pattern-tag search below
        // with noise. An exact title match, though, means the input is naming a specific problem
        // (e.g. "Task Scheduler II") rather than describing a pattern, and should win outright
        // regardless of whatever pattern the LLM also guessed at.
        var exactTitleMatch = await TryFindExactTitleMatchAsync(rawInput, cancellationToken);

        var summaries = exactTitleMatch is not null
            ? [exactTitleMatch]
            : await SearchByPatternTagAsync(intent, cancellationToken);

        var freeCandidates = summaries.Where(s => !s.IsPaidOnly).ToList();
        if (freeCandidates.Count == 0)
        {
            return [];
        }

        var needsContent = intent.Keywords.Count > 0 || intent.ExcludeKeywords.Count > 0;
        if (!needsContent)
        {
            return freeCandidates
                .Select(s => ToProblem(s, description: null))
                .ToList();
        }

        var results = new Problem?[freeCandidates.Count];
        using var semaphore = new SemaphoreSlim(ContentFetchConcurrency);

        var fetchTasks = freeCandidates.Select(async (summary, index) =>
        {
            await semaphore.WaitAsync(cancellationToken);
            try
            {
                var content = await _client.GetQuestionContentAsync(summary.TitleSlug, cancellationToken);
                results[index] = ToProblem(summary, StripHtml(content?.Content));
            }
            catch
            {
                // A single content fetch failing shouldn't sink the whole search; fall back to
                // metadata-only for that candidate (KeywordRelevanceScorer will just no-op on it).
                results[index] = ToProblem(summary, description: null);
            }
            finally
            {
                semaphore.Release();
            }
        });

        await Task.WhenAll(fetchTasks);

        return results.Where(p => p is not null).Cast<Problem>().ToList();
    }

    private async Task<IReadOnlyList<LeetCodeQuestionSummary>> SearchByPatternTagAsync(ProblemIntent intent, CancellationToken cancellationToken)
    {
        var pattern = intent.Patterns.FirstOrDefault();
        if (pattern is null)
        {
            return [];
        }

        var tagSlug = LeetCodePatternTagMap.TryGetTagSlug(pattern);
        if (tagSlug is null)
        {
            return [];
        }

        return await _client.SearchQuestionsAsync(
            tagSlug,
            searchKeywords: null,
            intent.Difficulty?.ToString(),
            MetadataCandidateLimit,
            cancellationToken);
    }

    private async Task<LeetCodeQuestionSummary?> TryFindExactTitleMatchAsync(string rawInput, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(rawInput))
        {
            return null;
        }

        var withoutNumber = ProblemTitleQuery.StripProblemNumber(rawInput);

        var results = await _client.SearchQuestionsAsync(
            tagSlug: null,
            searchKeywords: withoutNumber,
            difficulty: null,
            TitleSearchCandidateLimit,
            cancellationToken);

        return results.FirstOrDefault(r => string.Equals(r.Title, rawInput.Trim(), StringComparison.OrdinalIgnoreCase)
            || string.Equals(r.Title, withoutNumber, StringComparison.OrdinalIgnoreCase));
    }

    private static Problem ToProblem(LeetCodeQuestionSummary summary, string? description)
    {
        // Only keep tags that map to our own pattern vocabulary - LeetCode's raw tags (Array,
        // String, Sorting, Math, ...) aren't patterns this app tracks, and keeping them would
        // break PatternMatchScorer and pollute weak-pattern stats with categories we don't score.
        var patterns = summary.TopicTags
            .Select(t => LeetCodePatternTagMap.TryGetPatternName(t.Slug))
            .Where(p => p is not null)
            .Cast<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new Problem
        {
            Id = int.Parse(summary.QuestionFrontendId),
            Title = summary.Title,
            Slug = summary.TitleSlug,
            Difficulty = Enum.Parse<Difficulty>(summary.Difficulty, ignoreCase: true),
            Url = LeetCodeUrlBuilder.Build(summary.TitleSlug),
            Patterns = patterns,
            Description = description
        };
    }

    private static string? StripHtml(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return null;
        }

        var withoutTags = Regex.Replace(html, "<[^>]+>", " ");
        var decoded = WebUtility.HtmlDecode(withoutTags);
        var collapsed = Regex.Replace(decoded, @"\s+", " ").Trim();

        return collapsed.Length > DescriptionSnippetLength
            ? collapsed[..DescriptionSnippetLength]
            : collapsed;
    }
}
