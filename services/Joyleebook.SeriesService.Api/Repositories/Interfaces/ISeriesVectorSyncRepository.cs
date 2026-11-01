using JoyleeBook.SeriesService.Api.Entities;

namespace JoyleeBook.SeriesService.Api.Repositories.Interfaces;

public interface ISeriesVectorSyncRepository
{
    Task<SeriesVectorSyncJob?> GetBySeriesIdAsync(Guid seriesId, CancellationToken cancellationToken);
    Task<IReadOnlyList<Guid>> GetSyncedOrQueuedSeriesIdsAsync(CancellationToken cancellationToken);
    Task<SeriesVectorSyncJob> EnqueueAsync(
        Guid seriesId,
        VectorSyncOperation operation,
        CancellationToken cancellationToken);
    Task<IReadOnlyList<SeriesVectorSyncJob>> GetDueJobsAsync(
        DateTime utcNow,
        int maxRetryCount,
        int take,
        CancellationToken cancellationToken);
    Task MarkSyncedAsync(
        Guid seriesId,
        VectorSyncOperation operation,
        string? contentHash,
        CancellationToken cancellationToken);
    Task MarkFailedAsync(
        Guid seriesId,
        VectorSyncOperation operation,
        string errorMessage,
        TimeSpan retryDelay,
        CancellationToken cancellationToken);
    Task ResetAllSyncedToPendingAsync(CancellationToken cancellationToken);
}
