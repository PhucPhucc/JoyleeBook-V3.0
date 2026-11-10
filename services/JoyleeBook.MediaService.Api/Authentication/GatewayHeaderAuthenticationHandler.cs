using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace JoyleeBook.MediaService.Api.Authentication;

public sealed class GatewayHeaderAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly IOptions<GatewayTrustOptions> _trustOptions;

    public GatewayHeaderAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IOptions<GatewayTrustOptions> trustOptions)
        : base(options, logger, encoder)
    {
        _trustOptions = trustOptions;
    }
    public const string SchemeName = "TrustedGateway";
    public const string HeaderGatewayKey = "X-Gateway-Key";
    public const string HeaderUserId = "X-User-Id";
    public const string HeaderUserRole = "X-User-Role";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var expectedKey = _trustOptions.Value.Key;
        if (string.IsNullOrWhiteSpace(expectedKey) || Encoding.UTF8.GetByteCount(expectedKey) < 32
            || !Request.Headers.TryGetValue(HeaderGatewayKey, out var keys) || keys.Count != 1
            || string.IsNullOrWhiteSpace(keys[0])
            || !CryptographicOperations.FixedTimeEquals(
                SHA256.HashData(Encoding.UTF8.GetBytes(expectedKey)),
                SHA256.HashData(Encoding.UTF8.GetBytes(keys[0]!))))
            return Task.FromResult(AuthenticateResult.Fail("Request did not originate from the trusted Gateway."));

        var claims = new List<Claim>();
        if (Request.Headers.TryGetValue(HeaderUserId, out var userIds) && userIds.Count == 1
            && Guid.TryParse(userIds[0], out var userId) && userId != Guid.Empty)
        {
            claims.Add(new Claim(ClaimTypes.NameIdentifier, userId.ToString()));
        }
        else
        {
            claims.Add(new Claim(ClaimTypes.NameIdentifier, Guid.Empty.ToString()));
        }

        if (Request.Headers.TryGetValue(HeaderUserRole, out var roles) && roles.Count == 1 && !string.IsNullOrWhiteSpace(roles[0]))
        {
            claims.Add(new Claim(ClaimTypes.Role, roles[0]!));
        }
        else
        {
            claims.Add(new Claim(ClaimTypes.Role, "Service"));
        }

        var identity = new ClaimsIdentity(claims, SchemeName);
        return Task.FromResult(AuthenticateResult.Success(
            new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties) =>
        Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Unauthorized").ExecuteAsync(Context);

    protected override Task HandleForbiddenAsync(AuthenticationProperties properties) =>
        Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Forbidden").ExecuteAsync(Context);
}
