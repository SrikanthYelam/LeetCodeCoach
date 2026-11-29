using Microsoft.EntityFrameworkCore;

namespace LeetCodeCoach.Infrastructure.Database;

/// <summary>
/// EnsureCreated() only builds the schema when the database file doesn't exist yet - it never
/// adds a table to one that does. Now that the database holds real practice history it can't
/// just be deleted and recreated, so tables added after the first release are created here,
/// idempotently. (EF migrations are the proper long-term answer; for a single-user local tool
/// this is the smaller step.)
/// </summary>
public static class SchemaUpgrader
{
    public static Task EnsureSnoozeTableAsync(LeetCodeCoachDbContext dbContext, CancellationToken cancellationToken = default)
        => dbContext.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS "ProblemSnoozes" (
                "ProblemId" INTEGER NOT NULL CONSTRAINT "PK_ProblemSnoozes" PRIMARY KEY,
                "SnoozedAtUtc" TEXT NOT NULL,
                "RemindAtUtc" TEXT NOT NULL,
                CONSTRAINT "FK_ProblemSnoozes_Problems_ProblemId" FOREIGN KEY ("ProblemId") REFERENCES "Problems" ("Id") ON DELETE CASCADE
            );
            """, cancellationToken);
}
