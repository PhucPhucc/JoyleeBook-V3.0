using JoyleeBook.Authentication.Api.DTOs.Responses;
using JoyleeBook.Authentication.Api.Entities;

namespace JoyleeBook.Authentication.Api.Services.Interfaces;

public interface IJwtTokenService
{
    SignInResponse CreateAccessToken(UserAccount account);
}
