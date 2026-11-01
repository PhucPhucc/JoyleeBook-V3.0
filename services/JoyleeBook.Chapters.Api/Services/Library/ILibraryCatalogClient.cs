namespace JoyleeBook.Chapters.Api.Services.Library;

public interface ILibraryCatalogClient
{
    Task<IReadOnlyList<Guid>> GetReadersBySeriesIdAsync(Guid seriesId, CancellationToken cancellationToken = default);
}
