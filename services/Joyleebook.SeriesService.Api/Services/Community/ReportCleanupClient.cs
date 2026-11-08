using JoyleeBook.SeriesService.Api.Authentication;
using Microsoft.Extensions.Options;

namespace JoyleeBook.SeriesService.Api.Services.Community;

// Xóa report Pending trước khi commit xóa series; Community xác minh khóa nội bộ.
public sealed class ReportCleanupClient : IReportCleanupClient
{
    private readonly HttpClient _httpClient;
    private readonly GatewayTrustOptions _trustOptions;
    private readonly ILogger<ReportCleanupClient> _logger;

    public ReportCleanupClient(
        HttpClient httpClient,
        IOptions<GatewayTrustOptions> trustOptions,
        ILogger<ReportCleanupClient> logger)
    {
        _httpClient = httpClient;
        _trustOptions = trustOptions.Value;
        _logger = logger;
    }
    public async Task<bool> DeletePendingForSeriesAsync(Guid seriesId, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Delete,
            $"internal/reports/content/series/{seriesId}");
        request.Headers.Add(GatewayHeaderAuthenticationHandler.HeaderGatewayKey, _trustOptions.Key);
        request.Headers.Add("X-Service-Name", "series");

        try
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                return true;
            }

            _logger.LogWarning("Community trả {StatusCode} khi dọn report cho series {SeriesId}",
                (int)response.StatusCode, seriesId);
            return false;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "Không gọi được Community để dọn report cho series {SeriesId}", seriesId);
            return false;
        }
    }
}
