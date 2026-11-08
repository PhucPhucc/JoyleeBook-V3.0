using System.Net.Http.Json;
using JoyleeBook.Library.Api.Common;
using JoyleeBook.Library.Api.Services.Interfaces;

namespace JoyleeBook.Library.Api.Services;

// Gọi Series API trực tiếp (ẩn danh) để lấy tiêu đề và ảnh bìa của các Series đã xuất bản.
public sealed class SeriesCatalogClient : ISeriesCatalogClient
{
    private readonly HttpClient _httpClient;

    public SeriesCatalogClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }
    public async Task<Result<IReadOnlyDictionary<Guid, SeriesSummary>>> GetPublishedSeriesAsync(
        IReadOnlyCollection<Guid> seriesIds,
        CancellationToken cancellationToken = default)
    {
        if (seriesIds.Count == 0)
        {
            return Result<IReadOnlyDictionary<Guid, SeriesSummary>>.Success(new Dictionary<Guid, SeriesSummary>());
        }

        var query = string.Join("&", seriesIds.Distinct().Select(id => $"ids={id}"));
        HttpResponseMessage response;

        try
        {
            response = await _httpClient.GetAsync($"api/series/lookup?{query}", cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return SeriesUnavailable();
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                return SeriesUnavailable();
            }

            try
            {
                var items = await response.Content.ReadFromJsonAsync<IReadOnlyList<SeriesContract>>(cancellationToken);
                if (items is null)
                {
                    return SeriesUnavailable();
                }

                IReadOnlyDictionary<Guid, SeriesSummary> summaries = items
                    .Where(series => series.Id != Guid.Empty)
                    .GroupBy(series => series.Id)
                    .ToDictionary(
                        group => group.Key,
                        group => new SeriesSummary(group.Key, group.First().Title, group.First().CoverImageUrl));

                return Result<IReadOnlyDictionary<Guid, SeriesSummary>>.Success(summaries);
            }
            catch (System.Text.Json.JsonException)
            {
                return SeriesUnavailable();
            }
        }
    }

    public async Task<Result<SeriesSummary>> GetPublishedSeriesByIdAsync(
        Guid seriesId,
        CancellationToken cancellationToken = default)
    {
        if (seriesId == Guid.Empty)
        {
            return Result<SeriesSummary>.Failure(
                Error.Validation("Series.InvalidId", "Id bộ truyện không hợp lệ."));
        }

        var result = await GetPublishedSeriesAsync([seriesId], cancellationToken);
        if (result.IsFailure)
        {
            return Result<SeriesSummary>.Failure(result.Error);
        }

        if (!result.Value!.TryGetValue(seriesId, out var summary))
        {
            return Result<SeriesSummary>.Failure(
                Error.NotFound("Series.NotFound", "Bộ truyện không tồn tại hoặc chưa được xuất bản."));
        }

        return Result<SeriesSummary>.Success(summary);
    }

    private static Result<IReadOnlyDictionary<Guid, SeriesSummary>> SeriesUnavailable() =>
        Result<IReadOnlyDictionary<Guid, SeriesSummary>>.Failure(
            Error.Unavailable("SeriesCatalog.Unavailable", "Không thể tải thông tin bộ truyện lúc này."));


    private sealed record SeriesContract(Guid Id, string Title, string? CoverImageUrl);
}
