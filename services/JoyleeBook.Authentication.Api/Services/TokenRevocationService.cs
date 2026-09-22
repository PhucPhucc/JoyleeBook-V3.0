using JoyleeBook.Authentication.Api.Entities;
using JoyleeBook.Authentication.Api.Repositories.Interfaces;
using JoyleeBook.Authentication.Api.Services.Interfaces;

namespace JoyleeBook.Authentication.Api.Services;

public sealed class TokenRevocationService(
    IRevokedAccessTokenRepository revokedTokens,
    TimeProvider timeProvider)
    : ITokenRevocationService
{
    public Task<bool> IsRevokedAsync(string jwtId, CancellationToken cancellationToken) =>
        revokedTokens.ExistsAsync(jwtId, cancellationToken);

    public async Task RevokeAsync(
        Guid userAccountId,
        string jwtId,
        DateTimeOffset expiresAtUtc,
        CancellationToken cancellationToken)
    {
        if (await revokedTokens.ExistsAsync(jwtId, cancellationToken))
        {
            return;
        }

        await revokedTokens.AddAsync(new RevokedAccessToken
        {
            Id = Guid.NewGuid(),
            JwtId = jwtId,
            UserAccountId = userAccountId,
            RevokedAtUtc = timeProvider.GetUtcNow(),
            ExpiresAtUtc = expiresAtUtc
        }, cancellationToken);
    }
}
