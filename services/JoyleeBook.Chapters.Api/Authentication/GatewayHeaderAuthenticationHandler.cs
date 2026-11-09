using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace JoyleeBook.Chapters.Api.Authentication;

public sealed class GatewayHeaderAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public GatewayHeaderAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }
    public const string SchemeName = "GatewayHeader";
    public const string HeaderGatewayKey = "X-Gateway-Key";
    public const string HeaderUserId = "X-User-Id";
    public const string HeaderUserRole = "X-User-Role";
    public const string HeaderUserName = "X-User-Name";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(HeaderUserId, out var userIdValues) ||
            string.IsNullOrWhiteSpace(userIdValues.FirstOrDefault()))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var userId = userIdValues.First()!;
        if (!Guid.TryParse(userId, out _))
        {
            return Task.FromResult(AuthenticateResult.Fail("Header X-User-Id không phải định dạng GUID hợp lệ."));
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId),
            new("sub", userId)
        };

        if (Request.Headers.TryGetValue(HeaderUserRole, out var roleValues) &&
            !string.IsNullOrWhiteSpace(roleValues.FirstOrDefault()))
        {
            claims.Add(new Claim(ClaimTypes.Role, roleValues.First()!));
        }

        if (Request.Headers.TryGetValue(HeaderUserName, out var nameValues) &&
            !string.IsNullOrWhiteSpace(nameValues.FirstOrDefault()))
        {
            claims.Add(new Claim(ClaimTypes.Name, nameValues.First()!));
        }

        var identity = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, SchemeName);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
