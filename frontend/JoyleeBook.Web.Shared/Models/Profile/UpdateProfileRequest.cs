namespace JoyleeBook.Web.Shared.Models.Profile;

public sealed record UpdateProfileRequest(
    string? DisplayName,
    string? Bio,
    string? AvatarUrl,
    string? Email);
