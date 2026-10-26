using Google.Apis.Auth;
using Microsoft.Extensions.Options;
using JoyleeBook.Authentication.Api.Options;
using JoyleeBook.Authentication.Api.Services.Interfaces;

namespace JoyleeBook.Authentication.Api.Services;

public sealed class GoogleIdTokenValidator : IGoogleIdTokenValidator
{
    private readonly GoogleAuthenticationOptions _google;
    private readonly ILogger<GoogleIdTokenValidator> _logger;

    public GoogleIdTokenValidator(
        IOptions<GoogleAuthenticationOptions> options,
        ILogger<GoogleIdTokenValidator> logger)
    {
        _logger = logger;
        _google = options.Value;
    }

    public async Task<GoogleIdentity?> ValidateAsync(string idToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_google.ClientId))
        {
            _logger.LogWarning("Google sign-in was requested but GoogleAuthentication:ClientId is not configured.");
            throw new GoogleSignInUnavailableException("Google sign-in is not configured.");
        }

        GoogleJsonWebSignature.Payload payload;
        try
        {
            payload = await GoogleJsonWebSignature.ValidateAsync(
                idToken,
                new GoogleJsonWebSignature.ValidationSettings { Audience = [_google.ClientId] });
        }
        catch (InvalidJwtException exception)
        {
            _logger.LogInformation("Rejected Google ID token: {Reason}", exception.Message);
            return null;
        }
        catch (Exception exception) when (exception is not OperationCanceledException
                                          || !cancellationToken.IsCancellationRequested)
        {
            // Thường do không tải được chứng chỉ của Google; không để lộ thành lỗi 500.
            _logger.LogWarning(exception, "Could not validate the Google ID token.");
            throw new GoogleSignInUnavailableException("Google sign-in is temporarily unavailable.", exception);
        }

        cancellationToken.ThrowIfCancellationRequested();
        return string.IsNullOrWhiteSpace(payload.Subject)
            || string.IsNullOrWhiteSpace(payload.Email)
            || !payload.EmailVerified
                ? null
                : new GoogleIdentity(payload.Subject, payload.Email.Trim());
    }
}
