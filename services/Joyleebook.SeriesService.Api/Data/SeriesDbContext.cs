using System.Xml.Linq;
using Joyleebook.SeriesService.Api.Entities;
using JoyleeBook.SeriesService.Api.Entities;
using Microsoft.EntityFrameworkCore;
namespace JoyleeBook.SeriesService.Api.Data;

public class SeriesDbContext : DbContext
{
    public SeriesDbContext(DbContextOptions<SeriesDbContext> options) : base(options) { }

    public DbSet<Series> Series => Set<Series>();
    public DbSet<Genre> Genres => Set<Genre>();
    public DbSet<SeriesGenre> SeriesGenres => Set<SeriesGenre>();
    public DbSet<SeriesVectorSyncJob> SeriesVectorSyncJobs => Set<SeriesVectorSyncJob>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Cáº¥u hÃ¬nh Series
        modelBuilder.Entity<Series>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.AuthorId).IsRequired();

            entity.Property(e => e.Title).HasMaxLength(250).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.CoverImageUrl).HasMaxLength(500).IsRequired();
            entity.Property(e => e.Status).IsRequired();

            entity.Property(e => e.IsPublish).IsRequired();
            entity.Property(e => e.IsDeleted).IsRequired();
            entity.Property(e => e.IsLocked).IsRequired().HasDefaultValue(false);
            entity.Property(e => e.LockedReason).HasMaxLength(500);
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.UpdatedAt).IsRequired();
            entity.Ignore(e => e.Genres);
        });

        // Cáº¥u hÃ¬nh Genre
        modelBuilder.Entity<Genre>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(100).IsRequired();
            entity.HasIndex(e => e.Name)
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.IsDeleted).IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.UpdatedAt).IsRequired();
        });

        // Cau hinh SeriesGenre
        modelBuilder.Entity<SeriesGenre>(entity =>
        {
            entity.HasKey(sg => new { sg.SeriesId, sg.GenreId });

            entity.HasOne(sg => sg.Series)
                .WithMany(s => s.SeriesGenres)
                .HasForeignKey(sg => sg.SeriesId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(sg => sg.Genre)
                .WithMany(s => s.SeriesGenres)
                .HasForeignKey(sg => sg.GenreId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Cáº¥u hÃ¬nh hÃ ng Ä‘á»£i Ä‘á»“ng bá»™ Vector DB cho Series (US-63)
        modelBuilder.Entity<SeriesVectorSyncJob>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.SeriesId).IsRequired();
            entity.HasIndex(e => e.SeriesId).IsUnique();
            entity.HasIndex(e => new { e.Status, e.NextRetryAtUtc });

            entity.Property(e => e.Operation).IsRequired();
            entity.Property(e => e.Status).IsRequired();
            entity.Property(e => e.AttemptCount).IsRequired();
            entity.Property(e => e.NextRetryAtUtc).IsRequired();
            entity.Property(e => e.ContentHash).HasMaxLength(128);
            entity.Property(e => e.LastError).HasMaxLength(1000);
            entity.Property(e => e.CreatedAtUtc).IsRequired();
            entity.Property(e => e.UpdatedAtUtc).IsRequired();
        });
    }
}
