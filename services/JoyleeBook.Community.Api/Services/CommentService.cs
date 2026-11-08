using JoyleeBook.Community.Api.Common;
using JoyleeBook.Community.Api.DTOs.Requests;
using JoyleeBook.Community.Api.DTOs.Responses;
using JoyleeBook.Community.Api.Entities;
using JoyleeBook.Community.Api.Repositories.Interfaces;
using JoyleeBook.Community.Api.Services.Interfaces;

using JoyleeBook.Community.Api.Services.Notifications;
using JoyleeBook.Community.Api.Services.Notifications.Interfaces;

namespace JoyleeBook.Community.Api.Services;

// Service: nghiệp vụ bình luận (validate nội dung, kiểm tra quyền chủ sở hữu)
public class CommentService : ICommentService
{
    private readonly ICommentRepository _commentRepository;
    private readonly IReportTargetClient _targetClient;
    private readonly ICommunityNotificationQueue _notificationQueue;

    public CommentService(
        ICommentRepository commentRepository,
        IReportTargetClient targetClient,
        ICommunityNotificationQueue notificationQueue)
    {
        _commentRepository = commentRepository;
        _targetClient = targetClient;
        _notificationQueue = notificationQueue;
    }
    private const int MaxContentLength = 1000;
    private const int MaxPageSize = 50;

    // US-40: xem bình luận, bắt buộc có seriesId hoặc chapterId
    public async Task<Result<PagedResponse<CommentResponse>>> GetPageAsync(
        Guid? seriesId,
        Guid? chapterId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        if (seriesId.GetValueOrDefault() == Guid.Empty && chapterId.GetValueOrDefault() == Guid.Empty)
        {
            return Result<PagedResponse<CommentResponse>>.Failure(
                Error.Validation("Comment.MissingFilter", "Cần cung cấp mã bộ truyện hoặc mã chương."));
        }

        // Chặn page < 1 và pageSize quá lớn (tối đa 50)
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var (items, totalCount) = await _commentRepository.GetPageAsync(
            seriesId == Guid.Empty ? null : seriesId,
            chapterId == Guid.Empty ? null : chapterId,
            page,
            pageSize,
            cancellationToken);
        // Tính tổng số trang để frontend biết còn "Xem thêm" không
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        return Result<PagedResponse<CommentResponse>>.Success(
            new PagedResponse<CommentResponse>(items.Select(MapToResponse).ToList(), page, pageSize, totalCount, totalPages));
    }

    // US-37: viết bình luận
    public async Task<Result<CommentResponse>> CreateAsync(
        CreateCommentRequest request,
        Guid userId,
        string username,
        CancellationToken cancellationToken = default)
    {
        if (request.SeriesId == Guid.Empty || request.ChapterId == Guid.Empty)
        {
            return Result<CommentResponse>.Failure(
                Error.Validation("Comment.InvalidTarget", "Mã bộ truyện hoặc mã chương không hợp lệ."));
        }

        // Cắt khoảng trắng đầu/cuối rồi kiểm tra 1-1000 ký tự
        var content = request.Content?.Trim() ?? string.Empty;
        var contentError = ValidateContent(content);
        if (contentError is not null)
        {
            return Result<CommentResponse>.Failure(contentError);
        }

        var now = DateTime.UtcNow;
        var comment = new Comment
        {
            Id = Guid.NewGuid(),
            SeriesId = request.SeriesId,
            ChapterId = request.ChapterId,
            UserId = userId,
            Username = string.IsNullOrWhiteSpace(username) ? "Người dùng" : username.Trim(),
            Content = content,
            CreatedAt = now,
            UpdatedAt = now
        };

        await _commentRepository.AddAsync(comment, cancellationToken);
        await _commentRepository.SaveChangesAsync(cancellationToken);

        NotifyAuthor(request.SeriesId, userId, comment.Username);

        return Result<CommentResponse>.Success(MapToResponse(comment));
    }

    private void NotifyAuthor(Guid seriesId, Guid commenterUserId, string commenterName)
    {
        _ = Task.Run(async () =>
        {
            try
            {
                var target = await _targetClient.GetAsync(ReportTargetType.Series, seriesId, CancellationToken.None);
                if (target.IsSuccess && target.Value.AuthorId != Guid.Empty && target.Value.AuthorId != commenterUserId)
                {
                    _notificationQueue.TryEnqueue(new CommunityNotificationPayload(
                        target.Value.AuthorId,
                        0, // System
                        "💬 Tác phẩm của bạn có bình luận mới!",
                        $"Độc giả {commenterName} vừa bình luận trên tác phẩm \"{target.Value.Title}\".",
                        $"/series/{seriesId}"));
                }
            }
            catch
            {
                // Best effort
            }
        });
    }

    // US-38: sửa bình luận
    public async Task<Result<CommentResponse>> UpdateAsync(
        Guid commentId,
        UpdateCommentRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var comment = await _commentRepository.GetByIdAsync(commentId, cancellationToken);
        if (comment is null)
        {
            return Result<CommentResponse>.Failure(
                Error.NotFound("Comment.NotFound", "Không tìm thấy bình luận."));
        }

        // Chỉ chủ bình luận được sửa => người khác nhận 403
        if (comment.UserId != userId)
        {
            return Result<CommentResponse>.Failure(
                Error.Forbidden("Comment.Forbidden", "Bạn chỉ có thể sửa bình luận của chính mình."));
        }

        var content = request.Content?.Trim() ?? string.Empty;
        var contentError = ValidateContent(content);
        if (contentError is not null)
        {
            return Result<CommentResponse>.Failure(contentError);
        }

        comment.Content = content;
        comment.UpdatedAt = DateTime.UtcNow;

        _commentRepository.Update(comment);
        await _commentRepository.SaveChangesAsync(cancellationToken);

        return Result<CommentResponse>.Success(MapToResponse(comment));
    }

    // US-39: xóa bình luận
    public async Task<Result> DeleteAsync(
        Guid commentId,
        Guid userId,
        bool isModerator,
        CancellationToken cancellationToken = default)
    {
        var comment = await _commentRepository.GetByIdAsync(commentId, cancellationToken);
        if (comment is null)
        {
            return Result.Failure(
                Error.NotFound("Comment.NotFound", "Không tìm thấy bình luận."));
        }

        // Chủ bình luận hoặc Admin/Censor mới được xóa
        if (comment.UserId != userId && !isModerator)
        {
            return Result.Failure(
                Error.Forbidden("Comment.Forbidden", "Bạn chỉ có thể xóa bình luận của chính mình."));
        }

        _commentRepository.Delete(comment);
        await _commentRepository.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    // Trả về lỗi nếu nội dung rỗng hoặc quá dài, hợp lệ thì null
    private static Error? ValidateContent(string content)
    {
        if (string.IsNullOrEmpty(content))
        {
            return Error.Validation("Comment.EmptyContent", "Nội dung bình luận không được để trống.");
        }

        if (content.Length > MaxContentLength)
        {
            return Error.Validation("Comment.ContentTooLong", $"Bình luận tối đa {MaxContentLength} ký tự.");
        }

        return null;
    }

    // Entity => DTO; IsEdited = đã từng sửa (UpdatedAt > CreatedAt)
    private static CommentResponse MapToResponse(Comment c) =>
        new(c.Id, c.SeriesId, c.ChapterId, c.UserId, c.Username, c.Content, c.CreatedAt, c.UpdatedAt, c.UpdatedAt > c.CreatedAt);
}
