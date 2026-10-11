using JoyleeBook.Web.Interfaces;
using JoyleeBook.Web.Models.AuthorApplication;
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

    public Task<ApiResponse<AuthorApplicationResponse>> GetAuthorApplicationAsync(
        CancellationToken cancellationToken = default) =>
        apiClient.GetAuthorizedAsync<AuthorApplicationResponse>("/api/auth/me/author-application", cancellationToken);

    public Task<ApiResponse<AuthorApplicationResponse>> SubmitAuthorApplicationAsync(
        SubmitAuthorApplicationRequest request,
        CancellationToken cancellationToken = default) =>
        apiClient.PostAsync<AuthorApplicationResponse>("/api/auth/me/author-application", request, cancellationToken);
}
