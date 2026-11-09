using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace JoyleeBook.SeriesService.Api.Authentication;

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
    public const string HeaderUserName = "X-User-Name";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        // Chỉ tin X-User-* khi request mang đúng khóa nội bộ do Gateway gắn.
        var expectedKey = _trustOptions.Value.Key;
        if (string.IsNullOrWhiteSpace(expectedKey) || Encoding.UTF8.GetByteCount(expectedKey) < 32
            || !Request.Headers.TryGetValue(HeaderGatewayKey, out var keys) || keys.Count != 1
            || string.IsNullOrWhiteSpace(keys[0])
            || !CryptographicOperations.FixedTimeEquals(
                SHA256.HashData(Encoding.UTF8.GetBytes(expectedKey)),
                SHA256.HashData(Encoding.UTF8.GetBytes(keys[0]!))))
            return Task.FromResult(AuthenticateResult.Fail("Request không đến từ Gateway đã xác minh."));

        // Request ẩn danh qua Gateway không có X-User-*; endpoint public vẫn chạy, endpoint [Authorize] trả 401.
        if (!Request.Headers.TryGetValue(HeaderUserId, out var userIds) || userIds.Count != 1
            || !Guid.TryParse(userIds[0], out var userId) || userId == Guid.Empty
            || !Request.Headers.TryGetValue(HeaderUserRole, out var roles) || roles.Count != 1
            || string.IsNullOrWhiteSpace(roles[0]))
            return Task.FromResult(AuthenticateResult.Fail("Danh tính được chuyển tiếp không hợp lệ."));

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Role, roles[0]!)
        };
        if (Request.Headers.TryGetValue(HeaderUserName, out var names) && names.Count == 1
            && !string.IsNullOrWhiteSpace(names[0]))
            claims.Add(new Claim(ClaimTypes.Name, names[0]!));
        var identity = new ClaimsIdentity(claims, SchemeName);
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
