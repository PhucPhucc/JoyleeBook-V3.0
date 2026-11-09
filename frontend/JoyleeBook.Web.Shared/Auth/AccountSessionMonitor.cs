using System.Net;
using JoyleeBook.Web.Shared.Configuration;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JoyleeBook.Web.Shared.Auth;

public sealed class AccountSessionMonitor : IAccountSessionMonitor, IAsyncDisposable
{
    private readonly IOptions<GatewayOptions> _gateway;
    private readonly IAuthenticationService _authentication;
    private readonly UserSession _session;
    private readonly ILogger<AccountSessionMonitor> _logger;

    public AccountSessionMonitor(
        IOptions<GatewayOptions> gateway,
        IAuthenticationService authentication,
        UserSession session,
        ILogger<AccountSessionMonitor> logger)
    {
        _gateway = gateway;
        _authentication = authentication;
        _session = session;
        _logger = logger;
    }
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
            var accessToken = _authentication.IsSignedIn
                ? (await _session.GetAccessTokenAsync(cancellationToken: cancellationToken))?.Value
                : null;

            // Đăng nhập, đăng xuất hoặc đổi role (token mới) thì kết nối lại; refresh định kỳ không cần
            // vì AccessTokenProvider lấy token mới mỗi lần kết nối lại.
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
                .WithUrl(new Uri(_gateway.Value.BaseUrl, HubPath), options =>
                    options.AccessTokenProvider = async () => (await _session.GetAccessTokenAsync())?.Value)
                .WithAutomaticReconnect()
                .Build();
            connection.On<string>("ForceLogout", reason => ForcedLogout?.Invoke(reason));

            var restart = new CancellationTokenSource();
            connection.Closed += exception =>
            {
                // Closed với exception null là do chủ động dừng; còn lại là tự kết nối lại đã bỏ cuộc.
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
            // Realtime logout is an enhancement; the Gateway still rejects banned or revoked tokens.
            _logger.LogWarning(exception, "Could not connect to the account hub.");
        }
        finally
        {
            _gate.Release();
        }
    }

    // Keeps retrying while the session lasts so realtime logout survives a long API outage.
    private async Task RestartAsync(HubConnection connection, CancellationToken cancellationToken)
    {
        var delay = InitialRestartDelay;
        while (!cancellationToken.IsCancellationRequested && _authentication.IsSignedIn)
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
                _logger.LogInformation("Account hub rejected the access token; stopped reconnecting.");
                return;
            }
            catch (Exception exception)
            {
                _logger.LogDebug(exception, "Account hub restart failed; retrying in {Delay}.", delay);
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
