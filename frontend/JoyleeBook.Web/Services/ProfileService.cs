using JoyleeBook.Web.Interfaces;
using JoyleeBook.Web.Models.Authentication;
using JoyleeBook.Web.Models.Common;
using JoyleeBook.Web.Models.Profile;
using JoyleeBook.Web.Services.Common;

namespace JoyleeBook.Web.Services;

public sealed class ProfileService(IApiClient apiClient) : IProfileService
{
    public Task<ApiResponse<ProfileResponse>> GetAsync(CancellationToken cancellationToken = default) =>
        apiClient.GetAuthorizedAsync<ProfileResponse>("/api/auth/me", cancellationToken);

    public Task<ApiResponse<ProfileResponse>> UpdateAsync(
        UpdateProfileRequest request,
        CancellationToken cancellationToken = default) =>
        apiClient.PutAsync<ProfileResponse>("/api/auth/me", request, cancellationToken);

    public Task<ApiResponse<bool>> ChangePasswordAsync(
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default) =>
        apiClient.PutNoContentAsync("/api/auth/me/password", request, cancellationToken);

    public Task<ApiResponse<SignInResponse>> BecomeAuthorAsync(
        BecomeAuthorRequest request,
        CancellationToken cancellationToken = default) =>
        apiClient.PostAsync<SignInResponse>("/api/auth/me/become-author", request, cancellationToken);
}
