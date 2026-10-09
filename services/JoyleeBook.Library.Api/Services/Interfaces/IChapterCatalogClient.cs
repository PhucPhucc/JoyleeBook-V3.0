using JoyleeBook.Library.Api.Common;

namespace JoyleeBook.Library.Api.Services.Interfaces;

public interface IChapterCatalogClient
{
    Task<Result<PublishedChapter>> GetPublishedChapterAsync(
        Guid chapterId,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<PublishedChapter>>> GetPublishedChaptersBySeriesAsync(
        Guid seriesId,
        int pageSize = 20,
        CancellationToken cancellationToken = default);
}

public sealed record PublishedChapter(Guid Id, Guid SeriesId, int SortOrder);
