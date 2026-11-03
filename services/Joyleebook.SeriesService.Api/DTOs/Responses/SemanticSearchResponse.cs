namespace JoyleeBook.SeriesService.Api.DTOs.Responses;

public sealed record SemanticSearchItemResponse(
    SeriesResponse Series,
    double RelevanceScore);

public sealed record SemanticSearchResponse(
    string Query,
    int TotalFound,
    IReadOnlyList<SemanticSearchItemResponse> Items);

