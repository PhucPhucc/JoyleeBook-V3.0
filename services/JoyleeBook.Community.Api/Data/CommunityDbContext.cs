using Microsoft.EntityFrameworkCore;
using JoyleeBook.Community.Api.Entities;

namespace JoyleeBook.Community.Api.Data;

public sealed class CommunityDbContext : DbContext
{
    public CommunityDbContext(DbContextOptions<CommunityDbContext> options) : base(options)
    {
    }
    // Mỗi DbSet tương ứng 1 bảng trong CommunityDb
    public DbSet<Rating> Ratings => Set<Rating>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<CommentReport> CommentReports => Set<CommentReport>();

    public DbSet<ContentReport> ContentReports => Set<ContentReport>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ContentReport>(entity =>
        {
            entity.ToTable("ContentReports");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Reason).IsRequired().HasMaxLength(500);
            // Không giới hạn theo UI: tiêu đề thuộc service sở hữu, snapshot giữ nguyên.
            entity.Property(r => r.TargetTitleSnapshot).IsRequired();
            entity.Property(r => r.ModeratorNote).HasMaxLength(500);
            entity.HasIndex(r => new { r.TargetType, r.TargetId, r.ReporterUserId }).IsUnique();
            entity.HasIndex(r => new { r.TargetType, r.Status, r.CreatedAt, r.Id });
            entity.HasIndex(r => new { r.Status, r.CreatedAt, r.Id });
        });

        // Cấu hình bảng Ratings
        modelBuilder.Entity<Rating>(entity =>
        {
            entity.ToTable("Ratings");
            entity.HasKey(r => r.Id);

            entity.Property(r => r.Score)
                .IsRequired();

            entity.Property(r => r.SeriesId)
                .IsRequired();

            entity.Property(r => r.UserId)
                .IsRequired();

            entity.Property(r => r.CreatedAt)
                .IsRequired();

            entity.Property(r => r.UpdatedAt)
                .IsRequired();

            // Unique: mỗi user chỉ đánh giá 1 lần trên 1 truyện
            entity.HasIndex(r => new { r.SeriesId, r.UserId })
                .IsUnique()
                .HasDatabaseName("IX_Ratings_SeriesId_UserId");

            // Index để tính thống kê theo truyện nhanh
            entity.HasIndex(r => r.SeriesId)
                .HasDatabaseName("IX_Ratings_SeriesId");
        });

        // Cấu hình bảng Comments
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

            entity.Property(c => c.IsHidden)
                .IsRequired()
                .HasDefaultValue(false);

            // Index cho truy vấn bình luận theo chương, sắp xếp theo thời gian
            entity.HasIndex(c => new { c.ChapterId, c.CreatedAt })
                .HasDatabaseName("IX_Comments_ChapterId_CreatedAt");

            // Index cho truy vấn bình luận theo cả bộ truyện
            entity.HasIndex(c => new { c.SeriesId, c.CreatedAt })
                .HasDatabaseName("IX_Comments_SeriesId_CreatedAt");
        });

        // Cấu hình bảng CommentReports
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

            entity.Property(r => r.ModeratorNote)
                .HasMaxLength(500);

            // Khóa ngoại tới Comments; xóa bình luận => tự xóa các báo cáo của nó (Cascade)
            entity.HasOne(r => r.Comment)
                .WithMany(c => c.Reports)
                .HasForeignKey(r => r.CommentId)
                .OnDelete(DeleteBehavior.Cascade);

            // Unique: mỗi user chỉ báo cáo 1 bình luận 1 lần
            entity.HasIndex(r => new { r.CommentId, r.ReporterUserId })
                .IsUnique()
                .HasDatabaseName("IX_CommentReports_CommentId_ReporterUserId");

            // Index để kiểm duyệt viên lọc báo cáo theo trạng thái
            entity.HasIndex(r => new { r.Status, r.CreatedAt })
                .HasDatabaseName("IX_CommentReports_Status_CreatedAt");
        });
    }
}
