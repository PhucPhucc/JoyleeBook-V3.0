namespace JoyleeBook.Web.Shared.Models.Notification;

/// <summary>Notification API không trả TotalPages nên frontend tự tính.</summary>
public sealed record PagedNotificationsResponse(
    IReadOnlyList<NotificationResponse> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}
