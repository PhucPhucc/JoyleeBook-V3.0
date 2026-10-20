namespace JoyleeBook.SeriesService.Api.DTOs.Responses;

public sealed record SeriesStatisticsResponse(
    int TotalSeries,
    int PublishedSeries,
    int DraftSeries,
    int CompletedSeries,
    int OngoingSeries,
    int NewSeriesInPeriod
);
