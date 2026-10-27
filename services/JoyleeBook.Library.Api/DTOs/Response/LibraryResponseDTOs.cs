namespace JoyleeBook.Library.Api.DTOs.Response;

public sealed record ReadingProgressResponse(
        Guid Id,
        Guid UserId,
        Guid SeriesId,
        Guid ChapterId,
        int ChapterSortOrder,
        float ScrollPercentage,
        bool IsCompleted,
    DateTime LastReadAtUtc
);

public sealed record ReadingStatisticsResponse(
    int SeriesStarted,
    int ChaptersCompleted,
    int PeriodDays,
    int ChaptersCompletedInPeriod,
    int ActiveDaysInPeriod,
    int CurrentStreakDays,
    int LongestStreakDays,
    DateTime? LastReadAtUtc,
    IReadOnlyList<DailyReadingActivityResponse> DailyActivity,
    IReadOnlyList<SeriesReadingSummaryResponse> TopSeries
);

public sealed record DailyReadingActivityResponse(
    DateOnly Date,
    int ChaptersCompleted
);

public sealed record SeriesReadingSummaryResponse(
    Guid SeriesId,
    int ChaptersCompleted,
    DateTime LastCompletedAtUtc,
    // Lấy từ Series API; null khi Series không còn công khai hoặc Series API không phản hồi.
    string? Title = null,
    string? CoverImageUrl = null
);

public sealed record CompletedChapterResponse(
    Guid ChapterId,
    Guid SeriesId,
    int ChapterSortOrder,
    DateTime CompletedAtUtc
);

public sealed record BookmarkedSeriesResponse(
    Guid Id,
    Guid UserId,
    Guid SeriesId,
    DateTime BookmarkedAtUtc,
    string? Title = null,
    string? CoverImageUrl = null,
    ReadingProgressResponse? Progress = null
);

public sealed record BookmarkStatusResponse(
    bool IsBookmarked,
    Guid? BookmarkId = null,
    DateTime? BookmarkedAtUtc = null
);

