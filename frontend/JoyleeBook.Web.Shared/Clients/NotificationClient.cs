using JoyleeBook.Web.Shared.Clients.Interfaces;
using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Models.Notification;
using JoyleeBook.Web.Shared.Http;

namespace JoyleeBook.Web.Shared.Clients;

public sealed class NotificationClient(IApiClient apiClient) : INotificationClient
{
    // API chỉ cho phép userId trùng người gọi; truyền Id của phiên hiện tại.
    public Task<ApiResponse<PagedNotificationsResponse>> GetMineAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default) =>
        apiClient.GetAuthorizedAsync<PagedNotificationsResponse>(
            $"/api/notifications/user/{userId}?page={page}&pageSize={pageSize}",
            cancellationToken);

    public Task<ApiResponse<NotificationResponse>> MarkSeenAsync(
        Guid notificationId,
        CancellationToken cancellationToken = default) =>
        apiClient.PatchAsync<NotificationResponse>(
            $"/api/notifications/{notificationId}/seen",
            cancellationToken: cancellationToken);
}
