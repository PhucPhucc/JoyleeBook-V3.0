namespace JoyleeBook.Web.Shared.Models.Notification;

/// <summary><see cref="ReadAt"/> là null khi người nhận chưa xem thông báo.</summary>
public sealed record NotificationResponse(
    Guid Id,
    Guid UserId,
    NotificationType Type,
    string Title,
    string Message,
    string? Url,
    DateTime? ReadAt,
    DateTime CreatedAt,
    DateTime UpdatedAt)
{
    public bool IsSeen => ReadAt is not null;
}

/// <summary>Khớp thứ tự enum của Notification API (serialize dạng số).</summary>
public enum NotificationType
{
    System,
    SubmissionStatus,
    Moderation,
    Account
}
