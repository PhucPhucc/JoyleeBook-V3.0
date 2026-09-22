using JoyleeBook.Web.Interfaces;
using JoyleeBook.Web.Models.Authentication;
using Microsoft.JSInterop;

namespace JoyleeBook.Web.Services.Authentication;

public sealed class BrowserAuthSessionStore(IJSRuntime jsRuntime) : IAuthSessionStore
{
    public ValueTask<BrowserAuthSession?> GetAsync(CancellationToken cancellationToken = default) =>
        jsRuntime.InvokeAsync<BrowserAuthSession?>("joyleeAuth.get", cancellationToken);

    public ValueTask SetAsync(BrowserAuthSession session, CancellationToken cancellationToken = default) =>
        jsRuntime.InvokeVoidAsync("joyleeAuth.set", cancellationToken, session);

    public ValueTask ClearAsync(CancellationToken cancellationToken = default) =>
        jsRuntime.InvokeVoidAsync("joyleeAuth.clear", cancellationToken);
}
