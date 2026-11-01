using System.Threading.Channels;
using JoyleeBook.Authentication.Api.Services.Notifications.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace JoyleeBook.Authentication.Api.Services.Notifications;

public sealed class AuthNotificationDispatcher(
    IServiceScopeFactory scopeFactory,
    ILogger<AuthNotificationDispatcher> logger) : BackgroundService, IAuthNotificationQueue
{
    private readonly Channel<AuthNotificationPayload> _queue = Channel.CreateBounded<AuthNotificationPayload>(
        new BoundedChannelOptions(256) { SingleReader = true, FullMode = BoundedChannelFullMode.Wait });

    public bool TryEnqueue(AuthNotificationPayload payload)
    {
        if (_queue.Writer.TryWrite(payload))
        {
            return true;
        }

        logger.LogWarning("Hàng đợi thông báo Auth đã đầy, bỏ qua thông báo cho UserId {UserId}", payload.UserId);
        return false;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var payload in _queue.Reader.ReadAllAsync(stoppingToken))
            {
                try
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    var client = scope.ServiceProvider.GetRequiredService<IAuthNotificationClient>();
                    await client.SendNotificationAsync(payload, stoppingToken);
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    logger.LogError(exception, "Lỗi khi gửi thông báo Auth cho UserId {UserId}", payload.UserId);
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }
}
