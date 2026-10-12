using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using JoyleeBook.Authentication.Api.DTOs.Requests;
using JoyleeBook.Authentication.Api.DTOs.Responses;
using JoyleeBook.Authentication.Api.Services.Interfaces;

namespace JoyleeBook.Authentication.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/auth/me")]
public sealed class ProfileController(IProfileService profileService) : ControllerBase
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

    [HttpPost("become-author")]
    [ProducesResponseType<SignInResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SignInResponse>> BecomeAuthor(
        BecomeAuthorRequest request,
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

        var result = await profileService.BecomeAuthorAsync(
            userId,
            jwtId,
            DateTimeOffset.FromUnixTimeSeconds(expiresAtUnixSeconds),
            request,
            cancellationToken);
        return result.Error switch
        {
            BecomeAuthorError.None => Ok(result.Token),
            BecomeAuthorError.NotEligible => StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = "Only active readers can become authors." }),
            BecomeAuthorError.OutdatedTerms => Conflict(new { message = "The author terms have changed. Reload and review the latest version." }),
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
