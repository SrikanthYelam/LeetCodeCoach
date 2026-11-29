using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LeetCodeCoach.Infrastructure.ExternalServices;

public record LeetCodeQuestionSummary(
    [property: JsonPropertyName("questionFrontendId")] string QuestionFrontendId,
    string Title,
    string TitleSlug,
    string Difficulty,
    bool IsPaidOnly,
    List<LeetCodeTopicTag> TopicTags);

public record LeetCodeTopicTag(string Name, string Slug);

public record LeetCodeQuestionContent(
    [property: JsonPropertyName("questionFrontendId")] string QuestionFrontendId,
    string Title,
    string TitleSlug,
    string Difficulty,
    string? Content,
    bool IsPaidOnly);

/// <summary>
/// Thin wrapper over LeetCode's public (unofficial, undocumented) GraphQL endpoint. Both queries
/// below were verified directly against https://leetcode.com/graphql before implementation -
/// anonymous access works for non-premium problems. This endpoint can change without notice;
/// callers are expected to catch failures and fall back gracefully rather than treat this as a
/// guaranteed-stable dependency.
/// </summary>
public class LeetCodeGraphQlClient
{
    private const string QuestionListQuery = """
        query questionList($categorySlug: String, $limit: Int, $skip: Int, $filters: QuestionListFilterInput) {
          questionList(categorySlug: $categorySlug, limit: $limit, skip: $skip, filters: $filters) {
            totalNum
            data {
              questionFrontendId
              title
              titleSlug
              difficulty
              isPaidOnly
              topicTags { name slug }
            }
          }
        }
        """;

    private const string QuestionContentQuery = """
        query questionContent($titleSlug: String!) {
          question(titleSlug: $titleSlug) {
            questionFrontendId
            title
            titleSlug
            difficulty
            content
            isPaidOnly
          }
        }
        """;

    private readonly HttpClient _httpClient;

    public LeetCodeGraphQlClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    /// <summary>
    /// At least one of tagSlug/searchKeywords should be set. tagSlug filters by topic (e.g.
    /// "sliding-window"); searchKeywords does a free-text search against title/content (verified
    /// directly: searching "Task Scheduler" correctly returns that problem as the top hit) - this
    /// is what makes searching by a specific problem name work, not just by algorithmic pattern.
    /// </summary>
    public async Task<IReadOnlyList<LeetCodeQuestionSummary>> SearchQuestionsAsync(
        string? tagSlug, string? searchKeywords, string? difficulty, int limit, CancellationToken cancellationToken = default)
    {
        var filters = new Dictionary<string, object?>();
        if (tagSlug is not null)
        {
            filters["tags"] = new[] { tagSlug };
        }
        if (!string.IsNullOrWhiteSpace(searchKeywords))
        {
            filters["searchKeywords"] = searchKeywords;
        }
        if (difficulty is not null)
        {
            filters["difficulty"] = difficulty.ToUpperInvariant();
        }

        var payload = new
        {
            query = QuestionListQuery,
            variables = new { categorySlug = "", limit, skip = 0, filters }
        };

        using var response = await _httpClient.PostAsJsonAsync("graphql", payload, cancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<GraphQlEnvelope<QuestionListData>>(cancellationToken: cancellationToken);
        return result?.Data?.QuestionList?.Data ?? [];
    }

    public async Task<LeetCodeQuestionContent?> GetQuestionContentAsync(string titleSlug, CancellationToken cancellationToken = default)
    {
        var payload = new
        {
            query = QuestionContentQuery,
            variables = new { titleSlug }
        };

        using var response = await _httpClient.PostAsJsonAsync("graphql", payload, cancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<GraphQlEnvelope<QuestionContentData>>(cancellationToken: cancellationToken);
        return result?.Data?.Question;
    }

    private record GraphQlEnvelope<T>([property: JsonPropertyName("data")] T? Data);
    private record QuestionListData(LeetCodeQuestionListResult? QuestionList);
    private record LeetCodeQuestionListResult(int TotalNum, List<LeetCodeQuestionSummary> Data);
    private record QuestionContentData(LeetCodeQuestionContent? Question);
}
