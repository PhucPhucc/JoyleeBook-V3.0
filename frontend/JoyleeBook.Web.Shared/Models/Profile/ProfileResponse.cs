namespace JoyleeBook.Web.Shared.Models.Profile;

/// <summary>
/// User API gộp sẵn <see cref="Account"/> từ Authentication API; null khi Authentication tạm thời không phản hồi.
/// </summary>
public sealed record ProfileResponse(
    Guid Id,
    string Username,
    string Role,
    string? DisplayName,
    string? Bio,
    string? AvatarUrl,
    DateTimeOffset? UpdatedAtUtc,
    ProfileAccountResponse? Account);
