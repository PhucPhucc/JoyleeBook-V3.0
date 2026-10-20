using Microsoft.AspNetCore.Components.Server.Circuits;

namespace JoyleeBook.Public.Services.Authentication;

/// <summary>Đọc cookie phiên khi circuit vừa mở, lúc HttpContext của kết nối SignalR còn khả dụng.</summary>
public sealed class AuthSessionCircuitHandler(CookieAuthSessionStore sessionStore) : CircuitHandler
{
    public override Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        sessionStore.CaptureRequestCookies();
        return Task.CompletedTask;
    }
}
