using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using JoyleeBook.Authentication.Api.DTOs;
using JoyleeBook.Authentication.Api.DTOs.Requests;
using JoyleeBook.Authentication.Api.DTOs.Responses;
using JoyleeBook.Authentication.Api.Entities;
using JoyleeBook.Authentication.Api.Services.Interfaces;
namespace JoyleeBook.Authentication.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthenticationController : ControllerBase
{
    private readonly IAuthenticationService _authenticationService;
    private readonly ITokenRevocationService _tokenRevocationService;
    private readonly IRefreshTokenService _refreshTokenService;

    public AuthenticationController(
        IAuthenticationService authenticationService,
        ITokenRevocationService tokenRevocationService,
        IRefreshTokenService refreshTokenService)
    {
        _authenticationService = authenticationService;
        _tokenRevocationService = tokenRevocationService;
        _refreshTokenService = refreshTokenService;
    }

    [HttpPost("sign-up")]
    [ProducesResponseType<SignInResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SignInResponse>> SignUp(
        SignUpRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _authenticationService.SignUpAsync(request, cancellationToken);
        return response is null
            ? Conflict(new { message = "Username is already in use." })
            : StatusCode(StatusCodes.Status201Created, response);
    }

    [HttpPost("sign-in")]
    [ProducesResponseType<SignInResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<SignInResponse>> SignIn(
        SignInRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _authenticationService.SignInAsync(request, cancellationToken);
        return response is null
            ? Unauthorized(new { message = "Invalid username or password." })
            : Ok(response);
    }

    [HttpPost("google")]
    [ProducesResponseType<SignInResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<SignInResponse>> SignInWithGoogle(
        GoogleSignInRequest request,
        CancellationToken cancellationToken)
    {
        SignInResponse? response;
        try
        {
            response = await _authenticationService.SignInWithGoogleAsync(request, cancellationToken);
        }
        catch (GoogleSignInUnavailableException)
        {
            return Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Google sign-in is temporarily unavailable.");
        }

        return response is null
            ? Unauthorized(new { message = "Google sign-in failed." })
            : Ok(response);
    }

    [HttpPost("refresh")]
    [ProducesResponseType<SignInResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<SignInResponse>> Refresh(
        RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _refreshTokenService.RefreshAsync(request.RefreshToken, cancellationToken);
        return response is null
            ? Unauthorized(new { message = "The refresh token is invalid or expired." })
            : Ok(response);
    }

    [Authorize]
    [HttpPost("sign-out")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> SignOutCurrentToken(CancellationToken cancellationToken)
    {
        var userAccountIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var jwtId = User.FindFirstValue(JwtRegisteredClaimNames.Jti);
        var expiresAtValue = User.FindFirstValue(JwtRegisteredClaimNames.Exp);
        if (!Guid.TryParse(userAccountIdValue, out var userAccountId)
            || string.IsNullOrWhiteSpace(jwtId)
            || !long.TryParse(expiresAtValue, out var expiresAtUnixSeconds))
        {
            return Unauthorized();
        }

        await _tokenRevocationService.RevokeAsync(
            userAccountId,
            jwtId,
            DateTimeOffset.FromUnixTimeSeconds(expiresAtUnixSeconds),
            cancellationToken);
        // Token cấp trước khi có refresh token không mang claim sid.
        if (Guid.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sid), out var sessionId))
        {
            await _refreshTokenService.RevokeSessionAsync(sessionId, cancellationToken);
        }

        return NoContent();
    }

    [HttpGet("validate-reset-token")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ValidateResetToken(
        [FromQuery] string email,
        [FromQuery] string token,
        CancellationToken cancellationToken)
    {
        var isValid = await _authenticationService.ValidateResetTokenAsync(email, token, cancellationToken);
        return isValid ? Ok(new { message = "Reset token is valid." }) : BadRequest(new { message = "Invalid or expired reset token." });
    }

    [HttpPost("reset-password")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPassword(
       [FromBody] ResetPasswordRequest request,
       CancellationToken cancellationToken)
    {
        var result = await _authenticationService.ResetPasswordAsync(request, cancellationToken);
        return result switch
        {
            ResetPasswordResult.Success => Ok(new
            {
                message = "Password has been reset successfully." }),                                                                            
            ResetPasswordResult.InvalidOrExpiredToken => BadRequest(new
            {
                message = "Reset link is invalid or has expired." }),                                                               
            _ => BadRequest(new { message = "Unable to reset password." })
        };
    }

    [HttpPost("forgot-password")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ForgotPassword(
        [FromBody] ForgotPasswordRequest request,
        CancellationToken cancellationToken)
    {
        await _authenticationService.ForgotPasswordAsync(request, cancellationToken);
        return Ok(new { message = "If the email is registered, a password reset link has been sent." });
    }
}
