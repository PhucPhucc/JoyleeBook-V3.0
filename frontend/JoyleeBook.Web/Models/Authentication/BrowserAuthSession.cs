namespace JoyleeBook.Web.Models.Authentication;

public sealed record BrowserAuthSession(
    string AccessToken,
    string Username,
    DateTimeOffset ExpiresAtUtc);
