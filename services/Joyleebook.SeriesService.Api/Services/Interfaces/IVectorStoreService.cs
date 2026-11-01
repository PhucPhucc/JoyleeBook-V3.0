using JoyleeBook.SeriesService.Api.Common;

namespace JoyleeBook.SeriesService.Api.Services.Interfaces;

public sealed record StoryVectorPayload(
    Guid SeriesId,
    string Title,
    bool IsPublish,
    string Status,
    IReadOnlyList<Guid> GenreIds,
    DateTime UpdatedAtUtc);

public sealed record VectorScoredMatch(
    Guid SeriesId,
    double Score);

public interface IVectorStoreService
{
    Task<Result> EnsureCollectionAsync(CancellationToken cancellationToken);
    Task<Result<long>> GetPointCountAsync(CancellationToken cancellationToken);
    Task<Result> UpsertStoryPointAsync(
        Guid seriesId,
        float[] vector,
        StoryVectorPayload payload,
        CancellationToken cancellationToken);
    Task<Result> DeleteStoryPointAsync(Guid seriesId, CancellationToken cancellationToken);
    Task<Result<IReadOnlyList<VectorScoredMatch>>> RecommendSimilarStoriesAsync(
        Guid seriesId,
        int limit,
        float scoreThreshold,
        CancellationToken cancellationToken);
    Task<Result<IReadOnlyList<VectorScoredMatch>>> SearchByVectorAsync(
        float[] queryVector,
        int limit,
        float scoreThreshold,
        Guid? genreId,
        CancellationToken cancellationToken);
}
