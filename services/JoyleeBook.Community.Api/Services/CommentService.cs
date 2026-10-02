using JoyleeBook.Community.Api.Common;
using JoyleeBook.Community.Api.DTOs.Requests;
using JoyleeBook.Community.Api.DTOs.Responses;
using JoyleeBook.Community.Api.Entities;
using JoyleeBook.Community.Api.Repositories.Interfaces;
using JoyleeBook.Community.Api.Services.Interfaces;

namespace JoyleeBook.Community.Api.Services;

public class CommentService(ICommentRepository commentRepository) : ICommentService
{
    private const int MaxContentLength = 1000;
    private const int MaxPageSize = 50;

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

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var (items, totalCount) = await commentRepository.GetPageAsync(
            seriesId == Guid.Empty ? null : seriesId,
            chapterId == Guid.Empty ? null : chapterId,
            page,
            pageSize,
            cancellationToken);
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        return Result<PagedResponse<CommentResponse>>.Success(
            new PagedResponse<CommentResponse>(items.Select(MapToResponse).ToList(), page, pageSize, totalCount, totalPages));
    }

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

        await commentRepository.AddAsync(comment, cancellationToken);
        await commentRepository.SaveChangesAsync(cancellationToken);

        return Result<CommentResponse>.Success(MapToResponse(comment));
    }

    public async Task<Result<CommentResponse>> UpdateAsync(
        Guid commentId,
        UpdateCommentRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var comment = await commentRepository.GetByIdAsync(commentId, cancellationToken);
        if (comment is null)
        {
            return Result<CommentResponse>.Failure(
                Error.NotFound("Comment.NotFound", "Không tìm thấy bình luận."));
        }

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

        commentRepository.Update(comment);
        await commentRepository.SaveChangesAsync(cancellationToken);

        return Result<CommentResponse>.Success(MapToResponse(comment));
    }

    public async Task<Result> DeleteAsync(
        Guid commentId,
        Guid userId,
        bool isModerator,
        CancellationToken cancellationToken = default)
    {
        var comment = await commentRepository.GetByIdAsync(commentId, cancellationToken);
        if (comment is null)
        {
            return Result.Failure(
                Error.NotFound("Comment.NotFound", "Không tìm thấy bình luận."));
        }

        if (comment.UserId != userId && !isModerator)
        {
            return Result.Failure(
                Error.Forbidden("Comment.Forbidden", "Bạn chỉ có thể xóa bình luận của chính mình."));
        }

        commentRepository.Delete(comment);
        await commentRepository.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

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

    private static CommentResponse MapToResponse(Comment c) =>
        new(c.Id, c.SeriesId, c.ChapterId, c.UserId, c.Username, c.Content, c.CreatedAt, c.UpdatedAt, c.UpdatedAt > c.CreatedAt);
}
