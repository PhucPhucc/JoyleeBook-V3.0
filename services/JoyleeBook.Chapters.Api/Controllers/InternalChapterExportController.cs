using JoyleeBook.Chapters.Api.DTOs.Requests;
using JoyleeBook.Chapters.Api.DTOs.Response;
using JoyleeBook.Chapters.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JoyleeBook.Chapters.Api.Controllers;

// Endpoint nội bộ cho Export API. Gateway không proxy prefix "internal/", nên chỉ gọi được trong mạng dịch vụ.
// Chỉ trả chương đã xuất bản (dữ liệu vốn đã public qua GET api/chapters/{id}); không mở thêm bề mặt dữ liệu.
[Route("internal/chapters")]
[AllowAnonymous]
public sealed class InternalChapterExportController : BaseApiController
{
    private readonly IChapterService _chapterService;

    public InternalChapterExportController(IChapterService chapterService)
    {
        _chapterService = chapterService;
    }

    [HttpPost("export-content")]
    [ProducesResponseType(typeof(ExportContentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ExportContentResponse>> GetExportContent(
        [FromBody] ExportContentRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _chapterService.GetExportContentAsync(request, cancellationToken);
        return HandleResult(result);
    }
}
