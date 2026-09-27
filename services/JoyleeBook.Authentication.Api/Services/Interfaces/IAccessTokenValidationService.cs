namespace JoyleeBook.Authentication.Api.Services.Interfaces;

public interface IAccessTokenValidationService
{
    Task<bool> IsValidAsync(
        string jwtId,
        Guid userAccountId,
        string role,
        CancellationToken cancellationToken);
}
