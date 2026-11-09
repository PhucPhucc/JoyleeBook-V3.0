using System.Security.Claims;
using System.Text.Encodings.Web;
using JoyleeBook.Notifications.Api.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace JoyleeBook.Notifications.Api.Authentication;

/// <summary>
/// Xác thực service nội bộ (Community...) gọi trực tiếp bằng X-Gateway-Key, không cần X-User-*.
/// Gateway cũng gắn khóa này khi proxy tới Notification, vì vậy Gateway không được có route tới /internal.
/// </summary>
public sealed class ServiceKeyAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly IOptions<GatewayTrustOptions> _trustOptions;

    public ServiceKeyAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IOptions<GatewayTrustOptions> trustOptions)
        : base(options, logger, encoder)
    {
        _trustOptions = trustOptions;
    }
    public const string SchemeName = "ServiceKey";
    public const string HeaderServiceName = "X-Service-Name";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(GatewayKeyVerifier.HeaderGatewayKey, out var keys)
            || !GatewayKeyVerifier.IsValid(_trustOptions.Value.Key, keys))
            return Task.FromResult(AuthenticateResult.Fail("Service gọi nội bộ không có khóa hợp lệ."));

        var serviceName = Request.Headers.TryGetValue(HeaderServiceName, out var names) && !string.IsNullOrWhiteSpace(names[0])
            ? names[0]!
            : "unknown";
        var identity = new ClaimsIdentity([
            new Claim(ClaimTypes.Name, serviceName),
            new Claim(ClaimTypes.Role, NotificationAuthorization.ServiceRole)
        ], SchemeName);
        return Task.FromResult(AuthenticateResult.Success(
            new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties) =>
        Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Unauthorized").ExecuteAsync(Context);

    protected override Task HandleForbiddenAsync(AuthenticationProperties properties) =>
        Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Forbidden").ExecuteAsync(Context);
}
