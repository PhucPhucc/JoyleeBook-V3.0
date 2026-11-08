using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Models.Notification;

namespace JoyleeBook.Web.Shared.Clients.Interfaces;

public interface INotificationClient
{
    Task<ApiResponse<PagedNotificationsResponse>> GetMineAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<NotificationResponse>> MarkSeenAsync(
        Guid notificationId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gửi thông báo từ Admin đến Author (POST /api/notifications). Yêu cầu role Admin.
    /// </summary>
    Task<ApiResponse<NotificationResponse>> SendAsync(
        SendAdminNotificationRequest request,
        CancellationToken cancellationToken = default);
}
