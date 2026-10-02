using JoyleeBook.Notifications.Api.Entities;

namespace JoyleeBook.Notifications.Api.DTOs.Responses;

public sealed record NotificationResponse(
    Guid Id,
    Guid UserId,
    NotificationType Type,
    string Title,
    string Message,
    DateTime? ReadAt,
    DateTime CreatedAt,
    DateTime UpdatedAt);
