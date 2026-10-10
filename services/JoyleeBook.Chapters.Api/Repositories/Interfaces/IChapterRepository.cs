using JoyleeBook.Chapters.Api.Entities;

namespace JoyleeBook.Chapters.Api.Repositories.Interfaces;

public interface IChapterRepository
{
    Task<(IReadOnlyList<Chapter> Items, int TotalCount)>
    GetPageBySeriesAsync(
        Guid seriesId,
        Guid? currentUserId = null,
        string? search = null,
        bool sortDescending = false,
        int skip = 0,
        int take = 20,
        CancellationToken cancellationToken = default);

    Task AddAsync(Chapter chapter, CancellationToken cancellationToken = default);
    Task UpdateAsync(Chapter chapter, CancellationToken cancellationToken = default);

    Task<Chapter?> GetChapterAsyncById(Guid chapterId, bool publishedOnly = true, CancellationToken cancellationToken = default);
    Task<int> GetTotalChaptersBySeriesIdAsync(Guid seriesId, Guid? currentUserId = null, CancellationToken cancellationToken = default);
}
