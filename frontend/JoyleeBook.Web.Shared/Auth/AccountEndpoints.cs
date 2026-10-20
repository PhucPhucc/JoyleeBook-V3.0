using System.Security.Claims;
using JoyleeBook.Web.Shared.Http;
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

    public static string CompletionUrl(string code, string? returnUrl) =>
        $"{CompletePath}?code={Uri.EscapeDataString(code)}&returnUrl={Uri.EscapeDataString(LocalUrl.OrDefault(returnUrl, "/"))}";

    public static IEndpointRouteBuilder MapAccountEndpoints(this IEndpointRouteBuilder endpoints, string loginPath)
    {
        endpoints.MapGet(CompletePath, async (
            string? code,
            string? returnUrl,
            HttpContext context,
            LoginCodeStore loginCodes,
            SessionStore sessions) =>
        {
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
        });

        return endpoints;
    }
}
