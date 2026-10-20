using JoyleeBook.Web.Shared.Models.Authentication;

namespace JoyleeBook.Public.Services.Authentication;

/// <summary>Cookie HttpOnly giữ token; chỉ endpoint của frontend host đọc/ghi, JavaScript không truy cập được.</summary>
internal static class AuthCookies
{
    public const string AccessToken = "JoyleeBook.AccessToken";
    public const string RefreshToken = "JoyleeBook.RefreshToken";

    public static void Write(HttpContext context, SignInResponse response)
    {
        context.Response.Cookies.Append(AccessToken, response.AccessToken, CreateOptions(context, response.ExpiresAtUtc));
        context.Response.Cookies.Append(
            RefreshToken,
            response.RefreshToken,
            CreateOptions(context, response.RefreshTokenExpiresAtUtc));
    }

    public static void Delete(HttpContext context)
    {
        context.Response.Cookies.Delete(AccessToken, CreateOptions(context, null));
        context.Response.Cookies.Delete(RefreshToken, CreateOptions(context, null));
    }

    private static CookieOptions CreateOptions(HttpContext context, DateTimeOffset? expiresAtUtc) => new()
    {
        HttpOnly = true,
        Secure = IsHttps(context.Request),
        SameSite = SameSiteMode.Strict,
        Path = "/",
        IsEssential = true,
        Expires = expiresAtUtc
    };

    // Reverse proxy (Caddy) kết thúc TLS rồi gọi frontend bằng HTTP. Header chỉ dùng để bật Secure:
    // client giả mạo nó chỉ khiến cookie của chính trình duyệt đó chặt hơn.
    private static bool IsHttps(HttpRequest request) =>
        request.IsHttps
        || string.Equals(request.Headers["X-Forwarded-Proto"], "https", StringComparison.OrdinalIgnoreCase);
}
