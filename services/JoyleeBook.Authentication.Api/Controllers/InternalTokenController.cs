using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using JoyleeBook.Authentication.Api.Services.Interfaces;

namespace JoyleeBook.Authentication.Api.Controllers;

[ApiController]
[AllowAnonymous]
[ApiExplorerSettings(IgnoreApi = true)]
[Route("internal/auth/tokens")]
public sealed class InternalTokenController(ITokenRevocationService tokenRevocationService) : ControllerBase
{
    [HttpGet("{jwtId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Validate(string jwtId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(jwtId)
            || await tokenRevocationService.IsRevokedAsync(jwtId, cancellationToken))
        {
            return Unauthorized();
        }

        return NoContent();
    }
}
