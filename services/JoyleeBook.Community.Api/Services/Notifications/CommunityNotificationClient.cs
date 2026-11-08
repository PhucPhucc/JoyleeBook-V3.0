using System.Net.Http.Json;
using JoyleeBook.Community.Api.Authentication;
using JoyleeBook.Community.Api.Services.Notifications.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JoyleeBook.Community.Api.Services.Notifications;

public sealed class CommunityNotificationClient : ICommunityNotificationClient
{
    private readonly HttpClient _httpClient;
    private readonly GatewayTrustOptions _trustOptions;
    private readonly ILogger<CommunityNotificationClient> _logger;

    public CommunityNotificationClient(
        HttpClient httpClient,
        IOptions<GatewayTrustOptions> trustOptions,
        ILogger<CommunityNotificationClient> logger)
    {
        _httpClient = httpClient;
        _trustOptions = trustOptions.Value;
        _logger = logger;
    }
    public async Task<bool> SendNotificationAsync(CommunityNotificationPayload payload, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "internal/notifications")
        {
            Content = JsonContent.Create(payload)
        };
        request.Headers.Add("X-Gateway-Key", _trustOptions.Key);
        request.Headers.Add("X-Service-Name", "community");

        try
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                return true;
            }

            _logger.LogWarning("Notification service trả mã {StatusCode} khi gửi thông báo Community cho UserId {UserId}",
                (int)response.StatusCode, payload.UserId);
            return false;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "Không thể kết nối Notification service khi gửi thông báo Community cho UserId {UserId}", payload.UserId);
            return false;
        }
    }
}
