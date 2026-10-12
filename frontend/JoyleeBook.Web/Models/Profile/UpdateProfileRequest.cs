namespace JoyleeBook.Web.Models.Profile;

public sealed record UpdateProfileRequest(
    string? DisplayName,
    string? Bio,
    string? AvatarUrl,
    string? Email);
