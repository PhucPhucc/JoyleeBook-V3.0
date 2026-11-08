using AutoMapper;
using JoyleeBook.Chapters.Api.Common;
using JoyleeBook.Chapters.Api.DTOs.Requests;
using JoyleeBook.Chapters.Api.DTOs.Response;
using JoyleeBook.Chapters.Api.Entities;
using JoyleeBook.Chapters.Api.Repositories.Interfaces;
using JoyleeBook.Chapters.Api.Services.Interfaces;
using JoyleeBook.Chapters.Api.Services.Community.Interfaces;

using JoyleeBook.Chapters.Api.Services.Library;
using JoyleeBook.Chapters.Api.Services.Notifications;
using JoyleeBook.Chapters.Api.Services.Notifications.Interfaces;
using JoyleeBook.Chapters.Api.Services.VectorSync.Interfaces;
using Microsoft.Extensions.Logging;

namespace JoyleeBook.Chapters.Api.Services;

public sealed class ChapterService : IChapterService
{
    private readonly IChapterRepository _chapterRepository;
    private readonly IMapper _mapper;
    private readonly IChapterHtmlSanitizer _htmlSanitizer;
    private readonly IChapterNotificationQueue _notificationQueue;
    private readonly ISeriesVectorSyncQueue _vectorSyncQueue;
    private readonly ILibraryCatalogClient _libraryClient;
    private readonly IReportCleanupClient _reportCleanupClient;
    private readonly ILogger<ChapterService> _logger;

    public ChapterService(
        IChapterRepository chapterRepository,
        IMapper mapper,
        IChapterHtmlSanitizer htmlSanitizer,
        IChapterNotificationQueue notificationQueue,
        ISeriesVectorSyncQueue vectorSyncQueue,
        ILibraryCatalogClient libraryClient,
        IReportCleanupClient reportCleanupClient,
        ILogger<ChapterService> logger)
    {
        _chapterRepository = chapterRepository;
        _mapper = mapper;
        _htmlSanitizer = htmlSanitizer;
        _notificationQueue = notificationQueue;
        _vectorSyncQueue = vectorSyncQueue;
        _libraryClient = libraryClient;
        _reportCleanupClient = reportCleanupClient;
        _logger = logger;
    }
    private const int MinContentLength = 10;
    private const int MaxContentLength = 200_000;
    private const int MaxSeriesStatsIds = 100;
    // Giới hạn số chương trong một lần xuất file; khớp với Export API.
    private const int MaxExportChapters = 300;

    public async Task<Result<PagedResponse<ChapterSummaryResponse>>> GetPageBySeriesAsync(
        Guid seriesId,
        Guid? currentUserId = null,
        bool isAdmin = false,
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
        var (items, totalCount) = await _chapterRepository.GetPageBySeriesAsync(
            seriesId, currentUserId, isAdmin, search, sortDescending, skip, pageSize, cancellationToken);

        var responses = _mapper.Map<IReadOnlyList<ChapterSummaryResponse>>(items);

        return Result<PagedResponse<ChapterSummaryResponse>>.Success(
            new PagedResponse<ChapterSummaryResponse>(
                responses, page, pageSize, totalCount, (int)Math.Ceiling(totalCount / (double)pageSize)));
    }

    public async Task<Result<PagedResponse<ChapterSummaryResponse>>> GetModerationChaptersPageAsync(
        ChapterStatus? status,
        string? search = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (page < 1) page = 1;
        if (pageSize is < 1 or > 100) pageSize = 20;

        var (items, totalCount) = await _chapterRepository.GetModerationPageAsync(
            status, search, (page - 1) * pageSize, pageSize, cancellationToken);

        var responses = _mapper.Map<IReadOnlyList<ChapterSummaryResponse>>(items);

        return Result<PagedResponse<ChapterSummaryResponse>>.Success(
            new PagedResponse<ChapterSummaryResponse>(
                responses, page, pageSize, totalCount, (int)Math.Ceiling(totalCount / (double)pageSize)));
    }

    // Đếm chapter theo lô cho Series API (Author Studio); Series không có chapter vẫn trả về với số 0.
    public async Task<Result<IReadOnlyList<SeriesChapterStatsResponse>>> GetSeriesStatsAsync(
        IReadOnlyCollection<Guid> seriesIds, Guid? currentUserId = null, CancellationToken cancellationToken = default)
    {
        var ids = seriesIds.Where(id => id != Guid.Empty).Distinct().ToList();
        if (ids.Count is 0 or > MaxSeriesStatsIds)
        {
            return Result<IReadOnlyList<SeriesChapterStatsResponse>>.Failure(
                Error.Validation("CHAPTERS_SERIES_IDS_INVALID", $"Cần từ 1 đến {MaxSeriesStatsIds} seriesId."));
        }

        var stats = (await _chapterRepository.GetSeriesStatsAsync(ids, currentUserId, cancellationToken))
            .ToDictionary(item => item.SeriesId);
        IReadOnlyList<SeriesChapterStatsResponse> responses = ids
            .Select(id => stats.GetValueOrDefault(id) ?? new SeriesChapterStatsResponse(id, 0, 0))
            .ToList();

        return Result<IReadOnlyList<SeriesChapterStatsResponse>>.Success(responses);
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

        if (string.IsNullOrWhiteSpace(request.Content))
        {
            return Result<ChapterSummaryResponse>.Failure(
                Error.Validation("CHAPTERS_CONTENT_REQUIRED", "Nội dung chương không được để trống."));
        }

        var sanitizedContent = _htmlSanitizer.Sanitize(request.Content);
        var plainText = _htmlSanitizer.StripHtmlToPlainText(sanitizedContent);

        if (string.IsNullOrWhiteSpace(plainText))
        {
            return Result<ChapterSummaryResponse>.Failure(
                Error.Validation("CHAPTERS_CONTENT_REQUIRED", "Nội dung chương không được để trống."));
        }

        if (plainText.Length < MinContentLength)
        {
            return Result<ChapterSummaryResponse>.Failure(
                Error.Validation("CHAPTERS_CONTENT_TOO_SHORT", $"Nội dung chương quá ngắn (tối thiểu {MinContentLength} ký tự)."));
        }

        if (sanitizedContent.Length > MaxContentLength)
        {
            return Result<ChapterSummaryResponse>.Failure(
                Error.Validation("CHAPTERS_CONTENT_TOO_LONG", $"Nội dung chương vượt quá giới hạn tối đa cho phép ({MaxContentLength:N0} ký tự)."));
        }

        int sortOrder;
        if (request.SortOrder.HasValue && request.SortOrder.Value > 0)
        {
            sortOrder = request.SortOrder.Value;
            var exists = await _chapterRepository.ExistsSortOrderAsync(request.SeriesId, sortOrder, null, cancellationToken);
            if (exists)
            {
                return Result<ChapterSummaryResponse>.Failure(
                    Error.Validation("CHAPTERS_SORT_ORDER_DUPLICATED", $"Thứ tự chương ({sortOrder}) đã tồn tại trong bộ truyện này."));
            }
        }
        else
        {
            sortOrder = await _chapterRepository.GetNextSortOrderAsync(request.SeriesId, cancellationToken);
        }

        var chapter = new Chapter
        {
            Id = Guid.NewGuid(),
            SeriesId = request.SeriesId,
            AuthorId = authorId,
            Title = request.Title,
            Content = sanitizedContent,
            SortOrder = sortOrder,
            PublishedAt = request.PublishedAt,
            Status = ChapterStatus.Draft,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _chapterRepository.AddAsync(chapter, cancellationToken);
        _vectorSyncQueue.TryEnqueue(chapter.SeriesId);

        var response = _mapper.Map<ChapterSummaryResponse>(chapter);
        return Result<ChapterSummaryResponse>.Success(response);
    }

    public async Task<Result<ChapterDetailResponse>> GetChapterDetailByIdAsync(Guid chapterId, Guid? currentUserId = null, CancellationToken cancellationToken = default)
    {
        if (chapterId == Guid.Empty)
        {
            return Result<ChapterDetailResponse>.Failure(
                Error.Validation("CHAPTERS_ID_REQUIRED", "chapterId không hợp lệ."));
        }

        var chapter = await _chapterRepository.GetChapterAsyncById(chapterId, publishedOnly: false, cancellationToken);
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

        var totalChapters = await _chapterRepository.GetTotalChaptersBySeriesIdAsync(chapter.SeriesId, currentUserId, cancellationToken);

        var response = _mapper.Map<ChapterDetailResponse>(chapter) with { TotalChapters = totalChapters };

        return Result<ChapterDetailResponse>.Success(response);
    }

    public async Task<Result<ChapterDetailResponse>> GetModerationChapterDetailAsync(
        Guid chapterId, CancellationToken cancellationToken = default)
    {
        if (chapterId == Guid.Empty)
        {
            return Result<ChapterDetailResponse>.Failure(
                Error.Validation("CHAPTERS_ID_REQUIRED", "chapterId không hợp lệ."));
        }

        var chapter = await _chapterRepository.GetChapterAsyncById(chapterId, publishedOnly: false, cancellationToken);
        if (chapter is null)
        {
            return Result<ChapterDetailResponse>.Failure(
                Error.NotFound("CHAPTERS_NOT_FOUND", "Không tìm thấy chapter."));
        }

        var totalChapters = await _chapterRepository.GetTotalChaptersBySeriesIdAsync(chapter.SeriesId, null, cancellationToken);
        var response = _mapper.Map<ChapterDetailResponse>(chapter) with { TotalChapters = totalChapters };
        return Result<ChapterDetailResponse>.Success(response);
    }

    public async Task<Result<ChapterDetailResponse>> GetAuthorChapterDetailAsync(
        Guid chapterId, Guid authorId, bool isAdmin = false, CancellationToken cancellationToken = default)
    {
        if (chapterId == Guid.Empty)
        {
            return Result<ChapterDetailResponse>.Failure(
                Error.Validation("CHAPTERS_ID_REQUIRED", "chapterId không hợp lệ."));
        }

        var chapter = await _chapterRepository.GetChapterAsyncById(chapterId, publishedOnly: false, cancellationToken);
        if (chapter is null)
        {
            return Result<ChapterDetailResponse>.Failure(
                Error.NotFound("CHAPTERS_NOT_FOUND", "Không tìm thấy chapter."));
        }

        if (!isAdmin && chapter.AuthorId != authorId)
        {
            return Result<ChapterDetailResponse>.Failure(
                Error.Forbidden("CHAPTERS_ACCESS_DENIED", "Bạn không có quyền xem chi tiết chương của tác giả khác."));
        }

        var totalChapters = await _chapterRepository.GetTotalChaptersBySeriesIdAsync(chapter.SeriesId, authorId, cancellationToken);

        var response = _mapper.Map<ChapterDetailResponse>(chapter) with { TotalChapters = totalChapters };

        return Result<ChapterDetailResponse>.Success(response);
    }

    public async Task<Result<ChapterDetailResponse>> UpdateAsync(Guid chapterId, UpdateChapterRequest request, Guid currentUserId, CancellationToken cancellationToken = default)
    {
        var chapter = await _chapterRepository.GetChapterAsyncById(chapterId, publishedOnly: false, cancellationToken);
        if (chapter is null)
        {
            return Result<ChapterDetailResponse>.Failure(
                Error.NotFound("CHAPTERS_NOT_FOUND", "Không tìm thấy chapter."));
        }

        if (chapter.AuthorId != currentUserId)
        {
            return Result<ChapterDetailResponse>.Failure(
                Error.Forbidden("CHAPTERS_NOT_AUTHORIZED", "Bạn không có quyền sửa chapter này."));
        }

        if (chapter.Status == ChapterStatus.Locked)
        {
            return Result<ChapterDetailResponse>.Failure(
                Error.Validation("CHAPTERS_LOCKED", "Chương đã bị khóa, không thể chỉnh sửa."));
        }

        if (string.IsNullOrWhiteSpace(request.Content))
        {
            return Result<ChapterDetailResponse>.Failure(
                Error.Validation("CHAPTERS_CONTENT_REQUIRED", "Nội dung chương không được để trống."));
        }

        var sanitizedContent = _htmlSanitizer.Sanitize(request.Content);
        var plainText = _htmlSanitizer.StripHtmlToPlainText(sanitizedContent);

        if (string.IsNullOrWhiteSpace(plainText))
        {
            return Result<ChapterDetailResponse>.Failure(
                Error.Validation("CHAPTERS_CONTENT_REQUIRED", "Nội dung chương không được để trống."));
        }

        if (plainText.Length < MinContentLength)
        {
            return Result<ChapterDetailResponse>.Failure(
                Error.Validation("CHAPTERS_CONTENT_TOO_SHORT", $"Nội dung chương quá ngắn (tối thiểu {MinContentLength} ký tự)."));
        }

        if (sanitizedContent.Length > MaxContentLength)
        {
            return Result<ChapterDetailResponse>.Failure(
                Error.Validation("CHAPTERS_CONTENT_TOO_LONG", $"Nội dung chương vượt quá giới hạn tối đa cho phép ({MaxContentLength:N0} ký tự)."));
        }

        if (request.SortOrder <= 0)
        {
            return Result<ChapterDetailResponse>.Failure(
                Error.Validation("CHAPTERS_SORT_ORDER_INVALID", "Thứ tự chương phải lớn hơn 0."));
        }

        if (chapter.SortOrder != request.SortOrder)
        {
            var exists = await _chapterRepository.ExistsSortOrderAsync(chapter.SeriesId, request.SortOrder, chapterId, cancellationToken);
            if (exists)
            {
                return Result<ChapterDetailResponse>.Failure(
                    Error.Validation("CHAPTERS_SORT_ORDER_DUPLICATED", $"Thứ tự chương ({request.SortOrder}) đã tồn tại trong bộ truyện này."));
            }
        }

        chapter.Title = request.Title;
        chapter.Content = sanitizedContent;
        chapter.SortOrder = request.SortOrder;
        chapter.PublishedAt = request.PublishedAt;
        chapter.Status = ChapterStatus.Draft;
        chapter.UpdatedAt = DateTime.UtcNow;

        await _chapterRepository.UpdateAsync(chapter, cancellationToken);
        _vectorSyncQueue.TryEnqueue(chapter.SeriesId);

        var totalChapters = await _chapterRepository.GetTotalChaptersBySeriesIdAsync(chapter.SeriesId, currentUserId, cancellationToken);
        var response = _mapper.Map<ChapterDetailResponse>(chapter) with { TotalChapters = totalChapters };
        return Result<ChapterDetailResponse>.Success(response);
    }

    public async Task<Result> DeleteAsync(Guid chapterId, Guid currentUserId, bool isAdmin = false, CancellationToken cancellationToken = default)
    {
        var chapter = await _chapterRepository.GetChapterAsyncById(chapterId, publishedOnly: false, cancellationToken);
        if (chapter is null)
        {
            return Result.Failure(Error.NotFound("CHAPTERS_NOT_FOUND", "Không tìm thấy chapter."));
        }

        if (chapter.AuthorId != currentUserId && !isAdmin)
        {
            return Result.Failure(Error.Forbidden("CHAPTERS_NOT_AUTHORIZED", "Bạn không có quyền xoá chapter này."));
        }

        if (chapter.Status == ChapterStatus.Locked)
        {
            return Result.Failure(Error.Validation("CHAPTERS_LOCKED", "Chương đã bị khóa, không thể xóa."));
        }

        await using var transaction = await _chapterRepository.BeginTransactionAsync(cancellationToken);
        chapter.DeletedAt = DateTime.UtcNow;
        await _chapterRepository.UpdateAsync(chapter, cancellationToken);

        if (!await _reportCleanupClient.DeletePendingForChapterAsync(chapterId, cancellationToken))
        {
            return Result.Failure(Error.Unavailable(
                "CHAPTERS_REPORT_CLEANUP_FAILED",
                "Không thể xóa báo cáo liên quan. Chapter chưa bị xóa, vui lòng thử lại."));
        }

        await transaction.CommitAsync(cancellationToken);
        _vectorSyncQueue.TryEnqueue(chapter.SeriesId);

        return Result.Success();
    }

    public async Task<Result> HideForViolationAsync(Guid chapterId, CancellationToken cancellationToken = default)
    {
        var chapter = await _chapterRepository.GetChapterAsyncById(chapterId, publishedOnly: false, cancellationToken);
        if (chapter is null) return Result.Success();

        if (chapter.Status == ChapterStatus.Locked) return Result.Success();

        chapter.Status = ChapterStatus.Locked;
        chapter.UpdatedAt = DateTime.UtcNow;
        await _chapterRepository.UpdateAsync(chapter, cancellationToken);
        _vectorSyncQueue.TryEnqueue(chapter.SeriesId);

        return Result.Success();
    }

    public async Task<Result> HideSeriesForViolationAsync(Guid seriesId, CancellationToken cancellationToken = default)
    {
        if (seriesId == Guid.Empty)
        {
            return Result.Failure(Error.Validation("CHAPTERS_SERIES_ID_REQUIRED", "seriesId không hợp lệ."));
        }

        var updated = await _chapterRepository.LockBySeriesAsync(seriesId, DateTime.UtcNow, cancellationToken);
        if (updated > 0) _vectorSyncQueue.TryEnqueue(seriesId);

        return Result.Success();
    }

    public async Task<Result> PublishAsync(Guid chapterId, Guid currentUserId, bool isAdmin = false, CancellationToken cancellationToken = default)
    {
        var chapter = await _chapterRepository.GetChapterAsyncById(chapterId, publishedOnly: false, cancellationToken);
        if (chapter is null) return Result.Failure(Error.NotFound("CHAPTERS_NOT_FOUND", "Không tìm thấy chapter."));
        if (chapter.AuthorId != currentUserId && !isAdmin) return Result.Failure(Error.Forbidden("CHAPTERS_NOT_AUTHORIZED", "Bạn không có quyền thực hiện."));

        if (chapter.Status == ChapterStatus.Locked)
        {
            return Result.Failure(Error.Validation("CHAPTERS_LOCKED", "Chương đã bị khóa, không thể xuất bản."));
        }

        if (chapter.Status == ChapterStatus.Draft || chapter.Status == ChapterStatus.Rejected)
        {
            chapter.Status = ChapterStatus.Pending;
            chapter.RejectionReason = null;
            chapter.UpdatedAt = DateTime.UtcNow;
            await _chapterRepository.UpdateAsync(chapter, cancellationToken);

            _notificationQueue.TryEnqueue(new ChapterNotificationPayload(
                chapter.AuthorId,
                1,
                "Chương truyện đã gửi duyệt ⏳",
                $"Chương \"{chapter.Title}\" đã được gửi vào hàng chờ kiểm duyệt.",
                $"/studio/series/{chapter.SeriesId}/chapters/{chapter.Id}"));
        }
        return Result.Success();
    }

    public async Task<Result> UnpublishAsync(Guid chapterId, Guid currentUserId, bool isAdmin = false, CancellationToken cancellationToken = default)
    {
        var chapter = await _chapterRepository.GetChapterAsyncById(chapterId, publishedOnly: false, cancellationToken);
        if (chapter is null) return Result.Failure(Error.NotFound("CHAPTERS_NOT_FOUND", "Không tìm thấy chapter."));
        if (chapter.AuthorId != currentUserId && !isAdmin) return Result.Failure(Error.Forbidden("CHAPTERS_NOT_AUTHORIZED", "Bạn không có quyền thực hiện."));

        if (chapter.Status == ChapterStatus.Locked)
        {
            return Result.Failure(Error.Validation("CHAPTERS_LOCKED", "Chương đã bị khóa, không thể hủy xuất bản."));
        }

        if (chapter.Status == ChapterStatus.Pending || chapter.Status == ChapterStatus.Published)
        {
            chapter.Status = ChapterStatus.Draft;
            chapter.UpdatedAt = DateTime.UtcNow;
            await _chapterRepository.UpdateAsync(chapter, cancellationToken);
            _vectorSyncQueue.TryEnqueue(chapter.SeriesId);
        }
        return Result.Success();
    }

    public async Task<Result> ApproveAsync(Guid chapterId, Guid reviewerId, CancellationToken cancellationToken = default)
    {
        var chapter = await _chapterRepository.GetChapterAsyncById(chapterId, publishedOnly: false, cancellationToken);
        if (chapter is null) return Result.Failure(Error.NotFound("CHAPTERS_NOT_FOUND", "Không tìm thấy chapter."));

        if (chapter.Status != ChapterStatus.Pending)
        {
            return Result.Failure(Error.Conflict(
                "CHAPTER_ALREADY_REVIEWED",
                $"Chương này không ở trạng thái chờ duyệt (Trạng thái hiện tại: {chapter.Status})."));
        }

        chapter.Status = ChapterStatus.Published;
        chapter.UpdatedAt = DateTime.UtcNow;
        chapter.ReviewedBy = reviewerId;
        chapter.ReviewedAt = DateTime.UtcNow;
        chapter.RejectionReason = null;
        if (!chapter.PublishedAt.HasValue) chapter.PublishedAt = DateTime.UtcNow;
        await _chapterRepository.UpdateAsync(chapter, cancellationToken);
        _vectorSyncQueue.TryEnqueue(chapter.SeriesId);

        _notificationQueue.TryEnqueue(new ChapterNotificationPayload(
            chapter.AuthorId,
            1,
            "Chương truyện đã được duyệt xuất bản 🎉",
            $"Chương \"{chapter.Title}\" của bạn đã được phê duyệt và xuất bản thành công.",
            $"/studio/series/{chapter.SeriesId}/chapters/{chapter.Id}"));

        NotifyReaders(chapter.SeriesId, chapter.Id, chapter.AuthorId, chapter.Title);

        return Result.Success();
    }

    private void NotifyReaders(Guid seriesId, Guid chapterId, Guid authorId, string chapterTitle)
    {
        _ = Task.Run(async () =>
        {
            try
            {
                var readers = await _libraryClient.GetReadersBySeriesIdAsync(seriesId, CancellationToken.None);
                foreach (var readerId in readers)
                {
                    if (readerId != authorId)
                    {
                        _notificationQueue.TryEnqueue(new ChapterNotificationPayload(
                            readerId,
                            0, // System
                            "📖 Chương mới vừa ra mắt!",
                            $"Bộ truyện bạn đang đọc vừa có chương mới: \"{chapterTitle}\". Đọc ngay!",
                            $"/series/{seriesId}/chapters/{chapterId}"));
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Lỗi khi gửi thông báo chương mới cho độc giả Series {SeriesId}", seriesId);
            }
        });
    }

    public async Task<Result> RejectAsync(Guid chapterId, Guid reviewerId, RejectChapterRequest request, CancellationToken cancellationToken = default)
    {
        var chapter = await _chapterRepository.GetChapterAsyncById(chapterId, publishedOnly: false, cancellationToken);
        if (chapter is null) return Result.Failure(Error.NotFound("CHAPTERS_NOT_FOUND", "Không tìm thấy chapter."));

        if (chapter.Status != ChapterStatus.Pending)
        {
            return Result.Failure(Error.Conflict(
                "CHAPTER_ALREADY_REVIEWED",
                $"Chương này không ở trạng thái chờ duyệt (Trạng thái hiện tại: {chapter.Status})."));
        }

        if (string.IsNullOrWhiteSpace(request?.Reason))
        {
            return Result.Failure(Error.Validation(
                "CHAPTER_REJECTION_REASON_REQUIRED",
                "Lý do từ chối không được để trống."));
        }

        chapter.Status = ChapterStatus.Rejected;
        chapter.RejectionReason = request.Reason.Trim();
        chapter.ReviewedBy = reviewerId;
        chapter.ReviewedAt = DateTime.UtcNow;
        chapter.UpdatedAt = DateTime.UtcNow;
        await _chapterRepository.UpdateAsync(chapter, cancellationToken);

        _notificationQueue.TryEnqueue(new ChapterNotificationPayload(
            chapter.AuthorId,
            1,
            "Chương truyện bị từ chối phê duyệt ⚠️",
            $"Chương \"{chapter.Title}\" của bạn không được phê duyệt xuất bản. Lý do: {chapter.RejectionReason}",
            $"/studio/series/{chapter.SeriesId}/chapters/{chapter.Id}"));

        return Result.Success();
    }

    public async Task<Result> LockAsync(Guid chapterId, Guid currentUserId, bool isModerator, CancellationToken cancellationToken = default)
    {
        var chapter = await _chapterRepository.GetChapterAsyncById(chapterId, publishedOnly: false, cancellationToken);
        if (chapter is null)
        {
            return Result.Failure(Error.NotFound("CHAPTERS_NOT_FOUND", "Không tìm thấy chapter."));
        }

        if (!isModerator && chapter.AuthorId != currentUserId)
        {
            return Result.Failure(Error.Forbidden("CHAPTERS_ACCESS_DENIED", "Bạn không có quyền khóa chapter này."));
        }

        chapter.Status = ChapterStatus.Locked;
        chapter.UpdatedAt = DateTime.UtcNow;

        await _chapterRepository.UpdateAsync(chapter, cancellationToken);
        _vectorSyncQueue.TryEnqueue(chapter.SeriesId);
        return Result.Success();
    }

    public async Task<Result> UnlockAsync(Guid chapterId, Guid currentUserId, bool isModerator, CancellationToken cancellationToken = default)
    {
        var chapter = await _chapterRepository.GetChapterAsyncById(chapterId, publishedOnly: false, cancellationToken);
        if (chapter is null)
        {
            return Result.Failure(Error.NotFound("CHAPTERS_NOT_FOUND", "Không tìm thấy chapter."));
        }

        if (!isModerator && chapter.AuthorId != currentUserId)
        {
            return Result.Failure(Error.Forbidden("CHAPTERS_ACCESS_DENIED", "Bạn không có quyền mở khóa chapter này."));
        }

        chapter.Status = chapter.PublishedAt.HasValue ? ChapterStatus.Published : ChapterStatus.Draft;
        chapter.UpdatedAt = DateTime.UtcNow;

        await _chapterRepository.UpdateAsync(chapter, cancellationToken);
        _vectorSyncQueue.TryEnqueue(chapter.SeriesId);
        return Result.Success();
    }

    public async Task<Result> ReorderAsync(ReorderChaptersRequest request, Guid currentUserId, CancellationToken cancellationToken = default)
    {
        if (request.SeriesId == Guid.Empty)
        {
            return Result.Failure(Error.Validation("CHAPTERS_SERIES_ID_REQUIRED", "SeriesId không hợp lệ."));
        }

        if (request.Chapters is null || request.Chapters.Count == 0)
        {
            return Result.Failure(Error.Validation("CHAPTERS_REORDER_EMPTY", "Danh sách sắp xếp không được để trống."));
        }

        var chapterIds = request.Chapters.Select(c => c.ChapterId).ToList();
        if (chapterIds.Distinct().Count() != chapterIds.Count)
        {
            return Result.Failure(Error.Validation("CHAPTERS_REORDER_DUPLICATE_ID", "Danh sách chứa ID chương trùng lặp."));
        }

        var sortOrders = request.Chapters.Select(c => c.SortOrder).ToList();
        if (sortOrders.Distinct().Count() != sortOrders.Count)
        {
            return Result.Failure(Error.Validation("CHAPTERS_SORT_ORDER_DUPLICATED", "Thứ tự các chương không được trùng nhau."));
        }

        if (sortOrders.Any(o => o <= 0))
        {
            return Result.Failure(Error.Validation("CHAPTERS_SORT_ORDER_INVALID", "Thứ tự chương phải lớn hơn 0."));
        }

        var existingChapters = await _chapterRepository.GetChaptersByIdsAsync(chapterIds, cancellationToken);
        if (existingChapters.Count != chapterIds.Count)
        {
            return Result.Failure(Error.NotFound("CHAPTERS_NOT_FOUND", "Một số chương không tồn tại."));
        }

        if (existingChapters.Any(c => c.SeriesId != request.SeriesId))
        {
            return Result.Failure(Error.Validation("CHAPTERS_SERIES_MISMATCH", "Một số chương không thuộc bộ truyện này."));
        }

        if (existingChapters.Any(c => c.AuthorId != currentUserId))
        {
            return Result.Failure(Error.Forbidden("CHAPTERS_NOT_AUTHORIZED", "Bạn không có quyền sửa các chương này."));
        }

        // Các chương không có trong request giữ nguyên thứ tự; thứ tự cuối cùng của cả series không được trùng.
        var requested = request.Chapters.ToDictionary(c => c.ChapterId, c => c.SortOrder);
        var seriesOrders = await _chapterRepository.GetSortOrdersBySeriesAsync(request.SeriesId, cancellationToken);
        var finalOrders = seriesOrders
            .Select(c => requested.TryGetValue(c.ChapterId, out var sortOrder) ? sortOrder : c.SortOrder)
            .ToList();
        if (finalOrders.Distinct().Count() != finalOrders.Count)
        {
            return Result.Failure(Error.Validation(
                "CHAPTERS_SORT_ORDER_DUPLICATED",
                "Thứ tự mới trùng với chương khác trong bộ truyện. Hãy gửi đầy đủ các chương cần đổi thứ tự."));
        }

        var reorderedItems = request.Chapters.Select(c => (c.ChapterId, c.SortOrder)).ToList();
        await _chapterRepository.UpdateSortOrdersAsync(reorderedItems, cancellationToken);
        _vectorSyncQueue.TryEnqueue(request.SeriesId);

        return Result.Success();
    }

    public async Task<Result<ChapterStatisticsResponse>> GetStatisticsAsync(string? period, CancellationToken cancellationToken = default)
    {
        var fromDate = ParsePeriod(period);
        var stats = await _chapterRepository.GetStatisticsAsync(fromDate, cancellationToken);
        return Result<ChapterStatisticsResponse>.Success(stats);
    }

    private static DateTime? ParsePeriod(string? period) =>
        period?.ToLowerInvariant() switch
        {
            "today" => DateTime.UtcNow.Date,
            "7d" => DateTime.UtcNow.AddDays(-7),
            "30d" => DateTime.UtcNow.AddDays(-30),
            "90d" => DateTime.UtcNow.AddDays(-90),
            _ => null
        };

    public async Task<Result<ExportContentResponse>> GetExportContentAsync(
        ExportContentRequest request, CancellationToken cancellationToken = default)
    {
        if (request.SeriesId == Guid.Empty)
        {
            return Result<ExportContentResponse>.Failure(
                Error.Validation("CHAPTERS_SERIES_ID_REQUIRED", "seriesId không hợp lệ."));
        }

        IReadOnlyCollection<Guid>? chapterIds = null;
        if (request.ChapterIds is { Count: > 0 })
        {
            chapterIds = request.ChapterIds.Where(id => id != Guid.Empty).Distinct().ToList();
            if (chapterIds.Count == 0)
            {
                return Result<ExportContentResponse>.Failure(
                    Error.Validation("CHAPTERS_EXPORT_IDS_INVALID", "Danh sách chapterIds không hợp lệ."));
            }

            if (chapterIds.Count > MaxExportChapters)
            {
                return Result<ExportContentResponse>.Failure(
                    Error.Validation("CHAPTERS_EXPORT_TOO_MANY", $"Chỉ xuất tối đa {MaxExportChapters} chương mỗi lần."));
            }
        }

        var (items, totalPublished) = await _chapterRepository.GetPublishedForExportAsync(
            request.SeriesId, chapterIds, MaxExportChapters, cancellationToken);

        var truncated = items.Count > MaxExportChapters;
        var limited = truncated ? items.Take(MaxExportChapters).ToList() : items;
        var responses = _mapper.Map<IReadOnlyList<ChapterExportItem>>(limited);

        return Result<ExportContentResponse>.Success(
            new ExportContentResponse(request.SeriesId, responses, totalPublished, truncated));
    }
}
