using JoyleeBook.Web.Shared.Clients.Interfaces;
using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Models.Comment;
using JoyleeBook.Web.Shared.Models.Report;
using JoyleeBook.Web.Shared.Http;
using Microsoft.AspNetCore.Http;

namespace JoyleeBook.Web.Shared.Clients;

public sealed class ReportClient(
    IApiClient apiClient,
    ISeriesClient seriesClient,
    IChapterClient chapterClient,
    IAppLocalizer text) : IReportClient
{
    // Frontend điều phối: đọc đối tượng từ Series/Chapters qua Gateway rồi gửi snapshot cho Community,
    // vì các API không gọi lẫn nhau. Community chỉ lưu những gì frontend gửi.
    public async Task<ApiResponse<ContentReportResponse>> SubmitAsync(ReportTargetType type, Guid targetId, string reason,
        CancellationToken cancellationToken = default)
    {
        var target = type == ReportTargetType.Series
            ? await ResolveSeriesAsync(targetId, cancellationToken)
            : await ResolveChapterAsync(targetId, cancellationToken);
        if (!target.IsSuccess || target.Data is not { } snapshot)
        {
            return ApiResponse<ContentReportResponse>.Fail(
                target.ErrorMessage ?? text["Report.VerificationUnavailable"], target.StatusCode);
        }

        return await apiClient.PostAsync<ContentReportResponse>(
            $"/api/reports/{(type == ReportTargetType.Series ? "series" : "chapters")}/{targetId}",
            new SubmitContentReportRequest(reason, snapshot.StoryId, snapshot.Title, snapshot.AuthorId),
            cancellationToken);
    }

    private async Task<ApiResponse<ReportTargetSnapshot>> ResolveSeriesAsync(Guid seriesId,
        CancellationToken cancellationToken)
    {
        var series = await seriesClient.GetByIdAsync(seriesId, cancellationToken);
        if (series.StatusCode == StatusCodes.Status404NotFound
            || series is { IsSuccess: true, Data: { IsPublish: false } or { IsDeleted: true } })
            return TargetMissing();
        if (!series.IsSuccess || series.Data is not { } data || data.Id != seriesId || data.AuthorId == Guid.Empty)
            return TargetUnavailable();
        return ApiResponse<ReportTargetSnapshot>.Success(new(data.Id, data.Title, data.AuthorId));
    }

    // Chương chỉ báo cáo được khi đã xuất bản và thuộc một tác phẩm đang công khai.
    private async Task<ApiResponse<ReportTargetSnapshot>> ResolveChapterAsync(Guid chapterId,
        CancellationToken cancellationToken)
    {
        var chapter = await chapterClient.GetChapterDetailByIdAsync(chapterId, cancellationToken);
        if (chapter.StatusCode == StatusCodes.Status404NotFound
            || chapter is { IsSuccess: true, Data.PublishedAt: null })
            return TargetMissing();
        if (!chapter.IsSuccess || chapter.Data is not { } data || data.Id != chapterId
            || data.SeriesId == Guid.Empty || data.AuthorId == Guid.Empty)
            return TargetUnavailable();

        var parent = await ResolveSeriesAsync(data.SeriesId, cancellationToken);
        return parent.IsSuccess
            ? ApiResponse<ReportTargetSnapshot>.Success(new(data.SeriesId, data.Title, data.AuthorId))
            : parent;
    }

    private ApiResponse<ReportTargetSnapshot> TargetMissing() =>
        ApiResponse<ReportTargetSnapshot>.Fail(text["Report.TargetMissing"], StatusCodes.Status404NotFound);

    private ApiResponse<ReportTargetSnapshot> TargetUnavailable() =>
        ApiResponse<ReportTargetSnapshot>.Fail(text["Report.VerificationUnavailable"], StatusCodes.Status503ServiceUnavailable);

    private sealed record ReportTargetSnapshot(Guid StoryId, string Title, Guid AuthorId);

    public Task<ApiResponse<PagedResponse<ContentReportResponse>>> GetContentAsync(ReportTargetType type,
        string? status, int page, CancellationToken cancellationToken = default) =>
        apiClient.GetAuthorizedAsync<PagedResponse<ContentReportResponse>>(
            $"/api/reports/content?targetType={type}&page={page}&pageSize=20{StatusQuery(status)}", cancellationToken);

    public Task<ApiResponse<PagedResponse<CommentReportResponse>>> GetCommentsAsync(string? status, int page,
        CancellationToken cancellationToken = default) =>
        apiClient.GetAuthorizedAsync<PagedResponse<CommentReportResponse>>(
            $"/api/reports/comments?page={page}&pageSize=20{StatusQuery(status)}", cancellationToken);

    public Task<ApiResponse<ContentReportResponse>> HandleContentAsync(Guid reportId,
        UpdateContentReportStatusRequest request, CancellationToken cancellationToken = default) =>
        apiClient.PutAsync<ContentReportResponse>($"/api/reports/content/{reportId}/status", request, cancellationToken);

    private static string StatusQuery(string? status) => string.IsNullOrEmpty(status)
        ? string.Empty : $"&status={Uri.EscapeDataString(status)}";
}
