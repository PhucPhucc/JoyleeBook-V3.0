namespace JoyleeBook.SeriesService.Api.Services.Community;

public interface IReportCleanupClient
{
    Task<bool> DeletePendingForSeriesAsync(Guid seriesId, CancellationToken cancellationToken);
}
