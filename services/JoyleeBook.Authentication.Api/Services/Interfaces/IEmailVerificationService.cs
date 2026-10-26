using JoyleeBook.Authentication.Api.Entities;

namespace JoyleeBook.Authentication.Api.Services.Interfaces;

public enum EmailChangeRequestError
{
    None,
    TooManyRequests,
    SendFailed
}

public enum VerifyEmailError
{
    None,
    InvalidOrExpired,
    Taken
}

public sealed record VerifyEmailResult(string? Email, VerifyEmailError Error);

/// <summary>
/// Đổi email qua liên kết xác minh: email cũ vẫn dùng được cho đến khi email mới được xác minh.
/// </summary>
public interface IEmailVerificationService
{
    /// <summary>Email đang chờ xác minh còn hiệu lực của tài khoản, nếu có.</summary>
    Task<string?> GetPendingEmailAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Tạo token mới (vô hiệu yêu cầu cũ) và gửi liên kết tới <paramref name="newEmail"/>. Caller đã kiểm tra email chưa bị dùng.</summary>
    Task<EmailChangeRequestError> RequestChangeAsync(UserAccount account, string newEmail, CancellationToken cancellationToken);

    Task CancelPendingAsync(Guid userId, CancellationToken cancellationToken);

    Task<VerifyEmailResult> VerifyAsync(string token, CancellationToken cancellationToken);
}
