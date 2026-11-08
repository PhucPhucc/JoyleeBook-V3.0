using JoyleeBook.Chapters.Api.Options;
using JoyleeBook.Chapters.Api.Services.VectorSync.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JoyleeBook.Chapters.Api.Services.VectorSync;

public sealed class SeriesVectorSyncClient : ISeriesVectorSyncClient
{
    private readonly HttpClient _httpClient;
    private readonly GatewayTrustOptions _trustOptions;
    private readonly ILogger<SeriesVectorSyncClient> _logger;

    public SeriesVectorSyncClient(
        HttpClient httpClient,
        IOptions<GatewayTrustOptions> trustOptions,
        ILogger<SeriesVectorSyncClient> logger)
    {
        _httpClient = httpClient;
        _trustOptions = trustOptions.Value;
        _logger = logger;
    }
    public async Task<bool> NotifySeriesUpdatedAsync(Guid seriesId, CancellationToken cancellationToken = default)
    {
        if (seriesId == Guid.Empty)
        {
            return true;
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, $"internal/series/{seriesId}/sync-vector");
        request.Headers.Add("X-Gateway-Key", _trustOptions.Key);
        request.Headers.Add("X-Service-Name", "chapters");

        try
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                return true;
            }

            _logger.LogWarning(
                "Series service trả mã {StatusCode} khi báo đồng bộ Vector DB cho SeriesId {SeriesId}.",
                (int)response.StatusCode,
                seriesId);
            return false;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(
                exception,
                "Không thể kết nối đến Series service khi báo đồng bộ Vector DB cho SeriesId {SeriesId}.",
                seriesId);
            return false;
        }
    }
}
