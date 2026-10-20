namespace JoyleeBook.Public.Models.Authentication;

public sealed record BrowserAuthSession(
    string AccessToken,
    string Username,
    DateTimeOffset ExpiresAtUtc);
