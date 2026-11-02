using System.Security.Claims;
using JoyleeBook.Web.Shared.Http;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace JoyleeBook.Web.Shared.Auth;

/// <summary>HTTP endpoint ghi cookie đăng nhập, việc mà circuit Blazor không làm được.</summary>
public static class AccountEndpoints
{
    public const string CompletePath = "/account/complete";

    public static IEndpointRouteBuilder MapAccountEndpoints(this IEndpointRouteBuilder endpoints, string loginPath)
    {
        // POST hoàn tất đăng nhập: mã ngẫu nhiên 256-bit dùng một lần (LoginCodeStore), sống 30 giây
        // và được thu hồi ngay khi đổi phiên nên hoàn toàn an toàn chống giả mạo.
        endpoints.MapPost(CompletePath, async (
            HttpContext context,
            LoginCodeStore loginCodes,
            SessionStore sessions) =>
        {
            if (!context.Request.HasFormContentType)
            {
                return Results.LocalRedirect(loginPath);
            }

            var form = await context.Request.ReadFormAsync(context.RequestAborted);
            var code = form["code"].ToString();
            var returnUrl = form["returnUrl"].ToString();
            var response = loginCodes.Redeem(code);
            var sessionId = response is null ? null : sessions.Create(response);
            if (sessionId is null)
            {
                // Mã đã dùng hoặc hết hạn: đăng nhập lại.
                return Results.LocalRedirect(loginPath);
            }

            // Đăng nhập lại trên cùng trình duyệt thì bỏ phiên cũ.
            if (context.User.FindFirstValue(SessionStore.SessionIdClaimType) is { } previousSessionId)
            {
                sessions.Remove(previousSessionId);
            }

            await context.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                sessions.GetPrincipal(sessionId)!,
                new AuthenticationProperties
                {
                    IsPersistent = true,
                    ExpiresUtc = response!.RefreshTokenExpiresAtUtc,
                    AllowRefresh = false
                });
            return Results.LocalRedirect(LocalUrl.OrDefault(returnUrl, "/"));
        }).DisableAntiforgery(); // Tự kiểm tra ở trên để token sai thì về trang đăng nhập thay vì lỗi 400.

        return endpoints;
    }
}
