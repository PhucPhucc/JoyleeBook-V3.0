using JoyleeBook.Web.Shared.Clients.Interfaces;
using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Models.Notification;
using JoyleeBook.Web.Shared.Http;

namespace JoyleeBook.Web.Shared.Clients;

public sealed class NotificationClient(IApiClient apiClient) : INotificationClient
{
    // API chỉ cho phép userId trùng người gửi; truyền Id của phiên hiện tại.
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

    /// <summary>
    /// Gửi thông báo Admin đến Author qua POST /api/notifications (gateway policy: admin).
    /// Type: 2 = Moderation.
    /// </summary>
    public Task<ApiResponse<NotificationResponse>> SendAsync(
        SendAdminNotificationRequest request,
        CancellationToken cancellationToken = default) =>
        apiClient.PostAsync<NotificationResponse>("/api/notifications", request, cancellationToken);
}
