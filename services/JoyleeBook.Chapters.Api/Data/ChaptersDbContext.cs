using JoyleeBook.Chapters.Api.Entities;
using Microsoft.EntityFrameworkCore;
namespace JoyleeBook.Chapters.Api.Data;

public sealed class ChaptersDbContext : DbContext
{
    public ChaptersDbContext(DbContextOptions<ChaptersDbContext> options) : base(options)
    {
    }
    public DbSet<Chapter> Chapters => Set<Chapter>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var chapter = modelBuilder.Entity<Chapter>();

        chapter.ToTable("Chapters");
        chapter.HasKey(c => c.Id);
        chapter.Property(c => c.Id).ValueGeneratedNever();
        chapter.Property(c => c.Content).IsRequired();
        chapter.Property(c => c.Title).IsRequired().HasMaxLength(200);
        chapter.Property(c => c.RejectionReason).HasMaxLength(1000);

        chapter.HasIndex(c => new { c.SeriesId, c.SortOrder })
        .HasFilter("[DeletedAt] IS NULL AND [PublishedAt] IS NOT NULL")
        .HasDatabaseName("IX_Chapters_SeriesId_SortOrder_Published");
    }
}

