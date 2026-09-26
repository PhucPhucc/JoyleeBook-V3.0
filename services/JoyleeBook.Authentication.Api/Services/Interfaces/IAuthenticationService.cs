using JoyleeBook.Authentication.Api.DTOs;

namespace JoyleeBook.Authentication.Api.Services.Interfaces;

public interface IAuthenticationService
{
    Task<SignInResponse?> SignUpAsync(SignUpRequest request, CancellationToken cancellationToken);
    Task<SignInResponse?> SignInAsync(SignInRequest request, CancellationToken cancellationToken);
}
