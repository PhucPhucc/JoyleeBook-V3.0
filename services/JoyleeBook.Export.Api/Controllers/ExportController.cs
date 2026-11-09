using JoyleeBook.Export.Api.DTOs.Requests;
using JoyleeBook.Export.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JoyleeBook.Export.Api.Controllers;

[Route("api/export")]
[Authorize]
public sealed class ExportController : BaseApiController
{
    private readonly ISeriesExportService _exportService;

    public ExportController(ISeriesExportService exportService)
    {
        _exportService = exportService;
    }

    /// <summary>Xuất một bộ truyện đã xuất bản ra PDF hoặc EPUB; chọn chương hoặc để trống để lấy tất cả.</summary>
    [HttpPost("series/{seriesId:guid}")]
    [Produces("application/pdf", "application/epub+zip", "application/problem+json")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult> ExportSeries(
        Guid seriesId,
        [FromBody] ExportSeriesRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _exportService.ExportAsync(seriesId, request, cancellationToken);
        if (result.IsFailure)
        {
            return HandleError(result.Error);
        }

        var file = result.Value!;
        return File(file.Content, file.ContentType, file.FileName);
    }
}
