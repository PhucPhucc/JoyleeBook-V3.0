namespace JoyleeBook.SeriesService.Api.Services.Interfaces;

public interface ISeriesVectorSyncService
{
    Task ScheduleUpsertAsync(Guid seriesId, CancellationToken cancellationToken);
    Task ScheduleDeleteAsync(Guid seriesId, CancellationToken cancellationToken);
    Task<bool> ProcessSingleSeriesSyncAsync(Guid seriesId, CancellationToken cancellationToken);
    Task<int> ProcessDueJobsBatchAsync(CancellationToken cancellationToken);
    Task EnqueueMissingPublishedSeriesAsync(CancellationToken cancellationToken);
}

public interface IVectorSyncSignal
{
    void NotifyWorkAvailable();
    ValueTask<bool> WaitForWorkOrTimeoutAsync(TimeSpan timeout, CancellationToken cancellationToken);
}
