using System.Net.Http.Json;
using JoyleeBook.SeriesService.Api.Common;
using JoyleeBook.SeriesService.Api.Services.Interfaces;

namespace JoyleeBook.SeriesService.Api.Services;

// Gọi Chapters API trực tiếp. Chuyển tiếp danh tính người gọi (đã được Gateway xác minh) để
// Chapters đếm cả chapter nháp của chính tác giả.
public sealed class ChapterStatsClient : IChapterStatsClient
{
    private readonly HttpClient _httpClient;

    public ChapterStatsClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }
    public async Task<Result<IReadOnlyDictionary<Guid, SeriesChapterStats>>> GetSeriesStatsAsync(
        IReadOnlyCollection<Guid> seriesIds,
        Guid viewerId,
        string viewerRole,
        CancellationToken cancellationToken)
    {
        var query = string.Join("&", seriesIds.Select(id => $"seriesIds={id}"));
        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/chapters/series-stats?{query}");
        request.Headers.Add("X-User-Id", viewerId.ToString());
        request.Headers.Add("X-User-Role", viewerRole);

        try
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return ChaptersUnavailable();
            }

            var items = await response.Content.ReadFromJsonAsync<IReadOnlyList<StatsContract>>(cancellationToken);
            if (items is null)
            {
                return ChaptersUnavailable();
            }

            IReadOnlyDictionary<Guid, SeriesChapterStats> stats = items
                .GroupBy(item => item.SeriesId)
                .ToDictionary(
                    group => group.Key,
                    group => new SeriesChapterStats(group.First().PublishedChapters, group.First().TotalChapters));
            return Result<IReadOnlyDictionary<Guid, SeriesChapterStats>>.Success(stats);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            return ChaptersUnavailable();
        }
    }

    private static Result<IReadOnlyDictionary<Guid, SeriesChapterStats>> ChaptersUnavailable() =>
        Result<IReadOnlyDictionary<Guid, SeriesChapterStats>>.Failure(
            Error.Unavailable("SERIES_CHAPTERS_UNAVAILABLE", "Không thể tải số chapter lúc này."));

    private sealed record StatsContract(Guid SeriesId, int PublishedChapters, int TotalChapters);
}
