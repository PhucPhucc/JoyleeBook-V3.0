namespace JoyleeBook.Web.Shared.Models.Library;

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
    IReadOnlyList<SeriesReadingSummaryResponse> TopSeries);

public sealed record DailyReadingActivityResponse(DateOnly Date, int ChaptersCompleted);

// Library API lấy Title/CoverImageUrl từ Series API; Title null nghĩa là bộ truyện không còn khả dụng.
public sealed record SeriesReadingSummaryResponse(
    Guid SeriesId,
    int ChaptersCompleted,
    DateTime LastCompletedAtUtc,
    string? Title = null,
    string? CoverImageUrl = null);
