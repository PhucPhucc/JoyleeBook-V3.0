using JoyleeBook.Web.Shared.Clients.Interfaces;
using JoyleeBook.Web.Shared.Models.Authentication;
using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Models.Profile;
using JoyleeBook.Web.Shared.Http;

namespace JoyleeBook.Web.Shared.Clients;

public sealed class ProfileClient(IApiClient apiClient) : IProfileClient
{
    public Task<ApiResponse<ProfileResponse>> GetAsync(CancellationToken cancellationToken = default) =>
        apiClient.GetAuthorizedAsync<ProfileResponse>("/api/profiles/me", cancellationToken);

    public Task<ApiResponse<ProfileResponse>> UpdateAsync(
        UpdateProfileRequest request,
        CancellationToken cancellationToken = default) =>
        apiClient.PutAsync<ProfileResponse>("/api/profiles/me", request, cancellationToken);

    public Task<ApiResponse<VerifyEmailResponse>> VerifyEmailAsync(
        string token,
        CancellationToken cancellationToken = default) =>
        apiClient.PostAsync<VerifyEmailResponse>("/api/auth/verify-email", new VerifyEmailRequest(token), cancellationToken);

    public Task<ApiResponse<bool>> ChangePasswordAsync(
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default) =>
        apiClient.PutNoContentAsync("/api/auth/me/password", request, cancellationToken);

    public Task<ApiResponse<SignInResponse>> BecomeAuthorAsync(
        BecomeAuthorRequest request,
        CancellationToken cancellationToken = default) =>
        apiClient.PostAsync<SignInResponse>("/api/auth/me/become-author", request, cancellationToken);
}
