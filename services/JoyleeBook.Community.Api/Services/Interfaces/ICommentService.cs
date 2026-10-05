using JoyleeBook.Community.Api.Common;
using JoyleeBook.Community.Api.DTOs.Requests;
using JoyleeBook.Community.Api.DTOs.Responses;

namespace JoyleeBook.Community.Api.Services.Interfaces;

public interface ICommentService
{
    Task<Result<PagedResponse<CommentResponse>>> GetPageAsync(Guid? seriesId, Guid? chapterId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<Result<CommentResponse>> CreateAsync(CreateCommentRequest request, Guid userId, string username, CancellationToken cancellationToken = default);
    Task<Result<CommentResponse>> UpdateAsync(Guid commentId, UpdateCommentRequest request, Guid userId, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(Guid commentId, Guid userId, bool isModerator, CancellationToken cancellationToken = default);
}
