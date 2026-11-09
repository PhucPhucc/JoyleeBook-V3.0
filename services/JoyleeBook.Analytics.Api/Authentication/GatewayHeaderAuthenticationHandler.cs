using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace JoyleeBook.Analytics.Api.Authentication;

/// <summary>
/// Mọi request phải mang đúng <c>X-Gateway-Key</c>. Khách vãng lai qua Gateway vẫn được xác thực (không có claim người dùng)
/// để endpoint ghi nhận tương tác nhận cả khách lẫn người đã đăng nhập; X-User-* chỉ được đọc sau khi khóa khớp.
/// </summary>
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
        var expectedKey = _trustOptions.Value.Key;
        if (string.IsNullOrWhiteSpace(expectedKey) || Encoding.UTF8.GetByteCount(expectedKey) < 32
            || !Request.Headers.TryGetValue(HeaderGatewayKey, out var keys) || keys.Count != 1
            || string.IsNullOrWhiteSpace(keys[0])
            || !CryptographicOperations.FixedTimeEquals(
                SHA256.HashData(Encoding.UTF8.GetBytes(expectedKey)),
                SHA256.HashData(Encoding.UTF8.GetBytes(keys[0]!))))
            return Task.FromResult(AuthenticateResult.Fail("Request không đến từ Gateway đã xác minh."));

        var hasUserId = Request.Headers.TryGetValue(HeaderUserId, out var userIds);
        var hasRole = Request.Headers.TryGetValue(HeaderUserRole, out var roles);
        if (!hasUserId && !hasRole)
            return Task.FromResult(Success([]));

        if (!hasUserId || userIds.Count != 1 || !Guid.TryParse(userIds[0], out var userId) || userId == Guid.Empty
            || !hasRole || roles.Count != 1 || string.IsNullOrWhiteSpace(roles[0]))
            return Task.FromResult(AuthenticateResult.Fail("Danh tính được chuyển tiếp không hợp lệ."));

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(ClaimTypes.Role, roles[0]!)
        };
        if (Request.Headers.TryGetValue(HeaderUserName, out var names) && names.Count == 1
            && !string.IsNullOrWhiteSpace(names[0]))
            claims.Add(new Claim(ClaimTypes.Name, names[0]!));
        return Task.FromResult(Success(claims));
    }

    private static AuthenticateResult Success(IEnumerable<Claim> claims) =>
        AuthenticateResult.Success(new AuthenticationTicket(
            new ClaimsPrincipal(new ClaimsIdentity(claims, SchemeName)), SchemeName));

    protected override Task HandleChallengeAsync(AuthenticationProperties properties) =>
        WriteProblemAsync(StatusCodes.Status401Unauthorized, "Unauthorized");

    protected override Task HandleForbiddenAsync(AuthenticationProperties properties) =>
        WriteProblemAsync(StatusCodes.Status403Forbidden, "Forbidden");

    private Task WriteProblemAsync(int status, string title) =>
        Results.Problem(statusCode: status, title: title).ExecuteAsync(Context);
}
