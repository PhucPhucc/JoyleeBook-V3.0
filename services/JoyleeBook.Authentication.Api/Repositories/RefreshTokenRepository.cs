using Microsoft.EntityFrameworkCore;
using JoyleeBook.Authentication.Api.Data;
using JoyleeBook.Authentication.Api.Entities;
using JoyleeBook.Authentication.Api.Repositories.Interfaces;

namespace JoyleeBook.Authentication.Api.Repositories;

public sealed class RefreshTokenRepository(AuthenticationDbContext database) : IRefreshTokenRepository
{
    public Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken) =>
        database.RefreshTokens
            .AsNoTracking()
            .SingleOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);

    public async Task AddAsync(RefreshToken refreshToken, CancellationToken cancellationToken)
    {
        database.RefreshTokens.Add(refreshToken);
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> RotateAsync(
        Guid currentTokenId,
        RefreshToken replacement,
        DateTimeOffset revokedAtUtc,
        CancellationToken cancellationToken)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        // Điều kiện RevokedAtUtc IS NULL đảm bảo chỉ một request song song xoay vòng được token.
        var revoked = await database.RefreshTokens
            .Where(token => token.Id == currentTokenId && token.RevokedAtUtc == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(token => token.RevokedAtUtc, (DateTimeOffset?)revokedAtUtc)
                .SetProperty(token => token.ReplacedByTokenId, (Guid?)replacement.Id),
                cancellationToken);
        if (revoked == 0)
        {
            return false;
        }

        database.RefreshTokens.Add(replacement);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public Task RevokeSessionAsync(
        Guid sessionId,
        DateTimeOffset revokedAtUtc,
        CancellationToken cancellationToken) =>
        database.RefreshTokens
            .Where(token => token.SessionId == sessionId && token.RevokedAtUtc == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(token => token.RevokedAtUtc, (DateTimeOffset?)revokedAtUtc),
                cancellationToken);

    public Task RevokeAllForUserAsync(
        Guid userAccountId,
        DateTimeOffset revokedAtUtc,
        CancellationToken cancellationToken) =>
        database.RefreshTokens
            .Where(token => token.UserAccountId == userAccountId && token.RevokedAtUtc == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(token => token.RevokedAtUtc, (DateTimeOffset?)revokedAtUtc),
                cancellationToken);

    public Task DeleteExpiredForUserAsync(
        Guid userAccountId,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken) =>
        database.RefreshTokens
            .Where(token => token.UserAccountId == userAccountId && token.ExpiresAtUtc <= nowUtc)
            .ExecuteDeleteAsync(cancellationToken);
}
