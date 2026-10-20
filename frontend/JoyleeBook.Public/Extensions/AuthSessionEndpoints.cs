using JoyleeBook.Public.Services.Authentication;

namespace Microsoft.AspNetCore.Builder;

/// <summary>
/// Endpoint cùng origin để trình duyệt ghi, làm mới và xóa cookie HttpOnly chứa token.
/// Header bắt buộc khiến request cross-origin phải preflight và bị chặn vì frontend không bật CORS.
/// </summary>
public static class AuthSessionEndpoints
{
    private const string RequiredHeader = "X-JoyleeBook-Auth";

    public static IEndpointRouteBuilder MapAuthSessionEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/auth/session")
            .AddEndpointFilter(async (context, next) =>
                context.HttpContext.Request.Headers.ContainsKey(RequiredHeader)
                    ? await next(context)
                    : Results.BadRequest());

        group.MapPost("/", (SessionTicketRequest request, HttpContext context, AuthTicketStore tickets) =>
        {
            var response = tickets.Redeem(request.Ticket);
            if (response is null)
            {
                return Results.BadRequest();
            }

            AuthCookies.Write(context, response);
            return Results.NoContent();
        });

        group.MapDelete("/", (HttpContext context) =>
        {
            AuthCookies.Delete(context);
            return Results.NoContent();
        });

        group.MapPost("/refresh", async (
            SessionTicketRequest request,
            HttpContext context,
            AuthRefreshCoordinator coordinator,
            AuthTicketStore tickets) =>
        {
            var refreshToken = context.Request.Cookies[AuthCookies.RefreshToken];
            if (string.IsNullOrEmpty(refreshToken))
            {
                AuthCookies.Delete(context);
                return Results.Unauthorized();
            }

            var result = await coordinator.RefreshAsync(refreshToken);
            switch (result.Status)
            {
                case AuthRefreshStatus.Succeeded:
                    AuthCookies.Write(context, result.Response!);
                    // Ticket không hợp lệ (hết hạn) thì circuit thử lại lần sau với cookie mới vừa ghi.
                    tickets.Fulfill(request.Ticket, result.Response!);
                    return Results.NoContent();
                case AuthRefreshStatus.Rejected:
                    AuthCookies.Delete(context);
                    return Results.Unauthorized();
                default:
                    return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
            }
        });

        return endpoints;
    }

    private sealed record SessionTicketRequest(string? Ticket);
}
