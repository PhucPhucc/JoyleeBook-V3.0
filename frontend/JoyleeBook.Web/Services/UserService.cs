using JoyleeBook.Web.Interfaces;
using JoyleeBook.Web.Models.Common;
using JoyleeBook.Web.Models.User;
using JoyleeBook.Web.Services.Common;

namespace JoyleeBook.Web.Services;

public sealed class UserService(IApiClient apiClient) : IUserService
{
    public Task<ApiResponse<List<UserResponse>>> GetAllAsync(CancellationToken cancellationToken = default) =>
        apiClient.GetAuthorizedAsync<List<UserResponse>>("/api/users", cancellationToken);

    public Task<ApiResponse<UserResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        apiClient.GetAuthorizedAsync<UserResponse>($"/api/users/{id}", cancellationToken);

    public Task<ApiResponse<UserResponse>> CreateAsync(
        CreateUserRequest request,
        CancellationToken cancellationToken = default) =>
        apiClient.PostAsync<UserResponse>("/api/users", request, cancellationToken);

    public Task<ApiResponse<UserResponse>> UpdateAsync(
        Guid id,
        UpdateUserRequest request,
        CancellationToken cancellationToken = default) =>
        apiClient.PutAsync<UserResponse>($"/api/users/{id}", request, cancellationToken);

    public Task<ApiResponse<UserResponse>> SetStatusAsync(
        Guid id,
        bool isActive,
        CancellationToken cancellationToken = default) =>
        apiClient.PutAsync<UserResponse>(
            $"/api/users/{id}/status",
            new UpdateUserStatusRequest(isActive),
            cancellationToken);

    public Task<ApiResponse<bool>> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        apiClient.DeleteAsync($"/api/users/{id}", cancellationToken);
}
