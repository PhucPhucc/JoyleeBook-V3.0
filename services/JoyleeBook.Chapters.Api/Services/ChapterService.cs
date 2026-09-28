using AutoMapper;
using JoyleeBook.Chapters.Api.Common;
using JoyleeBook.Chapters.Api.DTOs.Requests;
using JoyleeBook.Chapters.Api.DTOs.Response;
using JoyleeBook.Chapters.Api.Entities;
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

    public async Task<Result<ChapterSummaryResponse>> CreateAsync(
        CreateChapterRequest request, Guid authorId, CancellationToken cancellationToken = default)
    {
        if (request.SeriesId == Guid.Empty)
        {
            return Result<ChapterSummaryResponse>.Failure(
                Error.Validation("CHAPTERS_SERIES_ID_REQUIRED", "SeriesId không hợp lệ."));
        }

        if (string.IsNullOrWhiteSpace(request.Title))
        {
            return Result<ChapterSummaryResponse>.Failure(
                Error.Validation("CHAPTERS_TITLE_REQUIRED", "Title không hợp lệ."));
        }

        var chapter = new Chapter
        {
            Id = Guid.NewGuid(),
            SeriesId = request.SeriesId,
            AuthorId = authorId,
            Title = request.Title,
            Content = request.Content ?? string.Empty,
            SortOrder = request.SortOrder ?? 0,
            PublishedAt = request.PublishedAt,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await repository.AddAsync(chapter, cancellationToken);

        var response = mapper.Map<ChapterSummaryResponse>(chapter);
        return Result<ChapterSummaryResponse>.Success(response);
    }
}

