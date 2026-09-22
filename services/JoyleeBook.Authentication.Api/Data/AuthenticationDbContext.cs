using Microsoft.EntityFrameworkCore;
using JoyleeBook.Authentication.Api.Entities;

namespace JoyleeBook.Authentication.Api.Data;
public sealed class AuthenticationDbContext(DbContextOptions<AuthenticationDbContext> options) : DbContext(options)
{
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var user = modelBuilder.Entity<UserAccount>();
        user.ToTable("UserAccounts");
        user.HasKey(account => account.Id);
        user.Property(account => account.Username).HasMaxLength(64).IsRequired();
        user.Property(account => account.NormalizedUsername).HasMaxLength(64).IsRequired();
        user.Property(account => account.PasswordHash).HasMaxLength(512).IsRequired();
        user.Property(account => account.Role).HasMaxLength(64).IsRequired();
        user.HasIndex(account => account.NormalizedUsername).IsUnique();
    }
}

