using Microsoft.EntityFrameworkCore;
using JoyleeBook.Community.Api.Entities;

namespace JoyleeBook.Community.Api.Data;

public sealed class CommunityDbContext(DbContextOptions<CommunityDbContext> options) : DbContext(options)
{
    public DbSet<Rating> Ratings => Set<Rating>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<CommentReport> CommentReports => Set<CommentReport>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Rating>(entity =>
        {
            entity.ToTable("Ratings");
            entity.HasKey(r => r.Id);

            entity.Property(r => r.Score)
                .IsRequired();

            entity.Property(r => r.StoryId)
                .IsRequired();

            entity.Property(r => r.UserId)
                .IsRequired();

            entity.Property(r => r.CreatedAt)
                .IsRequired();

            entity.Property(r => r.UpdatedAt)
                .IsRequired();

            entity.HasIndex(r => new { r.StoryId, r.UserId })
                .IsUnique()
                .HasDatabaseName("IX_Ratings_StoryId_UserId");

            entity.HasIndex(r => r.StoryId)
                .HasDatabaseName("IX_Ratings_StoryId");
        });

        modelBuilder.Entity<Comment>(entity =>
        {
            entity.ToTable("Comments");
            entity.HasKey(c => c.Id);

            entity.Property(c => c.ChapterId)
                .IsRequired();

            entity.Property(c => c.UserId)
                .IsRequired();

            entity.Property(c => c.Username)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(c => c.Content)
                .IsRequired()
                .HasMaxLength(1000);

            entity.Property(c => c.CreatedAt)
                .IsRequired();

            entity.Property(c => c.UpdatedAt)
                .IsRequired();

            entity.HasIndex(c => new { c.ChapterId, c.CreatedAt })
                .HasDatabaseName("IX_Comments_ChapterId_CreatedAt");

            entity.HasIndex(c => new { c.SeriesId, c.CreatedAt })
                .HasDatabaseName("IX_Comments_SeriesId_CreatedAt");
        });

        modelBuilder.Entity<CommentReport>(entity =>
        {
            entity.ToTable("CommentReports");
            entity.HasKey(r => r.Id);

            entity.Property(r => r.ReporterUserId)
                .IsRequired();

            entity.Property(r => r.Reason)
                .IsRequired()
                .HasMaxLength(500);

            entity.Property(r => r.Status)
                .IsRequired();

            entity.Property(r => r.CreatedAt)
                .IsRequired();

            entity.HasOne(r => r.Comment)
                .WithMany(c => c.Reports)
                .HasForeignKey(r => r.CommentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(r => new { r.CommentId, r.ReporterUserId })
                .IsUnique()
                .HasDatabaseName("IX_CommentReports_CommentId_ReporterUserId");

            entity.HasIndex(r => new { r.Status, r.CreatedAt })
                .HasDatabaseName("IX_CommentReports_Status_CreatedAt");
        });
    }
}
