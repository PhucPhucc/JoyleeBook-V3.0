using Joyleebook.SeriesService.Api.Entities;
using Microsoft.EntityFrameworkCore;
namespace JoyleeBook.SeriesService.Api.Data;

public class SeriesDbContext : DbContext
{
    public SeriesDbContext(DbContextOptions<SeriesDbContext> options) : base(options) { }

    public DbSet<Series> Series => Set<Series>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Cấu hình Series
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
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.UpdatedAt).IsRequired();
        });
    }
}
