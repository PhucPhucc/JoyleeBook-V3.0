namespace JoyleeBook.Chapters.Api.Services.VectorSync.Interfaces;

public interface ISeriesVectorSyncClient
{
    Task<bool> NotifySeriesUpdatedAsync(Guid seriesId, CancellationToken cancellationToken = default);
}
