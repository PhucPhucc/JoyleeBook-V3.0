using Microsoft.EntityFrameworkCore;
using JoyleeBook.Authentication.Api.Data;
using JoyleeBook.Authentication.Api.Entities;
using JoyleeBook.Authentication.Api.Repositories.Interfaces;

namespace JoyleeBook.Authentication.Api.Repositories;

public sealed class RevokedAccessTokenRepository : IRevokedAccessTokenRepository
{
    private readonly AuthenticationDbContext _database;

    public RevokedAccessTokenRepository(AuthenticationDbContext database)
    {
        _database = database;
    }

    public Task<bool> ExistsAsync(string jwtId, CancellationToken cancellationToken) =>
        _database.RevokedAccessTokens.AnyAsync(token => token.JwtId == jwtId, cancellationToken);

    public async Task AddAsync(RevokedAccessToken revokedToken, CancellationToken cancellationToken)
    {
        _database.RevokedAccessTokens.Add(revokedToken);
        await _database.SaveChangesAsync(cancellationToken);
    }
}
