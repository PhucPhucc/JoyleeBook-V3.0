using AutoMapper;
using JoyleeBook.Chapters.Api.Common;
using JoyleeBook.Chapters.Api.DTOs.Response;
using JoyleeBook.Chapters.Api.Repositories.Interfaces;
using JoyleeBook.Chapters.Api.Services.Interfaces;

namespace JoyleeBook.Chapters.Api.Services;

public sealed class ChapterService(IChapterRepository repository, IMapper mapper) : IChapterService
{
    public async Task<Result<PagedResponse<ChapterSummaryResponse>>> GetPublishedPageBySeriesAsync(
        Guid seriesId, int page, int pageSize, CancellationToken cancellationToken)
    {
        if (seriesId == Guid.Empty)
        {
            return Result<PagedResponse<ChapterSummaryResponse>>.Failure(
                Error.Validation("CHAPTERS_SERIES_ID_REQUIRED", "seriesId không hợp lệ."));
        }

        var (items, totalCount) = await repository.GetPublishedPageBySeriesAsync(
            seriesId, (page - 1) * pageSize, pageSize, cancellationToken);

        var responses = mapper.Map<IReadOnlyList<ChapterSummaryResponse>>(items);

        return Result<PagedResponse<ChapterSummaryResponse>>.Success(
            new PagedResponse<ChapterSummaryResponse>(
                responses, page, pageSize, totalCount, (int)Math.Ceiling(totalCount / (double)pageSize)));
    }
}
