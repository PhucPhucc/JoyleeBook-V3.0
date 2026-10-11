using Microsoft.EntityFrameworkCore;
using JoyleeBook.Authentication.Api.Authorization;
using JoyleeBook.Authentication.Api.Entities;

namespace JoyleeBook.Authentication.Api.Data;
public sealed class AuthenticationDbContext(DbContextOptions<AuthenticationDbContext> options) : DbContext(options)
{
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
    public DbSet<RevokedAccessToken> RevokedAccessTokens => Set<RevokedAccessToken>();
    public DbSet<AuthorApplication> AuthorApplications => Set<AuthorApplication>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var user = modelBuilder.Entity<UserAccount>();
        user.ToTable("UserAccounts", table => table.HasCheckConstraint(
            "CK_UserAccounts_Role",
            $"[Role] IN (N'{UserRoles.Admin}', N'{UserRoles.Censor}', N'{UserRoles.Author}', N'{UserRoles.Reader}')"));
        user.HasKey(account => account.Id);
        user.Property(account => account.Username).HasMaxLength(64).IsRequired();
        user.Property(account => account.NormalizedUsername).HasMaxLength(64).IsRequired();
        user.Property(account => account.PasswordHash).HasMaxLength(512).IsRequired();
        user.Property(account => account.Role).HasMaxLength(64).IsRequired();
        user.Property(account => account.DisplayName).HasMaxLength(64);
        user.Property(account => account.Bio).HasMaxLength(500);
        user.Property(account => account.AvatarUrl).HasMaxLength(500);
        user.Property(account => account.Email).HasMaxLength(256);
        user.HasIndex(account => account.NormalizedUsername).IsUnique();

        var application = modelBuilder.Entity<AuthorApplication>();
        application.ToTable("AuthorApplications", table => table.HasCheckConstraint(
            "CK_AuthorApplications_Status",
            $"[Status] IN (N'{AuthorApplicationStatuses.Pending}', N'{AuthorApplicationStatuses.Approved}', N'{AuthorApplicationStatuses.Rejected}')"));
        application.HasKey(item => item.Id);
        application.Property(item => item.Message).HasMaxLength(500);
        // Concurrency token: a review only succeeds while the row still has the status that was read.
        application.Property(item => item.Status).HasMaxLength(32).IsRequired().IsConcurrencyToken();
        application.Property(item => item.ReviewNote).HasMaxLength(500);
        application.HasIndex(item => new { item.Status, item.SubmittedAtUtc });
        // Each account may only have one application waiting for review.
        application.HasIndex(item => item.UserAccountId)
            .IsUnique()
            .HasFilter($"[Status] = N'{AuthorApplicationStatuses.Pending}'")
            .HasDatabaseName("IX_AuthorApplications_UserAccountId_Pending");
        application.HasIndex(item => new { item.UserAccountId, item.SubmittedAtUtc });
        application.HasOne(item => item.UserAccount)
            .WithMany()
            .HasForeignKey(item => item.UserAccountId)
            .OnDelete(DeleteBehavior.Cascade);

        var revokedToken = modelBuilder.Entity<RevokedAccessToken>();
        revokedToken.ToTable("RevokedAccessTokens");
        revokedToken.HasKey(token => token.Id);
        revokedToken.Property(token => token.JwtId).HasMaxLength(64).IsRequired();
        revokedToken.HasIndex(token => token.JwtId).IsUnique();
        revokedToken.HasIndex(token => token.ExpiresAtUtc);
        revokedToken.HasOne(token => token.UserAccount)
            .WithMany()
            .HasForeignKey(token => token.UserAccountId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

