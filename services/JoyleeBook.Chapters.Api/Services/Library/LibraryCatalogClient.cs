using System.Net.Http.Json;
using Microsoft.Extensions.Logging;

namespace JoyleeBook.Chapters.Api.Services.Library;

public sealed class LibraryCatalogClient : ILibraryCatalogClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<LibraryCatalogClient> _logger;

    public LibraryCatalogClient(HttpClient httpClient, ILogger<LibraryCatalogClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }
    public async Task<IReadOnlyList<Guid>> GetReadersBySeriesIdAsync(Guid seriesId, CancellationToken cancellationToken = default)
    {
        try
        {
            var readers = await _httpClient.GetFromJsonAsync<List<Guid>>($"internal/library/series/{seriesId}/readers", cancellationToken);
            return readers ?? (IReadOnlyList<Guid>)Array.Empty<Guid>();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Không thể lấy danh sách độc giả từ Library service cho SeriesId {SeriesId}", seriesId);
            return Array.Empty<Guid>();
        }
    }
}
