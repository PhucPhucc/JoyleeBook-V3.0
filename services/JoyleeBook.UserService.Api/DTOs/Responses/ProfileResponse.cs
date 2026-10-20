namespace JoyleeBook.UserService.Api.DTOs.Responses;

/// <summary>
/// <see cref="UpdatedAtUtc"/> là null khi người dùng chưa lưu hồ sơ lần nào.
/// </summary>
public sealed record ProfileResponse(
    Guid Id,
    string Username,
    string Role,
    string? DisplayName,
    string? Bio,
    string? AvatarUrl,
    string? Email,
    DateTimeOffset? UpdatedAtUtc);
