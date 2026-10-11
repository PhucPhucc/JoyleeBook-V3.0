using JoyleeBook.Web.Interfaces;
using JoyleeBook.Web.Models.AuthorApplication;
using JoyleeBook.Web.Models.Common;
using JoyleeBook.Web.Services.Common;

namespace JoyleeBook.Web.Services;

public sealed class AuthorApplicationService(IApiClient apiClient) : IAuthorApplicationService
{
    public event Action? Changed;

    public Task<ApiResponse<List<AuthorApplicationResponse>>> GetAllAsync(
        string? status,
        CancellationToken cancellationToken = default) =>
        apiClient.GetAuthorizedAsync<List<AuthorApplicationResponse>>(
            string.IsNullOrWhiteSpace(status)
                ? "/api/author-applications"
                : $"/api/author-applications?status={Uri.EscapeDataString(status)}",
            cancellationToken);

    public Task<ApiResponse<PendingCountResponse>> GetPendingCountAsync(CancellationToken cancellationToken = default) =>
        apiClient.GetAuthorizedAsync<PendingCountResponse>("/api/author-applications/pending-count", cancellationToken);

    public Task<ApiResponse<AuthorApplicationResponse>> ApproveAsync(
        Guid id,
        ReviewAuthorApplicationRequest request,
        CancellationToken cancellationToken = default) =>
        ReviewAsync($"/api/author-applications/{id}/approve", request, cancellationToken);

    public Task<ApiResponse<AuthorApplicationResponse>> RejectAsync(
        Guid id,
        ReviewAuthorApplicationRequest request,
        CancellationToken cancellationToken = default) =>
        ReviewAsync($"/api/author-applications/{id}/reject", request, cancellationToken);

    private async Task<ApiResponse<AuthorApplicationResponse>> ReviewAsync(
        string url,
        ReviewAuthorApplicationRequest request,
        CancellationToken cancellationToken)
    {
        var response = await apiClient.PostAsync<AuthorApplicationResponse>(url, request, cancellationToken);
        // 409 nghĩa là đơn đã được người khác xử lý; số đơn chờ cũng đã thay đổi.
        if (response.IsSuccess || response.StatusCode == StatusCodes.Status409Conflict)
        {
            Changed?.Invoke();
        }

        return response;
    }
}
