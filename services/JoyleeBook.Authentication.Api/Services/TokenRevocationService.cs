using Microsoft.EntityFrameworkCore;
using JoyleeBook.Authentication.Api.Data;
using JoyleeBook.Authentication.Api.Entities;
using JoyleeBook.Authentication.Api.Services.Interfaces;

namespace JoyleeBook.Authentication.Api.Services;

public sealed class TokenRevocationService(AuthenticationDbContext database, TimeProvider timeProvider)
    : ITokenRevocationService
{
    public Task<bool> IsRevokedAsync(string jwtId, CancellationToken cancellationToken) =>
        database.RevokedAccessTokens.AnyAsync(token => token.JwtId == jwtId, cancellationToken);

    public async Task RevokeAsync(
        Guid userAccountId,
        string jwtId,
        DateTimeOffset expiresAtUtc,
        CancellationToken cancellationToken)
    {
        if (await IsRevokedAsync(jwtId, cancellationToken))
        {
            return;
        }

        database.RevokedAccessTokens.Add(new RevokedAccessToken
        {
            Id = Guid.NewGuid(),
            JwtId = jwtId,
            UserAccountId = userAccountId,
            RevokedAtUtc = timeProvider.GetUtcNow(),
            ExpiresAtUtc = expiresAtUtc
        });
        await database.SaveChangesAsync(cancellationToken);
    }
}
