using JoyleeBook.Web.Shared.Models.Comment;
using JoyleeBook.Web.Shared.Models.Common;

namespace JoyleeBook.Web.Shared.Clients.Interfaces;

public interface ICommentClient
{
    Task<ApiResponse<PagedResponse<CommentResponse>>> GetBySeriesAsync(Guid seriesId, int page = 1, int pageSize = 10, CancellationToken cancellationToken = default);
    Task<ApiResponse<PagedResponse<CommentResponse>>> GetByChapterAsync(Guid chapterId, int page = 1, int pageSize = 10, CancellationToken cancellationToken = default);
    Task<ApiResponse<CommentResponse>> CreateAsync(Guid seriesId, Guid chapterId, string content, CancellationToken cancellationToken = default);
    Task<ApiResponse<CommentResponse>> UpdateAsync(Guid commentId, string content, CancellationToken cancellationToken = default);
    Task<ApiResponse<bool>> DeleteAsync(Guid commentId, CancellationToken cancellationToken = default);
    Task<ApiResponse<CommentReportResponse>> ReportAsync(Guid commentId, string reason, CancellationToken cancellationToken = default);
}
