namespace JoyleeBook.Authentication.Api.DTOs;

public sealed record SignInResponse(string AccessToken, string TokenType, DateTimeOffset ExpiresAtUtc);
