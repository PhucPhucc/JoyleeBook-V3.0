namespace JoyleeBook.UserService.Api.Entities;

/// <summary>
/// Hồ sơ của một tài khoản. <see cref="UserId"/> là Id tài khoản trong Authentication (không có khóa ngoại liên database).
/// </summary>
public sealed class UserProfile
{
    public Guid UserId { get; set; }

    public string? DisplayName { get; set; }

    public string? Bio { get; set; }

    public string? AvatarUrl { get; set; }

    public string? Email { get; set; }

    /// <summary>Thời điểm hồ sơ được lưu lần đầu.</summary>
    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset? UpdatedAtUtc { get; set; }
}
