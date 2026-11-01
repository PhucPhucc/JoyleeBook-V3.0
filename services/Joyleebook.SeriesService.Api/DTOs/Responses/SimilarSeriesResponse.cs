namespace JoyleeBook.SeriesService.Api.DTOs.Responses;

public sealed record SimilarSeriesItemResponse(
    SeriesResponse Series,
    double? SimilarityScore);

public sealed record SimilarSeriesListResponse(
    Guid SourceSeriesId,
    bool IsFallbackByGenre,
    IReadOnlyList<SimilarSeriesItemResponse> Items);

