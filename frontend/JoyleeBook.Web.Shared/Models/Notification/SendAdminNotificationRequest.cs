namespace JoyleeBook.Web.Shared.Models.Notification;

/// <summary>
/// Request gửi thông báo từ Admin đến Author khi thực hiện hành động kiểm duyệt.
/// Type tương ứng với NotificationType enum trong Notifications.Api: 0=System, 1=SubmissionStatus, 2=Moderation.
/// </summary>
public sealed record SendAdminNotificationRequest(
    Guid UserId,
    int Type,
    string Title,
    string Message,
    string? Url = null);
