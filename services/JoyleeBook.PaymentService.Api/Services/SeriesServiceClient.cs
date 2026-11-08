using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using JoyleeBook.PaymentService.Api.Services.Interfaces;

namespace JoyleeBook.PaymentService.Api.Services;

public sealed class SeriesServiceClient : ISeriesServiceClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<SeriesServiceClient> _logger;

    public SeriesServiceClient(HttpClient httpClient, ILogger<SeriesServiceClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<SeriesInfo?> GetSeriesAsync(Guid seriesId, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync($"api/series/{seriesId}", cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadFromJsonAsync<SeriesInfo>(JsonOptions, cancellationToken: cancellationToken);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve series info for seriesId={SeriesId}", seriesId);
            return null;
        }
    }
}
