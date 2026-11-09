using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using JoyleeBook.Community.Api.DTOs.Responses;
using JoyleeBook.Community.Api.DTOs.Requests;
using JoyleeBook.Community.Api.Entities;
using JoyleeBook.Community.Api.Services.Interfaces;

namespace JoyleeBook.Community.Api.Controllers;

// API cho kiểm duyệt viên: /api/reports (Gateway route reports => Community)
[Route("api/reports")]
public class ReportsController : BaseApiController
{
    private readonly ICommentReportService _reportService;
    private readonly IContentReportService _contentReports;

    public ReportsController(
        ICommentReportService reportService,
        IContentReportService contentReports)
    {
        _reportService = reportService;
        _contentReports = contentReports;
    }
    [HttpPost("series/{seriesId:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(ContentReportResponse), StatusCodes.Status201Created)]
    public Task<ActionResult> ReportSeries(Guid seriesId, ReportContentRequest request, CancellationToken cancellationToken) =>
        CreateAsync(ReportTargetType.Series, seriesId, request, cancellationToken);

    [HttpPost("chapters/{chapterId:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(ContentReportResponse), StatusCodes.Status201Created)]
    public Task<ActionResult> ReportChapter(Guid chapterId, ReportContentRequest request, CancellationToken cancellationToken) =>
        CreateAsync(ReportTargetType.Chapter, chapterId, request, cancellationToken);

    [HttpGet("content")]
    [Authorize(Roles = "Admin,Censor")]
    [ProducesResponseType(typeof(PagedResponse<ContentReportResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetContentReports([FromQuery] ReportTargetType? targetType,
        [FromQuery] ContentReportStatus? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        HandleResult(await _contentReports.GetPageAsync(targetType, status, page, pageSize, cancellationToken));

    // Admin/Censor đánh dấu báo cáo tác phẩm/chương là Resolved hoặc Dismissed, kèm ghi chú tùy chọn.
    [HttpPut("content/{id:guid}/status")]
    [Authorize(Roles = "Admin,Censor")]
    [ProducesResponseType(typeof(ContentReportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult> HandleContentReport(Guid id, UpdateContentReportStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var moderatorId)) return Unauthorized();
        return HandleResult(await _contentReports.HandleAsync(id, request, moderatorId, cancellationToken));
    }

    private async Task<ActionResult> CreateAsync(ReportTargetType type, Guid id,
        ReportContentRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId)) return Unauthorized();
        var result = await _contentReports.ReportAsync(type, id, request, userId, cancellationToken);
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.Value) : HandleResult(result);
    }

    // Admin/Censor đánh dấu báo cáo bình luận là Resolved (ẩn bình luận) hoặc Dismissed, kèm ghi chú tùy chọn.
    [HttpPut("comments/{id:guid}/status")]
    [Authorize(Roles = "Admin,Censor")]
    [ProducesResponseType(typeof(CommentReportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult> HandleCommentReport(Guid id, UpdateCommentReportStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var moderatorId)) return Unauthorized();
        return HandleResult(await _reportService.HandleAsync(id, request, moderatorId, cancellationToken));
    }

    // Chỉ Admin/Censor: danh sách báo cáo bình luận, ?status=Pending để lọc
    [HttpGet("comments")]
    [Authorize(Roles = "Admin,Censor")]
    [ProducesResponseType(typeof(PagedResponse<CommentReportResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult> GetCommentReports(
        [FromQuery] CommentReportStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _reportService.GetReportsAsync(status, page, pageSize, cancellationToken);
        return HandleResult(result);
    }
}
