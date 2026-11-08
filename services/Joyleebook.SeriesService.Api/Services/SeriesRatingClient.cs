using System.Net.Http.Json;
using JoyleeBook.SeriesService.Api.Common;
using JoyleeBook.SeriesService.Api.Services.Interfaces;

namespace JoyleeBook.SeriesService.Api.Services;

// Gọi Community API trực tiếp (ẩn danh) vì thống kê đánh giá là dữ liệu công khai.
public sealed class SeriesRatingClient : ISeriesRatingClient
{
    private readonly HttpClient _httpClient;

    public SeriesRatingClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }
    public async Task<Result<IReadOnlyDictionary<Guid, SeriesRatingBrief>>> GetRatingBriefsAsync(
        IReadOnlyCollection<Guid> seriesIds,
        CancellationToken cancellationToken)
    {
        var query = string.Join("&", seriesIds.Select(id => $"ids={id}"));

        try
        {
            using var response = await _httpClient.GetAsync($"api/ratings/series?{query}", cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return RatingsUnavailable();
            }

            var items = await response.Content.ReadFromJsonAsync<IReadOnlyList<RatingContract>>(cancellationToken);
            if (items is null)
            {
                return RatingsUnavailable();
            }

            IReadOnlyDictionary<Guid, SeriesRatingBrief> briefs = items
                .GroupBy(item => item.SeriesId)
                .ToDictionary(
                    group => group.Key,
                    group => new SeriesRatingBrief(group.First().AverageRating, group.First().TotalRatings));
            return Result<IReadOnlyDictionary<Guid, SeriesRatingBrief>>.Success(briefs);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            return RatingsUnavailable();
        }
    }

    private static Result<IReadOnlyDictionary<Guid, SeriesRatingBrief>> RatingsUnavailable() =>
        Result<IReadOnlyDictionary<Guid, SeriesRatingBrief>>.Failure(
            Error.Unavailable("SERIES_RATINGS_UNAVAILABLE", "Không thể tải đánh giá lúc này."));

    private sealed record RatingContract(Guid SeriesId, double AverageRating, int TotalRatings);
}
