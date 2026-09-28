using JoyleeBook.Chapters.Api.Entities;

namespace JoyleeBook.Chapters.Api.Repositories.Interfaces;

public interface IChapterRepository
{
    Task<(IReadOnlyList<Chapter> Items, int TotalCount)>
    GetPublishedPageBySeriesAsync(
        Guid seriesId,
        int skip,
        int take,
        CancellationToken cancellationToken = default);

    Task AddAsync(Chapter chapter, CancellationToken cancellationToken = default);
}
