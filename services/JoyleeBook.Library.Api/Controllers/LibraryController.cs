using System.Security.Claims;
using JoyleeBook.Library.Api.DTOs.Request;
using JoyleeBook.Library.Api.DTOs.Response;
using JoyleeBook.Library.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JoyleeBook.Library.Api.Controllers;

[Route("api/library")]
public class LibraryController : BaseApiController
{
    private readonly ILibraryService _libraryService;

    public LibraryController(ILibraryService libraryService)
    {
        _libraryService = libraryService;
    }

    /// <summary>Lấy tiến độ đọc của một bộ truyện cụ thể của người dùng hiện tại.</summary>
    [HttpGet("progress")]
    [Authorize]
    [ProducesResponseType(typeof(ReadingProgressResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetProgress([FromQuery] Guid seriesId, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _libraryService.GetProgressAsync(userId, seriesId, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>Lưu hoặc cập nhật tiến độ đọc truyện.</summary>
    [HttpPut("progress")]
    [Authorize]
    [ProducesResponseType(typeof(ReadingProgressResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult> UpsertProgress([FromBody] UpsertReadingProgressRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _libraryService.UpsertProgressAsync(userId, request, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>Lấy toàn bộ lịch sử đọc truyện của người dùng hiện tại.</summary>
    [HttpGet("history")]
    [Authorize]
    [ProducesResponseType(typeof(IReadOnlyList<ReadingProgressResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult> GetHistory(CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _libraryService.GetHistoryAsync(userId, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>Lấy các chapter đã hoàn thành của một series.</summary>
    [HttpGet("completed-chapters")]
    [Authorize]
    [ProducesResponseType(typeof(IReadOnlyList<CompletedChapterResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult> GetCompletedChapters(
        [FromQuery] Guid seriesId,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _libraryService.GetCompletedChaptersAsync(userId, seriesId, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>Thống kê hoạt động đọc của người dùng hiện tại.</summary>
    /// <param name="days">Số ngày gần nhất cho biểu đồ hoạt động (7–365).</param>
    /// <param name="utcOffsetMinutes">Số phút lệch so với UTC của người dùng (Việt Nam = 420).</param>
    [HttpGet("stats")]
    [Authorize]
    [ProducesResponseType(typeof(ReadingStatisticsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult> GetStatistics(
        [FromQuery] int days = 30,
        [FromQuery] int utcOffsetMinutes = 0,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _libraryService.GetStatisticsAsync(userId, days, utcOffsetMinutes, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>Thống kê hoạt động đọc toàn hệ thống cho Admin.</summary>
    [HttpGet("statistics")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(SystemReadingStatisticsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult> GetSystemStatistics(
        [FromQuery] string? period,
        CancellationToken cancellationToken = default)
    {
        var result = await _libraryService.GetSystemStatisticsAsync(period, cancellationToken);
        return HandleResult(result);
    }

    private bool TryGetCurrentUserId(out Guid currentUserId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(userId, out currentUserId);
    }
}
