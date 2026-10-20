using System.Net;
using JoyleeBook.Public.Interfaces;
using Microsoft.AspNetCore.SignalR.Client;

namespace JoyleeBook.Public.Services.Authentication;

public sealed class AccountSessionMonitor(
    HttpClient gatewayClient,
    IAuthenticationService authentication,
    IAuthSessionStore sessionStore,
    ILogger<AccountSessionMonitor> logger) : IAccountSessionMonitor, IAsyncDisposable
{
    private const string HubPath = "hubs/account";
    private static readonly TimeSpan InitialRestartDelay = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan MaxRestartDelay = TimeSpan.FromMinutes(1);
    private readonly SemaphoreSlim _gate = new(1, 1);
    private HubConnection? _connection;
    private CancellationTokenSource? _restart;
    private string? _connectedToken;

    public event Action<string>? ForcedLogout;

    public async Task SyncAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            // Read the session while still on the circuit; SignalR reconnects run outside it.
            var session = authentication.IsSignedIn
                ? await sessionStore.GetValidAsync(cancellationToken: cancellationToken)
                : null;
            var accessToken = session?.AccessToken;

            // Token đổi (làm mới định kỳ hoặc sau khi trở thành tác giả) thì kết nối lại bằng token mới.
            if (_connection is not null && accessToken == _connectedToken)
            {
                return;
            }

            await StopAsync();
            if (session is null || string.IsNullOrEmpty(accessToken))
            {
                return;
            }

            var connection = new HubConnectionBuilder()
                .WithUrl(new Uri(gatewayClient.BaseAddress!, HubPath), options =>
                    options.AccessTokenProvider = () => Task.FromResult<string?>(accessToken))
                .WithAutomaticReconnect()
                .Build();
            connection.On<string>("ForceLogout", reason => ForcedLogout?.Invoke(reason));

            var restart = new CancellationTokenSource();
            var expiresAtUtc = session.ExpiresAtUtc;
            connection.Closed += exception =>
            {
                // Closed với exception null là do chủ động dừng; còn lại là tự kết nối lại đã bỏ cuộc.
                if (exception is not null)
                {
                    _ = RestartAsync(connection, expiresAtUtc, restart.Token);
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
            // Realtime logout is an enhancement; the Gateway still rejects banned or revoked tokens.
            logger.LogWarning(exception, "Could not connect to the account hub.");
        }
        finally
        {
            _gate.Release();
        }
    }

    // Keeps retrying until the token expires so realtime logout survives a long API outage.
    private async Task RestartAsync(
        HubConnection connection,
        DateTimeOffset expiresAtUtc,
        CancellationToken cancellationToken)
    {
        var delay = InitialRestartDelay;
        while (!cancellationToken.IsCancellationRequested && DateTimeOffset.UtcNow < expiresAtUtc)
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
                // Token bị thu hồi hoặc tài khoản bị khóa: Gateway sẽ từ chối các request tiếp theo.
                logger.LogInformation("Account hub rejected the access token; stopped reconnecting.");
                return;
            }
            catch (Exception exception)
            {
                logger.LogDebug(exception, "Account hub restart failed; retrying in {Delay}.", delay);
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
