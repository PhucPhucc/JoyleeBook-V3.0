namespace JoyleeBook.Web.Shared.Models.Authentication;

public sealed record BrowserAuthSession(
    string AccessToken,
    string Username,
    DateTimeOffset ExpiresAtUtc);
