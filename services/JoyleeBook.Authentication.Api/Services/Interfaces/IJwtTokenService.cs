using JoyleeBook.Authentication.Api.Entities;

namespace JoyleeBook.Authentication.Api.Services.Interfaces;

public sealed record IssuedAccessToken(string Token, DateTimeOffset ExpiresAtUtc);

public interface IJwtTokenService
{
    IssuedAccessToken CreateAccessToken(UserAccount account, Guid sessionId);
}
