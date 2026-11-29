using System.Text.Json;
using LeetCodeCoach.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace LeetCodeCoach.Infrastructure.Database;

public class LeetCodeCoachDbContext : DbContext
{
    public LeetCodeCoachDbContext(DbContextOptions<LeetCodeCoachDbContext> options) : base(options)
    {
    }

    public DbSet<Problem> Problems => Set<Problem>();
    public DbSet<PracticeAttempt> PracticeAttempts => Set<PracticeAttempt>();
    public DbSet<ProblemSnooze> ProblemSnoozes => Set<ProblemSnooze>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var patternsComparer = new ValueComparer<List<string>>(
            (a, b) => a!.SequenceEqual(b!),
            a => a.Aggregate(0, (hash, s) => HashCode.Combine(hash, s.GetHashCode())),
            a => a.ToList());

        modelBuilder.Entity<Problem>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Id).ValueGeneratedNever();
            entity.Property(p => p.Title).IsRequired();
            entity.Property(p => p.Slug).IsRequired();
            entity.Property(p => p.Url).IsRequired();
            entity.Property(p => p.Difficulty).HasConversion<string>();

            entity.Property(p => p.Patterns)
                .HasConversion(
                    v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                    v => JsonSerializer.Deserialize<List<string>>(v, (JsonSerializerOptions?)null) ?? new List<string>())
                .Metadata.SetValueComparer(patternsComparer);
        });

        // Keep in sync with SchemaUpgrader.EnsureSnoozeTableAsync, which creates this same table
        // on databases that already existed before it was added.
        modelBuilder.Entity<ProblemSnooze>(entity =>
        {
            entity.HasKey(s => s.ProblemId);
            entity.Property(s => s.ProblemId).ValueGeneratedNever();
            entity.HasOne<Problem>()
                .WithMany()
                .HasForeignKey(s => s.ProblemId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PracticeAttempt>(entity =>
        {
            entity.HasKey(a => a.Id);
            entity.Property(a => a.AttemptedAtUtc).IsRequired();
            entity.HasOne(a => a.Problem)
                .WithMany()
                .HasForeignKey(a => a.ProblemId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
