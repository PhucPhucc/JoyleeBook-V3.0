using JoyleeBook.Authentication.Api.Authorization;

namespace JoyleeBook.Authentication.Api.Entities;

public sealed class UserAccount
{
    public Guid Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string NormalizedUsername { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? GoogleSubject { get; set; }
    public string Role { get; set; } = UserRoles.Reader;
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public string? DisplayName { get; set; }
    public string? Bio { get; set; }
    public string? AvatarUrl { get; set; }
    public DateTimeOffset? UpdatedAtUtc { get; set; }
    public string? AuthorTermsVersion { get; set; }
    public DateTimeOffset? AuthorTermsAcceptedAtUtc { get; set; }
}
