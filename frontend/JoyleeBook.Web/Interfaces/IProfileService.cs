using JoyleeBook.Web.Models.AuthorApplication;
using JoyleeBook.Web.Models.Common;
using JoyleeBook.Web.Models.Profile;

namespace JoyleeBook.Web.Interfaces;

public interface IProfileService
{
    Task<ApiResponse<ProfileResponse>> GetAsync(CancellationToken cancellationToken = default);

    Task<ApiResponse<ProfileResponse>> UpdateAsync(
        UpdateProfileRequest request,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<bool>> ChangePasswordAsync(
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<AuthorApplicationResponse>> GetAuthorApplicationAsync(CancellationToken cancellationToken = default);

    Task<ApiResponse<AuthorApplicationResponse>> SubmitAuthorApplicationAsync(
        SubmitAuthorApplicationRequest request,
        CancellationToken cancellationToken = default);
}
