using JoyleeBook.Chapters.Api.DTOs.Response;
using JoyleeBook.Chapters.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace JoyleeBook.Chapters.Api.Controllers;

[Route("api/chapters")]
public sealed class ChaptersController(IChapterService chapterService) : BaseApiController
{
    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 100;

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

        var result = await chapterService.GetPublishedPageBySeriesAsync(
            seriesId, search, sortDescending, page, pageSize, cancellationToken);

        return HandleResult(result);
    }

    [HttpGet("{chapterId:guid}")]
    public async Task<ActionResult<ChapterDetailResponse>> GetById(Guid chapterId, CancellationToken cancellationToken = default)
    {
        var result = await chapterService.GetChapterDetailByIdAsync(chapterId, cancellationToken);

        return HandleResult(result);
    }
}
