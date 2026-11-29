using System.Text.Json;
using System.Text.Json.Serialization;
using LeetCodeCoach.Application.Interfaces;
using LeetCodeCoach.Application.Models;
using LeetCodeCoach.Application.Recommendation;
using LeetCodeCoach.Domain.Enums;
using Microsoft.Extensions.AI;

namespace LeetCodeCoach.Infrastructure.LLM;

/// <summary>
/// Extracts structured intent from a natural-language practice request. Depends only on
/// Microsoft.Extensions.AI's provider-agnostic IChatClient - swapping to a different provider
/// later is a DI registration change in Program.cs, not a change to this class. The prompt
/// constrains "patterns" to the app's fixed vocabulary so the model can't invent an unsupported
/// category; any pattern name outside that list in the model's response is discarded.
/// </summary>
public class OpenAiProblemUnderstandingService : IProblemUnderstandingService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IChatClient _chatClient;

    public OpenAiProblemUnderstandingService(IChatClient chatClient)
    {
        _chatClient = chatClient;
    }

    public async Task<ProblemIntent> AnalyzeAsync(string userInput, CancellationToken cancellationToken = default)
    {
        var systemPrompt =
            "You extract structured search intent from a LeetCode practice request. Respond with ONLY a JSON " +
            "object matching this shape: " +
            "{\"patterns\": string[], \"keywords\": string[], \"excludeKeywords\": string[], \"difficulty\": string|null}. " +
            "\"patterns\" must contain only values from this exact list, and only ones clearly implied by the request: " +
            $"[{string.Join(", ", SupportedPatterns.All.Select(p => $"\"{p}\""))}]. " +
            "\"keywords\" are short words/phrases describing the specific variant of problem wanted (e.g. \"count\", " +
            "\"subarray\"). \"excludeKeywords\" are words/phrases describing what the user explicitly does NOT want " +
            "(e.g. if they say \"counting subarrays instead of length\", excludeKeywords should include \"length\"). " +
            "\"difficulty\" must be exactly \"Easy\", \"Medium\", \"Hard\", or null if not implied. " +
            "If no pattern is clearly implied, return an empty patterns array. Do not include any text outside the JSON object.";

        var messages = new List<ChatMessage>
        {
            new(ChatRole.System, systemPrompt),
            new(ChatRole.User, userInput)
        };

        var options = new ChatOptions { ResponseFormat = ChatResponseFormat.Json };

        var response = await _chatClient.GetResponseAsync(messages, options, cancellationToken);
        var parsed = JsonSerializer.Deserialize<RawIntent>(response.Text, JsonOptions)
            ?? throw new InvalidOperationException("Model returned no parseable intent.");

        var validPatterns = (parsed.Patterns ?? [])
            .Where(p => SupportedPatterns.All.Contains(p, StringComparer.OrdinalIgnoreCase))
            .ToList();

        Difficulty? difficulty = null;
        if (!string.IsNullOrWhiteSpace(parsed.Difficulty) &&
            Enum.TryParse<Difficulty>(parsed.Difficulty, ignoreCase: true, out var parsedDifficulty))
        {
            difficulty = parsedDifficulty;
        }

        return new ProblemIntent(
            validPatterns,
            parsed.Keywords ?? [],
            parsed.ExcludeKeywords ?? [],
            difficulty);
    }

    private record RawIntent(
        [property: JsonPropertyName("patterns")] List<string>? Patterns,
        [property: JsonPropertyName("keywords")] List<string>? Keywords,
        [property: JsonPropertyName("excludeKeywords")] List<string>? ExcludeKeywords,
        [property: JsonPropertyName("difficulty")] string? Difficulty);
}
