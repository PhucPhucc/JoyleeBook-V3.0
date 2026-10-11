using JoyleeBook.Library.Api.Common;
using JoyleeBook.Library.Api.DTOs.Request;
using JoyleeBook.Library.Api.DTOs.Response;

namespace JoyleeBook.Library.Api.Services.Interfaces;

public interface ILibraryService
{
    Task<Result<ReadingProgressResponse>> GetProgressAsync(Guid userId, Guid seriesId, CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<ReadingProgressResponse>>> GetHistoryAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<CompletedChapterResponse>>> GetCompletedChaptersAsync(
        Guid userId,
        Guid seriesId,
        CancellationToken cancellationToken = default);

    Task<Result<ReadingProgressResponse>> UpsertProgressAsync(Guid userId, UpsertReadingProgressRequest request, CancellationToken cancellationToken = default);
}
