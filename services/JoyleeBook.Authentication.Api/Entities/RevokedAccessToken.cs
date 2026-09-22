namespace JoyleeBook.Authentication.Api.Entities;

public sealed class RevokedAccessToken
{
    public Guid Id { get; set; }
    public string JwtId { get; set; } = string.Empty;
    public Guid UserAccountId { get; set; }
    public DateTimeOffset RevokedAtUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public UserAccount UserAccount { get; set; } = null!;
}
