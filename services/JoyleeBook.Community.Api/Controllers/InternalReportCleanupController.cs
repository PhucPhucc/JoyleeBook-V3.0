using JoyleeBook.Community.Api.Authentication;
using JoyleeBook.Community.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace JoyleeBook.Community.Api.Controllers;

// Series/Chapters gọi trực tiếp khi tác giả xóa nội dung; Gateway không proxy prefix "internal/".
[ApiController]
[Route("internal/reports")]
[AllowAnonymous]
public sealed class InternalReportCleanupController : ControllerBase
{
    private readonly IContentReportService _contentReports;
    private readonly IOptions<GatewayTrustOptions> _trustOptions;

    public InternalReportCleanupController(
        IContentReportService contentReports,
        IOptions<GatewayTrustOptions> trustOptions)
    {
        _contentReports = contentReports;
        _trustOptions = trustOptions;
    }

    [HttpDelete("content/chapters/{chapterId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> DeletePendingChapterReports(Guid chapterId, CancellationToken cancellationToken)
    {
        if (!GatewayKeyVerifier.IsValid(Request, _trustOptions.Value))
        {
            return Unauthorized();
        }

        await _contentReports.DeletePendingForChapterAsync(chapterId, cancellationToken);
        return NoContent();
    }

    [HttpDelete("content/series/{seriesId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> DeletePendingSeriesReports(Guid seriesId, CancellationToken cancellationToken)
    {
        if (!GatewayKeyVerifier.IsValid(Request, _trustOptions.Value))
        {
            return Unauthorized();
        }

        await _contentReports.DeletePendingForStoryAsync(seriesId, cancellationToken);
        return NoContent();
    }
}
