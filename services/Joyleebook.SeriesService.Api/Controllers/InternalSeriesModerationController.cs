using JoyleeBook.SeriesService.Api.Authentication;
using JoyleeBook.SeriesService.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace JoyleeBook.SeriesService.Api.Controllers;

// Community gọi trực tiếp khi xác nhận report vi phạm; Gateway không proxy prefix "internal/".
[ApiController]
[Route("internal/series")]
[AllowAnonymous]
public sealed class InternalSeriesModerationController : BaseApiController
{
    private readonly ISeriesService _seriesService;
    private readonly IOptions<GatewayTrustOptions> _trustOptions;

    public InternalSeriesModerationController(
        ISeriesService seriesService,
        IOptions<GatewayTrustOptions> trustOptions)
    {
        _seriesService = seriesService;
        _trustOptions = trustOptions;
    }

    [HttpPut("{id:guid}/hide")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Hide(Guid id, CancellationToken cancellationToken)
    {
        if (!GatewayKeyVerifier.IsValid(Request, _trustOptions.Value))
        {
            return Unauthorized();
        }

        return HandleResult(await _seriesService.HideForViolationAsync(id, cancellationToken));
    }
}
