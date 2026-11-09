using System.Security.Claims;
using JoyleeBook.Chapters.Api.DTOs.Requests;
using JoyleeBook.Chapters.Api.DTOs.Response;
using JoyleeBook.Chapters.Api.Entities;
using JoyleeBook.Chapters.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JoyleeBook.Chapters.Api.Controllers;

[Route("api/chapters")]
public sealed class ChaptersController : BaseApiController
{
    private readonly IChapterService _chapterService;

    public ChaptersController(IChapterService chapterService)
    {
        _chapterService = chapterService;
    }

    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 100;
    // Chỉ kiểm duyệt viên và quản trị viên được duyệt hoặc từ chối chương chờ xuất bản.
    private const string ModeratorRoles = "Admin,Censor";

    [HttpGet]
    public async Task<ActionResult<PagedResponse<ChapterSummaryResponse>>> GetBySeries(
        [FromQuery] Guid seriesId,
        [FromQuery] string? search = null,
        [FromQuery] bool sortDescending = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        if (page < 1)
        {
            page = 1;
        }

        if (pageSize is < 1 or > MaxPageSize)
        {
            pageSize = DefaultPageSize;
        }

        Guid? userId = TryGetCurrentUserId(out var id) ? id : null;
        var isAdmin = User.IsInRole("Admin");

        var result = await _chapterService.GetPageBySeriesAsync(
            seriesId, userId, isAdmin, search, sortDescending, page, pageSize, cancellationToken);

        return HandleResult(result);
    }

    [HttpGet("series-stats")]
    [ProducesResponseType(typeof(IReadOnlyList<SeriesChapterStatsResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<SeriesChapterStatsResponse>>> GetSeriesStats(
        [FromQuery] Guid[] seriesIds,
        CancellationToken cancellationToken = default)
    {
        Guid? userId = TryGetCurrentUserId(out var id) ? id : null;
        var result = await _chapterService.GetSeriesStatsAsync(seriesIds, userId, cancellationToken);

        return HandleResult(result);
    }

    [HttpGet("{chapterId:guid}")]
    public async Task<ActionResult<ChapterDetailResponse>> GetById(Guid chapterId, CancellationToken cancellationToken = default)
    {
        Guid? userId = TryGetCurrentUserId(out var id) ? id : null;
        var result = await _chapterService.GetChapterDetailByIdAsync(chapterId, userId, cancellationToken);

        return HandleResult(result);
    }

    [HttpGet("statistics")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ChapterStatisticsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ChapterStatisticsResponse>> GetStatistics(
        [FromQuery] string? period,
        CancellationToken cancellationToken = default)
    {
        var result = await _chapterService.GetStatisticsAsync(period, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("{chapterId:guid}/author")]
    [Authorize]
    [ProducesResponseType(typeof(ChapterDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ChapterDetailResponse>> GetAuthorDetail(Guid chapterId, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        var isAdmin = User.IsInRole("Admin");
        var result = await _chapterService.GetAuthorChapterDetailAsync(chapterId, currentUserId, isAdmin, cancellationToken);

        return HandleResult(result);
    }

    [HttpPost]
    [Authorize]
    [ProducesResponseType(typeof(ChapterSummaryResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult> Create([FromBody] CreateChapterRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        var result = await _chapterService.CreateAsync(request, currentUserId, cancellationToken);
        return HandleCreatedResult(result, $"/api/chapters/{result.Value?.Id}");
    }

    [HttpPut("{chapterId:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(ChapterDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ChapterDetailResponse>> Update(
        Guid chapterId, [FromBody] UpdateChapterRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        var result = await _chapterService.UpdateAsync(chapterId, request, currentUserId, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("reorder")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Reorder(
        [FromBody] ReorderChaptersRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        var result = await _chapterService.ReorderAsync(request, currentUserId, cancellationToken);
        return HandleResult(result);
    }

    [HttpDelete("{chapterId:guid}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Delete(Guid chapterId, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        var isAdmin = User.IsInRole("Admin");
        var result = await _chapterService.DeleteAsync(chapterId, currentUserId, isAdmin, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("{chapterId:guid}/publish")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Publish(Guid chapterId, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId)) return Unauthorized();
        var isAdminPub = User.IsInRole("Admin");
        var result = await _chapterService.PublishAsync(chapterId, currentUserId, isAdminPub, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("{chapterId:guid}/unpublish")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Unpublish(Guid chapterId, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId)) return Unauthorized();
        var isAdminUnp = User.IsInRole("Admin");
        var result = await _chapterService.UnpublishAsync(chapterId, currentUserId, isAdminUnp, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("moderation")]
    [Authorize(Roles = ModeratorRoles)]
    [ProducesResponseType(typeof(PagedResponse<ChapterSummaryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResponse<ChapterSummaryResponse>>> GetModerationChapters(
        [FromQuery] ChapterStatus? status,
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var result = await _chapterService.GetModerationChaptersPageAsync(status, search, page, pageSize, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("{chapterId:guid}/moderation")]
    [Authorize(Roles = ModeratorRoles)]
    [ProducesResponseType(typeof(ChapterDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ChapterDetailResponse>> GetModerationChapterDetail(
        Guid chapterId, CancellationToken cancellationToken = default)
    {
        var result = await _chapterService.GetModerationChapterDetailAsync(chapterId, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("{chapterId:guid}/approve")]
    [Authorize(Roles = ModeratorRoles)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult> Approve(Guid chapterId, CancellationToken cancellationToken)
    {
        Guid? reviewerId = TryGetCurrentUserId(out var id) ? id : null;
        var result = await _chapterService.ApproveAsync(chapterId, reviewerId ?? Guid.Empty, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("{chapterId:guid}/reject")]
    [Authorize(Roles = ModeratorRoles)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult> Reject(
        Guid chapterId, [FromBody] RejectChapterRequest request, CancellationToken cancellationToken)
    {
        Guid? reviewerId = TryGetCurrentUserId(out var id) ? id : null;
        var result = await _chapterService.RejectAsync(chapterId, reviewerId ?? Guid.Empty, request, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("{chapterId:guid}/lock")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Lock(Guid chapterId, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        var isModerator = User.IsInRole("Admin") || User.IsInRole("Censor");
        var result = await _chapterService.LockAsync(chapterId, currentUserId, isModerator, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("{chapterId:guid}/unlock")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Unlock(Guid chapterId, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        var isModerator = User.IsInRole("Admin") || User.IsInRole("Censor");
        var result = await _chapterService.UnlockAsync(chapterId, currentUserId, isModerator, cancellationToken);
        return HandleResult(result);
    }

    private bool TryGetCurrentUserId(out Guid currentUserId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(userId, out currentUserId);
    }
}
