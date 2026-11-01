using AutoMapper;
using JoyleeBook.SeriesService.Api.Common;
using JoyleeBook.SeriesService.Api.DTOs.Requests;
using JoyleeBook.SeriesService.Api.DTOs.Responses;
using JoyleeBook.SeriesService.Api.Options;
using JoyleeBook.SeriesService.Api.Repositories.Interfaces;
using JoyleeBook.SeriesService.Api.Services.Interfaces;
using Joyleebook.SeriesService.Api.Entities;
using JoyleeBook.SeriesService.Api.Entities;
using Microsoft.Extensions.Options;

namespace JoyleeBook.SeriesService.Api.Services;

public class SeriesService : ISeriesService
{
    private const int MaxLookupIds = 100;
    private const int DefaultSimilarLimit = 6;
    private const int MaxSimilarLimit = 24;

    private readonly ISeriesRepository _seriesRepository;
    private readonly IGenreRepository _genreRepository;
    private readonly IChapterStatsClient _chapterStatsClient;
    private readonly ISeriesRatingClient _seriesRatingClient;
    private readonly ISeriesVectorSyncService _vectorSyncService;
    private readonly IVectorStoreService _vectorStoreService;
    private readonly VectorSearchOptions _vectorOptions;
    private readonly IMapper _mapper;
    private readonly ILogger<SeriesService> _logger;

    public SeriesService(
        ISeriesRepository seriesRepository,
        IGenreRepository genreRepository,
        IChapterStatsClient chapterStatsClient,
        ISeriesRatingClient seriesRatingClient,
        ISeriesVectorSyncService vectorSyncService,
        IVectorStoreService vectorStoreService,
        IOptions<VectorSearchOptions> vectorOptions,
        IMapper mapper,
        ILogger<SeriesService> logger)
    {
        _seriesRepository = seriesRepository;
        _genreRepository = genreRepository;
        _chapterStatsClient = chapterStatsClient;
        _seriesRatingClient = seriesRatingClient;
        _vectorSyncService = vectorSyncService;
        _vectorStoreService = vectorStoreService;
        _vectorOptions = vectorOptions.Value;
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

    public async Task<Result<SimilarSeriesListResponse>> GetSimilarAsync(
        Guid id,
        int limit,
        Guid? currentUserId,
        bool canManageAll,
        CancellationToken cancellationToken)
    {
        var sourceSeries = await _seriesRepository.GetByIdAsync(id, cancellationToken);
        if (sourceSeries is null
            || (!sourceSeries.IsPublish && !canManageAll && sourceSeries.AuthorId != currentUserId))
        {
            return Result<SimilarSeriesListResponse>.Failure(
                Error.NotFound("SERIES_NOT_FOUND", $"Không tìm thấy Series với Id '{id}'."));
        }

        var clampedLimit = Math.Clamp(limit <= 0 ? DefaultSimilarLimit : limit, 1, MaxSimilarLimit);

        // AC-01: Truy vấn Vector DB theo khoảng cách vector để tìm các truyện đã xuất bản tương đồng.
        var vectorResult = await _vectorStoreService.RecommendSimilarStoriesAsync(
            id,
            clampedLimit,
            _vectorOptions.SimilarScoreThreshold,
            cancellationToken);

        if (vectorResult.IsSuccess && vectorResult.Value is { Count: > 0 } vectorMatches)
        {
            var matchedIds = vectorMatches.Select(m => m.SeriesId).Distinct().ToList();
            var matchedEntities = await _seriesRepository.GetPublishedByIdsAsync(matchedIds, cancellationToken);

            if (matchedEntities.Count > 0)
            {
                var entityMap = matchedEntities.ToDictionary(s => s.Id);
                var ratingsMap = await TryGetRatingsAsync(entityMap.Keys.ToList(), cancellationToken);

                var vectorItems = new List<SimilarSeriesItemResponse>(matchedEntities.Count);
                foreach (var match in vectorMatches)
                {
                    if (!entityMap.TryGetValue(match.SeriesId, out var entity))
                    {
                        continue;
                    }

                    var dto = MapSeriesWithRatings(entity, ratingsMap);
                    vectorItems.Add(new SimilarSeriesItemResponse(dto, match.Score));
                    if (vectorItems.Count >= clampedLimit)
                    {
                        break;
                    }
                }

                if (vectorItems.Count > 0)
                {
                    return Result<SimilarSeriesListResponse>.Success(
                        new SimilarSeriesListResponse(id, IsFallbackByGenre: false, vectorItems));
                }
            }
        }
        else if (vectorResult.IsFailure)
        {
            _logger.LogWarning(
                "Không thể truy vấn Vector DB cho Series {SeriesId} ({ErrorCode}), chuyển sang fallback theo thể loại.",
                id,
                vectorResult.Error.Code);
        }

        // AC-02: Fallback hiển thị truyện phổ biến cùng thể loại khi Vector DB không có kết quả trên ngưỡng.
        var sourceGenreIds = sourceSeries.SeriesGenres
            .Select(sg => sg.GenreId)
            .Distinct()
            .ToHashSet();

        var candidateTake = Math.Min(MaxLookupIds, Math.Max(clampedLimit * 4, 24));
        var fallbackCandidates = await _seriesRepository.GetPublishedFallbackCandidatesAsync(
            sourceGenreIds,
            id,
            candidateTake,
            cancellationToken);

        if (fallbackCandidates.Count == 0)
        {
            return Result<SimilarSeriesListResponse>.Success(
                new SimilarSeriesListResponse(id, IsFallbackByGenre: true, []));
        }

        var candidateIds = fallbackCandidates.Select(s => s.Id).ToList();
        var fallbackRatings = await TryGetRatingsAsync(candidateIds, cancellationToken);

        var rankedFallback = fallbackCandidates
            .OrderByDescending(s => sourceGenreIds.Count == 0
                ? 0
                : s.SeriesGenres.Count(sg => sourceGenreIds.Contains(sg.GenreId)))
            .ThenByDescending(s => fallbackRatings.GetValueOrDefault(s.Id)?.AverageRating ?? 0d)
            .ThenByDescending(s => fallbackRatings.GetValueOrDefault(s.Id)?.TotalRatings ?? 0)
            .ThenByDescending(s => s.UpdatedAt)
            .Take(clampedLimit)
            .Select(s => new SimilarSeriesItemResponse(
                MapSeriesWithRatings(s, fallbackRatings),
                SimilarityScore: null))
            .ToList();

        return Result<SimilarSeriesListResponse>.Success(
            new SimilarSeriesListResponse(id, IsFallbackByGenre: true, rankedFallback));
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

    private SeriesResponse MapSeriesWithRatings(
        Series entity,
        IReadOnlyDictionary<Guid, SeriesRatingBrief> ratingsMap)
    {
        var dto = _mapper.Map<SeriesResponse>(entity);
        if (!ratingsMap.TryGetValue(entity.Id, out var rating))
        {
            return dto;
        }

        return dto with
        {
            Metrics = new SeriesMetricsResponse(
                ChapterCount: null,
                PublishedChapterCount: null,
                AverageRating: rating.AverageRating,
                RatingCount: rating.TotalRatings)
        };
    }

    private async Task<IReadOnlyDictionary<Guid, SeriesRatingBrief>> TryGetRatingsAsync(
        IReadOnlyCollection<Guid> seriesIds,
        CancellationToken cancellationToken)
    {
        if (seriesIds.Count == 0)
        {
            return new Dictionary<Guid, SeriesRatingBrief>();
        }

        var ratingsResult = await _seriesRatingClient.GetRatingBriefsAsync(seriesIds, cancellationToken);
        if (ratingsResult.IsSuccess && ratingsResult.Value is not null)
        {
            return ratingsResult.Value;
        }

        _logger.LogDebug(
            "Không lấy được điểm đánh giá từ Community API ({ErrorCode}), xếp hạng fallback theo thể loại và thời gian cập nhật.",
            ratingsResult.IsFailure ? ratingsResult.Error.Code : "empty");
        return new Dictionary<Guid, SeriesRatingBrief>();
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
