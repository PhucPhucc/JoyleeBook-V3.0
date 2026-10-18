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

public sealed class RefreshTokenService(
    IRefreshTokenRepository refreshTokens,
    IUserAccountRepository userAccounts,
    IJwtTokenService jwtTokenService,
    IOptions<JwtOptions> options,
    TimeProvider timeProvider) : IRefreshTokenService
{
    private const int TokenByteLength = 64;
    private readonly JwtOptions jwt = options.Value;

    public async Task<SignInResponse> IssueAsync(UserAccount account, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        // Dọn token đã hết hạn của chính tài khoản để bảng không phình theo thời gian.
        await refreshTokens.DeleteExpiredForUserAsync(account.Id, now, cancellationToken);

        var (refreshToken, value) = CreateRefreshToken(account.Id, Guid.NewGuid(), now);
        await refreshTokens.AddAsync(refreshToken, cancellationToken);
        return CreateResponse(account, refreshToken, value);
    }

    public async Task<SignInResponse?> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var stored = await refreshTokens.FindByHashAsync(Hash(refreshToken), cancellationToken);
        if (stored is null)
        {
            return null;
        }

        var now = timeProvider.GetUtcNow();
        if (stored.RevokedAtUtc is not null)
        {
            // Token đã xoay vòng bị dùng lại nghĩa là có thể đã bị lộ: thu hồi toàn bộ phiên.
            if (stored.ReplacedByTokenId is not null)
            {
                await refreshTokens.RevokeSessionAsync(stored.SessionId, now, cancellationToken);
            }

            return null;
        }

        if (stored.ExpiresAtUtc <= now)
        {
            return null;
        }

        var account = await userAccounts.FindByIdAsync(stored.UserAccountId, cancellationToken);
        if (account is not { IsActive: true })
        {
            return null;
        }

        var (replacement, value) = CreateRefreshToken(account.Id, stored.SessionId, now);
        return await refreshTokens.RotateAsync(stored.Id, replacement, now, cancellationToken)
            ? CreateResponse(account, replacement, value)
            : null;
    }

    public Task RevokeSessionAsync(Guid sessionId, CancellationToken cancellationToken) =>
        refreshTokens.RevokeSessionAsync(sessionId, timeProvider.GetUtcNow(), cancellationToken);

    public Task RevokeAllForUserAsync(Guid userAccountId, CancellationToken cancellationToken) =>
        refreshTokens.RevokeAllForUserAsync(userAccountId, timeProvider.GetUtcNow(), cancellationToken);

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
            ExpiresAtUtc = now.AddDays(jwt.RefreshTokenDays)
        };
        return (entity, value);
    }

    private SignInResponse CreateResponse(UserAccount account, RefreshToken refreshToken, string value)
    {
        var accessToken = jwtTokenService.CreateAccessToken(account, refreshToken.SessionId);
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
