using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
        var result = await _seriesService.GetAllAsync(cancellationToken);
        return HandleResult(result);
    }

    /// <summary>Lấy danh sách tất cả Series của một tác giả.</summary>
    [HttpGet("author/{authorId:guid}")]
    [HttpGet("~/api/authors/{authorId:guid}/series")]
    [Authorize]
    [ProducesResponseType(typeof(IReadOnlyList<SeriesResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetByAuthorId(Guid authorId, CancellationToken cancellationToken)
    {
        if (!CurrentUserMatches(authorId))
        {
            return Forbid();
        }

        var result = await _seriesService.GetByAuthorIdAsync(authorId, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>Lấy chi tiết một Series theo Id.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(SeriesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _seriesService.GetByIdAsync(id, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>Lấy chi tiết một Series của tác giả (kiểm tra quyền sở hữu).</summary>
    [HttpGet("{id:guid}/author/{authorId:guid}")]
    [HttpGet("~/api/authors/{authorId:guid}/series/{id:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(SeriesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetMySeriesDetail(Guid id, Guid authorId, CancellationToken cancellationToken)
    {
        if (!CurrentUserMatches(authorId))
        {
            return Forbid();
        }

        var result = await _seriesService.GetMySeriesDetailAsync(id, authorId, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>Tạo mới một Series.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(SeriesResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> Create([FromBody] CreateSeriesRequest request, CancellationToken cancellationToken)
    {
        var result = await _seriesService.CreateAsync(request, cancellationToken);
        return HandleCreatedResult(result, $"/api/series/{result.Value?.Id}");
    }

    /// <summary>Cập nhật thông tin Series theo Id.</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(SeriesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Update(Guid id, [FromBody] UpdateSeriesRequest request, CancellationToken cancellationToken)
    {
        var result = await _seriesService.UpdateAsync(id, request, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>Xóa mềm (soft delete) một Series theo Id.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await _seriesService.DeleteAsync(id, cancellationToken);
        return HandleResult(result);
    }

    private bool CurrentUserMatches(Guid authorId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        return Guid.TryParse(userId, out var currentUserId) && currentUserId == authorId;
    }
}
