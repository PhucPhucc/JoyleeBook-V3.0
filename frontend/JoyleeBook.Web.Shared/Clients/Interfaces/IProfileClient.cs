using JoyleeBook.Web.Shared.Models.Authentication;
using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Models.Profile;

namespace JoyleeBook.Web.Shared.Clients.Interfaces;

public interface IProfileClient
{
    Task<ApiResponse<ProfileResponse>> GetAsync(CancellationToken cancellationToken = default);

    Task<ApiResponse<ProfileResponse>> UpdateAsync(
        UpdateProfileRequest request,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<AccountResponse>> GetAccountAsync(CancellationToken cancellationToken = default);

    Task<ApiResponse<bool>> ChangePasswordAsync(
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<SignInResponse>> BecomeAuthorAsync(
        BecomeAuthorRequest request,
        CancellationToken cancellationToken = default);
}
