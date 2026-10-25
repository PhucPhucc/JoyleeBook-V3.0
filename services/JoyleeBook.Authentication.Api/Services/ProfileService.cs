using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
using JoyleeBook.Authentication.Api.Constants;
using JoyleeBook.Authentication.Api.DTOs.Requests;
using JoyleeBook.Authentication.Api.DTOs.Responses;
using JoyleeBook.Authentication.Api.Entities;
using JoyleeBook.Authentication.Api.Repositories.Interfaces;
using JoyleeBook.Authentication.Api.Services.Interfaces;

namespace JoyleeBook.Authentication.Api.Services;

public sealed class ProfileService(
    IUserAccountRepository userAccounts,
    IPasswordHasher<UserAccount> passwordHasher,
    ITokenRevocationService tokenRevocationService,
    IRefreshTokenService refreshTokenService,
    IEmailVerificationService emailVerification,
    IMemoryCache memoryCache,
    TimeProvider timeProvider) : IProfileService
{
    // Chặn dò mật khẩu bằng access token bị lộ: tối đa 5 lần nhập sai mỗi 15 phút cho thao tác đổi email.
    private const int MaxEmailPasswordFailures = 5;
    private static readonly TimeSpan EmailPasswordFailureWindow = TimeSpan.FromMinutes(15);

    public async Task<AccountResponse?> GetAccountAsync(Guid userId, CancellationToken cancellationToken)
    {
        var account = await userAccounts.FindByIdAsync(userId, cancellationToken);
        return account is null
            ? null
            : await ToAccountResponseAsync(account, cancellationToken);
    }

    public async Task<UpdateEmailResult> UpdateEmailAsync(
        Guid userId,
        UpdateEmailRequest request,
        CancellationToken cancellationToken)
    {
        var account = await userAccounts.FindByIdAsync(userId, cancellationToken);
        if (account is null)
        {
            return new UpdateEmailResult(null, UpdateEmailError.NotFound);
        }

        var email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim();

        // Nhập lại email hiện tại: không đổi gì nên không cần mật khẩu, chỉ hủy yêu cầu đổi email đang chờ.
        if (string.Equals(account.Email, email, StringComparison.OrdinalIgnoreCase))
        {
            await emailVerification.CancelPendingAsync(userId, cancellationToken);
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
            await emailVerification.CancelPendingAsync(userId, cancellationToken);
            account.Email = null;
            account.UpdatedAtUtc = timeProvider.GetUtcNow();
            await userAccounts.UpdateAsync(account, cancellationToken);
            return new UpdateEmailResult(await ToAccountResponseAsync(account, cancellationToken), UpdateEmailError.None);
        }

        // Kiểm tra sớm để báo lỗi ngay; lúc xác minh sẽ kiểm tra lại và unique index chặn request đồng thời.
        if (await userAccounts.IsEmailTakenAsync(email, userId, cancellationToken))
        {
            return new UpdateEmailResult(null, UpdateEmailError.Taken);
        }

        // Email mới chỉ được áp dụng sau khi người dùng mở liên kết xác minh gửi tới địa chỉ đó.
        var requestError = await emailVerification.RequestChangeAsync(account, email, cancellationToken);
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
        var failures = memoryCache.Get<PasswordFailures>(failureKey);
        if (failures is { Count: >= MaxEmailPasswordFailures })
        {
            return UpdateEmailError.PasswordAttemptsExceeded;
        }

        if (string.IsNullOrEmpty(currentPassword)
            || passwordHasher.VerifyHashedPassword(account, account.PasswordHash, currentPassword)
                == PasswordVerificationResult.Failed)
        {
            // Cửa sổ tính từ lần sai đầu tiên; bộ nhớ trong process nên reset khi Authentication khởi động lại.
            var updated = failures is null
                ? new PasswordFailures(1, timeProvider.GetUtcNow() + EmailPasswordFailureWindow)
                : failures with { Count = failures.Count + 1 };
            memoryCache.Set(failureKey, updated, updated.ExpiresAtUtc);
            return UpdateEmailError.InvalidPassword;
        }

        memoryCache.Remove(failureKey);
        return UpdateEmailError.None;
    }

    private async Task<AccountResponse> ToAccountResponseAsync(UserAccount account, CancellationToken cancellationToken) => new(
        account.Email,
        account.CreatedAtUtc,
        account.AuthorTermsVersion,
        account.AuthorTermsAcceptedAtUtc,
        await emailVerification.GetPendingEmailAsync(account.Id, cancellationToken));

    public async Task<ChangePasswordError> ChangePasswordAsync(
        Guid userId,
        string currentJwtId,
        DateTimeOffset currentTokenExpiresAtUtc,
        ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        var account = await userAccounts.FindByIdAsync(userId, cancellationToken);
        if (account is null)
        {
            return ChangePasswordError.NotFound;
        }

        var verification = passwordHasher.VerifyHashedPassword(account, account.PasswordHash, request.CurrentPassword);
        if (verification == PasswordVerificationResult.Failed)
        {
            return ChangePasswordError.InvalidCurrentPassword;
        }

        account.UpdatedAtUtc = timeProvider.GetUtcNow();
        await userAccounts.UpdatePasswordHashAsync(
            account,
            passwordHasher.HashPassword(account, request.NewPassword),
            cancellationToken);

        // The caller must sign in again with the new password; other sessions can no longer refresh either.
        await tokenRevocationService.RevokeAsync(userId, currentJwtId, currentTokenExpiresAtUtc, cancellationToken);
        await refreshTokenService.RevokeAllForUserAsync(userId, cancellationToken);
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
        var account = await userAccounts.FindByIdAsync(userId, cancellationToken);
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

        var now = timeProvider.GetUtcNow();
        account.Role = UserRoles.Author;
        account.AuthorTermsVersion = AuthorTerms.CurrentVersion;
        account.AuthorTermsAcceptedAtUtc = now;
        account.UpdatedAtUtc = now;
        await userAccounts.UpdateAsync(account, cancellationToken);

        // Token cũ mang role Reader sẽ bị Gateway từ chối; thu hồi cả phiên cũ và mở phiên mới ngay.
        await tokenRevocationService.RevokeAsync(userId, currentJwtId, currentTokenExpiresAtUtc, cancellationToken);
        if (currentSessionId is { } sessionId)
        {
            await refreshTokenService.RevokeSessionAsync(sessionId, cancellationToken);
        }

        return new BecomeAuthorResult(
            await refreshTokenService.IssueAsync(account, cancellationToken),
            BecomeAuthorError.None);
    }

    private sealed record PasswordFailures(int Count, DateTimeOffset ExpiresAtUtc);
}
