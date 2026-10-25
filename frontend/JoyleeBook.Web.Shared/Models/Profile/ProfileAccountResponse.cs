namespace JoyleeBook.Web.Shared.Models.Profile;

/// <summary>
/// Thông tin tài khoản do Authentication sở hữu: email đã xác minh, ngày tham gia, điều khoản tác giả.
/// <see cref="PendingEmail"/> là email mới đang chờ người dùng mở liên kết xác minh.
/// </summary>
public sealed record ProfileAccountResponse(
    string? Email,
    DateTimeOffset CreatedAtUtc,
    string? AuthorTermsVersion,
    DateTimeOffset? AuthorTermsAcceptedAtUtc,
    string? PendingEmail = null);
