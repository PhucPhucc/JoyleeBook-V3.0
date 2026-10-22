using JoyleeBook.Authentication.Api.Entities;
using JoyleeBook.Authentication.Api.Repositories.Interfaces;
using JoyleeBook.Authentication.Api.Services.Interfaces;

namespace JoyleeBook.Authentication.Api.Services;

public sealed class TokenRevocationService : ITokenRevocationService
{
    private readonly IRevokedAccessTokenRepository _revokedTokens;
    private readonly TimeProvider _timeProvider;

    public TokenRevocationService(
        IRevokedAccessTokenRepository revokedTokens,
        TimeProvider timeProvider)
    {
        _revokedTokens = revokedTokens;
        _timeProvider = timeProvider;
    }

    public Task<bool> IsRevokedAsync(string jwtId, CancellationToken cancellationToken) =>
        _revokedTokens.ExistsAsync(jwtId, cancellationToken);

    public async Task RevokeAsync(
        Guid userAccountId,
        string jwtId,
        DateTimeOffset expiresAtUtc,
        CancellationToken cancellationToken)
    {
        if (await _revokedTokens.ExistsAsync(jwtId, cancellationToken))
        {
            return;
        }

        await _revokedTokens.AddAsync(new RevokedAccessToken
        {
            Id = Guid.NewGuid(),
            JwtId = jwtId,
            UserAccountId = userAccountId,
            RevokedAtUtc = _timeProvider.GetUtcNow(),
            ExpiresAtUtc = expiresAtUtc
        }, cancellationToken);
    }
}
