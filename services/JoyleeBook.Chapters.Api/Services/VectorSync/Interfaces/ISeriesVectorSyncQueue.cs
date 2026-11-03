namespace JoyleeBook.Chapters.Api.Services.VectorSync.Interfaces;

public interface ISeriesVectorSyncQueue
{
    bool TryEnqueue(Guid seriesId);
}
