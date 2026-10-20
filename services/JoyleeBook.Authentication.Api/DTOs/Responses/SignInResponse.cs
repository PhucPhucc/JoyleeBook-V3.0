namespace JoyleeBook.Authentication.Api.DTOs.Responses;

public sealed record SignInResponse(
    string AccessToken,
    string TokenType,
    DateTimeOffset ExpiresAtUtc,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAtUtc);
