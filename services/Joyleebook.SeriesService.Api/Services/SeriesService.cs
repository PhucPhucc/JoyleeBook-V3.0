using AutoMapper;
using JoyleeBook.SeriesService.Api.Common;
using JoyleeBook.SeriesService.Api.DTOs.Requests;
using JoyleeBook.SeriesService.Api.DTOs.Responses;
using JoyleeBook.SeriesService.Api.Repositories.Interfaces;
using JoyleeBook.SeriesService.Api.Services.Interfaces;
using Joyleebook.SeriesService.Api.Entities;
using JoyleeBook.SeriesService.Api.Entities;

namespace JoyleeBook.SeriesService.Api.Services;

public class SeriesService : ISeriesService
{
    private const int MaxLookupIds = 100;

    private readonly ISeriesRepository _seriesRepository;
    private readonly IGenreRepository _genreRepository;
    private readonly IChapterStatsClient _chapterStatsClient;
    private readonly ISeriesRatingClient _seriesRatingClient;
    private readonly ISeriesVectorSyncService _vectorSyncService;
    private readonly IMapper _mapper;
    private readonly ILogger<SeriesService> _logger;

    public SeriesService(
        ISeriesRepository seriesRepository,
        IGenreRepository genreRepository,
        IChapterStatsClient chapterStatsClient,
        ISeriesRatingClient seriesRatingClient,
        ISeriesVectorSyncService vectorSyncService,
        IMapper mapper,
        ILogger<SeriesService> logger)
    {
        _seriesRepository = seriesRepository;
        _genreRepository = genreRepository;
        _chapterStatsClient = chapterStatsClient;
        _seriesRatingClient = seriesRatingClient;
        _vectorSyncService = vectorSyncService;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<Result<IReadOnlyList<SeriesResponse>>> GetAllAsync(
        bool includeUnpublished,
        CancellationToken cancellationToken)
    {
        var list = await _seriesRepository.GetAllAsync(!includeUnpublished, cancellationToken);
        var result = _mapper.Map<IReadOnlyList<SeriesResponse>>(list);
        return Result<IReadOnlyList<SeriesResponse>>.Success(result);
    }

    public async Task<Result<IReadOnlyList<SeriesResponse>>> GetByAuthorIdAsync(
        Guid authorId,
        SeriesViewer viewer,
        CancellationToken cancellationToken)
    {
        var list = await _seriesRepository.GetByAuthorIdAsync(authorId, cancellationToken);
        var result = _mapper.Map<IReadOnlyList<SeriesResponse>>(list);
        return Result<IReadOnlyList<SeriesResponse>>.Success(await AttachMetricsAsync(result, viewer, cancellationToken));
    }

    public async Task<Result<SeriesResponse>> GetVisibleByIdAsync(
        Guid id,
        Guid? currentUserId,
        bool canManageAll,
        CancellationToken cancellationToken)
    {
        var series = await _seriesRepository.GetByIdAsync(id, cancellationToken);

        if (series is null)
        {
            return Result<SeriesResponse>.Failure(
                Error.NotFound("SERIES_NOT_FOUND", $"Không tìm thấy Series với Id '{id}'."));
        }

        if (!series.IsPublish && !canManageAll && series.AuthorId != currentUserId)
        {
            return Result<SeriesResponse>.Failure(
                Error.NotFound("SERIES_NOT_FOUND", $"Không tìm thấy Series với Id '{id}'."));
        }

        return Result<SeriesResponse>.Success(_mapper.Map<SeriesResponse>(series));
    }

    // Tra cứu theo lô cho các service khác (Library...); chỉ trả Series đã xuất bản, Id không hợp lệ bị bỏ qua.
    public async Task<Result<IReadOnlyList<SeriesResponse>>> GetPublishedByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken)
    {
        var distinctIds = ids.Where(id => id != Guid.Empty).Distinct().ToList();
        if (distinctIds.Count is 0 or > MaxLookupIds)
        {
            return Result<IReadOnlyList<SeriesResponse>>.Failure(
                Error.Validation("SERIES_LOOKUP_INVALID", $"Cần từ 1 đến {MaxLookupIds} Id Series."));
        }

        var list = await _seriesRepository.GetPublishedByIdsAsync(distinctIds, cancellationToken);
        return Result<IReadOnlyList<SeriesResponse>>.Success(_mapper.Map<IReadOnlyList<SeriesResponse>>(list));
    }

    public async Task<Result<SeriesResponse>> GetMySeriesDetailAsync(
        Guid id,
        Guid authorId,
        SeriesViewer viewer,
        CancellationToken cancellationToken)
    {
        var series = await _seriesRepository.GetByIdAsync(id, cancellationToken);

        if (series is null)
        {
            return Result<SeriesResponse>.Failure(
                Error.NotFound("SERIES_NOT_FOUND", $"Không tìm thấy Series với Id '{id}'."));
        }

        if (series.AuthorId != authorId)
        {
            return Result<SeriesResponse>.Failure(
                Error.Forbidden("SERIES_FORBIDDEN", "Bạn không có quyền truy cập Series này."));
        }

        var response = await AttachMetricsAsync([_mapper.Map<SeriesResponse>(series)], viewer, cancellationToken);
        return Result<SeriesResponse>.Success(response[0]);
    }

    // Lấy số chapter (Chapters API) và đánh giá (Community API) song song; nguồn nào lỗi thì để null
    // để trang Author Studio vẫn hiển thị được danh sách.
    private async Task<IReadOnlyList<SeriesResponse>> AttachMetricsAsync(
        IReadOnlyList<SeriesResponse> series,
        SeriesViewer viewer,
        CancellationToken cancellationToken)
    {
        if (series.Count == 0)
        {
            return series;
        }

        var results = new List<SeriesResponse>(series.Count);
        foreach (var chunk in series.Chunk(MaxLookupIds))
        {
            var ids = chunk.Select(item => item.Id).ToList();
            var chaptersTask = _chapterStatsClient.GetSeriesStatsAsync(ids, viewer.UserId, viewer.Role, cancellationToken);
            var ratingsTask = _seriesRatingClient.GetRatingBriefsAsync(ids, cancellationToken);
            await Task.WhenAll(chaptersTask, ratingsTask);

            var chapters = chaptersTask.Result;
            var ratings = ratingsTask.Result;
            if (chapters.IsFailure || ratings.IsFailure)
            {
                _logger.LogWarning(
                    "Không tải đủ số liệu Series: chapters={ChaptersError}, ratings={RatingsError}",
                    chapters.IsFailure ? chapters.Error.Code : "ok",
                    ratings.IsFailure ? ratings.Error.Code : "ok");
            }

            results.AddRange(chunk.Select(item =>
            {
                var chapterStats = chapters.IsSuccess ? chapters.Value!.GetValueOrDefault(item.Id) : null;
                var rating = ratings.IsSuccess ? ratings.Value!.GetValueOrDefault(item.Id) : null;
                return item with
                {
                    Metrics = new SeriesMetricsResponse(
                        chapterStats?.TotalChapters,
                        chapterStats?.PublishedChapters,
                        rating?.AverageRating,
                        rating?.TotalRatings)
                };
            }));
        }

        return results;
    }

    public async Task<Result<SeriesResponse>> CreateAsync(CreateSeriesRequest request, CancellationToken cancellationToken)
    {
        if (request.GenreIds is { Count: > 0 })
        {
            var validGenreIds = await _genreRepository.GetExistingIdsAsync(request.GenreIds, cancellationToken);
            if (validGenreIds.Count != request.GenreIds.Distinct().Count())
            {
                return Result<SeriesResponse>.Failure(
                    Error.Validation("INVALID_GENRES", "Một hoặc nhiều thể loại không tồn tại hoặc đã bị xóa."));
            }
        }

        var series = _mapper.Map<Series>(request);

        if (request.GenreIds is { Count: > 0 })
        {
            series.SeriesGenres = request.GenreIds.Distinct()
                .Select(gid => new SeriesGenre { SeriesId = series.Id, GenreId = gid })
                .ToList();
        }

        await _seriesRepository.CreateAsync(series, cancellationToken);

        if (series.IsPublish)
        {
            await _vectorSyncService.ScheduleUpsertAsync(series.Id, cancellationToken);
        }

        _logger.LogInformation("Tạo Series thành công: {SeriesId} - {Title}", series.Id, series.Title);

        var created = await _seriesRepository.GetByIdAsync(series.Id, cancellationToken);
        return Result<SeriesResponse>.Success(_mapper.Map<SeriesResponse>(created ?? series));
    }

    public async Task<Result<SeriesResponse>> UpdateAsync(
        Guid id,
        UpdateSeriesRequest request,
        Guid currentUserId,
        bool canManageAll,
        CancellationToken cancellationToken)
    {
        var series = await _seriesRepository.GetByIdAsync(id, cancellationToken);

        if (series is null)
        {
            return Result<SeriesResponse>.Failure(
                Error.NotFound("SERIES_NOT_FOUND", $"Không tìm thấy Series với Id '{id}'."));
        }

        if (!canManageAll && series.AuthorId != currentUserId)
        {
            return Result<SeriesResponse>.Failure(
                Error.Forbidden("SERIES_FORBIDDEN", "Bạn không có quyền chỉnh sửa Series này."));
        }

        if (request.GenreIds is { Count: > 0 })
        {
            var validGenreIds = await _genreRepository.GetExistingIdsAsync(request.GenreIds, cancellationToken);
            if (validGenreIds.Count != request.GenreIds.Distinct().Count())
            {
                return Result<SeriesResponse>.Failure(
                    Error.Validation("INVALID_GENRES", "Một hoặc nhiều thể loại không tồn tại hoặc đã bị xóa."));
            }
        }

        _mapper.Map(request, series);

        await _seriesRepository.UpdateAsync(series, request.GenreIds, cancellationToken);

        if (series.IsPublish)
        {
            await _vectorSyncService.ScheduleUpsertAsync(series.Id, cancellationToken);
        }
        else
        {
            await _vectorSyncService.ScheduleDeleteAsync(series.Id, cancellationToken);
        }

        _logger.LogInformation("Cập nhật Series thành công: {SeriesId}", id);

        var updated = await _seriesRepository.GetByIdAsync(id, cancellationToken);
        return Result<SeriesResponse>.Success(_mapper.Map<SeriesResponse>(updated ?? series));
    }

    public async Task<Result> DeleteAsync(
        Guid id,
        Guid currentUserId,
        bool canManageAll,
        CancellationToken cancellationToken)
    {
        var series = await _seriesRepository.GetByIdAsync(id, cancellationToken);

        if (series is null)
        {
            return Result.Failure(
                Error.NotFound("SERIES_NOT_FOUND", $"Không tìm thấy Series với Id '{id}'."));
        }

        if (!canManageAll && series.AuthorId != currentUserId)
        {
            return Result.Failure(
                Error.Forbidden("SERIES_FORBIDDEN", "Bạn không có quyền xóa Series này."));
        }

        await _seriesRepository.DeleteAsync(series, cancellationToken);
        await _vectorSyncService.ScheduleDeleteAsync(id, cancellationToken);

        _logger.LogInformation("Xóa Series (soft delete) thành công: {SeriesId}", id);

        return Result.Success();
    }

    public async Task<Result<SeriesStatisticsResponse>> GetStatisticsAsync(string? period, CancellationToken cancellationToken)
    {
        var fromDate = ParsePeriod(period);
        var stats = await _seriesRepository.GetStatisticsAsync(fromDate, cancellationToken);
        return Result<SeriesStatisticsResponse>.Success(stats);
    }

    private static DateTime? ParsePeriod(string? period) =>
        period?.ToLowerInvariant() switch
        {
            "today" => DateTime.UtcNow.Date,
            "7d" => DateTime.UtcNow.AddDays(-7),
            "30d" => DateTime.UtcNow.AddDays(-30),
            "90d" => DateTime.UtcNow.AddDays(-90),
            _ => null
        };
}
