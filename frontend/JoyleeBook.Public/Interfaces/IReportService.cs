using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Models.Comment;
using JoyleeBook.Web.Shared.Models.Report;

namespace JoyleeBook.Public.Interfaces;

public interface IReportService
{
    Task<ApiResponse<ContentReportResponse>> SubmitAsync(ReportTargetType type, Guid targetId, string reason,
        CancellationToken cancellationToken = default);
    Task<ApiResponse<PagedResponse<ContentReportResponse>>> GetContentAsync(ReportTargetType type,
        string? status, int page, CancellationToken cancellationToken = default);
    Task<ApiResponse<PagedResponse<CommentReportResponse>>> GetCommentsAsync(string? status, int page,
        CancellationToken cancellationToken = default);
    Task<ApiResponse<ContentReportResponse>> HandleContentAsync(Guid reportId, UpdateContentReportStatusRequest request,
        CancellationToken cancellationToken = default);
}
