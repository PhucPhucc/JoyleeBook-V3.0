using AutoMapper;
using JoyleeBook.Chapters.Api.Common;
using JoyleeBook.Chapters.Api.DTOs.Response;
using JoyleeBook.Chapters.Api.Entities;
using JoyleeBook.Chapters.Api.Repositories.Interfaces;
using JoyleeBook.Chapters.Api.Services.Interfaces;

namespace JoyleeBook.Chapters.Api.Services;

public sealed class ChapterService(IChapterRepository repository, IMapper mapper) : IChapterService
{
    public async Task<Result<PagedResponse<ChapterSummaryResponse>>> GetPublishedPageBySeriesAsync(
        Guid seriesId,
        string? search = null,
        bool sortDescending = false,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (seriesId == Guid.Empty)
        {
            return Result<PagedResponse<ChapterSummaryResponse>>.Failure(
                Error.Validation("CHAPTERS_SERIES_ID_REQUIRED", "seriesId không hợp lệ."));
        }

        var skip = (page - 1) * pageSize;
        var (items, totalCount) = await repository.GetPublishedPageBySeriesAsync(
            seriesId, search, sortDescending, skip, pageSize, cancellationToken);

        var responses = mapper.Map<IReadOnlyList<ChapterSummaryResponse>>(items);

        return Result<PagedResponse<ChapterSummaryResponse>>.Success(
            new PagedResponse<ChapterSummaryResponse>(
                responses, page, pageSize, totalCount, (int)Math.Ceiling(totalCount / (double)pageSize)));
    }

    public async Task<Result<ChapterDetailResponse>> GetChapterDetailByIdAsync(Guid chapterId, CancellationToken cancellationToken = default)
    {
        if (chapterId == Guid.Empty)
        {
            return Result<ChapterDetailResponse>.Failure(
                Error.Validation("CHAPTERS_ID_REQUIRED", "chapterId không hợp lệ."));
        }

        var chapter = await repository.GetChapterAsyncById(chapterId, cancellationToken);
        if (chapter is null)
        {
            return Result<ChapterDetailResponse>.Failure(
                Error.NotFound("CHAPTERS_NOT_FOUND", "Không tìm thấy chapter."));
        }

        var totalChapters = await repository.GetTotalChaptersBySeriesIdAsync(chapter.SeriesId, cancellationToken);

        var response = mapper.Map<ChapterDetailResponse>(chapter) with { TotalChapters = totalChapters };

        return Result<ChapterDetailResponse>.Success(response);
    }
}
