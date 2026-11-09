using Microsoft.EntityFrameworkCore;

namespace JoyleeBook.Library.Api.Data;

public sealed class LibraryDbContext : DbContext
{
    public LibraryDbContext(DbContextOptions<LibraryDbContext> options) : base(options)
    {
    }
    public DbSet<Entities.Library> Libraries => Set<Entities.Library>();
    public DbSet<Entities.CompletedChapter> CompletedChapters => Set<Entities.CompletedChapter>();
    public DbSet<Entities.Bookmark> Bookmarks => Set<Entities.Bookmark>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var library = modelBuilder.Entity<Entities.Library>();

        library.ToTable("Libraries");
        library.HasKey(l => l.Id);
        library.Property(l => l.Id).ValueGeneratedNever();
        library.Property(l => l.UserId).IsRequired();
        library.Property(l => l.SeriesId).IsRequired();
        library.Property(l => l.ChapterId).IsRequired();
        library.Property(l => l.ChapterSortOrder).IsRequired();
        library.Property(l => l.ScrollPercentage).IsRequired();
        library.Property(l => l.IsCompleted).IsRequired();
        library.Property(l => l.LastReadAt).IsRequired();

        library.HasIndex(l => new { l.UserId, l.SeriesId }).IsUnique();

        var completedChapter = modelBuilder.Entity<Entities.CompletedChapter>();

        completedChapter.ToTable("CompletedChapters");
        completedChapter.HasKey(c => c.Id);
        completedChapter.Property(c => c.Id).ValueGeneratedNever();
        completedChapter.Property(c => c.UserId).IsRequired();
        completedChapter.Property(c => c.SeriesId).IsRequired();
        completedChapter.Property(c => c.ChapterId).IsRequired();
        completedChapter.Property(c => c.ChapterSortOrder).IsRequired();
        completedChapter.Property(c => c.CompletedAt).IsRequired();

        completedChapter.HasIndex(c => new { c.UserId, c.ChapterId }).IsUnique();
        completedChapter.HasIndex(c => new { c.UserId, c.SeriesId, c.ChapterSortOrder });

        var bookmark = modelBuilder.Entity<Entities.Bookmark>();

        bookmark.ToTable("Bookmarks");
        bookmark.HasKey(b => b.Id);
        bookmark.Property(b => b.Id).ValueGeneratedNever();
        bookmark.Property(b => b.UserId).IsRequired();
        bookmark.Property(b => b.SeriesId).IsRequired();
        bookmark.Property(b => b.CreatedAt).IsRequired();

        bookmark.HasIndex(b => new { b.UserId, b.SeriesId }).IsUnique();
        bookmark.HasIndex(b => new { b.UserId, b.CreatedAt });
    }
}
