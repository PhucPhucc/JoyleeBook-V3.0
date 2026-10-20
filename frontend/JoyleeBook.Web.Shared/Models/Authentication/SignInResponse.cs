namespace JoyleeBook.Web.Shared.Models.Authentication;

public sealed record SignInResponse(
    string AccessToken,
    string TokenType,
    DateTimeOffset ExpiresAtUtc,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAtUtc);
