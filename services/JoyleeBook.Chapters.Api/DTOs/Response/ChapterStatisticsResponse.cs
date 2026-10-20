namespace JoyleeBook.Chapters.Api.DTOs.Response;

public sealed record ChapterStatisticsResponse(
    int TotalChapters,
    int PublishedChapters,
    int PendingChapters,
    int DraftChapters,
    int NewChaptersInPeriod
);
