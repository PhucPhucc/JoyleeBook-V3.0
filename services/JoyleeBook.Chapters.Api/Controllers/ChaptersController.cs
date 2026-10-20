using System.Security.Claims;
using JoyleeBook.Chapters.Api.DTOs.Requests;
using JoyleeBook.Chapters.Api.DTOs.Response;
using JoyleeBook.Chapters.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JoyleeBook.Chapters.Api.Controllers;

[Route("api/chapters")]
public sealed class ChaptersController(IChapterService chapterService) : BaseApiController
{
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

        var result = await chapterService.GetPageBySeriesAsync(
            seriesId, userId, search, sortDescending, page, pageSize, cancellationToken);

        return HandleResult(result);
    }

    [HttpGet("{chapterId:guid}")]
    public async Task<ActionResult<ChapterDetailResponse>> GetById(Guid chapterId, CancellationToken cancellationToken = default)
    {
        Guid? userId = TryGetCurrentUserId(out var id) ? id : null;
        var result = await chapterService.GetChapterDetailByIdAsync(chapterId, userId, cancellationToken);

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
        var result = await chapterService.GetAuthorChapterDetailAsync(chapterId, currentUserId, isAdmin, cancellationToken);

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

        var result = await chapterService.CreateAsync(request, currentUserId, cancellationToken);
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

        var result = await chapterService.UpdateAsync(chapterId, request, currentUserId, cancellationToken);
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

        var result = await chapterService.ReorderAsync(request, currentUserId, cancellationToken);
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

        var result = await chapterService.DeleteAsync(chapterId, currentUserId, cancellationToken);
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
        var result = await chapterService.PublishAsync(chapterId, currentUserId, cancellationToken);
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
        var result = await chapterService.UnpublishAsync(chapterId, currentUserId, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("{chapterId:guid}/approve")]
    [Authorize(Roles = ModeratorRoles)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Approve(Guid chapterId, CancellationToken cancellationToken)
    {
        var result = await chapterService.ApproveAsync(chapterId, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("{chapterId:guid}/reject")]
    [Authorize(Roles = ModeratorRoles)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Reject(Guid chapterId, CancellationToken cancellationToken)
    {
        var result = await chapterService.RejectAsync(chapterId, cancellationToken);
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
        if (!TryGetCurrentUserId(out var currentUserId)) return Unauthorized();
        var isModerator = User.IsInRole("Admin") || User.IsInRole("Censor");
        var result = await chapterService.LockAsync(chapterId, currentUserId, isModerator, cancellationToken);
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
        if (!TryGetCurrentUserId(out var currentUserId)) return Unauthorized();
        var isModerator = User.IsInRole("Admin") || User.IsInRole("Censor");
        var result = await chapterService.UnlockAsync(chapterId, currentUserId, isModerator, cancellationToken);
        return HandleResult(result);
    }

    private bool TryGetCurrentUserId(out Guid currentUserId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(userId, out currentUserId);
    }
}
