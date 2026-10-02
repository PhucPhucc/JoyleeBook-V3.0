using Microsoft.EntityFrameworkCore;
using JoyleeBook.Community.Api.Entities;

namespace JoyleeBook.Community.Api.Data;

public sealed class CommunityDbContext(DbContextOptions<CommunityDbContext> options) : DbContext(options)
{
    public DbSet<Rating> Ratings => Set<Rating>();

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
    }
}
