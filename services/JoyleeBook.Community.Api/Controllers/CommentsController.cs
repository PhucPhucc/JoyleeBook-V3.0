using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using JoyleeBook.Community.Api.DTOs.Requests;
using JoyleeBook.Community.Api.DTOs.Responses;
using JoyleeBook.Community.Api.Services.Interfaces;

namespace JoyleeBook.Community.Api.Controllers;

// API bình luận: /api/comments. Controller chỉ lấy user hiện tại rồi gọi Service
[Route("api/comments")]
public class CommentsController : BaseApiController
{
    private readonly ICommentService _commentService;
    private readonly ICommentReportService _reportService;

    public CommentsController(
        ICommentService commentService,
        ICommentReportService reportService)
    {
        _commentService = commentService;
        _reportService = reportService;
    }

    // Các role được xóa bình luận của người khác
    private static readonly string[] ModeratorRoles = ["Admin", "Censor"];

    // US-40 công khai: GET /api/comments?seriesId=... hoặc ?chapterId=...
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<CommentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> GetComments(
        [FromQuery] Guid? seriesId,
        [FromQuery] Guid? chapterId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var result = await _commentService.GetPageAsync(seriesId, chapterId, page, pageSize, cancellationToken);
        return HandleResult(result);
    }

    // US-37 cần đăng nhập: tạo bình luận
    [HttpPost]
    [Authorize]
    [ProducesResponseType(typeof(CommentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult> Create([FromBody] CreateCommentRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        // Tên người viết lấy từ header X-User-Name do Gateway gửi
        var username = User.FindFirstValue(ClaimTypes.Name) ?? string.Empty;
        var result = await _commentService.CreateAsync(request, userId, username, cancellationToken);
        return HandleResult(result);
    }

    // US-38 cần đăng nhập: sửa bình luận của mình
    [HttpPut("{commentId:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(CommentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Update(
        Guid commentId,
        [FromBody] UpdateCommentRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _commentService.UpdateAsync(commentId, request, userId, cancellationToken);
        return HandleResult(result);
    }

    // US-39 cần đăng nhập: xóa bình luận
    [HttpDelete("{commentId:guid}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Delete(Guid commentId, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        // Kiểm tra user có phải Admin/Censor không
        var isModerator = ModeratorRoles.Any(User.IsInRole);
        var result = await _commentService.DeleteAsync(commentId, userId, isModerator, cancellationToken);
        return HandleResult(result);
    }

    // US-41 cần đăng nhập: báo cáo bình luận vi phạm
    [HttpPost("{commentId:guid}/reports")]
    [Authorize]
    [ProducesResponseType(typeof(CommentReportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult> Report(
        Guid commentId,
        [FromBody] ReportCommentRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _reportService.ReportAsync(commentId, request, userId, cancellationToken);
        return HandleResult(result);
    }
}
