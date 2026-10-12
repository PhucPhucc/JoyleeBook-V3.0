using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace JoyleeBook.Authentication.Api.Hubs;

// Clients only listen; the server pushes account events to Clients.User(<sub>) through IHubContext.
[Authorize]
public sealed class AccountHub : Hub<IAccountClient>
{
    public const string Path = "/hubs/account";
}
