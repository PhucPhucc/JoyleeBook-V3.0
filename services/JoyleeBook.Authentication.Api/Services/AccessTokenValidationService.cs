using JoyleeBook.Authentication.Api.Repositories.Interfaces;
using JoyleeBook.Authentication.Api.Services.Interfaces;

namespace JoyleeBook.Authentication.Api.Services;

public sealed class AccessTokenValidationService(
    IUserAccountRepository userAccounts,
    ITokenRevocationService tokenRevocation) : IAccessTokenValidationService
{
    public async Task<bool> IsValidAsync(
        string jwtId,
        Guid userAccountId,
        string role,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(jwtId)
            || userAccountId == Guid.Empty
            || string.IsNullOrWhiteSpace(role)
            || await tokenRevocation.IsRevokedAsync(jwtId, cancellationToken))
        {
            return false;
        }

        var account = await userAccounts.FindByIdAsync(userAccountId, cancellationToken);
        return account is not null
            && account.IsActive
            && string.Equals(account.Role, role, StringComparison.Ordinal);
    }
}
