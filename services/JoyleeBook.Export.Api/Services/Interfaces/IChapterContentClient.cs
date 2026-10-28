using JoyleeBook.Export.Api.Common;

namespace JoyleeBook.Export.Api.Services.Interfaces;

public sealed record ChapterContent(Guid Id, int SortOrder, string Title, string Content);

public sealed record ChapterContentBatch(IReadOnlyList<ChapterContent> Chapters, int TotalPublished, bool Truncated);

public interface IChapterContentClient
{
    Task<Result<ChapterContentBatch>> GetPublishedContentAsync(
        Guid seriesId,
        IReadOnlyCollection<Guid>? chapterIds,
        CancellationToken cancellationToken = default);
}
