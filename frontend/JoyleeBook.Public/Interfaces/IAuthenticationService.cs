using JoyleeBook.Web.Shared.Models.Authentication;
using JoyleeBook.Web.Shared.Models.Common;

namespace JoyleeBook.Public.Interfaces;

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
    Task<ApiResponse<SignInResponse>> SignUpAsync(
        SignUpRequest request,
        CancellationToken cancellationToken = default);
    Task<ApiResponse<SignInResponse>> SignInAsync(
        SignInRequest request,
        CancellationToken cancellationToken = default);
    Task<ApiResponse<SignInResponse>> SignInWithGoogleAsync(
        string idToken,
        CancellationToken cancellationToken = default);
    Task<ApiResponse<bool>> SignOutAsync(CancellationToken cancellationToken = default);
    /// <summary>
    /// Thay phiên hiện tại bằng token mới do API cấp (ví dụ sau khi được nâng role), giữ nguyên username.
    /// Trả về false nếu chưa đăng nhập hoặc token không hợp lệ.
    /// </summary>
    Task<bool> ApplySessionAsync(SignInResponse response, CancellationToken cancellationToken = default);
    Task ClearSessionAsync(CancellationToken cancellationToken = default);
}
