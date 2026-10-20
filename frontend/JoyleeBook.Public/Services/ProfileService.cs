using JoyleeBook.Public.Interfaces;
using JoyleeBook.Web.Shared.Models.Authentication;
using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Models.Profile;
using JoyleeBook.Public.Services.Common;

namespace JoyleeBook.Public.Services;

public sealed class ProfileService(IApiClient apiClient) : IProfileService
{
    public Task<ApiResponse<ProfileResponse>> GetAsync(CancellationToken cancellationToken = default) =>
        apiClient.GetAuthorizedAsync<ProfileResponse>("/api/profiles/me", cancellationToken);

    public Task<ApiResponse<ProfileResponse>> UpdateAsync(
        UpdateProfileRequest request,
        CancellationToken cancellationToken = default) =>
        apiClient.PutAsync<ProfileResponse>("/api/profiles/me", request, cancellationToken);

    public Task<ApiResponse<AccountResponse>> GetAccountAsync(CancellationToken cancellationToken = default) =>
        apiClient.GetAuthorizedAsync<AccountResponse>("/api/auth/me/account", cancellationToken);

    public Task<ApiResponse<bool>> ChangePasswordAsync(
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default) =>
        apiClient.PutNoContentAsync("/api/auth/me/password", request, cancellationToken);

    public Task<ApiResponse<SignInResponse>> BecomeAuthorAsync(
        BecomeAuthorRequest request,
        CancellationToken cancellationToken = default) =>
        apiClient.PostAsync<SignInResponse>("/api/auth/me/become-author", request, cancellationToken);
}
