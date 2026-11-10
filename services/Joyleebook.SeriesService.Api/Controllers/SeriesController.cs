using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Joyleebook.SeriesService.Api.Entities;
using JoyleeBook.SeriesService.Api.Authorization;
using JoyleeBook.SeriesService.Api.DTOs.Requests;
using JoyleeBook.SeriesService.Api.DTOs.Responses;
using JoyleeBook.SeriesService.Api.Services.Interfaces;

namespace JoyleeBook.SeriesService.Api.Controllers;

[Route("api/series")]
public class SeriesController : BaseApiController
{
    private readonly ISeriesService _seriesService;

    public SeriesController(ISeriesService seriesService)
    {
        _seriesService = seriesService;
    }

    /// <summary>Lấy danh sách tất cả Series (chưa bị xóa).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<SeriesResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await _seriesService.GetAllAsync(IsAdmin(), cancellationToken);
        return HandleResult(result);
    }

    /// <summary>Tìm kiếm truyện theo ngữ nghĩa ngôn ngữ tự nhiên (US-65).</summary>
    [HttpGet("semantic-search")]
    [ProducesResponseType(typeof(SemanticSearchResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult> SemanticSearch(
        [FromQuery] string? q,
        [FromQuery] int limit = 12,
        [FromQuery] Guid? genreId = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _seriesService.SemanticSearchAsync(q, limit, genreId, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>Thống kê Series cho Admin.</summary>
    [HttpGet("statistics")]
    [Authorize(Roles = SeriesAuthorization.AdminRole)]
    [ProducesResponseType(typeof(SeriesStatisticsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult> GetStatistics([FromQuery] string? period, CancellationToken cancellationToken)
    {
        var result = await _seriesService.GetStatisticsAsync(period, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>Lấy danh sách tất cả Series của một tác giả.</summary>
    [HttpGet("author/{authorId:guid}")]
    [HttpGet("~/api/authors/{authorId:guid}/series")]
    [Authorize(Policy = SeriesAuthorization.AuthoringPolicy)]
    [ProducesResponseType(typeof(IReadOnlyList<SeriesResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult> GetByAuthorId(Guid authorId, CancellationToken cancellationToken)
    {
        if (!CurrentUserMatches(authorId) && !IsAdmin())
        {
            return Forbid();
        }

        var result = await _seriesService.GetByAuthorIdAsync(authorId, CurrentViewer(), cancellationToken);
        return HandleResult(result);
    }

    /// <summary>Lấy chi tiết một Series theo Id.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(SeriesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        Guid? currentUserId = TryGetCurrentUserId(out var userId) ? userId : null;
        var result = await _seriesService.GetVisibleByIdAsync(id, currentUserId, IsAdmin(), cancellationToken);
        return HandleResult(result);
    }

    /// <summary>Gợi ý các bộ truyện tương tự dựa trên Vector DB hoặc thể loại phổ biến (US-64).</summary>
    [HttpGet("{id:guid}/similar")]
    [ProducesResponseType(typeof(SimilarSeriesListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetSimilar(
        Guid id,
        [FromQuery] int limit = 6,
        CancellationToken cancellationToken = default)
    {
        Guid? currentUserId = TryGetCurrentUserId(out var userId) ? userId : null;
        var result = await _seriesService.GetSimilarAsync(id, limit, currentUserId, IsAdmin(), cancellationToken);
        return HandleResult(result);
    }

    /// <summary>Tra cứu nhiều Series đã xuất bản theo Id (dùng cho service khác).</summary>
    [HttpGet("lookup")]
    [ProducesResponseType(typeof(IReadOnlyList<SeriesResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> GetPublishedByIds([FromQuery] Guid[] ids, CancellationToken cancellationToken)
    {
        var result = await _seriesService.GetPublishedByIdsAsync(ids, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>Lấy chi tiết một Series của tác giả (kiểm tra quyền sở hữu).</summary>
    [HttpGet("{id:guid}/author/{authorId:guid}")]
    [HttpGet("~/api/authors/{authorId:guid}/series/{id:guid}")]
    [Authorize(Policy = SeriesAuthorization.AuthoringPolicy)]
    [ProducesResponseType(typeof(SeriesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetMySeriesDetail(Guid id, Guid authorId, CancellationToken cancellationToken)
    {
        if (!CurrentUserMatches(authorId) && !IsAdmin())
        {
            return Forbid();
        }

        var result = await _seriesService.GetMySeriesDetailAsync(id, authorId, CurrentViewer(), cancellationToken);
        return HandleResult(result);
    }

    /// <summary>Tạo mới một Series (chỉ tác giả đã xác thực, hỗ trợ cả JSON và Multipart Form kèm ảnh).</summary>
    [HttpPost]
    [Authorize(Policy = SeriesAuthorization.AuthoringPolicy)]
    [Consumes("multipart/form-data", "application/json")]
    [ProducesResponseType(typeof(SeriesResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult> Create(CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        var request = await BindCreateRequestAsync(cancellationToken);
        if (request is null)
        {
            return BadRequest("Dữ liệu tạo tác phẩm không hợp lệ.");
        }

        var authorRequest = request with { AuthorId = currentUserId };
        var result = await _seriesService.CreateAsync(authorRequest, cancellationToken);
        return HandleCreatedResult(result, $"/api/series/{result.Value?.Id}");
    }

    /// <summary>Cập nhật thông tin Series theo Id (chỉ tác giả sở hữu, hỗ trợ cả JSON và Multipart Form kèm ảnh).</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = SeriesAuthorization.AuthoringPolicy)]
    [Consumes("multipart/form-data", "application/json")]
    [ProducesResponseType(typeof(SeriesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Update(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        var request = await BindUpdateRequestAsync(cancellationToken);
        if (request is null)
        {
            return BadRequest("Dữ liệu cập nhật tác phẩm không hợp lệ.");
        }

        var result = await _seriesService.UpdateAsync(id, request, currentUserId, IsAdmin(), cancellationToken);
        return HandleResult(result);
    }

    /// <summary>Xóa mềm (soft delete) một Series theo Id (chỉ tác giả sở hữu).</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = SeriesAuthorization.AuthoringPolicy)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        var result = await _seriesService.DeleteAsync(id, currentUserId, IsAdmin(), cancellationToken);
        return HandleResult(result);
    }

    private bool TryGetCurrentUserId(out Guid currentUserId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(userId, out currentUserId);
    }

    private bool CurrentUserMatches(Guid authorId)
    {
        return TryGetCurrentUserId(out var currentUserId) && currentUserId == authorId;
    }

    // Chỉ gọi sau [Authorize(Policy = AuthoringPolicy)] nên luôn có Id và role hợp lệ.
    private SeriesViewer CurrentViewer()
    {
        TryGetCurrentUserId(out var userId);
        return new SeriesViewer(userId, User.FindFirstValue(ClaimTypes.Role) ?? string.Empty);
    }

    private bool IsAdmin() => User.IsInRole(SeriesAuthorization.AdminRole);

    private async Task<CreateSeriesRequest?> BindCreateRequestAsync(CancellationToken cancellationToken)
    {
        if (Request.HasFormContentType)
        {
            var form = await Request.ReadFormAsync(cancellationToken);
            var title = form.TryGetValue("Title", out var titleVal) ? titleVal.ToString() : string.Empty;
            var desc = form.TryGetValue("Description", out var descVal) ? descVal.ToString() : null;
            var coverUrl = form.TryGetValue("CoverImageUrl", out var coverVal) ? coverVal.ToString() : null;
            var status = form.TryGetValue("Status", out var statusVal) && Enum.TryParse<StatusEnum>(statusVal.ToString(), true, out var parsedStatus)
                ? parsedStatus
                : StatusEnum.Ongoing;
            var isPublish = form.TryGetValue("IsPublish", out var isPublishVal) && bool.TryParse(isPublishVal.ToString(), out var pub) && pub;

            var genreIds = new List<Guid>();
            if (form.TryGetValue("GenreIds", out var genreVals))
            {
                foreach (var gStr in genreVals)
                {
                    if (Guid.TryParse(gStr, out var gid))
                    {
                        genreIds.Add(gid);
                    }
                }
            }

            var coverFile = form.Files.GetFile("CoverFile") ?? form.Files.GetFile("file") ?? form.Files.FirstOrDefault();

            return new CreateSeriesRequest(
                Guid.Empty,
                title,
                desc,
                coverUrl,
                status,
                isPublish,
                genreIds,
                coverFile);
        }

        return await Request.ReadFromJsonAsync<CreateSeriesRequest>(cancellationToken: cancellationToken);
    }

    private async Task<UpdateSeriesRequest?> BindUpdateRequestAsync(CancellationToken cancellationToken)
    {
        if (Request.HasFormContentType)
        {
            var form = await Request.ReadFormAsync(cancellationToken);
            var title = form.TryGetValue("Title", out var titleVal) ? titleVal.ToString() : string.Empty;
            var desc = form.TryGetValue("Description", out var descVal) ? descVal.ToString() : null;
            var coverUrl = form.TryGetValue("CoverImageUrl", out var coverVal) ? coverVal.ToString() : null;
            var status = form.TryGetValue("Status", out var statusVal) && Enum.TryParse<StatusEnum>(statusVal.ToString(), true, out var parsedStatus)
                ? parsedStatus
                : StatusEnum.Ongoing;
            var isPublish = form.TryGetValue("IsPublish", out var isPublishVal) && bool.TryParse(isPublishVal.ToString(), out var pub) && pub;

            var genreIds = new List<Guid>();
            if (form.TryGetValue("GenreIds", out var genreVals))
            {
                foreach (var gStr in genreVals)
                {
                    if (Guid.TryParse(gStr, out var gid))
                    {
                        genreIds.Add(gid);
                    }
                }
            }

            bool? isLocked = null;
            if (form.TryGetValue("IsLocked", out var lockedVal) && bool.TryParse(lockedVal.ToString(), out var locked))
            {
                isLocked = locked;
            }
            var lockedReason = form.TryGetValue("LockedReason", out var lrVal) ? lrVal.ToString() : null;

            var coverFile = form.Files.GetFile("CoverFile") ?? form.Files.GetFile("file") ?? form.Files.FirstOrDefault();

            return new UpdateSeriesRequest(
                title,
                desc,
                coverUrl,
                status,
                isPublish,
                genreIds,
                isLocked,
                lockedReason,
                coverFile);
        }

        return await Request.ReadFromJsonAsync<UpdateSeriesRequest>(cancellationToken: cancellationToken);
    }
}
