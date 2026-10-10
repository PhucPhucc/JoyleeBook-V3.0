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
    public async Task<Result<PagedResponse<ChapterSummaryResponse>>> GetPageBySeriesAsync(
        Guid seriesId,
        Guid? currentUserId = null,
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
        var (items, totalCount) = await repository.GetPageBySeriesAsync(
            seriesId, currentUserId, search, sortDescending, skip, pageSize, cancellationToken);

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
            Status = ChapterStatus.Draft,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await repository.AddAsync(chapter, cancellationToken);

        var response = mapper.Map<ChapterSummaryResponse>(chapter);
        return Result<ChapterSummaryResponse>.Success(response);
    }

    public async Task<Result<ChapterDetailResponse>> GetChapterDetailByIdAsync(Guid chapterId, Guid? currentUserId = null, CancellationToken cancellationToken = default)
    {
        if (chapterId == Guid.Empty)
        {
            return Result<ChapterDetailResponse>.Failure(
                Error.Validation("CHAPTERS_ID_REQUIRED", "chapterId không hợp lệ."));
        }

        var chapter = await repository.GetChapterAsyncById(chapterId, publishedOnly: false, cancellationToken);
        if (chapter is null)
        {
            return Result<ChapterDetailResponse>.Failure(
                Error.NotFound("CHAPTERS_NOT_FOUND", "Không tìm thấy chapter."));
        }

        if (chapter.Status != ChapterStatus.Published && (!currentUserId.HasValue || chapter.AuthorId != currentUserId.Value))
        {
            return Result<ChapterDetailResponse>.Failure(
                Error.NotFound("CHAPTERS_NOT_FOUND", "Không tìm thấy chapter."));
        }

        var totalChapters = await repository.GetTotalChaptersBySeriesIdAsync(chapter.SeriesId, currentUserId, cancellationToken);

        var response = mapper.Map<ChapterDetailResponse>(chapter) with { TotalChapters = totalChapters };

        return Result<ChapterDetailResponse>.Success(response);
    }

    public async Task<Result<ChapterDetailResponse>> UpdateAsync(Guid chapterId, UpdateChapterRequest request, Guid currentUserId, CancellationToken cancellationToken = default)
    {
        var chapter = await repository.GetChapterAsyncById(chapterId, publishedOnly: false, cancellationToken);
        if (chapter is null)
        {
            return Result<ChapterDetailResponse>.Failure(
                Error.NotFound("CHAPTERS_NOT_FOUND", "Không tìm thấy chapter."));
        }

        if (chapter.AuthorId != currentUserId)
        {
            return Result<ChapterDetailResponse>.Failure(
                Error.Validation("CHAPTERS_NOT_AUTHORIZED", "Bạn không có quyền sửa chapter này."));
        }

        chapter.Title = request.Title;
        chapter.Content = request.Content;
        chapter.SortOrder = request.SortOrder;
        chapter.PublishedAt = request.PublishedAt;
        chapter.Status = ChapterStatus.Draft;
        chapter.UpdatedAt = DateTime.UtcNow;

        await repository.UpdateAsync(chapter, cancellationToken);

        var totalChapters = await repository.GetTotalChaptersBySeriesIdAsync(chapter.SeriesId, currentUserId, cancellationToken);
        var response = mapper.Map<ChapterDetailResponse>(chapter) with { TotalChapters = totalChapters };
        return Result<ChapterDetailResponse>.Success(response);
    }

    public async Task<Result> DeleteAsync(Guid chapterId, Guid currentUserId, CancellationToken cancellationToken = default)
    {
        var chapter = await repository.GetChapterAsyncById(chapterId, publishedOnly: false, cancellationToken);
        if (chapter is null)
        {
            return Result.Failure(Error.NotFound("CHAPTERS_NOT_FOUND", "Không tìm thấy chapter."));
        }

        if (chapter.AuthorId != currentUserId)
        {
            return Result.Failure(Error.Validation("CHAPTERS_NOT_AUTHORIZED", "Bạn không có quyền xoá chapter này."));
        }

        chapter.DeletedAt = DateTime.UtcNow;
        await repository.UpdateAsync(chapter, cancellationToken);

        return Result.Success();
    }

    public async Task<Result> PublishAsync(Guid chapterId, Guid currentUserId, CancellationToken cancellationToken = default)
    {
        var chapter = await repository.GetChapterAsyncById(chapterId, publishedOnly: false, cancellationToken);
        if (chapter is null) return Result.Failure(Error.NotFound("CHAPTERS_NOT_FOUND", "Không tìm thấy chapter."));
        if (chapter.AuthorId != currentUserId) return Result.Failure(Error.Validation("CHAPTERS_NOT_AUTHORIZED", "Bạn không có quyền thực hiện."));

        if (chapter.Status == ChapterStatus.Draft)
        {
            chapter.Status = ChapterStatus.Pending;
            chapter.UpdatedAt = DateTime.UtcNow;
            await repository.UpdateAsync(chapter, cancellationToken);
        }
        return Result.Success();
    }

    public async Task<Result> UnpublishAsync(Guid chapterId, Guid currentUserId, CancellationToken cancellationToken = default)
    {
        var chapter = await repository.GetChapterAsyncById(chapterId, publishedOnly: false, cancellationToken);
        if (chapter is null) return Result.Failure(Error.NotFound("CHAPTERS_NOT_FOUND", "Không tìm thấy chapter."));
        if (chapter.AuthorId != currentUserId) return Result.Failure(Error.Validation("CHAPTERS_NOT_AUTHORIZED", "Bạn không có quyền thực hiện."));

        if (chapter.Status == ChapterStatus.Pending || chapter.Status == ChapterStatus.Published)
        {
            chapter.Status = ChapterStatus.Draft;
            chapter.UpdatedAt = DateTime.UtcNow;
            await repository.UpdateAsync(chapter, cancellationToken);
        }
        return Result.Success();
    }

    public async Task<Result> ApproveAsync(Guid chapterId, CancellationToken cancellationToken = default)
    {
        var chapter = await repository.GetChapterAsyncById(chapterId, publishedOnly: false, cancellationToken);
        if (chapter is null) return Result.Failure(Error.NotFound("CHAPTERS_NOT_FOUND", "Không tìm thấy chapter."));

        if (chapter.Status == ChapterStatus.Pending)
        {
            chapter.Status = ChapterStatus.Published;
            chapter.UpdatedAt = DateTime.UtcNow;
            if (!chapter.PublishedAt.HasValue) chapter.PublishedAt = DateTime.UtcNow;
            await repository.UpdateAsync(chapter, cancellationToken);
        }
        return Result.Success();
    }

    public async Task<Result> RejectAsync(Guid chapterId, CancellationToken cancellationToken = default)
    {
        var chapter = await repository.GetChapterAsyncById(chapterId, publishedOnly: false, cancellationToken);
        if (chapter is null) return Result.Failure(Error.NotFound("CHAPTERS_NOT_FOUND", "Không tìm thấy chapter."));

        if (chapter.Status == ChapterStatus.Pending)
        {
            chapter.Status = ChapterStatus.Draft;
            chapter.UpdatedAt = DateTime.UtcNow;
            await repository.UpdateAsync(chapter, cancellationToken);
        }
        return Result.Success();
    }
}
