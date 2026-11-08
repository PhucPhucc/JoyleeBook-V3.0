using AutoMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
using JoyleeBook.Authentication.Api.Constants;
using JoyleeBook.Authentication.Api.DTOs.Requests;
using JoyleeBook.Authentication.Api.DTOs.Responses;
using JoyleeBook.Authentication.Api.Entities;
using JoyleeBook.Authentication.Api.Repositories.Interfaces;
using JoyleeBook.Authentication.Api.Services.Interfaces;

using JoyleeBook.Authentication.Api.Services.Notifications;
using JoyleeBook.Authentication.Api.Services.Notifications.Interfaces;

namespace JoyleeBook.Authentication.Api.Services;

public sealed class ProfileService : IProfileService
{
    // Chặn dò mật khẩu bằng access token bị lộ: tối đa 5 lần nhập sai mỗi 15 phút cho thao tác đổi email.
    private const int MaxEmailPasswordFailures = 5;
    private static readonly TimeSpan EmailPasswordFailureWindow = TimeSpan.FromMinutes(15);

    private readonly IUserAccountRepository _userAccounts;
    private readonly IPasswordHasher<UserAccount> _passwordHasher;
    private readonly ITokenRevocationService _tokenRevocationService;
    private readonly IRefreshTokenService _refreshTokenService;
    private readonly IEmailVerificationService _emailVerification;
    private readonly IMemoryCache _memoryCache;
    private readonly IMapper _mapper;
    private readonly TimeProvider _timeProvider;
    private readonly IAuthNotificationQueue _notificationQueue;

    public ProfileService(
        IUserAccountRepository userAccounts,
        IPasswordHasher<UserAccount> passwordHasher,
        ITokenRevocationService tokenRevocationService,
        IRefreshTokenService refreshTokenService,
        IEmailVerificationService emailVerification,
        IMemoryCache memoryCache,
        IMapper mapper,
        TimeProvider timeProvider,
        IAuthNotificationQueue notificationQueue)
    {
        _userAccounts = userAccounts;
        _passwordHasher = passwordHasher;
        _tokenRevocationService = tokenRevocationService;
        _refreshTokenService = refreshTokenService;
        _emailVerification = emailVerification;
        _memoryCache = memoryCache;
        _mapper = mapper;
        _timeProvider = timeProvider;
        _notificationQueue = notificationQueue;
    }

    public async Task<AccountResponse?> GetAccountAsync(Guid userId, CancellationToken cancellationToken)
    {
        var account = await _userAccounts.FindByIdAsync(userId, cancellationToken);
        return account is null
            ? null
            : await ToAccountResponseAsync(account, cancellationToken);
    }

    public async Task<UpdateEmailResult> UpdateEmailAsync(
        Guid userId,
        UpdateEmailRequest request,
        CancellationToken cancellationToken)
    {
        var account = await _userAccounts.FindByIdAsync(userId, cancellationToken);
        if (account is null)
        {
            return new UpdateEmailResult(null, UpdateEmailError.NotFound);
        }

        var email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim();

        // Nhập lại email hiện tại: không đổi gì nên không cần mật khẩu, chỉ hủy yêu cầu đổi email đang chờ.
        if (string.Equals(account.Email, email, StringComparison.OrdinalIgnoreCase))
        {
            await _emailVerification.CancelPendingAsync(userId, cancellationToken);
            return new UpdateEmailResult(await ToAccountResponseAsync(account, cancellationToken), UpdateEmailError.None);
        }

        // Email quyết định ai khôi phục được mật khẩu nên mọi thay đổi phải xác nhận lại mật khẩu hiện tại.
        var passwordError = VerifyCurrentPassword(account, request.CurrentPassword);
        if (passwordError != UpdateEmailError.None)
        {
            return new UpdateEmailResult(null, passwordError);
        }

        if (email is null)
        {
            await _emailVerification.CancelPendingAsync(userId, cancellationToken);
            account.Email = null;
            account.UpdatedAtUtc = _timeProvider.GetUtcNow();
            await _userAccounts.UpdateAsync(account, cancellationToken);
            return new UpdateEmailResult(await ToAccountResponseAsync(account, cancellationToken), UpdateEmailError.None);
        }

        // Kiểm tra sớm để báo lỗi ngay; lúc xác minh sẽ kiểm tra lại và unique index chặn request đồng thời.
        if (await _userAccounts.IsEmailTakenAsync(email, userId, cancellationToken))
        {
            return new UpdateEmailResult(null, UpdateEmailError.Taken);
        }

        // Email mới chỉ được áp dụng sau khi người dùng mở liên kết xác minh gửi tới địa chỉ đó.
        var requestError = await _emailVerification.RequestChangeAsync(account, email, cancellationToken);
        return requestError switch
        {
            EmailChangeRequestError.None => new UpdateEmailResult(
                await ToAccountResponseAsync(account, cancellationToken), UpdateEmailError.None),
            EmailChangeRequestError.TooManyRequests => new UpdateEmailResult(null, UpdateEmailError.TooManyRequests),
            _ => new UpdateEmailResult(null, UpdateEmailError.SendFailed)
        };
    }

    private UpdateEmailError VerifyCurrentPassword(UserAccount account, string? currentPassword)
    {
        // Tài khoản tạo bằng Google không có mật khẩu; người dùng tạo mật khẩu qua "Quên mật khẩu" trước.
        if (string.IsNullOrEmpty(account.PasswordHash))
        {
            return UpdateEmailError.PasswordNotSet;
        }

        var failureKey = $"email-change-password-failures:{account.Id}";
        var failures = _memoryCache.Get<PasswordFailures>(failureKey);
        if (failures is { Count: >= MaxEmailPasswordFailures })
        {
            return UpdateEmailError.PasswordAttemptsExceeded;
        }

        if (string.IsNullOrEmpty(currentPassword)
            || _passwordHasher.VerifyHashedPassword(account, account.PasswordHash, currentPassword)
                == PasswordVerificationResult.Failed)
        {
            // Cửa sổ tính từ lần sai đầu tiên; bộ nhớ trong process nên reset khi Authentication khởi động lại.
            var updated = failures is null
                ? new PasswordFailures(1, _timeProvider.GetUtcNow() + EmailPasswordFailureWindow)
                : failures with { Count = failures.Count + 1 };
            _memoryCache.Set(failureKey, updated, updated.ExpiresAtUtc);
            return UpdateEmailError.InvalidPassword;
        }

        _memoryCache.Remove(failureKey);
        return UpdateEmailError.None;
    }

    // PendingEmail nằm ở bảng token xác minh nên gán sau khi map từ tài khoản.
    private async Task<AccountResponse> ToAccountResponseAsync(UserAccount account, CancellationToken cancellationToken) =>
        _mapper.Map<AccountResponse>(account) with
        {
            PendingEmail = await _emailVerification.GetPendingEmailAsync(account.Id, cancellationToken)
        };

    public async Task<ChangePasswordError> ChangePasswordAsync(
        Guid userId,
        string currentJwtId,
        DateTimeOffset currentTokenExpiresAtUtc,
        ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        var account = await _userAccounts.FindByIdAsync(userId, cancellationToken);
        if (account is null)
        {
            return ChangePasswordError.NotFound;
        }

        var verification = _passwordHasher.VerifyHashedPassword(account, account.PasswordHash, request.CurrentPassword);
        if (verification == PasswordVerificationResult.Failed)
        {
            return ChangePasswordError.InvalidCurrentPassword;
        }

        account.UpdatedAtUtc = _timeProvider.GetUtcNow();
        await _userAccounts.UpdatePasswordHashAsync(
            account,
            _passwordHasher.HashPassword(account, request.NewPassword),
            cancellationToken);

        // The caller must sign in again with the new password; other sessions can no longer refresh either.
        await _tokenRevocationService.RevokeAsync(userId, currentJwtId, currentTokenExpiresAtUtc, cancellationToken);
        await _refreshTokenService.RevokeAllForUserAsync(userId, cancellationToken);
        return ChangePasswordError.None;
    }

    public async Task<BecomeAuthorResult> BecomeAuthorAsync(
        Guid userId,
        string currentJwtId,
        DateTimeOffset currentTokenExpiresAtUtc,
        Guid? currentSessionId,
        BecomeAuthorRequest request,
        CancellationToken cancellationToken)
    {
        var account = await _userAccounts.FindByIdAsync(userId, cancellationToken);
        if (account is null)
        {
            return new BecomeAuthorResult(null, BecomeAuthorError.NotFound);
        }

        if (!account.IsActive || account.Role != UserRoles.Reader)
        {
            return new BecomeAuthorResult(null, BecomeAuthorError.NotEligible);
        }

        // Chỉ chấp nhận phiên bản điều khoản mà người dùng thực sự đã đọc.
        if (!string.Equals(request.TermsVersion.Trim(), AuthorTerms.CurrentVersion, StringComparison.Ordinal))
        {
            return new BecomeAuthorResult(null, BecomeAuthorError.OutdatedTerms);
        }

        var now = _timeProvider.GetUtcNow();
        account.Role = UserRoles.Author;
        account.AuthorTermsVersion = AuthorTerms.CurrentVersion;
        account.AuthorTermsAcceptedAtUtc = now;
        account.UpdatedAtUtc = now;
        await _userAccounts.UpdateAsync(account, cancellationToken);

        // Token cũ mang role Reader sẽ bị Gateway từ chối; thu hồi cả phiên cũ và mở phiên mới ngay.
        await _tokenRevocationService.RevokeAsync(userId, currentJwtId, currentTokenExpiresAtUtc, cancellationToken);
        if (currentSessionId is { } sessionId)
        {
            await _refreshTokenService.RevokeSessionAsync(sessionId, cancellationToken);
        }

        _notificationQueue.TryEnqueue(new AuthNotificationPayload(
            userId,
            3, // Account
            "🎉 Chúc mừng bạn đã trở thành Tác giả!",
            "Tài khoản của bạn đã được nâng cấp thành công lên quyền Tác giả. Bạn có thể bắt đầu sáng tác và quản lý tác phẩm tại Author Studio.",
            "/studio/series"));

        return new BecomeAuthorResult(
            await _refreshTokenService.IssueAsync(account, cancellationToken),
            BecomeAuthorError.None);
    }

    private sealed record PasswordFailures(int Count, DateTimeOffset ExpiresAtUtc);
}
