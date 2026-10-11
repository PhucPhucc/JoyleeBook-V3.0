using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using JoyleeBook.Authentication.Api.DTOs;
using JoyleeBook.Authentication.Api.Services.Interfaces;

namespace JoyleeBook.Authentication.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/auth/me")]
public sealed class ProfileController(
    IProfileService profileService,
    IAuthorApplicationService authorApplicationService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<ProfileResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ProfileResponse>> Get(CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var response = await profileService.GetAsync(userId, cancellationToken);
        return response is null ? Unauthorized() : Ok(response);
    }

    [HttpPut]
    [ProducesResponseType<ProfileResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ProfileResponse>> Update(
        UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var response = await profileService.UpdateAsync(userId, request, cancellationToken);
        return response is null ? Unauthorized() : Ok(response);
    }

    [HttpPut("password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePassword(
        ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        var jwtId = User.FindFirstValue(JwtRegisteredClaimNames.Jti);
        var expiresAtValue = User.FindFirstValue(JwtRegisteredClaimNames.Exp);
        if (!TryGetCurrentUserId(out var userId)
            || string.IsNullOrWhiteSpace(jwtId)
            || !long.TryParse(expiresAtValue, out var expiresAtUnixSeconds))
        {
            return Unauthorized();
        }

        return await profileService.ChangePasswordAsync(
            userId,
            jwtId,
            DateTimeOffset.FromUnixTimeSeconds(expiresAtUnixSeconds),
            request,
            cancellationToken) switch
        {
            ChangePasswordError.None => NoContent(),
            ChangePasswordError.InvalidCurrentPassword => BadRequest(new { message = "Current password is incorrect." }),
            _ => Unauthorized()
        };
    }

    [HttpGet("author-application")]
    [ProducesResponseType<AuthorApplicationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AuthorApplicationResponse>> GetAuthorApplication(CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var response = await authorApplicationService.GetMineAsync(userId, cancellationToken);
        return response is null
            ? NotFound(new { message = "No author application has been submitted." })
            : Ok(response);
    }

    [HttpPost("author-application")]
    [ProducesResponseType<AuthorApplicationResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthorApplicationResponse>> SubmitAuthorApplication(
        SubmitAuthorApplicationRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await authorApplicationService.SubmitAsync(userId, request, cancellationToken);
        return result.Error switch
        {
            AuthorApplicationError.None => CreatedAtAction(nameof(GetAuthorApplication), null, result.Value),
            AuthorApplicationError.NotEligible => StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = "Only active readers can apply to become an author." }),
            AuthorApplicationError.AlreadyPending => Conflict(new { message = "An author application is already waiting for review." }),
            _ => Unauthorized()
        };
    }

    private bool TryGetCurrentUserId(out Guid currentUserId)
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return Guid.TryParse(value, out currentUserId);
    }
}
