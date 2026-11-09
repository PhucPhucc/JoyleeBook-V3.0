using JoyleeBook.Web.Shared.Clients.Interfaces;
using JoyleeBook.Web.Shared.Http;
using JoyleeBook.Web.Shared.Models.Authentication;
using JoyleeBook.Web.Shared.Models.Common;

namespace JoyleeBook.Web.Shared.Clients;

public sealed class PasswordResetClient : IPasswordResetClient
{
    private readonly IApiClient _apiClient;

    public PasswordResetClient(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public Task<ApiResponse<object>> RequestResetAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default) =>
        _apiClient.PostAsync<object>("/api/auth/forgot-password", request, cancellationToken);

    public Task<ApiResponse<object>> ValidateTokenAsync(string email, string token, CancellationToken cancellationToken = default) =>
        _apiClient.GetAsync<object>(
            $"/api/auth/validate-reset-token?email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}",
            cancellationToken);

    public Task<ApiResponse<object>> ResetAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default) =>
        _apiClient.PostAsync<object>("/api/auth/reset-password", request, cancellationToken);
}
