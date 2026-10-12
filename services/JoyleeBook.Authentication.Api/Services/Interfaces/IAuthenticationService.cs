using JoyleeBook.Authentication.Api.DTOs.Requests;
using JoyleeBook.Authentication.Api.DTOs.Responses;

namespace JoyleeBook.Authentication.Api.Services.Interfaces;

public interface IAuthenticationService
{
    Task<SignInResponse?> SignUpAsync(SignUpRequest request, CancellationToken cancellationToken);
    Task<SignInResponse?> SignInAsync(SignInRequest request, CancellationToken cancellationToken);
    Task<SignInResponse?> SignInWithGoogleAsync(GoogleSignInRequest request, CancellationToken cancellationToken);
}
