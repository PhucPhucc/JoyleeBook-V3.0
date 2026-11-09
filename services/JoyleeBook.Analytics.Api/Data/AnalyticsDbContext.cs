using JoyleeBook.Analytics.Api.Common;
using JoyleeBook.Analytics.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace JoyleeBook.Analytics.Api.Data;

public sealed class AnalyticsDbContext : DbContext
{
    public AnalyticsDbContext(DbContextOptions<AnalyticsDbContext> options) : base(options)
    {
    }
    public DbSet<InteractionEvent> InteractionEvents => Set<InteractionEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var interaction = modelBuilder.Entity<InteractionEvent>();

        interaction.ToTable("InteractionEvents");
        interaction.HasKey(e => e.Id);
        interaction.Property(e => e.Id).ValueGeneratedNever();
        interaction.Property(e => e.Type).HasConversion<int>();
        interaction.Property(e => e.Target).HasMaxLength(InteractionTarget.MaxLength).IsRequired();
        interaction.Property(e => e.OccurredAtUtc).HasColumnType("datetime2");
        interaction.Property(e => e.RecordedAtUtc).HasColumnType("datetime2");
        // Báo cáo Admin luôn lọc theo khoảng thời gian rồi gom theo loại, đối tượng hoặc Series.
        interaction.HasIndex(e => new { e.OccurredAtUtc, e.Type });
        interaction.HasIndex(e => new { e.Type, e.SeriesId, e.OccurredAtUtc });
    }
}
