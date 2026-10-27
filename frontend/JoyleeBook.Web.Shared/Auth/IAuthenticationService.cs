using JoyleeBook.Web.Shared.Models.Authentication;
using JoyleeBook.Web.Shared.Models.Common;

namespace JoyleeBook.Web.Shared.Auth;

public interface IAuthenticationService
{
    event Action? SessionChanged;

    bool IsSignedIn { get; }
    Guid? UserId { get; }
    string? Username { get; }
    string? Role { get; }
    bool CanManageSeries { get; }
    bool CanManageUsers { get; }

    Task InitializeAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Đăng ký rồi đăng nhập. Thành công thì <c>Data</c> chứa mã hoàn tất đăng nhập dùng một lần;
    /// trang phải render <c>LoginCompletionForm</c> để trình duyệt POST mã đó và ghi cookie.
    /// </summary>
    Task<ApiResponse<LoginCompletion>> SignUpAsync(
        SignUpRequest request,
        string? returnUrl,
        CancellationToken cancellationToken = default);

    /// <inheritdoc cref="SignUpAsync" />
    Task<ApiResponse<LoginCompletion>> SignInAsync(
        SignInRequest request,
        string? returnUrl,
        CancellationToken cancellationToken = default);

    /// <inheritdoc cref="SignUpAsync" />
    Task<ApiResponse<LoginCompletion>> SignInWithGoogleAsync(
        string idToken,
        string? returnUrl,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<bool>> SignOutAsync(CancellationToken cancellationToken = default);

    /// <summary>Bỏ kết quả đăng nhập chưa hoàn tất (vd tài khoản thuộc app khác) và thu hồi token của nó.</summary>
    Task DiscardLoginAsync(LoginCompletion completion, CancellationToken cancellationToken = default);

    /// <summary>
    /// Thay token của phiên hiện tại bằng token mới do API cấp (ví dụ sau khi được nâng role).
    /// Trả về false nếu chưa đăng nhập hoặc token không hợp lệ.
    /// </summary>
    Task<bool> ApplySessionAsync(SignInResponse response, CancellationToken cancellationToken = default);

    Task ClearSessionAsync(CancellationToken cancellationToken = default);
}
