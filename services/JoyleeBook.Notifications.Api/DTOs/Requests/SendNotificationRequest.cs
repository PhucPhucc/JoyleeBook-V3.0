using System.ComponentModel.DataAnnotations;
using JoyleeBook.Notifications.Api.Entities;

namespace JoyleeBook.Notifications.Api.DTOs.Requests;

public sealed record SendNotificationRequest(
    [Required] Guid UserId,
    [EnumDataType(typeof(NotificationType))] NotificationType Type,
    [Required, StringLength(200, MinimumLength = 1)] string Title,
    [Required, StringLength(1000, MinimumLength = 1)] string Message,
    [StringLength(500)] string? Url = null);
