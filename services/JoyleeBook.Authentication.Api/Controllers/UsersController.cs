using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using JoyleeBook.Authentication.Api.Constants;
using JoyleeBook.Authentication.Api.DTOs;
using JoyleeBook.Authentication.Api.DTOs.Requests;
using JoyleeBook.Authentication.Api.DTOs.Responses;
using JoyleeBook.Authentication.Api.Services.Interfaces;

namespace JoyleeBook.Authentication.Api.Controllers;

[ApiController]
[Authorize(Roles = UserRoles.Admin)]
[Route("api/users")]
public sealed class UsersController : ControllerBase
{
    private readonly IUserManagementService _userManagement;

    public UsersController(IUserManagementService userManagement)
    {
        _userManagement = userManagement;
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<UserResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<UserResponse>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await _userManagement.GetAllAsync(cancellationToken));

    [HttpGet("stats")]
    [ProducesResponseType<UserStatsResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<UserStatsResponse>> GetStats(CancellationToken cancellationToken) =>
        Ok(await _userManagement.GetStatsAsync(cancellationToken));

    [HttpGet("statistics")]
    [ProducesResponseType<SystemUserStatisticsResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SystemUserStatisticsResponse>> GetStatistics(
        [FromQuery] string? period,
        CancellationToken cancellationToken) =>
        Ok(await _userManagement.GetSystemStatisticsAsync(period, cancellationToken));

    [HttpGet("{id:guid}")]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var response = await _userManagement.GetByIdAsync(id, cancellationToken);
        return response is null
            ? NotFound(new { message = "User was not found." })
            : Ok(response);
    }

    [HttpPost]
    [ProducesResponseType<UserResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserResponse>> Create(
        CreateUserRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _userManagement.CreateAsync(request, cancellationToken);
        return result.Error switch
        {
            UserManagementError.None => CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value),
            UserManagementError.DuplicateUsername => Conflict(new { message = "Username is already in use." }),
            _ => BadRequest(new { message = "Role is invalid." })
        };
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserResponse>> Update(
        Guid id,
        UpdateUserRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        var result = await _userManagement.UpdateAsync(id, currentUserId, request, cancellationToken);
        return ToActionResult(result, "An administrator cannot lower their own role.");
    }

    [HttpPut("{id:guid}/status")]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponse>> SetStatus(
        Guid id,
        UpdateUserStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        var result = await _userManagement.SetStatusAsync(id, currentUserId, request, cancellationToken);
        return ToActionResult(result, "An administrator cannot ban their own account.");
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        return await _userManagement.DeleteAsync(id, currentUserId, cancellationToken) switch
        {
            UserManagementError.None => NoContent(),
            UserManagementError.NotFound => NotFound(new { message = "User was not found." }),
            _ => StatusCode(StatusCodes.Status403Forbidden, new { message = "An administrator cannot delete their own account." })
        };
    }

    private ActionResult<UserResponse> ToActionResult(
        UserManagementResult<UserResponse> result,
        string selfProtectionMessage) => result.Error switch
    {
        UserManagementError.None => Ok(result.Value),
        UserManagementError.NotFound => NotFound(new { message = "User was not found." }),
        UserManagementError.DuplicateUsername => Conflict(new { message = "Username is already in use." }),
        UserManagementError.SelfProtection => StatusCode(
            StatusCodes.Status403Forbidden,
            new { message = selfProtectionMessage }),
        _ => BadRequest(new { message = "Role is invalid." })
    };

    private bool TryGetCurrentUserId(out Guid currentUserId)
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return Guid.TryParse(value, out currentUserId);
    }
}
