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

public sealed record SeriesReadingSummaryResponse(Guid SeriesId, int ChaptersCompleted, DateTime LastCompletedAtUtc);
