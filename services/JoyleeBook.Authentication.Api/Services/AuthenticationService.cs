using System.Text;
using Microsoft.AspNetCore.Identity;
using JoyleeBook.Authentication.Api.Constants;
using JoyleeBook.Authentication.Api.DTOs;
using JoyleeBook.Authentication.Api.DTOs.Requests;
using JoyleeBook.Authentication.Api.DTOs.Responses;
using JoyleeBook.Authentication.Api.Entities;
using JoyleeBook.Authentication.Api.Repositories.Interfaces;
using JoyleeBook.Authentication.Api.Services.Interfaces;
using JoyleeBook.Authentication.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace JoyleeBook.Authentication.Api.Services;

public sealed class AuthenticationService : IAuthenticationService
{
    private const int MinUsernameLength = 3;
    private const int MaxUsernameLength = 64;
    private const int MaxUsernameAttempts = 20;

    private readonly IUserAccountRepository _userAccounts;
    private readonly IPasswordHasher<UserAccount> _passwordHasher;
    private readonly IRefreshTokenService _refreshTokenService;
    private readonly IGoogleIdTokenValidator _googleIdTokenValidator;
    private readonly AuthenticationDbContext _database;
    private readonly IEmailService _emailService;
    private readonly IConfiguration _configuration;

    public AuthenticationService(
        IUserAccountRepository userAccounts,
        IPasswordHasher<UserAccount> passwordHasher,
        IRefreshTokenService refreshTokenService,
        IGoogleIdTokenValidator googleIdTokenValidator,
        AuthenticationDbContext database,
        IEmailService emailService,
        IConfiguration configuration)
    {
        _userAccounts = userAccounts;
        _passwordHasher = passwordHasher;
        _refreshTokenService = refreshTokenService;
        _googleIdTokenValidator = googleIdTokenValidator;
        _database = database;
        _emailService = emailService;
        _configuration = configuration;
    }

    public async Task<SignInResponse?> SignUpAsync(
        SignUpRequest request,
        CancellationToken cancellationToken)
    {
        var username = request.Username.Trim();
        var normalizedUsername = username.ToUpperInvariant();
        if (await _userAccounts.FindByNormalizedUsernameAsync(normalizedUsername, cancellationToken) is not null)
        {
            return null;
        }

        var account = new UserAccount
        {
            Id = Guid.NewGuid(),
            Username = username,
            NormalizedUsername = normalizedUsername,
            Role = UserRoles.Reader,
            IsActive = true,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
        account.PasswordHash = _passwordHasher.HashPassword(account, request.Password);

        return await _userAccounts.CreateAsync(account, cancellationToken)
            ? await _refreshTokenService.IssueAsync(account, cancellationToken)
            : null;
    }

    public async Task<SignInResponse?> SignInAsync(SignInRequest request, CancellationToken cancellationToken)
    {
        var identifier = request.Username.Trim();
        var normalizedUsername = identifier.ToUpperInvariant();
        var account = await _userAccounts.FindByNormalizedUsernameAsync(normalizedUsername, cancellationToken);

        if (account is null && identifier.Contains('@'))
        {
            var normalizedEmail = identifier.ToLowerInvariant();
            account = await _database.UserAccounts
                .FirstOrDefaultAsync(u => u.Email != null && u.Email.ToLower() == normalizedEmail && u.IsActive, cancellationToken);
        }

        if (account is null || !account.IsActive || string.IsNullOrEmpty(account.PasswordHash))
        {
            return null;
        }

        var verification = _passwordHasher.VerifyHashedPassword(account, account.PasswordHash, request.Password);
        if (verification == PasswordVerificationResult.Failed)
        {
            return null;
        }

        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            await _userAccounts.UpdatePasswordHashAsync(
                account,
                _passwordHasher.HashPassword(account, request.Password),
                cancellationToken);
        }

        return await _refreshTokenService.IssueAsync(account, cancellationToken);
    }

    public async Task<SignInResponse?> SignInWithGoogleAsync(
        GoogleSignInRequest request,
        CancellationToken cancellationToken)
    {
        var identity = await _googleIdTokenValidator.ValidateAsync(request.IdToken, cancellationToken);
        if (identity is null)
        {
            return null;
        }

        var account = await _userAccounts.FindByGoogleSubjectAsync(identity.Subject, cancellationToken)
            ?? await CreateGoogleAccountAsync(identity, cancellationToken);

        return account is { IsActive: true }
            ? await _refreshTokenService.IssueAsync(account, cancellationToken)
            : null;
    }

    private async Task<UserAccount?> CreateGoogleAccountAsync(
        GoogleIdentity identity,
        CancellationToken cancellationToken)
    {
        var baseUsername = CreateBaseUsername(identity.Email);
        for (var attempt = 0; attempt < MaxUsernameAttempts; attempt++)
        {
            var username = AppendSuffix(baseUsername, attempt);
            var normalizedUsername = username.ToUpperInvariant();
            if (await _userAccounts.FindByNormalizedUsernameAsync(normalizedUsername, cancellationToken) is not null)
            {
                continue;
            }

            var account = new UserAccount
            {
                Id = Guid.NewGuid(),
                Username = username,
                NormalizedUsername = normalizedUsername,
                Email = identity.Email,
                GoogleSubject = identity.Subject,
                Role = UserRoles.Reader,
                IsActive = true,
                CreatedAtUtc = DateTimeOffset.UtcNow
            };

            if (await _userAccounts.CreateAsync(account, cancellationToken))
            {
                return account;
            }

            // A concurrent request may have created the same Google account first.
            var existing = await _userAccounts.FindByGoogleSubjectAsync(identity.Subject, cancellationToken);
            if (existing is not null)
            {
                return existing;
            }
        }

        return null;
    }

    private static string CreateBaseUsername(string email)
    {
        var localPart = email.Split('@', 2)[0];
        var builder = new StringBuilder(localPart.Length);
        foreach (var character in localPart)
        {
            if (char.IsAsciiLetterOrDigit(character) || character is '.' or '_' or '-')
            {
                builder.Append(character);
            }
        }

        var username = builder.ToString();
        if (username.Length < MinUsernameLength)
        {
            username = string.IsNullOrEmpty(username) ? "reader" : $"{username}_reader";
        }

        return username.Length > MaxUsernameLength ? username[..MaxUsernameLength] : username;
    }

    private static string AppendSuffix(string baseUsername, int attempt)
    {
        if (attempt == 0)
        {
            return baseUsername;
        }

        var suffix = attempt < MaxUsernameAttempts - 1
            ? attempt.ToString(System.Globalization.CultureInfo.InvariantCulture)
            : Guid.NewGuid().ToString("N")[..8];
        var prefixLength = Math.Min(baseUsername.Length, MaxUsernameLength - suffix.Length);
        return baseUsername[..prefixLength] + suffix;
    }

    public async Task<bool> ValidateResetTokenAsync(
        string email,
        string token,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        // Tìm tài khoản theo email                                                             
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var account = await _database.UserAccounts
            .FirstOrDefaultAsync(u => u.Email != null && u.Email.ToLower() == normalizedEmail && u.IsActive, cancellationToken);

        if (account is null)
        {
            return false;
        }

        var tokenHash = HashToken(token);

        // Tìm token trong DB (qua DbContext hoặc Repository)                                   
        var resetToken = await _database.PasswordResetTokens
            .FirstOrDefaultAsync(t => t.UserId == account.Id && t.TokenHash == tokenHash, cancellationToken);

        if (resetToken is null)
        {
            return false;
        }

        // Kiểm tra chưa bị sử dụng và chưa hết hạn                                             
        var isExpired = resetToken.ExpiresAtUtc <= DateTimeOffset.UtcNow;
        var isUsed = resetToken.UsedAtUtc is not null;

        return !isExpired && !isUsed;
    }

    public async Task<ResetPasswordResult> ResetPasswordAsync(
        ResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(request.NewPassword, request.ConfirmPassword, StringComparison.Ordinal))
        {
            return ResetPasswordResult.PasswordMismatch;
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var account = await _database.UserAccounts
            .FirstOrDefaultAsync(u => u.Email != null && u.Email.ToLower() == normalizedEmail && u.IsActive, cancellationToken);

        if (account is null)
        {
            return ResetPasswordResult.InvalidOrExpiredToken;
        }

        var tokenHash = HashToken(request.Token);
        var resetToken = await _database.PasswordResetTokens
            .FirstOrDefaultAsync(t => t.UserId == account.Id && t.TokenHash == tokenHash, cancellationToken);

        // Kiểm tra token
        if (resetToken is null || resetToken.UsedAtUtc is not null || resetToken.ExpiresAtUtc <= DateTimeOffset.UtcNow)
        {
            return ResetPasswordResult.InvalidOrExpiredToken;
        }

        // Băm và cập nhật mật khẩu mới
        account.PasswordHash = _passwordHasher.HashPassword(account, request.NewPassword);
        account.UpdatedAtUtc = DateTimeOffset.UtcNow;

        // Đánh dấu token này đã được dùng
        resetToken.UsedAtUtc = DateTimeOffset.UtcNow;

        await _database.SaveChangesAsync(cancellationToken);

        return ResetPasswordResult.Success;
    }

    public async Task ForgotPasswordAsync(
        ForgotPasswordRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
        {
            return;
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var account = await _database.UserAccounts
            .FirstOrDefaultAsync(u => u.Email != null && u.Email.ToLower() == normalizedEmail && u.IsActive, cancellationToken);

        if (account is null || string.IsNullOrWhiteSpace(account.Email))
        {
            return;
        }

        // Vô hiệu hoá các token đặt lại mật khẩu cũ chưa sử dụng của tài khoản này
        var activeExistingTokens = await _database.PasswordResetTokens
            .Where(t => t.UserId == account.Id && t.UsedAtUtc == null && t.ExpiresAtUtc > DateTimeOffset.UtcNow)
            .ToListAsync(cancellationToken);

        foreach (var oldToken in activeExistingTokens)
        {
            oldToken.UsedAtUtc = DateTimeOffset.UtcNow;
        }

        // Tạo chuỗi token ngẫu nhiên an toàn 32 bytes (64 ký tự hex)
        var rawToken = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        var tokenHash = HashToken(rawToken);

        var resetToken = new PasswordResetToken
        {
            Id = Guid.NewGuid(),
            UserId = account.Id,
            TokenHash = tokenHash,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(15)
        };

        _database.PasswordResetTokens.Add(resetToken);
        await _database.SaveChangesAsync(cancellationToken);

        var frontendOrigin = _configuration["Frontend:Origin"]?.TrimEnd('/') ?? "http://localhost:5080";
        var resetUrl = $"{frontendOrigin}/reset-password?email={Uri.EscapeDataString(account.Email)}&token={Uri.EscapeDataString(rawToken)}";

        await _emailService.SendPasswordResetEmailAsync(account.Email, resetUrl, cancellationToken);
    }

    private static string HashToken(string token)
    {
        var bytes = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.
  GetBytes(token));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
