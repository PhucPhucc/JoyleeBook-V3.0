namespace JoyleeBook.Authentication.Api.Services.Interfaces;

public interface ITokenRevocationService
{
    Task<bool> IsRevokedAsync(string jwtId, CancellationToken cancellationToken);

    Task RevokeAsync(
        Guid userAccountId,
        string jwtId,
        DateTimeOffset expiresAtUtc,
        CancellationToken cancellationToken);
}
