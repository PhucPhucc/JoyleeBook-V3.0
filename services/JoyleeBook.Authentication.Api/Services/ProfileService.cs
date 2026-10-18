using Microsoft.AspNetCore.Identity;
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
    TimeProvider timeProvider) : IProfileService
{
    public async Task<AccountResponse?> GetAccountAsync(Guid userId, CancellationToken cancellationToken)
    {
        var account = await userAccounts.FindByIdAsync(userId, cancellationToken);
        return account is null
            ? null
            : new AccountResponse(account.CreatedAtUtc, account.AuthorTermsVersion, account.AuthorTermsAcceptedAtUtc);
    }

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
}
