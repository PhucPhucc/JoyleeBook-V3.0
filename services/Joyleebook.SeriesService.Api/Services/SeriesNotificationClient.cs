using System.Net.Http.Json;
using JoyleeBook.SeriesService.Api.Authentication;
using JoyleeBook.SeriesService.Api.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace JoyleeBook.SeriesService.Api.Services;

public sealed class SeriesNotificationClient : ISeriesNotificationClient
{
    private readonly HttpClient _httpClient;
    private readonly GatewayTrustOptions _trustOptions;
    private readonly ILogger<SeriesNotificationClient> _logger;

    public SeriesNotificationClient(
        HttpClient httpClient,
        IOptions<GatewayTrustOptions> trustOptions,
        ILogger<SeriesNotificationClient> logger)
    {
        _httpClient = httpClient;
        _trustOptions = trustOptions.Value;
        _logger = logger;
    }

    // Giá trị số của NotificationType.Moderation bên Notification API
    private const int ModerationNotificationType = 2;

    public async Task<bool> NotifySeriesLockedAsync(
        Guid authorId,
        Guid seriesId,
        string seriesTitle,
        string? reason,
        CancellationToken cancellationToken)
    {
        var message = string.IsNullOrWhiteSpace(reason)
            ? $"Tác phẩm \"{seriesTitle}\" của bạn đã bị Quản trị viên khóa do vi phạm."
            : $"Tác phẩm \"{seriesTitle}\" của bạn đã bị Quản trị viên khóa do vi phạm. Lý do: {reason}";

        using var request = new HttpRequestMessage(HttpMethod.Post, "internal/notifications")
        {
            Content = JsonContent.Create(new
            {
                UserId = authorId,
                Type = ModerationNotificationType,
                Title = "Tác phẩm đã bị khóa",
                Message = message,
                Url = $"/studio/series/{seriesId}"
            })
        };

        request.Headers.Add(GatewayHeaderAuthenticationHandler.HeaderGatewayKey, _trustOptions.Key);
        request.Headers.Add("X-Service-Name", "series");

        try
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                return true;
            }

            _logger.LogWarning("Notification API trả {StatusCode} khi gửi thông báo khóa truyện {SeriesId} cho tác giả {AuthorId}",
                (int)response.StatusCode, seriesId, authorId);
            return false;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(ex, "Không thể gửi thông báo khóa truyện {SeriesId} cho tác giả {AuthorId}", seriesId, authorId);
            return false;
        }
    }
}

