using System.Text;
using AutoMapper;
using Microsoft.AspNetCore.Identity;
using JoyleeBook.Authentication.Api.DTOs;
using JoyleeBook.Authentication.Api.DTOs.Requests;
using JoyleeBook.Authentication.Api.DTOs.Responses;
using JoyleeBook.Authentication.Api.Entities;
using JoyleeBook.Authentication.Api.Repositories.Interfaces;
using JoyleeBook.Authentication.Api.Services.Interfaces;
using JoyleeBook.Authentication.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace JoyleeBook.Authentication.Api.Services;

public sealed class AuthenticationService : IAuthenticationService
{
    private const int MinUsernameLength = 3;
    private const int MaxUsernameLength = 64;
    private const int MaxUsernameAttempts = 20;
    private const int MaxPasswordFailures = 5;
    private static readonly TimeSpan PasswordFailureWindow = TimeSpan.FromMinutes(15);

    private readonly IUserAccountRepository _userAccounts;
    private readonly IPasswordHasher<UserAccount> _passwordHasher;
    private readonly IRefreshTokenService _refreshTokenService;
    private readonly IGoogleIdTokenValidator _googleIdTokenValidator;
    private readonly AuthenticationDbContext _database;
    private readonly IEmailService _emailService;
    private readonly IConfiguration _configuration;
    private readonly IMapper _mapper;
    private readonly ITokenRevocationService _tokenRevocationService;
    private readonly IMemoryCache _memoryCache;
    private readonly TimeProvider _timeProvider;

    public AuthenticationService(
        IUserAccountRepository userAccounts,
        IPasswordHasher<UserAccount> passwordHasher,
        IRefreshTokenService refreshTokenService,
        IGoogleIdTokenValidator googleIdTokenValidator,
        AuthenticationDbContext database,
        IEmailService emailService,
        IConfiguration configuration,
        IMapper mapper,
        ITokenRevocationService tokenRevocationService,
        IMemoryCache memoryCache,
        TimeProvider timeProvider)
    {
        _userAccounts = userAccounts;
        _passwordHasher = passwordHasher;
        _refreshTokenService = refreshTokenService;
        _googleIdTokenValidator = googleIdTokenValidator;
        _database = database;
        _emailService = emailService;
        _configuration = configuration;
        _mapper = mapper;
        _tokenRevocationService = tokenRevocationService;
        _memoryCache = memoryCache;
        _timeProvider = timeProvider;
    }

    public async Task<SignInResponse?> SignUpAsync(
        SignUpRequest request,
        CancellationToken cancellationToken)
    {
        var account = _mapper.Map<UserAccount>(request);
        if (await _userAccounts.FindByNormalizedUsernameAsync(account.NormalizedUsername, cancellationToken) is not null)
        {
            return null;
        }

        account.CreatedAtUtc = DateTimeOffset.UtcNow;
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
        // Email đã thuộc tài khoản khác: vẫn tạo tài khoản Google nhưng không gắn email để tránh trùng unique index.
        var email = await _userAccounts.IsEmailTakenAsync(identity.Email, null, cancellationToken) ? null : identity.Email;
        for (var attempt = 0; attempt < MaxUsernameAttempts; attempt++)
        {
            var username = AppendSuffix(baseUsername, attempt);
            var normalizedUsername = username.ToUpperInvariant();
            if (await _userAccounts.FindByNormalizedUsernameAsync(normalizedUsername, cancellationToken) is not null)
            {
                continue;
            }

            var account = _mapper.Map<UserAccount>(identity);
            account.Username = username;
            account.NormalizedUsername = normalizedUsername;
            account.Email = email;
            account.CreatedAtUtc = DateTimeOffset.UtcNow;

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

    public async Task<ChangePasswordResult> ChangePasswordAsync(
        Guid userId,
        string currentJwtId,
        DateTimeOffset currentTokenExpiresAtUtc,
        ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(request.NewPassword, request.ConfirmNewPassword, StringComparison.Ordinal))
        {
            return ChangePasswordResult.PasswordMismatch;
        }

        var account = await _userAccounts.FindByIdAsync(userId, cancellationToken);
        if (account is null || !account.IsActive)
        {
            return ChangePasswordResult.NotFound;
        }

        if (string.IsNullOrEmpty(account.PasswordHash))
        {
            return ChangePasswordResult.PasswordNotSet;
        }

        var failureKey = $"change-password-failures:{account.Id}";
        var failures = _memoryCache.Get<PasswordFailures>(failureKey);
        if (failures is { Count: >= MaxPasswordFailures })
        {
            return ChangePasswordResult.PasswordAttemptsExceeded;
        }

        var verification = _passwordHasher.VerifyHashedPassword(account, account.PasswordHash, request.CurrentPassword);
        if (verification == PasswordVerificationResult.Failed)
        {
            var updated = failures is null
                ? new PasswordFailures(1, _timeProvider.GetUtcNow() + PasswordFailureWindow)
                : failures with { Count = failures.Count + 1 };
            _memoryCache.Set(failureKey, updated, updated.ExpiresAtUtc);
            return ChangePasswordResult.InvalidCurrentPassword;
        }

        _memoryCache.Remove(failureKey);

        account.UpdatedAtUtc = _timeProvider.GetUtcNow();
        await _userAccounts.UpdatePasswordHashAsync(
            account,
            _passwordHasher.HashPassword(account, request.NewPassword),
            cancellationToken);

        // The caller must sign in again with the new password; other sessions can no longer refresh either.
        await _tokenRevocationService.RevokeAsync(userId, currentJwtId, currentTokenExpiresAtUtc, cancellationToken);
        await _refreshTokenService.RevokeAllForUserAsync(userId, cancellationToken);
        return ChangePasswordResult.Success;
    }

    private sealed record PasswordFailures(int Count, DateTimeOffset ExpiresAtUtc);
}
