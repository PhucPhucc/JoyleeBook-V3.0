using JoyleeBook.Web.Shared.Clients.Interfaces;
using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Models.Comment;
using JoyleeBook.Web.Shared.Models.Report;
using JoyleeBook.Web.Shared.Http;
using Microsoft.AspNetCore.Http;

namespace JoyleeBook.Web.Shared.Clients;

public sealed class ReportClient : IReportClient
{
    private readonly IApiClient _apiClient;
    private readonly IAppLocalizer _text;

    public ReportClient(IApiClient apiClient, IAppLocalizer text)
    {
        _apiClient = apiClient;
        _text = text;
    }

    // Community tự xác minh đối tượng với Series/Chapters và lưu snapshot; frontend chỉ gửi lý do.
    public async Task<ApiResponse<ContentReportResponse>> SubmitAsync(ReportTargetType type, Guid targetId, string reason,
        CancellationToken cancellationToken = default)
    {
        var response = await _apiClient.PostAsync<ContentReportResponse>(
            $"/api/reports/{(type == ReportTargetType.Series ? "series" : "chapters")}/{targetId}",
            new SubmitContentReportRequest(reason),
            cancellationToken);

        return response.StatusCode switch
        {
            StatusCodes.Status404NotFound => ApiResponse<ContentReportResponse>.Fail(
                _text["Report.TargetMissing"], response.StatusCode),
            StatusCodes.Status503ServiceUnavailable => ApiResponse<ContentReportResponse>.Fail(
                _text["Report.VerificationUnavailable"], response.StatusCode),
            _ => response
        };
    }

    public Task<ApiResponse<PagedResponse<ContentReportResponse>>> GetContentAsync(ReportTargetType type,
        string? status, int page, CancellationToken cancellationToken = default) =>
        _apiClient.GetAuthorizedAsync<PagedResponse<ContentReportResponse>>(
            $"/api/reports/content?targetType={type}&page={page}&pageSize=20{StatusQuery(status)}", cancellationToken);

    public Task<ApiResponse<PagedResponse<CommentReportResponse>>> GetCommentsAsync(string? status, int page,
        CancellationToken cancellationToken = default) =>
        _apiClient.GetAuthorizedAsync<PagedResponse<CommentReportResponse>>(
            $"/api/reports/comments?page={page}&pageSize=20{StatusQuery(status)}", cancellationToken);

    public Task<ApiResponse<ContentReportResponse>> HandleContentAsync(Guid reportId,
        UpdateContentReportStatusRequest request, CancellationToken cancellationToken = default) =>
        _apiClient.PutAsync<ContentReportResponse>($"/api/reports/content/{reportId}/status", request, cancellationToken);

    public Task<ApiResponse<CommentReportResponse>> HandleCommentAsync(Guid reportId,
        UpdateCommentReportStatusRequest request, CancellationToken cancellationToken = default) =>
        _apiClient.PutAsync<CommentReportResponse>($"/api/reports/comments/{reportId}/status", request, cancellationToken);

    private static string StatusQuery(string? status) => string.IsNullOrEmpty(status)
        ? string.Empty : $"&status={Uri.EscapeDataString(status)}";
}
