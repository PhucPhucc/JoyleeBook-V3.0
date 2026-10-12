using JoyleeBook.UserService.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace JoyleeBook.UserService.Api.Data;

public sealed class UserDbContext(DbContextOptions<UserDbContext> options) : DbContext(options)
{
    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var profile = modelBuilder.Entity<UserProfile>();

        profile.ToTable("UserProfiles");
        profile.HasKey(p => p.UserId);
        profile.Property(p => p.UserId).ValueGeneratedNever();
        profile.Property(p => p.DisplayName).HasMaxLength(64);
        profile.Property(p => p.Bio).HasMaxLength(500);
        profile.Property(p => p.AvatarUrl).HasMaxLength(500);
        profile.Property(p => p.Email).HasMaxLength(256);
    }
}
