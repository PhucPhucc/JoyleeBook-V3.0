using JoyleeBook.Authentication.Api.DTOs;
using JoyleeBook.Authentication.Api.DTOs.Requests;
using JoyleeBook.Authentication.Api.DTOs.Responses;
using JoyleeBook.Authentication.Api.Entities;

namespace JoyleeBook.Authentication.Api.Services.Interfaces;

public enum ChangePasswordResult
{
    Success,
    NotFound,
    InvalidCurrentPassword,
    PasswordNotSet,
    PasswordAttemptsExceeded,
    PasswordMismatch
}

public interface IAuthenticationService
{
    Task<SignInResponse?> SignUpAsync(SignUpRequest request, CancellationToken cancellationToken);
    Task<SignInResponse?> SignInAsync(SignInRequest request, CancellationToken cancellationToken);
    Task<SignInResponse?> SignInWithGoogleAsync(GoogleSignInRequest request, CancellationToken cancellationToken);
    Task<bool> ValidateResetTokenAsync(string email, string token, CancellationToken cancellationToken);
    Task<ResetPasswordResult> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken);
    Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken);
    Task<ChangePasswordResult> ChangePasswordAsync(
        Guid userId,
        string currentJwtId,
        DateTimeOffset currentTokenExpiresAtUtc,
        ChangePasswordRequest request,
        CancellationToken cancellationToken);
}
