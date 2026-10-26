namespace JoyleeBook.Authentication.Api.DTOs.Responses;

/// <summary>
/// Thông tin tài khoản của chính người gọi do Authentication sở hữu. Hồ sơ hiển thị thuộc User API.
/// <see cref="Email"/> là email đã xác minh dùng để đăng nhập/khôi phục mật khẩu;
/// <see cref="PendingEmail"/> là email mới đang chờ người dùng mở liên kết xác minh.
/// </summary>
public sealed record AccountResponse(
    string? Email,
    DateTimeOffset CreatedAtUtc,
    string? AuthorTermsVersion,
    DateTimeOffset? AuthorTermsAcceptedAtUtc,
    string? PendingEmail = null);
