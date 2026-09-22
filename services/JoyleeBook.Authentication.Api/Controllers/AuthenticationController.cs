using Microsoft.AspNetCore.Mvc;
using JoyleeBook.Authentication.Api.DTOs;
using JoyleeBook.Authentication.Api.Services.Interfaces;

namespace JoyleeBook.Authentication.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthenticationController(IAuthenticationService authenticationService) : ControllerBase
{
    [HttpPost("sign-in")]
    [ProducesResponseType<SignInResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<SignInResponse>> SignIn(
        SignInRequest request,
        CancellationToken cancellationToken)
    {
        var response = await authenticationService.SignInAsync(request, cancellationToken);
        return response is null
            ? Unauthorized(new { message = "Invalid username or password." })
            : Ok(response);
    }
}
