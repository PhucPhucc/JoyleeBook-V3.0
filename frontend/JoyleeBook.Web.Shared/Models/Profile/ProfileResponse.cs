namespace JoyleeBook.Web.Shared.Models.Profile;

public sealed record ProfileResponse(
    Guid Id,
    string Username,
    string Role,
    string? DisplayName,
    string? Bio,
    string? AvatarUrl,
    string? Email,
    DateTimeOffset? UpdatedAtUtc);
