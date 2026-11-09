using JoyleeBook.Public.ViewModels;
using JoyleeBook.Web.Shared.Clients.Interfaces;
using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Models.Series;

namespace JoyleeBook.Public.Services;

// Danh sách Series công khai kèm đánh giá (Community) và số chương (Chapters), dùng chung cho trang chủ và /series.
public sealed class SeriesCatalog
{
    private readonly ISeriesClient _seriesClient;
    private readonly IRatingClient _ratingClient;
    private readonly IChapterClient _chapterClient;

    public SeriesCatalog(
        ISeriesClient seriesClient,
        IRatingClient ratingClient,
        IChapterClient chapterClient)
    {
        _seriesClient = seriesClient;
        _ratingClient = ratingClient;
        _chapterClient = chapterClient;
    }
    private const int BatchSize = 100;

    public async Task<ApiResponse<List<SeriesOverview>>> GetPublishedAsync(CancellationToken cancellationToken = default)
    {
        var response = await _seriesClient.GetAllAsync(cancellationToken);
        if (!response.IsSuccess)
        {
            return new ApiResponse<List<SeriesOverview>>
            {
                IsSuccess = false,
                StatusCode = response.StatusCode,
                ErrorMessage = response.ErrorMessage,
                ErrorCode = response.ErrorCode
            };
        }

        var series = (response.Data ?? []).DistinctBy(item => item.Id).ToList();
        return ApiResponse<List<SeriesOverview>>.Success(await AttachMetricsAsync(series, cancellationToken), response.StatusCode);
    }

    // Số liệu lấy theo lô; nguồn nào lỗi thì để null, danh sách vẫn hiển thị.
    private async Task<List<SeriesOverview>> AttachMetricsAsync(List<SeriesResponse> series, CancellationToken cancellationToken)
    {
        var chunks = series.Select(item => item.Id).Chunk(BatchSize).ToList();
        var ratingsTask = Task.WhenAll(chunks.Select(ids => _ratingClient.GetSeriesRatingBriefsAsync(ids, cancellationToken)));
        var chaptersTask = Task.WhenAll(chunks.Select(ids => _chapterClient.GetSeriesStatsAsync(ids, cancellationToken)));
        await Task.WhenAll(ratingsTask, chaptersTask);

        var ratings = (await ratingsTask).Where(r => r.IsSuccess && r.Data is not null).SelectMany(r => r.Data!)
            .ToDictionary(r => r.SeriesId);
        var chapters = (await chaptersTask).Where(r => r.IsSuccess && r.Data is not null).SelectMany(r => r.Data!)
            .ToDictionary(r => r.SeriesId);

        return series.Select(item =>
        {
            var rating = ratings.GetValueOrDefault(item.Id);
            return new SeriesOverview(item, rating?.AverageRating, rating?.TotalRatings ?? 0,
                chapters.GetValueOrDefault(item.Id)?.PublishedChapters);
        }).ToList();
    }
}
