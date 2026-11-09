using JoyleeBook.Chapters.Api.Authentication;
using JoyleeBook.Chapters.Api.Options;
using JoyleeBook.Chapters.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace JoyleeBook.Chapters.Api.Controllers;

// Community gọi trực tiếp khi xác nhận report vi phạm; Gateway không proxy prefix "internal/".
[ApiController]
[Route("internal/chapters")]
[AllowAnonymous]
public sealed class InternalChapterModerationController : BaseApiController
{
    private readonly IChapterService _chapterService;
    private readonly IOptions<GatewayTrustOptions> _trustOptions;

    public InternalChapterModerationController(
        IChapterService chapterService,
        IOptions<GatewayTrustOptions> trustOptions)
    {
        _chapterService = chapterService;
        _trustOptions = trustOptions;
    }

    [HttpPut("{chapterId:guid}/hide")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult> Hide(Guid chapterId, CancellationToken cancellationToken)
    {
        if (!GatewayKeyVerifier.IsValid(Request, _trustOptions.Value))
        {
            return Unauthorized();
        }

        return HandleResult(await _chapterService.HideForViolationAsync(chapterId, cancellationToken));
    }

    [HttpPut("series/{seriesId:guid}/hide")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult> HideSeries(Guid seriesId, CancellationToken cancellationToken)
    {
        if (!GatewayKeyVerifier.IsValid(Request, _trustOptions.Value))
        {
            return Unauthorized();
        }

        return HandleResult(await _chapterService.HideSeriesForViolationAsync(seriesId, cancellationToken));
    }
}
