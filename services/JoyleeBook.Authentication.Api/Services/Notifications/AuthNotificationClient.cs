using System.Net.Http.Json;
using JoyleeBook.Authentication.Api.Options;
using JoyleeBook.Authentication.Api.Services.Notifications.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JoyleeBook.Authentication.Api.Services.Notifications;

public sealed class AuthNotificationClient : IAuthNotificationClient
{
    private readonly HttpClient _httpClient;
    private readonly GatewayTrustOptions _trustOptions;
    private readonly ILogger<AuthNotificationClient> _logger;

    public AuthNotificationClient(
        HttpClient httpClient,
        IOptions<GatewayTrustOptions> trustOptions,
        ILogger<AuthNotificationClient> logger)
    {
        _httpClient = httpClient;
        _trustOptions = trustOptions.Value;
        _logger = logger;
    }
    public async Task<bool> SendNotificationAsync(AuthNotificationPayload payload, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "internal/notifications")
        {
            Content = JsonContent.Create(payload)
        };
        request.Headers.Add("X-Gateway-Key", _trustOptions.Key);
        request.Headers.Add("X-Service-Name", "authentication");

        try
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                return true;
            }

            _logger.LogWarning("Notification service trả mã {StatusCode} khi gửi thông báo Auth cho UserId {UserId}",
                (int)response.StatusCode, payload.UserId);
            return false;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "Không thể kết nối đến Notification service khi gửi thông báo Auth cho UserId {UserId}", payload.UserId);
            return false;
        }
    }
}
