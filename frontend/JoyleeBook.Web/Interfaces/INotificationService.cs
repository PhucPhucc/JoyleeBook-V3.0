using JoyleeBook.Web.Models.Common;
using JoyleeBook.Web.Models.Notification;

namespace JoyleeBook.Web.Interfaces;

public interface INotificationService
{
    Task<ApiResponse<PagedNotificationsResponse>> GetMineAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<NotificationResponse>> MarkSeenAsync(
        Guid notificationId,
        CancellationToken cancellationToken = default);
}
