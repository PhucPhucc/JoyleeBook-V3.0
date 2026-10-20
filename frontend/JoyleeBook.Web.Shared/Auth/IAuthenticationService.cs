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
    /// Đăng ký rồi đăng nhập. Thành công thì <c>Data</c> là URL hoàn tất đăng nhập dùng một lần;
    /// trang phải gọi <c>NavigateTo(url, forceLoad: true)</c> để HTTP request đó ghi cookie.
    /// </summary>
    Task<ApiResponse<string>> SignUpAsync(
        SignUpRequest request,
        string? returnUrl,
        CancellationToken cancellationToken = default);

    /// <inheritdoc cref="SignUpAsync" />
    Task<ApiResponse<string>> SignInAsync(
        SignInRequest request,
        string? returnUrl,
        CancellationToken cancellationToken = default);

    /// <inheritdoc cref="SignUpAsync" />
    Task<ApiResponse<string>> SignInWithGoogleAsync(
        string idToken,
        string? returnUrl,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<bool>> SignOutAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Thay token của phiên hiện tại bằng token mới do API cấp (ví dụ sau khi được nâng role).
    /// Trả về false nếu chưa đăng nhập hoặc token không hợp lệ.
    /// </summary>
    Task<bool> ApplySessionAsync(SignInResponse response, CancellationToken cancellationToken = default);

    Task ClearSessionAsync(CancellationToken cancellationToken = default);
}
