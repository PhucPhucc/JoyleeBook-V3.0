using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using JoyleeBook.Authentication.Api.DTOs.Responses;
using JoyleeBook.Authentication.Api.Entities;
using JoyleeBook.Authentication.Api.Options;
using JoyleeBook.Authentication.Api.Repositories.Interfaces;
using JoyleeBook.Authentication.Api.Services.Interfaces;

namespace JoyleeBook.Authentication.Api.Services;

public sealed class RefreshTokenService : IRefreshTokenService
{
    private const int TokenByteLength = 64;

    private readonly JwtOptions _jwt;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly IUserAccountRepository _userAccounts;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly TimeProvider _timeProvider;

    public RefreshTokenService(
        IRefreshTokenRepository refreshTokens,
        IUserAccountRepository userAccounts,
        IJwtTokenService jwtTokenService,
        IOptions<JwtOptions> options,
        TimeProvider timeProvider)
    {
        _refreshTokens = refreshTokens;
        _userAccounts = userAccounts;
        _jwtTokenService = jwtTokenService;
        _timeProvider = timeProvider;
        _jwt = options.Value;
    }

    public async Task<SignInResponse> IssueAsync(UserAccount account, CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow();
        // Dọn token đã hết hạn của chính tài khoản để bảng không phình theo thời gian.
        await _refreshTokens.DeleteExpiredForUserAsync(account.Id, now, cancellationToken);

        var (refreshToken, value) = CreateRefreshToken(account.Id, Guid.NewGuid(), now);
        await _refreshTokens.AddAsync(refreshToken, cancellationToken);
        return CreateResponse(account, refreshToken, value);
    }

    public async Task<SignInResponse?> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var stored = await _refreshTokens.FindByHashAsync(Hash(refreshToken), cancellationToken);
        if (stored is null)
        {
            return null;
        }

        var now = _timeProvider.GetUtcNow();
        if (stored.RevokedAtUtc is not null)
        {
            // Token đã xoay vòng bị dùng lại nghĩa là có thể đã bị lộ: thu hồi toàn bộ phiên.
            if (stored.ReplacedByTokenId is not null)
            {
                await _refreshTokens.RevokeSessionAsync(stored.SessionId, now, cancellationToken);
            }

            return null;
        }

        if (stored.ExpiresAtUtc <= now)
        {
            return null;
        }

        var account = await _userAccounts.FindByIdAsync(stored.UserAccountId, cancellationToken);
        if (account is not { IsActive: true })
        {
            return null;
        }

        var (replacement, value) = CreateRefreshToken(account.Id, stored.SessionId, now);
        return await _refreshTokens.RotateAsync(stored.Id, replacement, now, cancellationToken)
            ? CreateResponse(account, replacement, value)
            : null;
    }

    public Task RevokeSessionAsync(Guid sessionId, CancellationToken cancellationToken) =>
        _refreshTokens.RevokeSessionAsync(sessionId, _timeProvider.GetUtcNow(), cancellationToken);

    public Task RevokeAllForUserAsync(Guid userAccountId, CancellationToken cancellationToken) =>
        _refreshTokens.RevokeAllForUserAsync(userAccountId, _timeProvider.GetUtcNow(), cancellationToken);

    private (RefreshToken Entity, string Value) CreateRefreshToken(
        Guid userAccountId,
        Guid sessionId,
        DateTimeOffset now)
    {
        // Chỉ lưu hash; giá trị gốc chỉ được trả về cho client một lần.
        var value = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(TokenByteLength));
        var entity = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserAccountId = userAccountId,
            SessionId = sessionId,
            TokenHash = Hash(value),
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddDays(_jwt.RefreshTokenDays)
        };
        return (entity, value);
    }

    private SignInResponse CreateResponse(UserAccount account, RefreshToken refreshToken, string value)
    {
        var accessToken = _jwtTokenService.CreateAccessToken(account, refreshToken.SessionId);
        return new SignInResponse(
            accessToken.Token,
            "Bearer",
            accessToken.ExpiresAtUtc,
            value,
            refreshToken.ExpiresAtUtc);
    }

    private static string Hash(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
