using JoyleeBook.Library.Api.Common;

namespace JoyleeBook.Library.Api.Services.Interfaces;

public interface ISeriesCatalogClient
{
    Task<Result<IReadOnlyDictionary<Guid, SeriesSummary>>> GetPublishedSeriesAsync(
        IReadOnlyCollection<Guid> seriesIds,
        CancellationToken cancellationToken = default);

    Task<Result<SeriesSummary>> GetPublishedSeriesByIdAsync(
        Guid seriesId,
        CancellationToken cancellationToken = default);
}

public sealed record SeriesSummary(Guid Id, string Title, string? CoverImageUrl);
