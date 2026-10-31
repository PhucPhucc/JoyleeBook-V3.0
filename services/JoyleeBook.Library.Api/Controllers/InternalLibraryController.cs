using JoyleeBook.Library.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace JoyleeBook.Library.Api.Controllers;

[Route("internal/library")]
[ApiExplorerSettings(IgnoreApi = true)]
public sealed class InternalLibraryController(ILibraryService libraryService) : BaseApiController
{
    [HttpGet("series/{seriesId:guid}/readers")]
    public async Task<ActionResult<IReadOnlyList<Guid>>> GetReadersBySeries(Guid seriesId, CancellationToken cancellationToken)
    {
        var readers = await libraryService.GetReadersBySeriesIdAsync(seriesId, cancellationToken);
        return Ok(readers);
    }
}
