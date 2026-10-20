using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using JoyleeBook.Web.Shared.Models.Authentication;
using Microsoft.Extensions.Caching.Memory;

namespace JoyleeBook.Public.Services.Authentication;

public enum AuthRefreshStatus
{
    Succeeded,
    Rejected,
    Unavailable
}

public sealed record AuthRefreshResult(AuthRefreshStatus Status, SignInResponse? Response = null);

/// <summary>
/// Gọi Gateway để xoay vòng refresh token. Các tab cùng trình duyệt dùng chung cookie nên có thể gửi
/// cùng một refresh token gần như đồng thời; kết quả được dùng lại trong thời gian ngắn để API không coi đó là token bị dùng lại.
/// </summary>
public sealed class AuthRefreshCoordinator(
    IHttpClientFactory httpClientFactory,
    IMemoryCache cache,
    ILogger<AuthRefreshCoordinator> logger)
{
    public const string HttpClientName = "gateway-auth";
    private static readonly TimeSpan ReuseWindow = TimeSpan.FromSeconds(30);
    private readonly object _gate = new();

    public async Task<AuthRefreshResult> RefreshAsync(string refreshToken)
    {
        var key = "auth-refresh:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));
        Lazy<Task<AuthRefreshResult>> pending;
        lock (_gate)
        {
            pending = cache.GetOrCreate(key, entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = ReuseWindow;
                return new Lazy<Task<AuthRefreshResult>>(() => SendAsync(refreshToken));
            })!;
        }

        var result = await pending.Value;
        if (result.Status == AuthRefreshStatus.Unavailable)
        {
            // Lỗi tạm thời không được giữ lại để lần thử sau gọi API thật.
            cache.Remove(key);
        }

        return result;
    }

    private async Task<AuthRefreshResult> SendAsync(string refreshToken)
    {
        try
        {
            var client = httpClientFactory.CreateClient(HttpClientName);
            // Không gắn với request nào vì kết quả được chia sẻ giữa các request đồng thời.
            using var response = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken });
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.BadRequest)
            {
                return new AuthRefreshResult(AuthRefreshStatus.Rejected);
            }

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Token refresh failed with status {StatusCode}.", (int)response.StatusCode);
                return new AuthRefreshResult(AuthRefreshStatus.Unavailable);
            }

            var data = await response.Content.ReadFromJsonAsync<SignInResponse>();
            return data is null
                ? new AuthRefreshResult(AuthRefreshStatus.Unavailable)
                : new AuthRefreshResult(AuthRefreshStatus.Succeeded, data);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogWarning(exception, "Could not reach the gateway to refresh the access token.");
            return new AuthRefreshResult(AuthRefreshStatus.Unavailable);
        }
    }
}
