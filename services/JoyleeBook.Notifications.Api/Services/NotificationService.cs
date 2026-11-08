using JoyleeBook.Notifications.Api.Common;
using JoyleeBook.Notifications.Api.DTOs.Requests;
using JoyleeBook.Notifications.Api.DTOs.Responses;
using JoyleeBook.Notifications.Api.Entities;
using JoyleeBook.Notifications.Api.Hubs;
using JoyleeBook.Notifications.Api.Hubs.Interfaces;
using JoyleeBook.Notifications.Api.Repositories.Interfaces;
using JoyleeBook.Notifications.Api.Services.Interfaces;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;

namespace JoyleeBook.Notifications.Api.Services;

public sealed class NotificationService : INotificationService
{
    private readonly INotificationRepository _repository;
    private readonly TimeProvider _timeProvider;
    private readonly IHubContext<NotificationHub, INotificationHubClient> _hubContext;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(
        INotificationRepository repository,
        TimeProvider timeProvider,
        IHubContext<NotificationHub, INotificationHubClient> hubContext,
        ILogger<NotificationService> logger)
    {
        _repository = repository;
        _timeProvider = timeProvider;
        _hubContext = hubContext;
        _logger = logger;
    }
    public async Task<Result<PagedNotificationsResponse>> GetByUserIdAsync(
        Guid userId, Guid currentUserId, NotificationListRequest request, CancellationToken cancellationToken)
    {
        if (userId == Guid.Empty)
            return Result<PagedNotificationsResponse>.Failure(Invalid("NOTIFICATION_USER_ID_REQUIRED", "UserId không được rỗng."));
        if (currentUserId == Guid.Empty || userId != currentUserId)
            return Result<PagedNotificationsResponse>.Failure(Forbidden("NOTIFICATION_USER_MISMATCH", "Không có quyền xem thông báo của người dùng khác."));
        if (request.Page < 1 || request.PageSize is < 1 or > 100
            || (long)(request.Page - 1) * request.PageSize > int.MaxValue)
            return Result<PagedNotificationsResponse>.Failure(Invalid("NOTIFICATION_PAGING_INVALID", "Thông số phân trang không hợp lệ."));

        var (items, totalCount) = await _repository.GetByUserIdAsync(
            userId, request.Page, request.PageSize, cancellationToken);
        return Result<PagedNotificationsResponse>.Success(new(
            items.Select(ToResponse).ToArray(), request.Page, request.PageSize, totalCount));
    }

    public async Task<Result<NotificationResponse>> SendAsync(
        SendNotificationRequest request, bool isAdmin, CancellationToken cancellationToken)
    {
        if (!isAdmin)
            return Result<NotificationResponse>.Failure(Forbidden("NOTIFICATION_ADMIN_REQUIRED", "Chỉ quản trị viên mới có quyền gửi thông báo."));
        return await CreateAsync(request, cancellationToken);
    }

    // Không kiểm tra quyền: SendAsync kiểm tra Admin, endpoint /internal kiểm tra khóa service.
    public async Task<Result<NotificationResponse>> CreateAsync(
        SendNotificationRequest request, CancellationToken cancellationToken)
    {
        if (request.UserId == Guid.Empty)
            return Result<NotificationResponse>.Failure(Invalid("NOTIFICATION_USER_ID_REQUIRED", "UserId người nhận không được rỗng."));
        if (!Enum.IsDefined(request.Type))
            return Result<NotificationResponse>.Failure(Invalid("NOTIFICATION_TYPE_INVALID", "Loại thông báo không hợp lệ."));
        if (string.IsNullOrWhiteSpace(request.Title) || request.Title.Length > 200)
            return Result<NotificationResponse>.Failure(Invalid("NOTIFICATION_TITLE_INVALID", "Tiêu đề không được để trống và tối đa 200 ký tự."));
        if (string.IsNullOrWhiteSpace(request.Message) || request.Message.Length > 1000)
            return Result<NotificationResponse>.Failure(Invalid("NOTIFICATION_MESSAGE_INVALID", "Nội dung không được để trống và tối đa 1000 ký tự."));
        if (!TryNormalizeUrl(request.Url, out var url))
            return Result<NotificationResponse>.Failure(Invalid(
                "NOTIFICATION_URL_INVALID",
                "Url phải là đường dẫn nội bộ bắt đầu bằng /, không chứa \\ hoặc ký tự điều khiển và tối đa 500 ký tự."));

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var notification = new Notification
        {
            Id = Guid.NewGuid(),
            UserId = request.UserId,
            Type = request.Type,
            Title = request.Title.Trim(),
            Message = request.Message.Trim(),
            Url = url,
            CreatedAt = now,
            UpdatedAt = now
        };
        var saved = await _repository.CreateAsync(notification, cancellationToken);
        var response = ToResponse(saved);

        try
        {
            await _hubContext.Clients.User(saved.UserId.ToString()).ReceiveNotification(response);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Không thể gửi realtime notification cho UserId {UserId}", saved.UserId);
        }

        return Result<NotificationResponse>.Success(response);
    }

    public async Task<Result<NotificationResponse>> MarkSeenAsync(
        Guid notificationId, Guid currentUserId, CancellationToken cancellationToken)
    {
        if (notificationId == Guid.Empty)
            return Result<NotificationResponse>.Failure(Invalid("NOTIFICATION_ID_REQUIRED", "NotificationId không được rỗng."));
        var notification = await _repository.GetByIdAsync(notificationId, cancellationToken);
        if (notification is null)
            return Result<NotificationResponse>.Failure(NotFound());
        if (currentUserId == Guid.Empty || notification.UserId != currentUserId)
            return Result<NotificationResponse>.Failure(Forbidden("NOTIFICATION_NOT_OWNER", "Không có quyền thao tác trên thông báo của người khác."));
        if (notification.ReadAt is not null)
            return Result<NotificationResponse>.Success(ToResponse(notification));

        var updated = await _repository.MarkSeenAsync(
            notificationId, currentUserId, _timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        return updated is null
            ? Result<NotificationResponse>.Failure(NotFound())
            : Result<NotificationResponse>.Success(ToResponse(updated));
    }

    private static NotificationResponse ToResponse(Notification n) => new(
        n.Id, n.UserId, n.Type, n.Title, n.Message, n.Url,
        n.ReadAt is { } readAt ? DateTime.SpecifyKind(readAt, DateTimeKind.Utc) : null,
        DateTime.SpecifyKind(n.CreatedAt, DateTimeKind.Utc),
        DateTime.SpecifyKind(n.UpdatedAt, DateTimeKind.Utc));

    // Chỉ nhận đường dẫn tương đối trong app để tránh điều hướng ra ngoài hoặc scheme lạ.
    private static bool TryNormalizeUrl(string? value, out string? url)
    {
        url = null;
        if (string.IsNullOrWhiteSpace(value))
            return true;

        var candidate = value.Trim();
        if (candidate.Length > 500
            || !candidate.StartsWith('/')
            || candidate.StartsWith("//", StringComparison.Ordinal)
            || candidate.Contains('\\')
            || candidate.Any(char.IsControl))
            return false;

        url = candidate;
        return true;
    }

    private static Error Invalid(string code, string message) => Error.Validation(code, message);
    private static Error Forbidden(string code = "NOTIFICATION_FORBIDDEN", string message = "Bạn không có quyền thực hiện thao tác này.") => Error.Forbidden(code, message);
    private static Error NotFound(string code = "NOTIFICATION_NOT_FOUND", string message = "Không tìm thấy thông báo.") => Error.NotFound(code, message);
}
