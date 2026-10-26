namespace JoyleeBook.Web.Shared.Models.Profile;

/// <summary>
/// <c>Email</c>: null = giữ nguyên, chuỗi rỗng = xóa ngay, giá trị khác = gửi liên kết xác minh tới email đó
/// (email hiện tại chỉ đổi sau khi xác minh). Đổi hoặc xóa email cần <c>CurrentPassword</c>.
/// </summary>
public sealed record UpdateProfileRequest(
    string? DisplayName,
    string? Bio,
    string? AvatarUrl,
    string? Email,
    string? CurrentPassword = null);
