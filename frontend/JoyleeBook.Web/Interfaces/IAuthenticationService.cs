using JoyleeBook.Web.Models.Authentication;
using JoyleeBook.Web.Models.Common;

namespace JoyleeBook.Web.Interfaces;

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
    Task ClearSessionAsync(CancellationToken cancellationToken = default);
}
