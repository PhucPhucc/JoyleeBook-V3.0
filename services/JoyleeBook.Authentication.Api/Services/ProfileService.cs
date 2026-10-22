using AutoMapper;
using Microsoft.AspNetCore.Identity;
using JoyleeBook.Authentication.Api.Constants;
using JoyleeBook.Authentication.Api.DTOs.Requests;
using JoyleeBook.Authentication.Api.DTOs.Responses;
using JoyleeBook.Authentication.Api.Entities;
using JoyleeBook.Authentication.Api.Repositories.Interfaces;
using JoyleeBook.Authentication.Api.Services.Interfaces;

namespace JoyleeBook.Authentication.Api.Services;

public sealed class ProfileService : IProfileService
{
    private readonly IUserAccountRepository _userAccounts;
    private readonly IPasswordHasher<UserAccount> _passwordHasher;
    private readonly ITokenRevocationService _tokenRevocationService;
    private readonly IRefreshTokenService _refreshTokenService;
    private readonly IMapper _mapper;
    private readonly TimeProvider _timeProvider;

    public ProfileService(
        IUserAccountRepository userAccounts,
        IPasswordHasher<UserAccount> passwordHasher,
        ITokenRevocationService tokenRevocationService,
        IRefreshTokenService refreshTokenService,
        IMapper mapper,
        TimeProvider timeProvider)
    {
        _userAccounts = userAccounts;
        _passwordHasher = passwordHasher;
        _tokenRevocationService = tokenRevocationService;
        _refreshTokenService = refreshTokenService;
        _mapper = mapper;
        _timeProvider = timeProvider;
    }

    public async Task<AccountResponse?> GetAccountAsync(Guid userId, CancellationToken cancellationToken)
    {
        var account = await _userAccounts.FindByIdAsync(userId, cancellationToken);
        return account is null ? null : _mapper.Map<AccountResponse>(account);
    }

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

        return new BecomeAuthorResult(
            await _refreshTokenService.IssueAsync(account, cancellationToken),
            BecomeAuthorError.None);
    }
}
