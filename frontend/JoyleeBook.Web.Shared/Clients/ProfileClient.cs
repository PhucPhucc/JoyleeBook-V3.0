using System.Net.Http.Headers;
using Microsoft.AspNetCore.Components.Forms;
using JoyleeBook.Web.Shared.Clients.Interfaces;
using JoyleeBook.Web.Shared.Models.Authentication;
using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Models.Profile;
using JoyleeBook.Web.Shared.Http;

namespace JoyleeBook.Web.Shared.Clients;

public sealed class ProfileClient : IProfileClient
{
    private readonly IApiClient _apiClient;

    public ProfileClient(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public Task<ApiResponse<ProfileResponse>> GetAsync(CancellationToken cancellationToken = default) =>
        _apiClient.GetAuthorizedAsync<ProfileResponse>("/api/profiles/me", cancellationToken);

    public async Task<ApiResponse<ProfileResponse>> UpdateAsync(
        UpdateProfileRequest request,
        IBrowserFile? avatarFile = null,
        CancellationToken cancellationToken = default)
    {
        if (avatarFile is null)
        {
            return await _apiClient.PutAsync<ProfileResponse>("/api/profiles/me", request, cancellationToken);
        }

        using var formData = new MultipartFormDataContent();
        var fileStream = avatarFile.OpenReadStream(maxAllowedSize: 2 * 1024 * 1024);
        var streamContent = new StreamContent(fileStream);
        streamContent.Headers.ContentType = MediaTypeHeaderValue.Parse(
            string.IsNullOrWhiteSpace(avatarFile.ContentType) ? "application/octet-stream" : avatarFile.ContentType);
        formData.Add(streamContent, "AvatarFile", avatarFile.Name);

        if (!string.IsNullOrWhiteSpace(request.DisplayName))
        {
            formData.Add(new StringContent(request.DisplayName), "DisplayName");
        }
        if (!string.IsNullOrWhiteSpace(request.Bio))
        {
            formData.Add(new StringContent(request.Bio), "Bio");
        }
        if (!string.IsNullOrWhiteSpace(request.AvatarUrl))
        {
            formData.Add(new StringContent(request.AvatarUrl), "AvatarUrl");
        }
        if (request.Email is not null)
        {
            formData.Add(new StringContent(request.Email), "Email");
        }
        if (!string.IsNullOrWhiteSpace(request.CurrentPassword))
        {
            formData.Add(new StringContent(request.CurrentPassword), "CurrentPassword");
        }

        return await _apiClient.PutMultipartAsync<ProfileResponse>("/api/profiles/me", formData, cancellationToken);
    }

    public Task<ApiResponse<VerifyEmailResponse>> VerifyEmailAsync(
        string token,
        CancellationToken cancellationToken = default) =>
        _apiClient.PostAsync<VerifyEmailResponse>("/api/auth/verify-email", new VerifyEmailRequest(token), cancellationToken);

    public Task<ApiResponse<bool>> ChangePasswordAsync(
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default) =>
        _apiClient.PutNoContentAsync("/api/auth/me/password", request, cancellationToken);

    public Task<ApiResponse<SignInResponse>> BecomeAuthorAsync(
        BecomeAuthorRequest request,
        CancellationToken cancellationToken = default) =>
        _apiClient.PostAsync<SignInResponse>("/api/auth/me/become-author", request, cancellationToken);
}
