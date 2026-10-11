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
    DateTime LastCompletedAtUtc
);

public sealed record CompletedChapterResponse(
    Guid ChapterId,
    Guid SeriesId,
    int ChapterSortOrder,
    DateTime CompletedAtUtc
);
