using JoyleeBook.Notifications.Api.Common;
using JoyleeBook.Notifications.Api.DTOs.Requests;
using JoyleeBook.Notifications.Api.DTOs.Responses;
using JoyleeBook.Notifications.Api.Entities;
using JoyleeBook.Notifications.Api.Repositories.Interfaces;
using JoyleeBook.Notifications.Api.Services.Interfaces;

namespace JoyleeBook.Notifications.Api.Services;

public sealed class NotificationService(INotificationRepository repository, TimeProvider timeProvider)
    : INotificationService
{
    public async Task<Result<PagedNotificationsResponse>> GetByUserIdAsync(
        Guid userId, Guid currentUserId, NotificationListRequest request, CancellationToken cancellationToken)
    {
        if (userId == Guid.Empty)
            return Result<PagedNotificationsResponse>.Failure(Invalid("UserId không được rỗng."));
        if (currentUserId == Guid.Empty || userId != currentUserId)
            return Result<PagedNotificationsResponse>.Failure(Forbidden());
        if (request.Page < 1 || request.PageSize is < 1 or > 100
            || (long)(request.Page - 1) * request.PageSize > int.MaxValue)
            return Result<PagedNotificationsResponse>.Failure(Invalid("Thông số phân trang không hợp lệ."));

        var (items, totalCount) = await repository.GetByUserIdAsync(
            userId, request.Page, request.PageSize, cancellationToken);
        return Result<PagedNotificationsResponse>.Success(new(
            items.Select(ToResponse).ToArray(), request.Page, request.PageSize, totalCount));
    }

    public async Task<Result<NotificationResponse>> SendAsync(
        SendNotificationRequest request, bool isAdmin, CancellationToken cancellationToken)
    {
        if (!isAdmin)
            return Result<NotificationResponse>.Failure(Forbidden());
        return await CreateAsync(request, cancellationToken);
    }

    // Không kiểm tra quyền: SendAsync kiểm tra Admin, endpoint /internal kiểm tra khóa service.
    public async Task<Result<NotificationResponse>> CreateAsync(
        SendNotificationRequest request, CancellationToken cancellationToken)
    {
        if (request.UserId == Guid.Empty || !Enum.IsDefined(request.Type)
            || string.IsNullOrWhiteSpace(request.Title) || request.Title.Length > 200
            || string.IsNullOrWhiteSpace(request.Message) || request.Message.Length > 1000)
            return Result<NotificationResponse>.Failure(Invalid("UserId, Type, Title hoặc Message không hợp lệ."));

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var notification = new Notification
        {
            Id = Guid.NewGuid(),
            UserId = request.UserId,
            Type = request.Type,
            Title = request.Title.Trim(),
            Message = request.Message.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };
        var saved = await repository.CreateAsync(notification, cancellationToken);
        return Result<NotificationResponse>.Success(ToResponse(saved));
    }

    public async Task<Result<NotificationResponse>> MarkSeenAsync(
        Guid notificationId, Guid currentUserId, CancellationToken cancellationToken)
    {
        if (notificationId == Guid.Empty)
            return Result<NotificationResponse>.Failure(Invalid("NotificationId không được rỗng."));
        var notification = await repository.GetByIdAsync(notificationId, cancellationToken);
        if (notification is null)
            return Result<NotificationResponse>.Failure(NotFound());
        if (currentUserId == Guid.Empty || notification.UserId != currentUserId)
            return Result<NotificationResponse>.Failure(Forbidden());
        if (notification.ReadAt is not null)
            return Result<NotificationResponse>.Success(ToResponse(notification));

        var updated = await repository.MarkSeenAsync(
            notificationId, currentUserId, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        return updated is null
            ? Result<NotificationResponse>.Failure(NotFound())
            : Result<NotificationResponse>.Success(ToResponse(updated));
    }

    private static NotificationResponse ToResponse(Notification n) => new(
        n.Id, n.UserId, n.Type, n.Title, n.Message,
        n.ReadAt is { } readAt ? DateTime.SpecifyKind(readAt, DateTimeKind.Utc) : null,
        DateTime.SpecifyKind(n.CreatedAt, DateTimeKind.Utc),
        DateTime.SpecifyKind(n.UpdatedAt, DateTimeKind.Utc));

    private static Error Invalid(string message) => Error.Validation("NOTIFICATION_VALIDATION", message);
    private static Error Forbidden() => Error.Forbidden("NOTIFICATION_FORBIDDEN", "Bạn không có quyền thực hiện thao tác này.");
    private static Error NotFound() => Error.NotFound("NOTIFICATION_NOT_FOUND", "Không tìm thấy thông báo.");
}
