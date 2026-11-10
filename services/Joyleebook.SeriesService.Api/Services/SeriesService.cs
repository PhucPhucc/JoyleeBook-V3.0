using AutoMapper;
using JoyleeBook.SeriesService.Api.Common;
using JoyleeBook.SeriesService.Api.DTOs.Requests;
using JoyleeBook.SeriesService.Api.DTOs.Responses;
using JoyleeBook.SeriesService.Api.Options;
using JoyleeBook.SeriesService.Api.Repositories.Interfaces;
using JoyleeBook.SeriesService.Api.Services.Community;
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
    private const int DefaultSearchLimit = 12;
    private const int MaxSearchLimit = 50;
    private const int MaxSemanticQueryLength = 500;

    private readonly ISeriesRepository _seriesRepository;
    private readonly IGenreRepository _genreRepository;
    private readonly IChapterStatsClient _chapterStatsClient;
    private readonly IChapterContentClient _chapterContentClient;
    private readonly ISeriesRatingClient _seriesRatingClient;
    private readonly ISeriesVectorSyncService _vectorSyncService;
    private readonly IReportCleanupClient _reportCleanupClient;
    private readonly ISeriesNotificationClient _notificationClient;
    private readonly IMediaServiceClient _mediaServiceClient;
    private readonly IEmbeddingService _embeddingService;
    private readonly IVectorStoreService _vectorStoreService;
    private readonly VectorSearchOptions _vectorOptions;
    private readonly IMapper _mapper;
    private readonly ILogger<SeriesService> _logger;

    public SeriesService(
        ISeriesRepository seriesRepository,
        IGenreRepository genreRepository,
        IChapterStatsClient chapterStatsClient,
        IChapterContentClient chapterContentClient,
        ISeriesRatingClient seriesRatingClient,
        ISeriesVectorSyncService vectorSyncService,
        IReportCleanupClient reportCleanupClient,
        ISeriesNotificationClient notificationClient,
        IMediaServiceClient mediaServiceClient,
        IEmbeddingService embeddingService,
        IVectorStoreService vectorStoreService,
        IOptions<VectorSearchOptions> vectorOptions,
        IMapper mapper,
        ILogger<SeriesService> logger)
    {
        _seriesRepository = seriesRepository;
        _genreRepository = genreRepository;
        _chapterStatsClient = chapterStatsClient;
        _chapterContentClient = chapterContentClient;
        _seriesRatingClient = seriesRatingClient;
        _vectorSyncService = vectorSyncService;
        _reportCleanupClient = reportCleanupClient;
        _notificationClient = notificationClient;
        _mediaServiceClient = mediaServiceClient;
        _embeddingService = embeddingService;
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

        if (vectorResult.IsSuccess && vectorResult.Value is { Count: > 0 } rawMatches)
        {
            var vectorMatches = KeepNearTop(rawMatches, _vectorOptions.SimilarRelativeMargin);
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

    public async Task<Result<SemanticSearchResponse>> SemanticSearchAsync(
        string? query,
        int limit,
        Guid? genreId,
        CancellationToken cancellationToken)
    {
        // AC-02: Từ chối truy vấn rỗng hoặc chỉ chứa khoảng trắng với lỗi Validation (HTTP 400).
        if (string.IsNullOrWhiteSpace(query))
        {
            return Result<SemanticSearchResponse>.Failure(
                Error.Validation("SEARCH_QUERY_REQUIRED", "Vui lòng nhập từ khóa hoặc câu mô tả tìm kiếm."));
        }

        var normalizedQuery = query.Trim();
        if (normalizedQuery.Length > MaxSemanticQueryLength)
        {
            return Result<SemanticSearchResponse>.Failure(
                Error.Validation(
                    "SEARCH_QUERY_TOO_LONG",
                    $"Nội dung tìm kiếm không được vượt quá {MaxSemanticQueryLength} ký tự."));
        }

        var clampedLimit = Math.Clamp(limit <= 0 ? DefaultSearchLimit : limit, 1, MaxSearchLimit);

        // AC-01: Sinh query vector bằng mô hình embedding (RETRIEVAL_QUERY) và tìm kiếm trên Vector DB.
        var embeddingResult = await _embeddingService.GenerateQueryEmbeddingAsync(normalizedQuery, cancellationToken);
        if (embeddingResult.IsFailure)
        {
            return Result<SemanticSearchResponse>.Failure(embeddingResult.Error);
        }

        var searchResult = await _vectorStoreService.SearchByVectorAsync(
            embeddingResult.Value!,
            clampedLimit,
            _vectorOptions.SearchScoreThreshold,
            genreId,
            cancellationToken);

        if (searchResult.IsFailure)
        {
            return Result<SemanticSearchResponse>.Failure(searchResult.Error);
        }

        var matches = KeepNearTop(searchResult.Value!, _vectorOptions.SearchRelativeMargin);
        if (matches.Count == 0)
        {
            return Result<SemanticSearchResponse>.Success(
                new SemanticSearchResponse(normalizedQuery, TotalFound: 0, []));
        }

        var matchedIds = matches.Select(m => m.SeriesId).Distinct().ToList();
        var entities = await _seriesRepository.GetPublishedByIdsAsync(matchedIds, cancellationToken);
        if (entities.Count == 0)
        {
            return Result<SemanticSearchResponse>.Success(
                new SemanticSearchResponse(normalizedQuery, TotalFound: 0, []));
        }

        var entityMap = entities.ToDictionary(s => s.Id);
        var ratingsMap = await TryGetRatingsAsync(entityMap.Keys.ToList(), cancellationToken);

        var items = new List<SemanticSearchItemResponse>(entities.Count);
        foreach (var match in matches)
        {
            if (!entityMap.TryGetValue(match.SeriesId, out var entity))
            {
                continue;
            }

            items.Add(new SemanticSearchItemResponse(
                MapSeriesWithRatings(entity, ratingsMap),
                match.Score));

            if (items.Count >= clampedLimit)
            {
                break;
            }
        }

        return Result<SemanticSearchResponse>.Success(
            new SemanticSearchResponse(normalizedQuery, items.Count, items));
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

    // Điểm Cosine của Gemini dồn trong khoảng hẹp (truyện không liên quan vẫn ~0.55–0.75),
    // nên ngoài ngưỡng tuyệt đối còn giữ lại chỉ các kết quả cách kết quả tốt nhất không quá `margin`.
    private static IReadOnlyList<VectorScoredMatch> KeepNearTop(IReadOnlyList<VectorScoredMatch> matches, double margin)
    {
        if (matches.Count == 0 || margin <= 0)
        {
            return matches;
        }

        var cutoff = matches.Max(m => m.Score) - margin;
        return matches.Where(m => m.Score >= cutoff).ToList();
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
        // Rule 2: Chống trùng tiêu đề của cùng một tác giả
        if (await _seriesRepository.ExistsByTitleAsync(request.AuthorId, request.Title, null, cancellationToken))
        {
            return Result<SeriesResponse>.Failure(
                Error.Validation("DUPLICATE_SERIES_TITLE", "Bạn đã có một tác phẩm khác với tiêu đề này."));
        }

        // Rule 3: Ràng buộc số lượng thể loại (1 - 5 thể loại)
        var distinctGenreIds = request.GenreIds?.Distinct().ToList() ?? [];
        if (distinctGenreIds.Count is < 1 or > 5)
        {
            return Result<SeriesResponse>.Failure(
                Error.Validation("INVALID_GENRE_COUNT", "Tác phẩm phải có từ 1 đến 5 thể loại."));
        }

        var validGenreIds = await _genreRepository.GetExistingIdsAsync(distinctGenreIds, cancellationToken);
        if (validGenreIds.Count != distinctGenreIds.Count)
        {
            return Result<SeriesResponse>.Failure(
                Error.Validation("INVALID_GENRES", "Một hoặc nhiều thể loại không tồn tại hoặc đã bị xóa."));
        }

        // Rule 4: Tác phẩm mới tạo chưa có chương, không thể đặt trạng thái Đã hoàn thành
        if (request.Status == StatusEnum.Completed)
        {
            return Result<SeriesResponse>.Failure(
                Error.Validation("SERIES_CANNOT_COMPLETE_WITHOUT_CHAPTERS",
                    "Tác phẩm mới tạo chưa có chương, không thể đặt trạng thái Đã hoàn thành."));
        }

        if (request.CoverFile is not null && request.CoverFile.Length > 0)
        {
            var uploadedUrl = await _mediaServiceClient.UploadImageAsync(
                request.CoverFile,
                folder: "joyleebook/series-covers",
                publicId: null,
                cancellationToken);

            if (string.IsNullOrWhiteSpace(uploadedUrl))
            {
                return Result<SeriesResponse>.Failure(
                    Error.Failure("SERIES_COVER_UPLOAD_FAILED", "Không thể tải ảnh bìa lên hệ thống."));
            }

            request = request with { CoverImageUrl = uploadedUrl };
        }

        var series = _mapper.Map<Series>(request);
        series.Status = StatusEnum.Ongoing;
        series.IsPublish = false; // Khi tạo mới, luôn đưa về bản nháp (Draft)
        series.SeriesGenres = distinctGenreIds
            .Select(gid => new SeriesGenre { SeriesId = series.Id, GenreId = gid })
            .ToList();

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

        // Rule 2: Chống trùng tiêu đề của cùng một tác giả
        if (!string.Equals(series.Title.Trim(), request.Title.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            if (await _seriesRepository.ExistsByTitleAsync(series.AuthorId, request.Title, id, cancellationToken))
            {
                return Result<SeriesResponse>.Failure(
                    Error.Validation("DUPLICATE_SERIES_TITLE", "Bạn đã có một tác phẩm khác với tiêu đề này."));
            }
        }

        if (series.IsLocked && !canManageAll && request.IsPublish)
        {
            return Result<SeriesResponse>.Failure(
                Error.Validation("SERIES_LOCKED_BY_ADMIN",
                    $"Tác phẩm đã bị Quản trị viên gỡ bỏ do vi phạm. Bạn không thể xuất bản lại tác phẩm này.{(string.IsNullOrWhiteSpace(series.LockedReason) ? "" : " Lý do: " + series.LockedReason)}"));
        }

        // Rule 3: Ràng buộc số lượng thể loại (1 - 5 thể loại)
        List<Guid>? distinctGenreIds = null;
        if (request.GenreIds is not null)
        {
            distinctGenreIds = request.GenreIds.Distinct().ToList();
            if (distinctGenreIds.Count is < 1 or > 5)
            {
                return Result<SeriesResponse>.Failure(
                    Error.Validation("INVALID_GENRE_COUNT", "Tác phẩm phải có từ 1 đến 5 thể loại."));
            }

            var validGenreIds = await _genreRepository.GetExistingIdsAsync(distinctGenreIds, cancellationToken);
            if (validGenreIds.Count != distinctGenreIds.Count)
            {
                return Result<SeriesResponse>.Failure(
                    Error.Validation("INVALID_GENRES", "Một hoặc nhiều thể loại không tồn tại hoặc đã bị xóa."));
            }
        }

        // Ràng buộc số liệu chương: Không thể xuất bản hoặc đánh dấu hoàn thành nếu chưa có chương xuất bản
        var isPublishing = request.IsPublish && !series.IsPublish;
        var isCompleting = request.Status == StatusEnum.Completed && series.Status != StatusEnum.Completed;

        if (isPublishing || isCompleting)
        {
            var statsResult = await _chapterStatsClient.GetSeriesStatsAsync(
                [id], currentUserId, canManageAll ? "Admin" : "Author", cancellationToken);

            var publishedChapters = 0;
            if (statsResult.IsSuccess && statsResult.Value != null && statsResult.Value.TryGetValue(id, out var stats) && stats != null)
            {
                publishedChapters = stats.PublishedChapters;
            }

            if (isPublishing && publishedChapters <= 0)
            {
                return Result<SeriesResponse>.Failure(
                    Error.Validation("SERIES_CANNOT_PUBLISH_WITHOUT_CHAPTERS",
                        "Tác phẩm phải có ít nhất một chương đã xuất bản trước khi có thể xuất bản công khai."));
            }

            if (isCompleting && publishedChapters <= 0)
            {
                return Result<SeriesResponse>.Failure(
                    Error.Validation("SERIES_CANNOT_COMPLETE_WITHOUT_CHAPTERS",
                        "Tác phẩm phải có ít nhất một chương đã xuất bản trước khi đánh dấu Đã hoàn thành."));
            }
        }

        if (request.CoverFile is not null && request.CoverFile.Length > 0)
        {
            var uploadedUrl = await _mediaServiceClient.UploadImageAsync(
                request.CoverFile,
                folder: "joyleebook/series-covers",
                publicId: null,
                cancellationToken);

            if (string.IsNullOrWhiteSpace(uploadedUrl))
            {
                return Result<SeriesResponse>.Failure(
                    Error.Failure("SERIES_COVER_UPLOAD_FAILED", "Không thể tải ảnh bìa lên hệ thống."));
            }

            request = request with { CoverImageUrl = uploadedUrl };
        }
        else if (string.IsNullOrWhiteSpace(request.CoverImageUrl))
        {
            request = request with { CoverImageUrl = series.CoverImageUrl };
        }

        _mapper.Map(request, series);

        // Rule 6: Ghi nhận nếu tác phẩm vừa bị Admin khóa
        var wasJustLocked = false;
        if (canManageAll)
        {
            if (request.IsLocked.HasValue)
            {
                wasJustLocked = request.IsLocked.Value && !series.IsLocked;
                series.IsLocked = request.IsLocked.Value;
                series.LockedReason = request.IsLocked.Value ? request.LockedReason : null;
            }
        }
        else
        {
            if (series.IsLocked)
            {
                series.IsPublish = false;
            }
        }

        await _seriesRepository.UpdateAsync(series, distinctGenreIds ?? request.GenreIds, cancellationToken);

        if (series.IsPublish)
        {
            await _vectorSyncService.ScheduleUpsertAsync(series.Id, cancellationToken);
        }
        else
        {
            await _vectorSyncService.ScheduleDeleteAsync(series.Id, cancellationToken);
        }

        // Rule 6: Gửi thông báo cho tác giả khi Admin khóa tác phẩm
        if (wasJustLocked)
        {
            _ = _notificationClient.NotifySeriesLockedAsync(
                series.AuthorId, series.Id, series.Title, request.LockedReason, CancellationToken.None);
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

        await using var transaction = await _seriesRepository.BeginTransactionAsync(cancellationToken);
        await _seriesRepository.DeleteAsync(series, cancellationToken);

        if (!await _reportCleanupClient.DeletePendingForSeriesAsync(id, cancellationToken))
        {
            return Result.Failure(Error.Unavailable(
                "SERIES_REPORT_CLEANUP_FAILED",
                "Không thể xóa báo cáo liên quan. Series chưa bị xóa, vui lòng thử lại."));
        }

        await transaction.CommitAsync(cancellationToken);
        await _vectorSyncService.ScheduleDeleteAsync(id, cancellationToken);

        // Rule 5: Cascade ẩn/khóa toàn bộ chương của Series đã xóa ở Chapters API
        await _chapterContentClient.HideChaptersBySeriesAsync(id, cancellationToken);

        _logger.LogInformation("Xóa Series (soft delete) thành công: {SeriesId}", id);

        return Result.Success();
    }

    public async Task<Result> HideForViolationAsync(Guid id, CancellationToken cancellationToken)
    {
        var series = await _seriesRepository.GetByIdAsync(id, cancellationToken);
        if (series is null || !series.IsPublish) return Result.Success();

        series.IsPublish = false;
        series.UpdatedAt = DateTime.UtcNow;
        await _seriesRepository.UpdateAsync(series, null, cancellationToken);
        await _vectorSyncService.ScheduleDeleteAsync(id, cancellationToken);

        _logger.LogInformation("Ẩn Series do report vi phạm: {SeriesId}", id);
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
