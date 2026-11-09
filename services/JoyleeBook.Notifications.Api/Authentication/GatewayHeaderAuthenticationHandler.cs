using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace JoyleeBook.Notifications.Api.Authentication;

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
    public const string HeaderGatewayKey = GatewayKeyVerifier.HeaderGatewayKey;
    public const string HeaderUserId = "X-User-Id";
    public const string HeaderUserRole = "X-User-Role";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(HeaderGatewayKey, out var keys)
            || !GatewayKeyVerifier.IsValid(_trustOptions.Value.Key, keys))
            return Task.FromResult(AuthenticateResult.Fail("Request không đến từ Gateway đã xác minh."));

        if (!Request.Headers.TryGetValue(HeaderUserId, out var userIds) || userIds.Count != 1
            || !Guid.TryParse(userIds[0], out var userId) || userId == Guid.Empty
            || !Request.Headers.TryGetValue(HeaderUserRole, out var roles) || roles.Count != 1
            || string.IsNullOrWhiteSpace(roles[0]))
            return Task.FromResult(AuthenticateResult.Fail("Danh tính được chuyển tiếp không hợp lệ."));

        var identity = new ClaimsIdentity([
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Role, roles[0]!)
        ], SchemeName);
        return Task.FromResult(AuthenticateResult.Success(
            new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties) =>
        WriteProblemAsync(StatusCodes.Status401Unauthorized, "Unauthorized");

    protected override Task HandleForbiddenAsync(AuthenticationProperties properties) =>
        WriteProblemAsync(StatusCodes.Status403Forbidden, "Forbidden");

    private Task WriteProblemAsync(int status, string title) =>
        Results.Problem(statusCode: status, title: title).ExecuteAsync(Context);
}
