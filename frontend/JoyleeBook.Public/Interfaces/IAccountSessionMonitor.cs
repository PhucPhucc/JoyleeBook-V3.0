namespace JoyleeBook.Public.Interfaces;

public interface IAccountSessionMonitor
{
    /// <summary>Raised from a SignalR thread with the reason code sent by the Authentication API.</summary>
    event Action<string>? ForcedLogout;

    /// <summary>Connects to the account hub for the signed-in user, or disconnects after sign-out.</summary>
    Task SyncAsync(CancellationToken cancellationToken = default);
}
