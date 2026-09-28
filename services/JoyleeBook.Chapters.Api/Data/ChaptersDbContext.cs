using Microsoft.EntityFrameworkCore;
namespace JoyleeBook.Chapters.Api.Data;

public class ChaptersDbContext : DbContext
{
    public ChaptersDbContext(DbContextOptions<ChaptersDbContext> options) : base(options) { }
    public DbSet<JoyleeBook.Chapters.Api.Entities.Chapters> Chapters => Set<JoyleeBook.Chapters.Api.Entities.Chapters>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Cấu hình Chapters
        modelBuilder.Entity<JoyleeBook.Chapters.Api.Entities.Chapters>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.SeriesId).IsRequired();
            entity.Property(e => e.Order).IsRequired();
            entity.Property(e => e.Title).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Content).HasMaxLength(5000).IsRequired();
            entity.Property(e => e.Status).IsRequired();

            entity.Property(e => e.IsPublish).IsRequired();
            entity.Property(e => e.IsDeleted).IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.UpdatedAt).IsRequired();
        });
    }

}
