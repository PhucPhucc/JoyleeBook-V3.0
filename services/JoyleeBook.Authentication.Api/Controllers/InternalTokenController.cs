using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using JoyleeBook.Authentication.Api.Services.Interfaces;

namespace JoyleeBook.Authentication.Api.Controllers;

[ApiController]
[AllowAnonymous]
[ApiExplorerSettings(IgnoreApi = true)]
[Route("internal/auth/tokens")]
public sealed class InternalTokenController(IAccessTokenValidationService tokenValidation) : ControllerBase
{
    [HttpGet("{jwtId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Validate(
        string jwtId,
        [FromQuery] Guid userId,
        [FromQuery] string role,
        CancellationToken cancellationToken)
    {
        if (!await tokenValidation.IsValidAsync(jwtId, userId, role, cancellationToken))
        {
            return Unauthorized();
        }

        return NoContent();
    }
}
