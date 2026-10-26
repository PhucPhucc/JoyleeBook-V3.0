namespace JoyleeBook.Web.Shared.Models.Statistics;

public sealed record SystemUserStatistics(
    int TotalUsers,
    int ActiveUsers,
    int BannedUsers,
    int Admins,
    int Censors,
    int Authors,
    int Readers,
    int NewUsersInPeriod
);

public sealed record SystemSeriesStatistics(
    int TotalSeries,
    int PublishedSeries,
    int DraftSeries,
    int CompletedSeries,
    int OngoingSeries,
    int NewSeriesInPeriod
);

public sealed record SystemChapterStatistics(
    int TotalChapters,
    int PublishedChapters,
    int PendingChapters,
    int DraftChapters,
    int NewChaptersInPeriod
);

public sealed record SystemReadingStatistics(
    int TotalReadingSessions,
    int TotalCompletedChapters,
    int ActiveReadersInPeriod,
    int CompletedChaptersInPeriod
);
