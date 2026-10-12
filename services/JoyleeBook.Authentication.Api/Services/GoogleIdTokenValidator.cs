using Google.Apis.Auth;
using Microsoft.Extensions.Options;
using JoyleeBook.Authentication.Api.Options;
using JoyleeBook.Authentication.Api.Services.Interfaces;

namespace JoyleeBook.Authentication.Api.Services;

public sealed class GoogleIdTokenValidator(
    IOptions<GoogleAuthenticationOptions> options,
    ILogger<GoogleIdTokenValidator> logger) : IGoogleIdTokenValidator
{
    private readonly GoogleAuthenticationOptions google = options.Value;

    public async Task<GoogleIdentity?> ValidateAsync(string idToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(google.ClientId))
        {
            logger.LogWarning("Google sign-in was requested but GoogleAuthentication:ClientId is not configured.");
            return null;
        }

        GoogleJsonWebSignature.Payload payload;
        try
        {
            payload = await GoogleJsonWebSignature.ValidateAsync(
                idToken,
                new GoogleJsonWebSignature.ValidationSettings { Audience = [google.ClientId] });
        }
        catch (InvalidJwtException exception)
        {
            logger.LogInformation("Rejected Google ID token: {Reason}", exception.Message);
            return null;
        }

        cancellationToken.ThrowIfCancellationRequested();
        return string.IsNullOrWhiteSpace(payload.Subject)
            || string.IsNullOrWhiteSpace(payload.Email)
            || !payload.EmailVerified
                ? null
                : new GoogleIdentity(payload.Subject, payload.Email.Trim());
    }
}
