using System.Net.Http.Json;
using JoyleeBook.Community.Api.Authentication;
using JoyleeBook.Community.Api.Entities;
using JoyleeBook.Community.Api.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace JoyleeBook.Community.Api.Services;

// Gọi trực tiếp endpoint nội bộ của Notification (không qua Gateway), xác thực bằng khóa GatewayTrust dùng chung.
public sealed class ReportNotificationClient(
    HttpClient httpClient,
    IOptions<GatewayTrustOptions> trustOptions,
    ILogger<ReportNotificationClient> logger) : IReportNotificationClient
{
    // Giá trị số của NotificationType.Moderation bên Notification API.
    private const int ModerationNotificationType = 2;

    public async Task<bool> NotifyReportHandledAsync(ContentReport report, CancellationToken cancellationToken)
    {
        // Không đưa ModeratorNote vào thông báo vì ghi chú có thể chỉ dành cho nội bộ kiểm duyệt.
        var message = report.Status == ContentReportStatus.Resolved
            ? $"Báo cáo của bạn về \"{report.TargetTitleSnapshot}\" đã được xác nhận vi phạm. Cảm ơn bạn đã góp phần giữ cộng đồng an toàn."
            : $"Báo cáo của bạn về \"{report.TargetTitleSnapshot}\" đã được xem xét và không phát hiện vi phạm.";
        var url = report.TargetType == ReportTargetType.Series
            ? $"/series/{report.TargetId}"
            : $"/series/{report.StoryId}/chapters/{report.TargetId}";
        using var request = new HttpRequestMessage(HttpMethod.Post, "internal/notifications")
        {
            Content = JsonContent.Create(new
            {
                UserId = report.ReporterUserId,
                Type = ModerationNotificationType,
                Title = "Báo cáo của bạn đã được xử lý",
                Message = message,
                Url = url
            })
        };
        request.Headers.Add("X-Gateway-Key", trustOptions.Value.Key);
        request.Headers.Add("X-Service-Name", "community");

        try
        {
            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode)
                return true;
            logger.LogWarning("Notification trả {StatusCode} khi gửi thông báo cho báo cáo {ReportId}",
                (int)response.StatusCode, report.Id);
            return false;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            logger.LogWarning(exception, "Không gọi được Notification cho báo cáo {ReportId}", report.Id);
            return false;
        }
    }
}
