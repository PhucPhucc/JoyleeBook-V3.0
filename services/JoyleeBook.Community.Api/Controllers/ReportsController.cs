using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using JoyleeBook.Community.Api.DTOs.Responses;
using JoyleeBook.Community.Api.Entities;
using JoyleeBook.Community.Api.Services.Interfaces;

namespace JoyleeBook.Community.Api.Controllers;

// API cho kiểm duyệt viên: /api/reports (Gateway route reports => Community)
[Route("api/reports")]
public class ReportsController(ICommentReportService reportService) : BaseApiController
{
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
        var result = await reportService.GetReportsAsync(status, page, pageSize, cancellationToken);
        return HandleResult(result);
    }
}
