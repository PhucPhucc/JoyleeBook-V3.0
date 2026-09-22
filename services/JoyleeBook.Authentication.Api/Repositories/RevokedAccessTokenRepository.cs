using Microsoft.EntityFrameworkCore;
using JoyleeBook.Authentication.Api.Data;
using JoyleeBook.Authentication.Api.Entities;
using JoyleeBook.Authentication.Api.Repositories.Interfaces;

namespace JoyleeBook.Authentication.Api.Repositories;

public sealed class RevokedAccessTokenRepository(AuthenticationDbContext database)
    : IRevokedAccessTokenRepository
{
    public Task<bool> ExistsAsync(string jwtId, CancellationToken cancellationToken) =>
        database.RevokedAccessTokens.AnyAsync(token => token.JwtId == jwtId, cancellationToken);

    public async Task AddAsync(RevokedAccessToken revokedToken, CancellationToken cancellationToken)
    {
        database.RevokedAccessTokens.Add(revokedToken);
        await database.SaveChangesAsync(cancellationToken);
    }
}
