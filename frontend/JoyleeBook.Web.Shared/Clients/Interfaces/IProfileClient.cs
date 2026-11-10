using Microsoft.AspNetCore.Components.Forms;
using JoyleeBook.Web.Shared.Models.Authentication;
using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Models.Profile;

namespace JoyleeBook.Web.Shared.Clients.Interfaces;

public interface IProfileClient
{
    Task<ApiResponse<ProfileResponse>> GetAsync(CancellationToken cancellationToken = default);

    Task<ApiResponse<ProfileResponse>> UpdateAsync(
        UpdateProfileRequest request,
        IBrowserFile? avatarFile = null,
        CancellationToken cancellationToken = default);

    /// <summary>POST /api/auth/verify-email: mở liên kết xác minh email, không cần đăng nhập.</summary>
    Task<ApiResponse<VerifyEmailResponse>> VerifyEmailAsync(
        string token,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<bool>> ChangePasswordAsync(
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<SignInResponse>> BecomeAuthorAsync(
        BecomeAuthorRequest request,
        CancellationToken cancellationToken = default);
}
