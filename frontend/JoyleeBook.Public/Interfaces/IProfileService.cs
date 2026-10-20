using JoyleeBook.Public.Models.Authentication;
using JoyleeBook.Public.Models.Common;
using JoyleeBook.Public.Models.Profile;

namespace JoyleeBook.Public.Interfaces;

public interface IProfileService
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
