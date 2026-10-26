using JoyleeBook.Authentication.Api.Entities;

namespace JoyleeBook.Authentication.Api.Repositories.Interfaces;

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken);

    Task AddAsync(RefreshToken refreshToken, CancellationToken cancellationToken);

    /// <summary>
    /// Thu hồi token hiện tại và lưu token thay thế trong cùng transaction.
    /// Trả về false nếu token hiện tại đã bị thu hồi bởi request khác.
    /// </summary>
    Task<bool> RotateAsync(
        Guid currentTokenId,
        RefreshToken replacement,
        DateTimeOffset revokedAtUtc,
        CancellationToken cancellationToken);

    Task RevokeSessionAsync(Guid sessionId, DateTimeOffset revokedAtUtc, CancellationToken cancellationToken);

    Task RevokeAllForUserAsync(Guid userAccountId, DateTimeOffset revokedAtUtc, CancellationToken cancellationToken);

    Task DeleteExpiredForUserAsync(Guid userAccountId, DateTimeOffset nowUtc, CancellationToken cancellationToken);
}
