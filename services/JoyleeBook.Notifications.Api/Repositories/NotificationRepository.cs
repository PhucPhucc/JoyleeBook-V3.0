using JoyleeBook.Notifications.Api.Data;
using JoyleeBook.Notifications.Api.Entities;
using JoyleeBook.Notifications.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace JoyleeBook.Notifications.Api.Repositories;

public sealed class NotificationRepository(NotificationDbContext database) : INotificationRepository
{
    public async Task<(IReadOnlyList<Notification> Items, int TotalCount)> GetByUserIdAsync(
        Guid userId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = database.Notifications.AsNoTracking().Where(n => n.UserId == userId);
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return (items, totalCount);
    }

    public Task<Notification?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        database.Notifications.AsNoTracking().FirstOrDefaultAsync(n => n.Id == id, cancellationToken);

    public async Task<Notification> CreateAsync(Notification notification, CancellationToken cancellationToken)
    {
        database.Notifications.Add(notification);
        await database.SaveChangesAsync(cancellationToken);
        return notification;
    }

    public async Task<Notification?> MarkSeenAsync(
        Guid id, Guid userId, DateTime seenAt, CancellationToken cancellationToken)
    {
        // The conditional UPDATE is atomic: concurrent/repeated calls retain the first seen time.
        await database.Notifications.Where(n => n.Id == id && n.UserId == userId && n.ReadAt == null)
            .ExecuteUpdateAsync(update => update
                .SetProperty(n => n.ReadAt, (DateTime?)seenAt)
                .SetProperty(n => n.UpdatedAt, seenAt), cancellationToken);

        return await database.Notifications.AsNoTracking()
            .FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId, cancellationToken);
    }
}
