using System.Text.Json;
using System.Text.Json.Serialization;
using LeetCodeCoach.Domain.Entities;
using LeetCodeCoach.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace LeetCodeCoach.Infrastructure.Database;

public static class ProblemSeeder
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static async Task SeedAsync(LeetCodeCoachDbContext dbContext, string seedFilePath, CancellationToken cancellationToken = default)
    {
        if (await dbContext.Problems.AnyAsync(cancellationToken))
        {
            return;
        }

        var json = await File.ReadAllTextAsync(seedFilePath, cancellationToken);
        var seedRecords = JsonSerializer.Deserialize<List<ProblemSeedRecord>>(json, JsonOptions)
            ?? throw new InvalidOperationException($"Problem seed file '{seedFilePath}' contained no data.");

        var problems = seedRecords.Select(r => new Problem
        {
            Id = r.Id,
            Title = r.Title,
            Slug = r.Slug,
            Difficulty = r.Difficulty,
            Url = LeetCodeUrlBuilder.Build(r.Slug),
            Patterns = r.Patterns,
            Description = r.Description
        });

        await dbContext.Problems.AddRangeAsync(problems, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private record ProblemSeedRecord(int Id, string Title, string Slug, Difficulty Difficulty, List<string> Patterns, string? Description);
}
