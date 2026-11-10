namespace JoyleeBook.SeriesService.Api.Services.Interfaces;

public sealed record PublishedChapterSnippet(int SortOrder, string Title, string PlainTextExcerpt);

public interface IChapterContentClient
{
    Task<IReadOnlyList<PublishedChapterSnippet>> GetPublishedChapterSnippetsAsync(
        Guid seriesId,
        CancellationToken cancellationToken);

    Task<bool> HideChaptersBySeriesAsync(
        Guid seriesId,
        CancellationToken cancellationToken);
}
