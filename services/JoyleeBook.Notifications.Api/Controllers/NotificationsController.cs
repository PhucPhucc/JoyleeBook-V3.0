using JoyleeBook.Notifications.Api.Authorization;
using JoyleeBook.Notifications.Api.DTOs.Requests;
using JoyleeBook.Notifications.Api.DTOs.Responses;
using JoyleeBook.Notifications.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JoyleeBook.Notifications.Api.Controllers;

[Authorize]
[Route("api/notifications")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public sealed class NotificationsController : BaseApiController
{
    private readonly INotificationService _notifications;

    public NotificationsController(INotificationService notifications)
    {
        _notifications = notifications;
    }

    /// <summary>Lấy danh sách thông báo của chính người gọi, có phân trang.</summary>
    [HttpGet("user/{userId:guid}")]
    [ProducesResponseType(typeof(PagedNotificationsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedNotificationsResponse>> GetByUserId(
        Guid userId, [FromQuery] NotificationListRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
            return Unauthorized();

        return HandleResult(await _notifications.GetByUserIdAsync(userId, currentUserId, request, cancellationToken));
    }

    /// <summary>Admin gửi một thông báo cho một người nhận.</summary>
    [HttpPost]
    [Authorize(Policy = NotificationAuthorization.SendPolicy)]
    [ProducesResponseType(typeof(NotificationResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<NotificationResponse>> Send(
        [FromBody] SendNotificationRequest request, CancellationToken cancellationToken) =>
        HandleResult(await _notifications.SendAsync(
            request, User.IsInRole(NotificationAuthorization.AdminRole), cancellationToken), StatusCodes.Status201Created);

    /// <summary>Người nhận đánh dấu một thông báo đã xem; giữ thời điểm xem đầu tiên.</summary>
    [HttpPatch("{notificationId:guid}/seen")]
    [ProducesResponseType(typeof(NotificationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NotificationResponse>> MarkSeen(Guid notificationId, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
            return Unauthorized();

        return HandleResult(await _notifications.MarkSeenAsync(notificationId, currentUserId, cancellationToken));
    }
}
