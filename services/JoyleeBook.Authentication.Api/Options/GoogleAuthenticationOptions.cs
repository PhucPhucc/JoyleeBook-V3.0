namespace JoyleeBook.Authentication.Api.Options;

public sealed class GoogleAuthenticationOptions
{
    public const string SectionName = "GoogleAuthentication";

    public string ClientId { get; init; } = string.Empty;
}
