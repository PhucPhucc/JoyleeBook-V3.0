using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using JoyleeBook.Authentication.Api.Authorization;
using JoyleeBook.Authentication.Api.DTOs;
using JoyleeBook.Authentication.Api.Services.Interfaces;

namespace JoyleeBook.Authentication.Api.Controllers;

[ApiController]
[Authorize(Roles = $"{UserRoles.Admin},{UserRoles.Censor}")]
[Route("api/author-applications")]
public sealed class AuthorApplicationsController(IAuthorApplicationService authorApplicationService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<AuthorApplicationResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<AuthorApplicationResponse>>> GetAll(
        [FromQuery] string? status,
        CancellationToken cancellationToken)
    {
        var result = await authorApplicationService.ListAsync(status, cancellationToken);
        return result.Error == AuthorApplicationError.None
            ? Ok(result.Value)
            : BadRequest(new { message = "Status is invalid." });
    }

    [HttpGet("pending-count")]
    [ProducesResponseType<PendingCountResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PendingCountResponse>> GetPendingCount(CancellationToken cancellationToken) =>
        Ok(new PendingCountResponse(await authorApplicationService.CountPendingAsync(cancellationToken)));

    [HttpPost("{id:guid}/approve")]
    [ProducesResponseType<AuthorApplicationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthorApplicationResponse>> Approve(
        Guid id,
        ReviewAuthorApplicationRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var reviewerId))
        {
            return Unauthorized();
        }

        return ToActionResult(await authorApplicationService.ApproveAsync(id, reviewerId, request, cancellationToken));
    }

    [HttpPost("{id:guid}/reject")]
    [ProducesResponseType<AuthorApplicationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthorApplicationResponse>> Reject(
        Guid id,
        ReviewAuthorApplicationRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var reviewerId))
        {
            return Unauthorized();
        }

        return ToActionResult(await authorApplicationService.RejectAsync(id, reviewerId, request, cancellationToken));
    }

    private ActionResult<AuthorApplicationResponse> ToActionResult(
        AuthorApplicationResult<AuthorApplicationResponse> result) => result.Error switch
    {
        AuthorApplicationError.None => Ok(result.Value),
        AuthorApplicationError.NotFound => NotFound(new { message = "Author application was not found." }),
        AuthorApplicationError.NotEligible => Conflict(new { message = "The account is no longer an active reader." }),
        _ => Conflict(new { message = "The author application has already been reviewed." })
    };

    private bool TryGetCurrentUserId(out Guid currentUserId)
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return Guid.TryParse(value, out currentUserId);
    }
}
