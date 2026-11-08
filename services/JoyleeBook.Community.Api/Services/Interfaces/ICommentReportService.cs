using JoyleeBook.Community.Api.Common;
using JoyleeBook.Community.Api.DTOs.Requests;
using JoyleeBook.Community.Api.DTOs.Responses;
using JoyleeBook.Community.Api.Entities;

namespace JoyleeBook.Community.Api.Services.Interfaces;

public interface ICommentReportService
{
    Task<Result<CommentReportResponse>> ReportAsync(Guid commentId, ReportCommentRequest request, Guid reporterUserId, CancellationToken cancellationToken = default);
    Task<Result<CommentReportResponse>> HandleAsync(Guid reportId, UpdateCommentReportStatusRequest request, Guid moderatorId, CancellationToken cancellationToken = default);
    Task<Result<PagedResponse<CommentReportResponse>>> GetReportsAsync(CommentReportStatus? status, int page, int pageSize, CancellationToken cancellationToken = default);
}
