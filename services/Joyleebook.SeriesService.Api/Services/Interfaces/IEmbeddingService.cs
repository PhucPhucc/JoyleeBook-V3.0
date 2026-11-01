using JoyleeBook.SeriesService.Api.Common;

namespace JoyleeBook.SeriesService.Api.Services.Interfaces;

public interface IEmbeddingService
{
    bool IsConfigured { get; }
    Task<Result<float[]>> GenerateDocumentEmbeddingAsync(
        string title,
        string documentText,
        CancellationToken cancellationToken);
    Task<Result<float[]>> GenerateQueryEmbeddingAsync(
        string queryText,
        CancellationToken cancellationToken);
}
