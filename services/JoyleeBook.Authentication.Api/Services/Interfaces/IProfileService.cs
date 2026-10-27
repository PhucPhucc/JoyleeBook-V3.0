using JoyleeBook.Authentication.Api.DTOs.Requests;
using JoyleeBook.Authentication.Api.DTOs.Responses;

namespace JoyleeBook.Authentication.Api.Services.Interfaces;

public enum ChangePasswordError
{
    None,
    NotFound,
    InvalidCurrentPassword,
    PasswordNotSet,
    PasswordAttemptsExceeded
}

public enum BecomeAuthorError
{
    None,
    NotFound,
    NotEligible,
    OutdatedTerms
}

public sealed record BecomeAuthorResult(SignInResponse? Token, BecomeAuthorError Error);

public enum UpdateEmailError
{
    None,
    NotFound,
    Taken,
    TooManyRequests,
    SendFailed,
    InvalidPassword,
    PasswordNotSet,
    PasswordAttemptsExceeded
}

public sealed record UpdateEmailResult(AccountResponse? Account, UpdateEmailError Error);

public interface IProfileService
{
    Task<AccountResponse?> GetAccountAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Yêu cầu đổi email của chính người gọi (User API gọi khi người dùng sửa email trong hồ sơ).
    /// Email mới được gửi liên kết xác minh và chỉ thay email hiện tại sau khi xác minh; xóa email áp dụng ngay.
    /// </summary>
    Task<UpdateEmailResult> UpdateEmailAsync(
        Guid userId,
        UpdateEmailRequest request,
        CancellationToken cancellationToken);

    Task<ChangePasswordError> ChangePasswordAsync(
        Guid userId,
        string currentJwtId,
        DateTimeOffset currentTokenExpiresAtUtc,
        ChangePasswordRequest request,
        CancellationToken cancellationToken);

    /// <summary>
    /// Nâng Reader thành Author khi chấp nhận điều khoản hiện hành, thu hồi token cũ và cấp token mới mang role Author.
    /// </summary>
    Task<BecomeAuthorResult> BecomeAuthorAsync(
        Guid userId,
        string currentJwtId,
        DateTimeOffset currentTokenExpiresAtUtc,
        Guid? currentSessionId,
        BecomeAuthorRequest request,
        CancellationToken cancellationToken);
}
