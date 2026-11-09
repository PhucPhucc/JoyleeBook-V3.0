using JoyleeBook.Library.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace JoyleeBook.Library.Api.Controllers;

[Route("internal/library")]
[ApiExplorerSettings(IgnoreApi = true)]
public sealed class InternalLibraryController : BaseApiController
{
    private readonly ILibraryService _libraryService;

    public InternalLibraryController(ILibraryService libraryService)
    {
        _libraryService = libraryService;
    }

    [HttpGet("series/{seriesId:guid}/readers")]
    public async Task<ActionResult<IReadOnlyList<Guid>>> GetReadersBySeries(Guid seriesId, CancellationToken cancellationToken)
    {
        var readers = await _libraryService.GetReadersBySeriesIdAsync(seriesId, cancellationToken);
        return Ok(readers);
    }
}
