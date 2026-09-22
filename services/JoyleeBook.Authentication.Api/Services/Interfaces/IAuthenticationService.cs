using JoyleeBook.Authentication.Api.DTOs;

namespace JoyleeBook.Authentication.Api.Services.Interfaces;

public interface IAuthenticationService
{
    Task<SignInResponse?> SignInAsync(SignInRequest request, CancellationToken cancellationToken);
}
