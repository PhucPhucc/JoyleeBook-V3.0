using System.ComponentModel.DataAnnotations;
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
    public async Task<ActionResult> Update(CancellationToken cancellationToken)
    {
        if (!CurrentUser.TryCreate(User, out var currentUser) || !TryGetAuthorization(out var authorization))
            return Unauthorized();

        UpdateProfileRequest? request;
        if (Request.HasFormContentType)
        {
            var form = await Request.ReadFormAsync(cancellationToken);
            request = new UpdateProfileRequest
            {
                DisplayName = form.TryGetValue("DisplayName", out var displayName) ? displayName.ToString() : null,
                Bio = form.TryGetValue("Bio", out var bio) ? bio.ToString() : null,
                AvatarUrl = form.TryGetValue("AvatarUrl", out var avatarUrl) ? avatarUrl.ToString() : null,
                Email = form.TryGetValue("Email", out var email) ? email.ToString() : null,
                CurrentPassword = form.TryGetValue("CurrentPassword", out var currentPassword) ? currentPassword.ToString() : null,
                AvatarFile = form.Files.GetFile("AvatarFile") ?? form.Files.GetFile("file") ?? form.Files.FirstOrDefault()
            };
        }
        else
        {
            request = await Request.ReadFromJsonAsync<UpdateProfileRequest>(cancellationToken);
        }

        if (request is null)
        {
            return BadRequest(new ProblemDetails { Title = "Invalid request payload." });
        }

        var validationContext = new ValidationContext(request);
        var validationResults = new List<ValidationResult>();
        if (!Validator.TryValidateObject(request, validationContext, validationResults, true))
        {
            foreach (var error in validationResults)
            {
                ModelState.AddModelError(error.MemberNames.FirstOrDefault() ?? string.Empty, error.ErrorMessage ?? "Validation error");
            }
            return ValidationProblem(ModelState);
        }

        return HandleResult(await _profiles.UpdateAsync(currentUser, request, authorization, cancellationToken));
    }

    // Gateway giữ nguyên header Authorization; User API chuyển tiếp nó khi gọi Authentication API.
    private bool TryGetAuthorization(out string authorization)
    {
        authorization = Request.Headers.Authorization.ToString();
        return authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase);
    }
}
