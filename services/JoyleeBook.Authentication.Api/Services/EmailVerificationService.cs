using System.Security.Cryptography;
using System.Text;
using JoyleeBook.Authentication.Api.Data;
using JoyleeBook.Authentication.Api.Entities;
using JoyleeBook.Authentication.Api.Services.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace JoyleeBook.Authentication.Api.Services;

public sealed class EmailVerificationService(
    AuthenticationDbContext database,
    IEmailService emailService,
    IConfiguration configuration,
    TimeProvider timeProvider,
    ILogger<EmailVerificationService> logger) : IEmailVerificationService
{
    private static readonly TimeSpan TokenLifetime = TimeSpan.FromMinutes(30);
    // Chống spam hộp thư: gửi lại cùng địa chỉ cách nhau tối thiểu 60 giây, tối đa 5 yêu cầu mỗi giờ.
    private static readonly TimeSpan ResendCooldown = TimeSpan.FromSeconds(60);
    private const int MaxRequestsPerHour = 5;

    public async Task<string?> GetPendingEmailAsync(Guid userId, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        return await database.EmailVerificationTokens
            .AsNoTracking()
            .Where(t => t.UserId == userId && t.UsedAtUtc == null && t.ExpiresAtUtc > now)
            .OrderByDescending(t => t.CreatedAtUtc)
            .Select(t => t.NewEmail)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<EmailChangeRequestError> RequestChangeAsync(
        UserAccount account,
        string newEmail,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var hourAgo = now.AddHours(-1);
        var recent = await database.EmailVerificationTokens
            .AsNoTracking()
            .Where(t => t.UserId == account.Id && t.CreatedAtUtc > hourAgo)
            .Select(t => new { t.NewEmail, t.CreatedAtUtc })
            .ToListAsync(cancellationToken);
        if (recent.Count >= MaxRequestsPerHour
            || recent.Any(t => t.CreatedAtUtc > now - ResendCooldown
                && string.Equals(t.NewEmail, newEmail, StringComparison.OrdinalIgnoreCase)))
        {
            return EmailChangeRequestError.TooManyRequests;
        }

        var rawToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        var token = new EmailVerificationToken
        {
            Id = Guid.NewGuid(),
            UserId = account.Id,
            NewEmail = newEmail,
            TokenHash = HashToken(rawToken),
            CreatedAtUtc = now,
            ExpiresAtUtc = now + TokenLifetime
        };
        database.EmailVerificationTokens.Add(token);
        await database.SaveChangesAsync(cancellationToken);

        var frontendOrigin = configuration["Frontend:Origin"]?.TrimEnd('/') ?? "http://localhost:5080";
        var verifyUrl = $"{frontendOrigin}/verify-email?token={Uri.EscapeDataString(rawToken)}";
        try
        {
            await emailService.SendEmailVerificationAsync(newEmail, verifyUrl, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Không gửi được thì hủy token để người dùng có thể thử lại ngay, không vướng giới hạn gửi lại.
            logger.LogWarning("Hủy yêu cầu xác minh email {TokenId} vì gửi email thất bại", token.Id);
            database.EmailVerificationTokens.Remove(token);
            await database.SaveChangesAsync(CancellationToken.None);
            return EmailChangeRequestError.SendFailed;
        }

        // Chỉ vô hiệu hóa yêu cầu cũ khi email mới đã gửi được, để gửi lỗi không làm mất link đang có trong hộp thư.
        // Email đã đi nên không để việc hủy request bỏ dở bước này.
        await MarkPendingAsUsedAsync(account.Id, now, CancellationToken.None, keepTokenId: token.Id);
        await database.SaveChangesAsync(CancellationToken.None);
        return EmailChangeRequestError.None;
    }

    public async Task CancelPendingAsync(Guid userId, CancellationToken cancellationToken)
    {
        await MarkPendingAsUsedAsync(userId, timeProvider.GetUtcNow(), cancellationToken);
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task<VerifyEmailResult> VerifyAsync(string token, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return new VerifyEmailResult(null, VerifyEmailError.InvalidOrExpired);
        }

        var now = timeProvider.GetUtcNow();
        var tokenHash = HashToken(token.Trim());
        var verification = await database.EmailVerificationTokens
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);
        if (verification is null || verification.UsedAtUtc is not null || verification.ExpiresAtUtc <= now)
        {
            return new VerifyEmailResult(null, VerifyEmailError.InvalidOrExpired);
        }

        var account = await database.UserAccounts
            .FirstOrDefaultAsync(a => a.Id == verification.UserId && a.IsActive, cancellationToken);
        if (account is null)
        {
            return new VerifyEmailResult(null, VerifyEmailError.InvalidOrExpired);
        }

        var normalizedEmail = verification.NewEmail.ToLowerInvariant();
        // Email có thể đã được tài khoản khác xác minh trong lúc chờ.
        var taken = await database.UserAccounts.AnyAsync(
            a => a.Id != account.Id && a.Email != null && a.Email.ToLower() == normalizedEmail,
            cancellationToken);
        if (taken)
        {
            verification.UsedAtUtc = now;
            await database.SaveChangesAsync(cancellationToken);
            return new VerifyEmailResult(null, VerifyEmailError.Taken);
        }

        account.Email = verification.NewEmail;
        account.UpdatedAtUtc = now;
        await MarkPendingAsUsedAsync(account.Id, now, cancellationToken);
        try
        {
            await database.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return new VerifyEmailResult(null, VerifyEmailError.Taken);
        }

        return new VerifyEmailResult(account.Email, VerifyEmailError.None);
    }

    // Chỉ đánh dấu trên DbContext; caller gọi SaveChanges.
    private async Task MarkPendingAsUsedAsync(
        Guid userId,
        DateTimeOffset now,
        CancellationToken cancellationToken,
        Guid? keepTokenId = null)
    {
        var pending = await database.EmailVerificationTokens
            .Where(t => t.UserId == userId && t.UsedAtUtc == null && t.ExpiresAtUtc > now && t.Id != keepTokenId)
            .ToListAsync(cancellationToken);
        foreach (var item in pending)
        {
            item.UsedAtUtc = now;
        }
    }

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
}
