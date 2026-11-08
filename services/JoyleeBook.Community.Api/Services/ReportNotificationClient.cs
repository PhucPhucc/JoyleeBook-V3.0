using System.Net.Http.Json;
using JoyleeBook.Community.Api.Authentication;
using JoyleeBook.Community.Api.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace JoyleeBook.Community.Api.Services;

// Gọi trực tiếp endpoint nội bộ của Notification (không qua Gateway), xác thực bằng khóa GatewayTrust dùng chung.
public sealed class ReportNotificationClient : IReportNotificationClient
{
    private readonly HttpClient _httpClient;
    private readonly GatewayTrustOptions _trustOptions;
    private readonly ILogger<ReportNotificationClient> _logger;

    public ReportNotificationClient(
        HttpClient httpClient,
        IOptions<GatewayTrustOptions> trustOptions,
        ILogger<ReportNotificationClient> logger)
    {
        _httpClient = httpClient;
        _trustOptions = trustOptions.Value;
        _logger = logger;
    }
    // Giá trị số của NotificationType.Moderation bên Notification API.
    private const int ModerationNotificationType = 2;

    public async Task<bool> NotifyReportHandledAsync(ReportNotificationPayload payload, CancellationToken cancellationToken)
    {
        // Không đưa ModeratorNote vào thông báo vì ghi chú có thể chỉ dành cho nội bộ kiểm duyệt.
        using var request = new HttpRequestMessage(HttpMethod.Post, "internal/notifications")
        {
            Content = JsonContent.Create(new
            {
                UserId = payload.ReporterUserId,
                Type = ModerationNotificationType,
                Title = "Báo cáo của bạn đã được xử lý",
                Message = payload.Message,
                Url = payload.Url
            })
        };
        request.Headers.Add("X-Gateway-Key", _trustOptions.Key);
        request.Headers.Add("X-Service-Name", "community");

        try
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode)
                return true;
            _logger.LogWarning("Notification trả {StatusCode} khi gửi thông báo xử lý báo cáo cho user {UserId}",
                (int)response.StatusCode, payload.ReporterUserId);
            return false;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "Không gọi được Notification cho user {UserId}", payload.ReporterUserId);
            return false;
        }
    }
}
