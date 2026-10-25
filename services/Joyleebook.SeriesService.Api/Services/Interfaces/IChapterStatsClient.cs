using JoyleeBook.SeriesService.Api.Common;

namespace JoyleeBook.SeriesService.Api.Services.Interfaces;

public interface IChapterStatsClient
{
    Task<Result<IReadOnlyDictionary<Guid, SeriesChapterStats>>> GetSeriesStatsAsync(
        IReadOnlyCollection<Guid> seriesIds,
        Guid viewerId,
        string viewerRole,
        CancellationToken cancellationToken);
}

public sealed record SeriesChapterStats(int PublishedChapters, int TotalChapters);
