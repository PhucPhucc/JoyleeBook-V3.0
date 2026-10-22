using Microsoft.AspNetCore.SignalR;
using JoyleeBook.Authentication.Api.Hubs;
using JoyleeBook.Authentication.Api.Services.Interfaces;

namespace JoyleeBook.Authentication.Api.Services;

public sealed class AccountSessionNotifier : IAccountSessionNotifier
{
    private readonly IHubContext<AccountHub, IAccountClient> _hub;
    private readonly ILogger<AccountSessionNotifier> _logger;

    public AccountSessionNotifier(
        IHubContext<AccountHub, IAccountClient> hub,
        ILogger<AccountSessionNotifier> logger)
    {
        _hub = hub;
        _logger = logger;
    }

    public async Task ForceLogoutAsync(Guid userAccountId, string reason)
    {
        try
        {
            await _hub.Clients.User(userAccountId.ToString()).ForceLogout(reason);
        }
        catch (Exception exception)
        {
            // The account change is already saved and the token is rejected by validation; realtime push is best effort.
            _logger.LogWarning(exception, "Could not push the force-logout event for user {UserAccountId}.", userAccountId);
        }
    }
}
