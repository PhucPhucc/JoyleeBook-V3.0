using JoyleeBook.Community.Api.Common;
using JoyleeBook.Community.Api.DTOs.Requests;
using JoyleeBook.Community.Api.DTOs.Responses;
using JoyleeBook.Community.Api.Entities;

namespace JoyleeBook.Community.Api.Services.Interfaces;

public interface IContentReportService
{
    Task<Result<ContentReportResponse>> ReportAsync(ReportTargetType type, Guid targetId,
        ReportContentRequest request, Guid reporterId, CancellationToken cancellationToken = default);
    Task<Result<PagedResponse<ContentReportResponse>>> GetPageAsync(ReportTargetType? type,
        ContentReportStatus? status, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<Result<ContentReportResponse>> HandleAsync(Guid reportId, UpdateContentReportStatusRequest request,
        Guid moderatorId, CancellationToken cancellationToken = default);
    Task<int> DeletePendingForChapterAsync(Guid chapterId, CancellationToken cancellationToken = default);
    Task<int> DeletePendingForStoryAsync(Guid storyId, CancellationToken cancellationToken = default);
}
