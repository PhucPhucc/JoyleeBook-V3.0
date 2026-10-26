namespace JoyleeBook.Library.Api.DTOs.Response;

public sealed record SystemReadingStatisticsResponse(
    int TotalReadingSessions,
    int TotalCompletedChapters,
    int ActiveReadersInPeriod,
    int CompletedChaptersInPeriod
);
