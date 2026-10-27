using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using JoyleeBook.Authentication.Api.DTOs.Requests;
using JoyleeBook.Authentication.Api.DTOs.Responses;
using JoyleeBook.Authentication.Api.Services.Interfaces;

namespace JoyleeBook.Authentication.Api.Controllers;

/// <summary>
/// Thao tác tài khoản của chính người dùng (xem thông tin tài khoản, đổi email, đổi mật khẩu, đăng ký tác giả).
/// Xem/sửa hồ sơ thuộc User API (<c>/api/profiles/me</c>); User API gọi <c>account</c> và <c>email</c> thay người dùng.
/// </summary>
[ApiController]
[Authorize]
[Route("api/auth/me")]
public sealed class ProfileController : ControllerBase
{
    private readonly IProfileService _profileService;

    public ProfileController(IProfileService profileService)
    {
        _profileService = profileService;
    }

    [HttpGet("account")]
    [ProducesResponseType<AccountResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AccountResponse>> GetAccount(CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var response = await _profileService.GetAccountAsync(userId, cancellationToken);
        return response is null ? Unauthorized() : Ok(response);
    }

    [HttpPut("email")]
    [ProducesResponseType<AccountResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<AccountResponse>> UpdateEmail(
        UpdateEmailRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _profileService.UpdateEmailAsync(userId, request, cancellationToken);
        return result.Error switch
        {
            UpdateEmailError.None => Ok(result.Account),
            UpdateEmailError.Taken => Conflict(new { message = "This email is already used by another account." }),
            UpdateEmailError.TooManyRequests => StatusCode(
                StatusCodes.Status429TooManyRequests,
                new { message = "A verification email was sent recently. Please wait before requesting another.", errorCode = "Account.EmailVerificationTooSoon" }),
            UpdateEmailError.PasswordAttemptsExceeded => StatusCode(
                StatusCodes.Status429TooManyRequests,
                new { message = "Too many incorrect password attempts. Please try again later.", errorCode = "Account.PasswordAttemptsExceeded" }),
            UpdateEmailError.InvalidPassword => BadRequest(
                new { message = "Current password is incorrect.", errorCode = "Account.InvalidPassword" }),
            UpdateEmailError.PasswordNotSet => BadRequest(
                new { message = "This account has no password. Use forgot password to create one first.", errorCode = "Account.PasswordNotSet" }),
            UpdateEmailError.SendFailed => StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new { message = "The verification email could not be sent. Please try again later." }),
            _ => Unauthorized()
        };
    }

    [HttpPut("password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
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

        return await _profileService.ChangePasswordAsync(
            userId,
            jwtId,
            DateTimeOffset.FromUnixTimeSeconds(expiresAtUnixSeconds),
            request,
            cancellationToken) switch
        {
            ChangePasswordError.None => NoContent(),
            ChangePasswordError.InvalidCurrentPassword => BadRequest(new { message = "Current password is incorrect.", errorCode = "Account.InvalidPassword" }),
            ChangePasswordError.PasswordNotSet => BadRequest(new { message = "This account has no password. Use forgot password to create one first.", errorCode = "Account.PasswordNotSet" }),
            ChangePasswordError.PasswordAttemptsExceeded => StatusCode(
                StatusCodes.Status429TooManyRequests,
                new { message = "Too many incorrect password attempts. Please try again later.", errorCode = "Account.PasswordAttemptsExceeded" }),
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

        var result = await _profileService.BecomeAuthorAsync(
            userId,
            jwtId,
            DateTimeOffset.FromUnixTimeSeconds(expiresAtUnixSeconds),
            Guid.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sid), out var sessionId) ? sessionId : null,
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
