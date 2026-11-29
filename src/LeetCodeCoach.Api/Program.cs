using LeetCodeCoach.Application.Interfaces;
using LeetCodeCoach.Application.Recommendation;
using LeetCodeCoach.Application.Services;
using LeetCodeCoach.Infrastructure.Database;
using LeetCodeCoach.Infrastructure.ExternalServices;
using LeetCodeCoach.Infrastructure.LLM;
using LeetCodeCoach.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using OpenAI.Chat;

// ContentRootPath defaults to Directory.GetCurrentDirectory(), but the Service Control Manager
// launches services with a working directory of C:\Windows\System32 - without this, wwwroot and
// other content-root-relative lookups silently resolve to the wrong place under a Windows
// Service (this bit us: the service crash-looped with no useful event log entry until this was
// pinned to the executable's actual directory).
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
});

// Lets this run as a real Windows Service (via sc.exe/New-Service) in addition to a normal
// console app - no-op when launched interactively (e.g. `dotnet run`), but under the Service
// Control Manager this switches logging to the Windows Event Log and reports start/stop status
// back to SCM correctly.
builder.Host.UseWindowsService();

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Anchored to the executable's own directory rather than a bare relative path: a Windows
// Service's working directory defaults to System32, not the app folder, so a relative SQLite
// path would silently try to read/write the database there instead of next to the app.
// Overridable via Database:Path (env var Database__Path) so a container can keep the file on a
// mounted volume instead of inside its own disposable filesystem.
var dbPath = builder.Configuration["Database:Path"] ?? Path.Combine(AppContext.BaseDirectory, "leetcodecoach.db");
builder.Services.AddDbContext<LeetCodeCoachDbContext>(options =>
    options.UseSqlite($"Data Source={dbPath}"));

builder.Services.AddScoped<IProblemRepository, EfProblemRepository>();
builder.Services.AddScoped<IPracticeHistoryRepository, EfPracticeHistoryRepository>();
builder.Services.AddScoped<IPracticeHistoryService, PracticeHistoryService>();
builder.Services.AddScoped<IProblemSnoozeRepository, EfProblemSnoozeRepository>();
builder.Services.AddScoped<IProblemSnoozeService, ProblemSnoozeService>();

builder.Services.AddScoped<IRecommendationScorer, PatternMatchScorer>();
builder.Services.AddScoped<IRecommendationScorer, DifficultyMatchScorer>();
builder.Services.AddScoped<IRecommendationScorer, PatternWeaknessScorer>();
builder.Services.AddScoped<IRecommendationScorer, RecencyScorer>();
builder.Services.AddScoped<IRecommendationScorer, FailureHistoryScorer>();
builder.Services.AddScoped<IRecommendationScorer, DifficultyProgressionScorer>();
builder.Services.AddScoped<IRecommendationScorer, KeywordRelevanceScorer>();

// IChatClient is provider-agnostic (Microsoft.Extensions.AI) - only this one registration
// knows it's backed by OpenAI. A missing/invalid OPENAI_API_KEY does NOT fail here; the
// ChatClient only errors when actually called, which OpenAiProblemUnderstandingService's
// caller already catches and falls back from gracefully. This registration itself is
// resolved eagerly (constructor-injected into that service, built for every recommendation
// request, not only ones with `input`), and ChatClient's own constructor throws immediately
// on an empty string - so an unset key falls back to a placeholder here, deferring the
// failure to the actual API call as intended.
builder.Services.AddSingleton<IChatClient>(_ =>
{
    var apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY");
    return new ChatClient("gpt-4o-mini", string.IsNullOrEmpty(apiKey) ? "unset" : apiKey).AsIChatClient();
});
builder.Services.AddScoped<IProblemUnderstandingService, OpenAiProblemUnderstandingService>();

builder.Services.AddHttpClient<LeetCodeGraphQlClient>(client =>
    client.BaseAddress = new Uri("https://leetcode.com/"));
builder.Services.AddScoped<ILiveProblemSearchService, LeetCodeLiveProblemSearchService>();

builder.Services.AddScoped<IProblemRecommendationService, ProblemRecommendationService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<LeetCodeCoachDbContext>();
    dbContext.Database.EnsureCreated();
    await SchemaUpgrader.EnsureSnoozeTableAsync(dbContext);

    var seedFilePath = Path.Combine(AppContext.BaseDirectory, "Data", "problems.seed.json");
    await ProblemSeeder.SeedAsync(dbContext, seedFilePath);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseDefaultFiles();
// Without an explicit Cache-Control, browsers apply their own heuristic caching to the UI's
// static files and can keep serving a stale app.js/index.html after a redeploy until a hard
// refresh - "no-cache" doesn't disable caching, it just makes the browser revalidate with the
// server (a cheap 304 when unchanged) instead of trusting a local guess about freshness.
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx => ctx.Context.Response.Headers.CacheControl = "no-cache"
});

app.UseAuthorization();

app.MapControllers();

app.Run();
