using JoyleeBook.Web.Interfaces;
using Microsoft.AspNetCore.SignalR.Client;

namespace JoyleeBook.Web.Services.Authentication;

public sealed class AccountSessionMonitor(
    HttpClient gatewayClient,
    IAuthenticationService authentication,
    IAuthSessionStore sessionStore,
    ILogger<AccountSessionMonitor> logger) : IAccountSessionMonitor, IAsyncDisposable
{
    private const string HubPath = "hubs/account";
    private readonly SemaphoreSlim _gate = new(1, 1);
    private HubConnection? _connection;
    private Guid? _connectedUserId;

    public event Action<string>? ForcedLogout;

    public async Task SyncAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var userId = authentication.IsSignedIn ? authentication.UserId : null;
            if (_connection is not null && userId == _connectedUserId)
            {
                return;
            }

            await StopAsync();
            if (userId is null)
            {
                return;
            }

            // Read the token while still on the circuit; SignalR reconnects run outside it.
            var accessToken = (await sessionStore.GetAsync(cancellationToken))?.AccessToken;
            if (string.IsNullOrEmpty(accessToken))
            {
                return;
            }

            var connection = new HubConnectionBuilder()
                .WithUrl(new Uri(gatewayClient.BaseAddress!, HubPath), options =>
                    options.AccessTokenProvider = () => Task.FromResult<string?>(accessToken))
                .WithAutomaticReconnect()
                .Build();
            connection.On<string>("ForceLogout", reason => ForcedLogout?.Invoke(reason));

            try
            {
                await connection.StartAsync(cancellationToken);
            }
            catch
            {
                await connection.DisposeAsync();
                throw;
            }

            _connection = connection;
            _connectedUserId = userId;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Realtime logout is an enhancement; the Gateway still rejects banned or revoked tokens.
            logger.LogWarning(exception, "Could not connect to the account hub.");
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task StopAsync()
    {
        if (_connection is null)
        {
            return;
        }

        var connection = _connection;
        _connection = null;
        _connectedUserId = null;
        await connection.DisposeAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
        _gate.Dispose();
    }
}
