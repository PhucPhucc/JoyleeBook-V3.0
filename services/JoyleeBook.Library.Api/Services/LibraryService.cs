using JoyleeBook.Library.Api.Common;
using JoyleeBook.Library.Api.DTOs.Request;
using JoyleeBook.Library.Api.DTOs.Response;
using JoyleeBook.Library.Api.Repositories.Interface;
using JoyleeBook.Library.Api.Services.Interfaces;

namespace JoyleeBook.Library.Api.Services;

public sealed class LibraryService : ILibraryService
{
    private const int MinStatisticsDays = 7;
    private const int MaxStatisticsDays = 365;
    private const int MaxUtcOffsetMinutes = 14 * 60;
    private const int TopSeriesCount = 5;

    private readonly ILibraryRepository _repository;
    private readonly IChapterCatalogClient _chapterCatalogClient;
    private readonly ISeriesCatalogClient _seriesCatalogClient;
    private readonly ILogger<LibraryService> _logger;

    public LibraryService(
        ILibraryRepository repository,
        IChapterCatalogClient chapterCatalogClient,
        ISeriesCatalogClient seriesCatalogClient,
        ILogger<LibraryService> logger)
    {
        _repository = repository;
        _chapterCatalogClient = chapterCatalogClient;
        _seriesCatalogClient = seriesCatalogClient;
        _logger = logger;
    }

    public async Task<Result<ReadingProgressResponse>> GetProgressAsync(Guid userId, Guid seriesId, CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty || seriesId == Guid.Empty)
        {
            return Result<ReadingProgressResponse>.Failure(
                Error.Validation("ReadingProgress.InvalidInput", "Thông tin yêu cầu không hợp lệ."));
        }

        var progress = await _repository.GetByUserAndSeriesAsync(userId, seriesId, cancellationToken);
        if (progress is null)
        {
            return Result<ReadingProgressResponse>.Failure(
                Error.NotFound("ReadingProgress.NotFound", "Không tìm thấy tiến độ đọc cho bộ truyện này."));
        }

        return Result<ReadingProgressResponse>.Success(MapToResponse(progress));
    }

    public async Task<Result<IReadOnlyList<ReadingProgressResponse>>> GetHistoryAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            return Result<IReadOnlyList<ReadingProgressResponse>>.Failure(
                Error.Validation("ReadingProgress.InvalidRequest", "Yêu cầu không hợp lệ."));
        }

        var list = await _repository.GetByUserIdAsync(userId, cancellationToken);
        var responses = list.Select(MapToResponse).ToList();
        return Result<IReadOnlyList<ReadingProgressResponse>>.Success(responses);
    }

    public async Task<Result<IReadOnlyList<CompletedChapterResponse>>> GetCompletedChaptersAsync(
        Guid userId,
        Guid seriesId,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty || seriesId == Guid.Empty)
        {
            return Result<IReadOnlyList<CompletedChapterResponse>>.Failure(
                Error.Validation("ReadingProgress.InvalidInput", "Thông tin yêu cầu không hợp lệ."));
        }

        var completed = await _repository.GetCompletedChaptersAsync(userId, seriesId, cancellationToken);
        var responses = completed
            .Select(c => new CompletedChapterResponse(
                c.ChapterId,
                c.SeriesId,
                c.ChapterSortOrder,
                c.CompletedAt))
            .ToList();

        return Result<IReadOnlyList<CompletedChapterResponse>>.Success(responses);
    }

    public async Task<Result<ReadingStatisticsResponse>> GetStatisticsAsync(
        Guid userId,
        int days,
        int utcOffsetMinutes,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            return Result<ReadingStatisticsResponse>.Failure(
                Error.Validation("ReadingStatistics.InvalidRequest", "Yêu cầu không hợp lệ."));
        }

        if (days is < MinStatisticsDays or > MaxStatisticsDays
            || utcOffsetMinutes is < -MaxUtcOffsetMinutes or > MaxUtcOffsetMinutes)
        {
            return Result<ReadingStatisticsResponse>.Failure(
                Error.Validation(
                    "ReadingStatistics.InvalidInput",
                    $"Số ngày thống kê phải từ {MinStatisticsDays} đến {MaxStatisticsDays} và múi giờ phải hợp lệ."));
        }

        var progress = await _repository.GetByUserIdAsync(userId, cancellationToken);
        var completed = await _repository.GetAllCompletedChaptersAsync(userId, cancellationToken);

        var offset = TimeSpan.FromMinutes(utcOffsetMinutes);
        DateOnly ToLocalDate(DateTime utc) => DateOnly.FromDateTime(AsUtc(utc).Add(offset));

        var today = DateOnly.FromDateTime(DateTime.UtcNow.Add(offset));
        var periodStart = today.AddDays(-(days - 1));

        var completedPerDay = completed
            .GroupBy(c => ToLocalDate(c.CompletedAt))
            .ToDictionary(group => group.Key, group => group.Count());

        var dailyActivity = Enumerable.Range(0, days)
            .Select(index => periodStart.AddDays(index))
            .Select(date => new DailyReadingActivityResponse(date, completedPerDay.GetValueOrDefault(date)))
            .ToList();

        var topSeries = completed
            .GroupBy(c => c.SeriesId)
            .Select(group => new SeriesReadingSummaryResponse(
                group.Key,
                group.Count(),
                AsUtc(group.Max(c => c.CompletedAt))))
            .OrderByDescending(series => series.ChaptersCompleted)
            .ThenByDescending(series => series.LastCompletedAtUtc)
            .Take(TopSeriesCount)
            .ToList();
        topSeries = await AttachSeriesDetailsAsync(topSeries, cancellationToken);

        var (currentStreak, longestStreak) = CalculateStreaks(completedPerDay.Keys, today);

        var response = new ReadingStatisticsResponse(
            SeriesStarted: progress.Count,
            ChaptersCompleted: completed.Count,
            PeriodDays: days,
            ChaptersCompletedInPeriod: dailyActivity.Sum(day => day.ChaptersCompleted),
            ActiveDaysInPeriod: dailyActivity.Count(day => day.ChaptersCompleted > 0),
            CurrentStreakDays: currentStreak,
            LongestStreakDays: longestStreak,
            LastReadAtUtc: progress.Count == 0 ? null : AsUtc(progress.Max(p => p.LastReadAt)),
            DailyActivity: dailyActivity,
            TopSeries: topSeries);

        return Result<ReadingStatisticsResponse>.Success(response);
    }

    // Thống kê vẫn trả về khi Series API lỗi; frontend hiển thị trạng thái "không khả dụng" cho Title null.
    private async Task<List<SeriesReadingSummaryResponse>> AttachSeriesDetailsAsync(
        List<SeriesReadingSummaryResponse> topSeries,
        CancellationToken cancellationToken)
    {
        if (topSeries.Count == 0)
        {
            return topSeries;
        }

        var lookup = await _seriesCatalogClient.GetPublishedSeriesAsync(
            topSeries.Select(series => series.SeriesId).ToList(),
            cancellationToken);
        if (lookup.IsFailure)
        {
            _logger.LogWarning("Không tải được thông tin Series cho thống kê đọc: {ErrorCode}", lookup.Error.Code);
            return topSeries;
        }

        return topSeries
            .Select(series => lookup.Value!.TryGetValue(series.SeriesId, out var summary)
                ? series with { Title = summary.Title, CoverImageUrl = summary.CoverImageUrl }
                : series)
            .ToList();
    }

    /// <summary>
    /// Chuỗi hiện tại vẫn được giữ nếu hôm nay chưa đọc nhưng hôm qua có đọc.
    /// </summary>
    private static (int Current, int Longest) CalculateStreaks(IEnumerable<DateOnly> activeDates, DateOnly today)
    {
        var dates = activeDates.Order().ToList();
        if (dates.Count == 0)
        {
            return (0, 0);
        }

        var longest = 1;
        var run = 1;
        for (var index = 1; index < dates.Count; index++)
        {
            run = dates[index] == dates[index - 1].AddDays(1) ? run + 1 : 1;
            longest = Math.Max(longest, run);
        }

        var activeSet = dates.ToHashSet();
        var cursor = activeSet.Contains(today) ? today : today.AddDays(-1);
        var current = 0;
        while (activeSet.Contains(cursor))
        {
            current++;
            cursor = cursor.AddDays(-1);
        }

        return (current, longest);
    }

    public async Task<Result<ReadingProgressResponse>> UpsertProgressAsync(Guid userId, UpsertReadingProgressRequest request, CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            return Result<ReadingProgressResponse>.Failure(
                Error.Validation("ReadingProgress.InvalidRequest", "Yêu cầu không hợp lệ."));
        }

        if (request.SeriesId == Guid.Empty || request.ChapterId == Guid.Empty || !float.IsFinite(request.ScrollPercentage))
        {
            return Result<ReadingProgressResponse>.Failure(
                Error.Validation("ReadingProgress.InvalidInput", "Dữ liệu cập nhật tiến độ đọc không hợp lệ."));
        }

        var chapterResult = await _chapterCatalogClient.GetPublishedChapterAsync(request.ChapterId, cancellationToken);
        if (chapterResult.IsFailure)
        {
            return Result<ReadingProgressResponse>.Failure(chapterResult.Error);
        }

        var chapter = chapterResult.Value!;
        if (chapter.SeriesId != request.SeriesId)
        {
            return Result<ReadingProgressResponse>.Failure(
                Error.Validation("ReadingProgress.ChapterSeriesMismatch", "Chapter không thuộc series được yêu cầu."));
        }

        var readAtUtc = NormalizeReadAt(request.ReadAtUtc);
        var scrollPercentage = Math.Clamp(request.ScrollPercentage, 0f, 100f);
        var isCompleted = request.IsCompleted || scrollPercentage >= 100f;
        if (isCompleted)
        {
            scrollPercentage = 100f;
        }

        var entity = new Entities.Library
        {
            UserId = userId,
            SeriesId = request.SeriesId,
            ChapterId = request.ChapterId,
            ChapterSortOrder = chapter.SortOrder,
            ScrollPercentage = scrollPercentage,
            IsCompleted = isCompleted,
            LastReadAt = readAtUtc
        };

        var saved = await _repository.UpsertAsync(entity, isCompleted, cancellationToken);
        return Result<ReadingProgressResponse>.Success(MapToResponse(saved));
    }

    private static DateTime NormalizeReadAt(DateTime? requestedReadAt)
    {
        var now = DateTime.UtcNow;
        if (requestedReadAt is null)
        {
            return now;
        }

        var utc = requestedReadAt.Value.Kind switch
        {
            DateTimeKind.Utc => requestedReadAt.Value,
            DateTimeKind.Local => requestedReadAt.Value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(requestedReadAt.Value, DateTimeKind.Utc)
        };

        return utc > now.AddMinutes(5) ? now : utc;
    }

    // SQL Server trả DateTime với Kind = Unspecified; dữ liệu được lưu theo UTC.
    private static DateTime AsUtc(DateTime value) =>
        value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);

    private static ReadingProgressResponse MapToResponse(Entities.Library entity) =>
        new(
            Id: entity.Id,
            UserId: entity.UserId,
            SeriesId: entity.SeriesId,
            ChapterId: entity.ChapterId,
            ChapterSortOrder: entity.ChapterSortOrder,
            ScrollPercentage: entity.ScrollPercentage,
            IsCompleted: entity.IsCompleted,
            LastReadAtUtc: entity.LastReadAt
        );

    public async Task<Result<SystemReadingStatisticsResponse>> GetSystemStatisticsAsync(string? period, CancellationToken cancellationToken = default)
    {
        var fromDate = ParsePeriod(period);
        var stats = await _repository.GetSystemStatisticsAsync(fromDate, cancellationToken);
        return Result<SystemReadingStatisticsResponse>.Success(stats);
    }

    public async Task<Result<BookmarkedSeriesResponse>> BookmarkSeriesAsync(
        Guid userId,
        Guid seriesId,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty || seriesId == Guid.Empty)
        {
            return Result<BookmarkedSeriesResponse>.Failure(
                Error.Validation("Bookmark.InvalidInput", "Thông tin yêu cầu không hợp lệ."));
        }

        var seriesResult = await _seriesCatalogClient.GetPublishedSeriesByIdAsync(seriesId, cancellationToken);
        if (seriesResult.IsFailure)
        {
            return Result<BookmarkedSeriesResponse>.Failure(seriesResult.Error);
        }

        var series = seriesResult.Value!;
        var bookmark = new Entities.Bookmark
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            SeriesId = seriesId,
            CreatedAt = DateTime.UtcNow
        };

        var saved = await _repository.AddBookmarkAsync(bookmark, cancellationToken);
        var progress = await _repository.GetByUserAndSeriesAsync(userId, seriesId, cancellationToken);

        return Result<BookmarkedSeriesResponse>.Success(new BookmarkedSeriesResponse(
            saved.Id,
            saved.SeriesId,
            AsUtc(saved.CreatedAt),
            series.Title,
            series.CoverImageUrl,
            progress is null ? null : MapToResponse(progress)));
    }

    public async Task<Result> UnbookmarkSeriesAsync(
        Guid userId,
        Guid seriesId,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty || seriesId == Guid.Empty)
        {
            return Result.Failure(
                Error.Validation("Bookmark.InvalidInput", "Thông tin yêu cầu không hợp lệ."));
        }

        var removed = await _repository.RemoveBookmarkAsync(userId, seriesId, cancellationToken);
        if (!removed)
        {
            return Result.Failure(
                Error.NotFound("Bookmark.NotFound", "Không tìm thấy đánh dấu cho bộ truyện này."));
        }

        return Result.Success();
    }

    public async Task<Result<IReadOnlyList<BookmarkedSeriesResponse>>> GetReadingListAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            return Result<IReadOnlyList<BookmarkedSeriesResponse>>.Failure(
                Error.Validation("Bookmark.InvalidRequest", "Yêu cầu không hợp lệ."));
        }

        var bookmarks = await _repository.GetBookmarksByUserIdAsync(userId, cancellationToken);
        if (bookmarks.Count == 0)
        {
            return Result<IReadOnlyList<BookmarkedSeriesResponse>>.Success(
                Array.Empty<BookmarkedSeriesResponse>());
        }

        var seriesIds = bookmarks.Select(bookmark => bookmark.SeriesId).Distinct().ToList();
        var seriesLookup = await _seriesCatalogClient.GetPublishedSeriesAsync(seriesIds, cancellationToken);
        var seriesMap = seriesLookup.IsSuccess
            ? seriesLookup.Value!
            : new Dictionary<Guid, SeriesSummary>();

        var userProgress = await _repository.GetByUserIdAsync(userId, cancellationToken);
        var progressMap = userProgress.ToDictionary(progress => progress.SeriesId);

        var responses = bookmarks.Select(bookmark =>
        {
            seriesMap.TryGetValue(bookmark.SeriesId, out var series);
            progressMap.TryGetValue(bookmark.SeriesId, out var progress);

            return new BookmarkedSeriesResponse(
                bookmark.Id,
                bookmark.SeriesId,
                AsUtc(bookmark.CreatedAt),
                series?.Title,
                series?.CoverImageUrl,
                progress is null ? null : MapToResponse(progress));
        }).ToList();

        return Result<IReadOnlyList<BookmarkedSeriesResponse>>.Success(responses);
    }

    public async Task<Result<BookmarkStatusResponse>> GetBookmarkStatusAsync(
        Guid userId,
        Guid seriesId,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty || seriesId == Guid.Empty)
        {
            return Result<BookmarkStatusResponse>.Failure(
                Error.Validation("Bookmark.InvalidInput", "Thông tin yêu cầu không hợp lệ."));
        }

        var bookmark = await _repository.GetBookmarkAsync(userId, seriesId, cancellationToken);
        if (bookmark is null)
        {
            return Result<BookmarkStatusResponse>.Success(new BookmarkStatusResponse(false));
        }

        return Result<BookmarkStatusResponse>.Success(new BookmarkStatusResponse(
            true,
            bookmark.Id,
            AsUtc(bookmark.CreatedAt)));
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

    public async Task<IReadOnlyList<Guid>> GetReadersBySeriesIdAsync(Guid seriesId, CancellationToken cancellationToken = default)
    {
        if (seriesId == Guid.Empty)
        {
            return Array.Empty<Guid>();
        }

        return await _repository.GetReaderUserIdsBySeriesAsync(seriesId, cancellationToken);
    }
}
