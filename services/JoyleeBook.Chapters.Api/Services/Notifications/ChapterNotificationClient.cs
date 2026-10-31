using System.Net.Http.Json;
using JoyleeBook.Chapters.Api.Options;
using JoyleeBook.Chapters.Api.Services.Notifications.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JoyleeBook.Chapters.Api.Services.Notifications;

public sealed class ChapterNotificationClient(
    HttpClient httpClient,
    IOptions<GatewayTrustOptions> trustOptions,
    ILogger<ChapterNotificationClient> logger) : IChapterNotificationClient
{
    public async Task<bool> SendNotificationAsync(ChapterNotificationPayload payload, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "internal/notifications")
        {
            Content = JsonContent.Create(payload)
        };
        request.Headers.Add("X-Gateway-Key", trustOptions.Value.Key);
        request.Headers.Add("X-Service-Name", "chapters");

        try
        {
            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                return true;
            }

            logger.LogWarning("Notification service trả mã {StatusCode} khi gửi thông báo cho UserId {UserId}",
                (int)response.StatusCode, payload.UserId);
            return false;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            logger.LogWarning(exception, "Không thể kết nối đến Notification service khi gửi thông báo cho UserId {UserId}", payload.UserId);
            return false;
        }
    }
}
