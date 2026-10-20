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
public sealed class ProfilesController(IUserProfileService profiles) : BaseApiController
{
    /// <summary>Xem hồ sơ của chính người gọi.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ProfileResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult> Get(CancellationToken cancellationToken)
    {
        if (!CurrentUser.TryCreate(User, out var currentUser))
            return Unauthorized();
        return HandleResult(await profiles.GetAsync(currentUser, cancellationToken));
    }

    /// <summary>Cập nhật tên hiển thị, giới thiệu, ảnh đại diện và email.</summary>
    [HttpPut]
    [ProducesResponseType(typeof(ProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> Update(UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        if (!CurrentUser.TryCreate(User, out var currentUser))
            return Unauthorized();
        return HandleResult(await profiles.UpdateAsync(currentUser, request, cancellationToken));
    }
}
