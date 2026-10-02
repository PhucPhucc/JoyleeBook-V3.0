namespace JoyleeBook.Notifications.Api.DTOs.Responses;

public sealed record PagedNotificationsResponse(
    IReadOnlyList<NotificationResponse> Items,
    int Page,
    int PageSize,
    int TotalCount);
