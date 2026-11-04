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
public sealed class InternalSeriesModerationController(
    ISeriesService seriesService,
    IOptions<GatewayTrustOptions> trustOptions) : BaseApiController
{
    [HttpPut("{id:guid}/hide")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Hide(Guid id, CancellationToken cancellationToken)
    {
        if (!GatewayKeyVerifier.IsValid(Request, trustOptions.Value))
        {
            return Unauthorized();
        }

        return HandleResult(await seriesService.HideForViolationAsync(id, cancellationToken));
    }
}
