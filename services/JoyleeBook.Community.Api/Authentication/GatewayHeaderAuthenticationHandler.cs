using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace JoyleeBook.Community.Api.Authentication;

// Handler xác thực: biến header do Gateway gửi thành User (ClaimsPrincipal) cho controller dùng
public sealed class GatewayHeaderAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "GatewayHeader";
    public const string HeaderUserId = "X-User-Id";
    public const string HeaderUserRole = "X-User-Role";
    public const string HeaderUserName = "X-User-Name";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        // Không có X-User-Id => khách (NoResult), endpoint [Authorize] sẽ trả 401
        if (!Request.Headers.TryGetValue(HeaderUserId, out var userIdValues) ||
            string.IsNullOrWhiteSpace(userIdValues.FirstOrDefault()))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var userId = userIdValues.First()!;
        // X-User-Id phải là GUID hợp lệ
        if (!Guid.TryParse(userId, out _))
        {
            return Task.FromResult(AuthenticateResult.Fail("Header X-User-Id không phải định dạng GUID hợp lệ."));
        }

        // Tạo các claim: Id, Role, Name để controller đọc qua User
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

        // Gói claims thành ticket => request được coi là đã đăng nhập
        var identity = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, SchemeName);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
