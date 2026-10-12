using JoyleeBook.Web.Interfaces;
using JoyleeBook.Web.Models.Common;
using JoyleeBook.Web.Models.Comment;
using JoyleeBook.Web.Models.Report;
using JoyleeBook.Web.Services.Common;

namespace JoyleeBook.Web.Services;

public sealed class ReportService(IApiClient apiClient) : IReportService
{
    public Task<ApiResponse<ContentReportResponse>> SubmitAsync(ReportTargetType type, Guid targetId, string reason,
        CancellationToken cancellationToken = default) =>
        apiClient.PostAsync<ContentReportResponse>(
            $"/api/reports/{(type == ReportTargetType.Series ? "series" : "chapters")}/{targetId}",
            new { reason }, cancellationToken);

    public Task<ApiResponse<PagedResponse<ContentReportResponse>>> GetContentAsync(ReportTargetType type,
        string? status, int page, CancellationToken cancellationToken = default) =>
        apiClient.GetAuthorizedAsync<PagedResponse<ContentReportResponse>>(
            $"/api/reports/content?targetType={type}&page={page}&pageSize=20{StatusQuery(status)}", cancellationToken);

    public Task<ApiResponse<PagedResponse<CommentReportResponse>>> GetCommentsAsync(string? status, int page,
        CancellationToken cancellationToken = default) =>
        apiClient.GetAuthorizedAsync<PagedResponse<CommentReportResponse>>(
            $"/api/reports/comments?page={page}&pageSize=20{StatusQuery(status)}", cancellationToken);

    private static string StatusQuery(string? status) => string.IsNullOrEmpty(status)
        ? string.Empty : $"&status={Uri.EscapeDataString(status)}";
}
