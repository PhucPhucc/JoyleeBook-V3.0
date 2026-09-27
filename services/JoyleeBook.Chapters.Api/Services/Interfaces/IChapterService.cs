using JoyleeBook.Chapters.Api.Common;
using JoyleeBook.Chapters.Api.DTOs.Response;

namespace JoyleeBook.Chapters.Api.Services.Interfaces;

public interface IChapterService
{
    Task<Result<PagedResponse<ChapterSummaryResponse>>> GetPublishedPageBySeriesAsync(
        Guid seriesId, int page, int pageSize, CancellationToken cancellationToken);
}
