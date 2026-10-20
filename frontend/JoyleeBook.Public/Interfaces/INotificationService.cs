using JoyleeBook.Public.Models.Common;
using JoyleeBook.Public.Models.Notification;

namespace JoyleeBook.Public.Interfaces;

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
