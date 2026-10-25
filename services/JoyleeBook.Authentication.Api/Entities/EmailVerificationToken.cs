namespace JoyleeBook.Authentication.Api.Entities;

/// <summary>
/// Yêu cầu đổi email đang chờ xác minh. <see cref="UserAccount.Email"/> chỉ đổi sang <see cref="NewEmail"/>
/// khi người dùng mở liên kết trong email; chỉ lưu SHA-256 của token.
/// </summary>
public sealed class EmailVerificationToken
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string NewEmail { get; set; } = string.Empty;
    public string TokenHash { get; set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    // Đặt khi đã xác minh hoặc bị thay bằng yêu cầu mới/hủy.
    public DateTimeOffset? UsedAtUtc { get; set; }
}
