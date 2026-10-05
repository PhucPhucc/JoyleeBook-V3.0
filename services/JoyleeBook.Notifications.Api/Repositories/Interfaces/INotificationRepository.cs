using JoyleeBook.Notifications.Api.Entities;

namespace JoyleeBook.Notifications.Api.Repositories.Interfaces;

public interface INotificationRepository
{
    Task<(IReadOnlyList<Notification> Items, int TotalCount)> GetByUserIdAsync(
        Guid userId, int page, int pageSize, CancellationToken cancellationToken);
    Task<Notification?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<Notification> CreateAsync(Notification notification, CancellationToken cancellationToken);
    Task<Notification?> MarkSeenAsync(
        Guid id, Guid userId, DateTime seenAt, CancellationToken cancellationToken);
}
