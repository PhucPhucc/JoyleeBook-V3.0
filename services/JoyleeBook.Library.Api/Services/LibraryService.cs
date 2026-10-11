using JoyleeBook.Library.Api.Common;
using JoyleeBook.Library.Api.DTOs.Request;
using JoyleeBook.Library.Api.DTOs.Response;
using JoyleeBook.Library.Api.Repositories.Interface;
using JoyleeBook.Library.Api.Services.Interfaces;

namespace JoyleeBook.Library.Api.Services;

public sealed class LibraryService : ILibraryService
{
    private readonly ILibraryRepository _repository;
    private readonly IChapterCatalogClient _chapterCatalogClient;

    public LibraryService(ILibraryRepository repository, IChapterCatalogClient chapterCatalogClient)
    {
        _repository = repository;
        _chapterCatalogClient = chapterCatalogClient;
    }

    public async Task<Result<ReadingProgressResponse>> GetProgressAsync(Guid userId, Guid seriesId, CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty || seriesId == Guid.Empty)
        {
            return Result<ReadingProgressResponse>.Failure(
                Error.Validation("ReadingProgress.InvalidInput", "Thông tin yêu cầu không hợp lệ."));
        }

        var progress = await _repository.GetByUserAndSeriesAsync(userId, seriesId, cancellationToken);
        if (progress is null)
        {
            return Result<ReadingProgressResponse>.Failure(
                Error.NotFound("ReadingProgress.NotFound", "Không tìm thấy tiến độ đọc cho bộ truyện này."));
        }

        return Result<ReadingProgressResponse>.Success(MapToResponse(progress));
    }

    public async Task<Result<IReadOnlyList<ReadingProgressResponse>>> GetHistoryAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            return Result<IReadOnlyList<ReadingProgressResponse>>.Failure(
                Error.Validation("ReadingProgress.InvalidRequest", "Yêu cầu không hợp lệ."));
        }

        var list = await _repository.GetByUserIdAsync(userId, cancellationToken);
        var responses = list.Select(MapToResponse).ToList();
        return Result<IReadOnlyList<ReadingProgressResponse>>.Success(responses);
    }

    public async Task<Result<IReadOnlyList<CompletedChapterResponse>>> GetCompletedChaptersAsync(
        Guid userId,
        Guid seriesId,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty || seriesId == Guid.Empty)
        {
            return Result<IReadOnlyList<CompletedChapterResponse>>.Failure(
                Error.Validation("ReadingProgress.InvalidInput", "Thông tin yêu cầu không hợp lệ."));
        }

        var completed = await _repository.GetCompletedChaptersAsync(userId, seriesId, cancellationToken);
        var responses = completed
            .Select(c => new CompletedChapterResponse(
                c.ChapterId,
                c.SeriesId,
                c.ChapterSortOrder,
                c.CompletedAt))
            .ToList();

        return Result<IReadOnlyList<CompletedChapterResponse>>.Success(responses);
    }

    public async Task<Result<ReadingProgressResponse>> UpsertProgressAsync(Guid userId, UpsertReadingProgressRequest request, CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            return Result<ReadingProgressResponse>.Failure(
                Error.Validation("ReadingProgress.InvalidRequest", "Yêu cầu không hợp lệ."));
        }

        if (request.SeriesId == Guid.Empty || request.ChapterId == Guid.Empty || !float.IsFinite(request.ScrollPercentage))
        {
            return Result<ReadingProgressResponse>.Failure(
                Error.Validation("ReadingProgress.InvalidInput", "Dữ liệu cập nhật tiến độ đọc không hợp lệ."));
        }

        var chapterResult = await _chapterCatalogClient.GetPublishedChapterAsync(request.ChapterId, cancellationToken);
        if (chapterResult.IsFailure)
        {
            return Result<ReadingProgressResponse>.Failure(chapterResult.Error);
        }

        var chapter = chapterResult.Value!;
        if (chapter.SeriesId != request.SeriesId)
        {
            return Result<ReadingProgressResponse>.Failure(
                Error.Validation("ReadingProgress.ChapterSeriesMismatch", "Chapter không thuộc series được yêu cầu."));
        }

        var readAtUtc = NormalizeReadAt(request.ReadAtUtc);
        var scrollPercentage = Math.Clamp(request.ScrollPercentage, 0f, 100f);
        var isCompleted = request.IsCompleted || scrollPercentage >= 100f;
        if (isCompleted)
        {
            scrollPercentage = 100f;
        }

        var entity = new Entities.Library
        {
            UserId = userId,
            SeriesId = request.SeriesId,
            ChapterId = request.ChapterId,
            ChapterSortOrder = chapter.SortOrder,
            ScrollPercentage = scrollPercentage,
            IsCompleted = isCompleted,
            LastReadAt = readAtUtc
        };

        var saved = await _repository.UpsertAsync(entity, isCompleted, cancellationToken);
        return Result<ReadingProgressResponse>.Success(MapToResponse(saved));
    }

    private static DateTime NormalizeReadAt(DateTime? requestedReadAt)
    {
        var now = DateTime.UtcNow;
        if (requestedReadAt is null)
        {
            return now;
        }

        var utc = requestedReadAt.Value.Kind switch
        {
            DateTimeKind.Utc => requestedReadAt.Value,
            DateTimeKind.Local => requestedReadAt.Value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(requestedReadAt.Value, DateTimeKind.Utc)
        };

        return utc > now.AddMinutes(5) ? now : utc;
    }

    private static ReadingProgressResponse MapToResponse(Entities.Library entity) =>
        new(
            Id: entity.Id,
            UserId: entity.UserId,
            SeriesId: entity.SeriesId,
            ChapterId: entity.ChapterId,
            ChapterSortOrder: entity.ChapterSortOrder,
            ScrollPercentage: entity.ScrollPercentage,
            IsCompleted: entity.IsCompleted,
            LastReadAtUtc: entity.LastReadAt
        );
}
