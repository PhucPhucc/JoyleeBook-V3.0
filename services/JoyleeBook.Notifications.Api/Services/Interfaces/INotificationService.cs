using JoyleeBook.Notifications.Api.Common;
using JoyleeBook.Notifications.Api.DTOs.Requests;
using JoyleeBook.Notifications.Api.DTOs.Responses;

namespace JoyleeBook.Notifications.Api.Services.Interfaces;

public interface INotificationService
{
    Task<Result<PagedNotificationsResponse>> GetByUserIdAsync(
        Guid userId, Guid currentUserId, NotificationListRequest request, CancellationToken cancellationToken);
    Task<Result<NotificationResponse>> SendAsync(
        SendNotificationRequest request, bool isAdmin, CancellationToken cancellationToken);
    Task<Result<NotificationResponse>> CreateAsync(
        SendNotificationRequest request, CancellationToken cancellationToken);
    Task<Result<NotificationResponse>> MarkSeenAsync(
        Guid notificationId, Guid currentUserId, CancellationToken cancellationToken);
}
