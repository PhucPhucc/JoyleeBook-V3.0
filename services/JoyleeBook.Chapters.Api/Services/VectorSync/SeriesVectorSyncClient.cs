using JoyleeBook.Chapters.Api.Options;
using JoyleeBook.Chapters.Api.Services.VectorSync.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JoyleeBook.Chapters.Api.Services.VectorSync;

public sealed class SeriesVectorSyncClient(
    HttpClient httpClient,
    IOptions<GatewayTrustOptions> trustOptions,
    ILogger<SeriesVectorSyncClient> logger) : ISeriesVectorSyncClient
{
    public async Task<bool> NotifySeriesUpdatedAsync(Guid seriesId, CancellationToken cancellationToken = default)
    {
        if (seriesId == Guid.Empty)
        {
            return true;
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, $"internal/series/{seriesId}/sync-vector");
        request.Headers.Add("X-Gateway-Key", trustOptions.Value.Key);
        request.Headers.Add("X-Service-Name", "chapters");

        try
        {
            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                return true;
            }

            logger.LogWarning(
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
            logger.LogWarning(
                exception,
                "Không thể kết nối đến Series service khi báo đồng bộ Vector DB cho SeriesId {SeriesId}.",
                seriesId);
            return false;
        }
    }
}
