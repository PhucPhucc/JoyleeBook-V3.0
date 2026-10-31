namespace JoyleeBook.PaymentService.Api.Services.Interfaces;

public sealed record SeriesInfo(
    Guid Id,
    Guid AuthorId,
    string Title,
    bool IsPublish,
    bool IsDeleted);

public interface ISeriesServiceClient
{
    Task<SeriesInfo?> GetSeriesAsync(Guid seriesId, CancellationToken cancellationToken = default);
}
