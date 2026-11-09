using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using JoyleeBook.SeriesService.Api.Authorization;
using JoyleeBook.SeriesService.Api.DTOs.Requests;
using JoyleeBook.SeriesService.Api.DTOs.Responses;
using JoyleeBook.SeriesService.Api.Services.Interfaces;

namespace JoyleeBook.SeriesService.Api.Controllers;

[Route("api/genres")]
public class GenresController : BaseApiController
{
    private readonly IGenreService _genreService;

    public GenresController(IGenreService genreService)
    {
        _genreService = genreService;
    }

    /// <summary>Lấy danh sách tất cả thể loại (chưa bị xóa).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<GenreResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await _genreService.GetAllAsync(cancellationToken);
        return HandleResult(result);
    }

    /// <summary>Lấy thông tin chi tiết thể loại theo Id.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(GenreResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _genreService.GetByIdAsync(id, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>Tạo mới thể loại (chỉ Admin).</summary>
    [HttpPost]
    [Authorize(Roles = SeriesAuthorization.AdminRole)]
    [ProducesResponseType(typeof(GenreResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult> Create([FromBody] CreateGenreRequest request, CancellationToken cancellationToken)
    {
        var result = await _genreService.CreateAsync(request, cancellationToken);
        return HandleCreatedResult(result, $"/api/genres/{result.Value?.Id}");
    }

    /// <summary>Cập nhật thể loại theo Id (chỉ Admin).</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = SeriesAuthorization.AdminRole)]
    [ProducesResponseType(typeof(GenreResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult> Update(Guid id, [FromBody] UpdateGenreRequest request, CancellationToken cancellationToken)
    {
        var result = await _genreService.UpdateAsync(id, request, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>Xóa mềm thể loại theo Id (chỉ Admin).</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = SeriesAuthorization.AdminRole)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await _genreService.DeleteAsync(id, cancellationToken);
        return HandleResult(result);
    }
}
