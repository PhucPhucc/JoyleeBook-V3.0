namespace JoyleeBook.Authentication.Api.Entities;

public sealed class RefreshToken
{
    public Guid Id { get; set; }
    public Guid UserAccountId { get; set; }
    // Mọi refresh token xoay vòng từ cùng một lần đăng nhập dùng chung SessionId (claim "sid" trong access token).
    public Guid SessionId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public DateTimeOffset? RevokedAtUtc { get; set; }
    public Guid? ReplacedByTokenId { get; set; }
    public UserAccount UserAccount { get; set; } = null!;
}
