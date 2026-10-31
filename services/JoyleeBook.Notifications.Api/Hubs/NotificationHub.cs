using JoyleeBook.Notifications.Api.Hubs.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace JoyleeBook.Notifications.Api.Hubs;

// Client chỉ lắng nghe; server push notification event tới Clients.User(userId) qua IHubContext.
[Authorize]
public sealed class NotificationHub : Hub<INotificationHubClient>
{
    public const string Path = "/hubs/notifications";
}
