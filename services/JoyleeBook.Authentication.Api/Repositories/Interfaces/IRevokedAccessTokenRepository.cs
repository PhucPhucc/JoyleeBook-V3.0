using JoyleeBook.Authentication.Api.Entities;

namespace JoyleeBook.Authentication.Api.Repositories.Interfaces;

public interface IRevokedAccessTokenRepository
{
    Task<bool> ExistsAsync(string jwtId, CancellationToken cancellationToken);

    Task AddAsync(RevokedAccessToken revokedToken, CancellationToken cancellationToken);
}
