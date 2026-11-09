using JoyleeBook.Notifications.Api.Authorization;
using JoyleeBook.Notifications.Api.DTOs.Requests;
using JoyleeBook.Notifications.Api.DTOs.Responses;
using JoyleeBook.Notifications.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JoyleeBook.Notifications.Api.Controllers;

// Chỉ dành cho service khác gọi trực tiếp trong mạng nội bộ; Gateway không có route tới /internal.
[Route("internal/notifications")]
[ApiExplorerSettings(IgnoreApi = true)]
[Authorize(Policy = NotificationAuthorization.InternalCreatePolicy)]
public sealed class InternalNotificationsController : BaseApiController
{
    private readonly INotificationService _notifications;

    public InternalNotificationsController(INotificationService notifications)
    {
        _notifications = notifications;
    }

    [HttpPost]
    [ProducesResponseType(typeof(NotificationResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<NotificationResponse>> Create([FromBody] SendNotificationRequest request, CancellationToken cancellationToken) =>
        HandleResult(await _notifications.CreateAsync(request, cancellationToken), StatusCodes.Status201Created);
}
