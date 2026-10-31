using System.Net;
using JoyleeBook.Web.Shared.Auth;
using JoyleeBook.Web.Shared.Configuration;
using JoyleeBook.Web.Shared.Models.Notification;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JoyleeBook.Web.Shared.Notifications;

public sealed class NotificationRealtimeMonitor(
    IOptions<GatewayOptions> gateway,
    IAuthenticationService authentication,
    UserSession session,
    ILogger<NotificationRealtimeMonitor> logger) : INotificationRealtimeMonitor, IAsyncDisposable
{
    private const string HubPath = "hubs/notifications";
    private static readonly TimeSpan InitialRestartDelay = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan MaxRestartDelay = TimeSpan.FromMinutes(1);
    private readonly SemaphoreSlim _gate = new(1, 1);
    private HubConnection? _connection;
    private CancellationTokenSource? _restart;
    private string? _connectedToken;

    public event Action<NotificationResponse>? NotificationReceived;

    public async Task SyncAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var accessToken = authentication.IsSignedIn
                ? (await session.GetAccessTokenAsync(cancellationToken: cancellationToken))?.Value
                : null;

            if (_connection is not null && accessToken == _connectedToken)
            {
                return;
            }

            await StopAsync();
            if (string.IsNullOrEmpty(accessToken))
            {
                return;
            }

            var connection = new HubConnectionBuilder()
                .WithUrl(new Uri(gateway.Value.BaseUrl, HubPath), options =>
                    options.AccessTokenProvider = async () => (await session.GetAccessTokenAsync())?.Value)
                .WithAutomaticReconnect()
                .Build();

            connection.On<NotificationResponse>("ReceiveNotification", notification =>
            {
                NotificationReceived?.Invoke(notification);
            });

            var restart = new CancellationTokenSource();
            connection.Closed += exception =>
            {
                if (exception is not null)
                {
                    _ = RestartAsync(connection, restart.Token);
                }

                return Task.CompletedTask;
            };

            try
            {
                await connection.StartAsync(cancellationToken);
            }
            catch
            {
                restart.Dispose();
                await connection.DisposeAsync();
                throw;
            }

            _connection = connection;
            _restart = restart;
            _connectedToken = accessToken;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "Could not connect to the notifications hub.");
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task RestartAsync(HubConnection connection, CancellationToken cancellationToken)
    {
        var delay = InitialRestartDelay;
        while (!cancellationToken.IsCancellationRequested && authentication.IsSignedIn)
        {
            try
            {
                await Task.Delay(delay, cancellationToken);
                await connection.StartAsync(cancellationToken);
                return;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.Unauthorized)
            {
                logger.LogInformation("Notifications hub rejected the access token; stopped reconnecting.");
                return;
            }
            catch (Exception exception)
            {
                logger.LogDebug(exception, "Notifications hub restart failed; retrying in {Delay}.", delay);
            }

            delay = TimeSpan.FromTicks(Math.Min(delay.Ticks * 2, MaxRestartDelay.Ticks));
        }
    }

    private async Task StopAsync()
    {
        if (_connection is null)
        {
            return;
        }

        var connection = _connection;
        var restart = _restart;
        _connection = null;
        _restart = null;
        _connectedToken = null;
        restart?.Cancel();
        await connection.DisposeAsync();
        restart?.Dispose();
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
        _gate.Dispose();
    }
}
