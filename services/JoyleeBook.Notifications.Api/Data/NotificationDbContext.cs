using JoyleeBook.Notifications.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace JoyleeBook.Notifications.Api.Data;

public sealed class NotificationDbContext : DbContext
{
    public NotificationDbContext(DbContextOptions<NotificationDbContext> options) : base(options)
    {
    }
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var notification = modelBuilder.Entity<Notification>();

        notification.ToTable("Notifications");
        notification.HasKey(n => n.Id);
        notification.Property(n => n.Id).ValueGeneratedNever();
        notification.Property(n => n.UserId).IsRequired();
        notification.Property(n => n.Type).HasConversion<int>();
        notification.Property(n => n.Title).IsRequired().HasMaxLength(200);
        notification.Property(n => n.Message).IsRequired().HasMaxLength(1000);
        notification.Property(n => n.Url).HasMaxLength(500);
        notification.Property(n => n.ReadAt).HasColumnType("datetime2");
        notification.Property(n => n.CreatedAt).HasColumnType("datetime2");
        notification.Property(n => n.UpdatedAt).HasColumnType("datetime2");
        notification.HasIndex(n => new { n.UserId, n.CreatedAt });
    }
}
