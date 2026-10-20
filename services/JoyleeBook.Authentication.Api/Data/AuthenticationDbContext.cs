using Microsoft.EntityFrameworkCore;
using JoyleeBook.Authentication.Api.Constants;
using JoyleeBook.Authentication.Api.Entities;

namespace JoyleeBook.Authentication.Api.Data;

public sealed class AuthenticationDbContext(DbContextOptions<AuthenticationDbContext> options) : DbContext(options)
{
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
    public DbSet<RevokedAccessToken> RevokedAccessTokens => Set<RevokedAccessToken>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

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
        user.Property(account => account.Email).HasMaxLength(256);
        user.Property(account => account.GoogleSubject).HasMaxLength(255);
        user.Property(account => account.AuthorTermsVersion).HasMaxLength(32);
        user.HasIndex(account => account.NormalizedUsername).IsUnique();
        user.HasIndex(account => account.GoogleSubject)
            .IsUnique()
            .HasFilter("[GoogleSubject] IS NOT NULL");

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

        var resetToken = modelBuilder.Entity<PasswordResetToken>();
        resetToken.ToTable("PasswordResetTokens");
        resetToken.HasKey(t => t.Id);

        resetToken.Property(t => t.TokenHash)
            .HasMaxLength(128)
            .IsRequired();

        // Đánh index để tra cứu token nhanh khi validate link                                      
        resetToken.HasIndex(t => t.TokenHash);
        resetToken.HasIndex(t => t.UserId);
        resetToken.HasIndex(t => t.ExpiresAtUtc);

        // Khóa ngoại liên kết với UserAccount                                                      
        resetToken.HasOne<UserAccount>()
            .WithMany()
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        var refreshToken = modelBuilder.Entity<RefreshToken>();
        refreshToken.ToTable("RefreshTokens");
        refreshToken.HasKey(token => token.Id);
        refreshToken.Property(token => token.TokenHash).HasMaxLength(64).IsRequired();
        refreshToken.HasIndex(token => token.TokenHash).IsUnique();
        refreshToken.HasIndex(token => token.SessionId);
        refreshToken.HasOne(token => token.UserAccount)
            .WithMany()
            .HasForeignKey(token => token.UserAccountId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

