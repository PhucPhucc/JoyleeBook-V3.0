using JoyleeBook.UserService.Api.Authentication;
using JoyleeBook.UserService.Api.DTOs.Requests;
using JoyleeBook.UserService.Api.DTOs.Responses;
using JoyleeBook.UserService.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JoyleeBook.UserService.Api.Controllers;

[Authorize]
[Route("api/profiles/me")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public sealed class ProfilesController : BaseApiController
{
    private readonly IUserProfileService _profiles;

    public ProfilesController(IUserProfileService profiles)
    {
        _profiles = profiles;
    }

    /// <summary>Xem hồ sơ của chính người gọi.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ProfileResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult> Get(CancellationToken cancellationToken)
    {
        if (!CurrentUser.TryCreate(User, out var currentUser) || !TryGetAuthorization(out var authorization))
            return Unauthorized();
        return HandleResult(await _profiles.GetAsync(currentUser, authorization, cancellationToken));
    }

    /// <summary>Cập nhật tên hiển thị, giới thiệu, ảnh đại diện và email.</summary>
    [HttpPut]
    [ProducesResponseType(typeof(ProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult> Update(UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        if (!CurrentUser.TryCreate(User, out var currentUser) || !TryGetAuthorization(out var authorization))
            return Unauthorized();
        return HandleResult(await _profiles.UpdateAsync(currentUser, request, authorization, cancellationToken));
    }

    // Gateway giữ nguyên header Authorization; User API chuyển tiếp nó khi gọi Authentication API.
    private bool TryGetAuthorization(out string authorization)
    {
        authorization = Request.Headers.Authorization.ToString();
        return authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase);
    }
}
