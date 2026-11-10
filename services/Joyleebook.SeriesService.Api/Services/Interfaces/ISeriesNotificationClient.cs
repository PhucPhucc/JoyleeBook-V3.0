namespace JoyleeBook.SeriesService.Api.Services.Interfaces;

public interface ISeriesNotificationClient
{
    Task<bool> NotifySeriesLockedAsync(
        Guid authorId,
        Guid seriesId,
        string seriesTitle,
        string? reason,
        CancellationToken cancellationToken);
}

