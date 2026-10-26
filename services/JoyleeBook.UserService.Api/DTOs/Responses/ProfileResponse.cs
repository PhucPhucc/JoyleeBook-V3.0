namespace JoyleeBook.UserService.Api.DTOs.Responses;

/// <summary>
/// <see cref="UpdatedAtUtc"/> là null khi người dùng chưa lưu hồ sơ lần nào.
/// <see cref="Account"/> lấy từ Authentication API; null khi Authentication tạm thời không phản hồi.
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

/// <summary>
/// Thông tin tài khoản do Authentication sở hữu. <see cref="Email"/> là email đã xác minh;
/// <see cref="PendingEmail"/> là email mới đang chờ người dùng mở liên kết xác minh.
/// </summary>
public sealed record ProfileAccountResponse(
    string? Email,
    DateTimeOffset CreatedAtUtc,
    string? AuthorTermsVersion,
    DateTimeOffset? AuthorTermsAcceptedAtUtc,
    string? PendingEmail);
