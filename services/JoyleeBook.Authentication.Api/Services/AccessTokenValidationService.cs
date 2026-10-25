using JoyleeBook.Authentication.Api.Repositories.Interfaces;
using JoyleeBook.Authentication.Api.Services.Interfaces;

namespace JoyleeBook.Authentication.Api.Services;

public sealed class AccessTokenValidationService : IAccessTokenValidationService
{
    private readonly IUserAccountRepository _userAccounts;
    private readonly ITokenRevocationService _tokenRevocation;

    public AccessTokenValidationService(
        IUserAccountRepository userAccounts,
        ITokenRevocationService tokenRevocation)
    {
        _userAccounts = userAccounts;
        _tokenRevocation = tokenRevocation;
    }

    public async Task<bool> IsValidAsync(
        string jwtId,
        Guid userAccountId,
        string role,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(jwtId)
            || userAccountId == Guid.Empty
            || string.IsNullOrWhiteSpace(role)
            || await _tokenRevocation.IsRevokedAsync(jwtId, cancellationToken))
        {
            return false;
        }

        var account = await _userAccounts.FindByIdAsync(userAccountId, cancellationToken);
        return account is not null
            && account.IsActive
            && string.Equals(account.Role, role, StringComparison.Ordinal);
    }
}
