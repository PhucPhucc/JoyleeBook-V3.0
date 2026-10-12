namespace JoyleeBook.Authentication.Api.Services.Interfaces;

public sealed record GoogleIdentity(string Subject, string Email);

public interface IGoogleIdTokenValidator
{
    Task<GoogleIdentity?> ValidateAsync(string idToken, CancellationToken cancellationToken);
}
