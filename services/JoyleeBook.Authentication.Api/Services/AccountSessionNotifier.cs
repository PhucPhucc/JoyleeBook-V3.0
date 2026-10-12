using Microsoft.AspNetCore.SignalR;
using JoyleeBook.Authentication.Api.Hubs;
using JoyleeBook.Authentication.Api.Services.Interfaces;

namespace JoyleeBook.Authentication.Api.Services;

public sealed class AccountSessionNotifier(
    IHubContext<AccountHub, IAccountClient> hub,
    ILogger<AccountSessionNotifier> logger) : IAccountSessionNotifier
{
    public async Task ForceLogoutAsync(Guid userAccountId, string reason)
    {
        try
        {
            await hub.Clients.User(userAccountId.ToString()).ForceLogout(reason);
        }
        catch (Exception exception)
        {
            // The account change is already saved and the token is rejected by validation; realtime push is best effort.
            logger.LogWarning(exception, "Could not push the force-logout event for user {UserAccountId}.", userAccountId);
        }
    }
}
