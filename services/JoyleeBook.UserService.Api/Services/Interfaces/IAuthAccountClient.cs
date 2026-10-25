using JoyleeBook.UserService.Api.Common;

namespace JoyleeBook.UserService.Api.Services.Interfaces;

/// <summary>
/// Gọi Authentication API thay người dùng bằng chính header Authorization mà Gateway chuyển tiếp.
/// </summary>
public interface IAuthAccountClient
{
    Task<Result<AccountInfo>> GetAccountAsync(string authorization, CancellationToken cancellationToken);

    /// <summary>Chuỗi rỗng xóa email ngay; email mới được gửi liên kết xác minh và nằm ở <see cref="AccountInfo.PendingEmail"/>.</summary>
    Task<Result<AccountInfo>> UpdateEmailAsync(
        string authorization,
        string email,
        string? currentPassword,
        CancellationToken cancellationToken);
}

public sealed record AccountInfo(
    string? Email,
    DateTimeOffset CreatedAtUtc,
    string? AuthorTermsVersion,
    DateTimeOffset? AuthorTermsAcceptedAtUtc,
    string? PendingEmail);
