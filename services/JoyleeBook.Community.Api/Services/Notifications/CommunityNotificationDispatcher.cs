using System.Threading.Channels;
using JoyleeBook.Community.Api.Services.Notifications.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace JoyleeBook.Community.Api.Services.Notifications;

public sealed class CommunityNotificationDispatcher : BackgroundService, ICommunityNotificationQueue
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<CommunityNotificationDispatcher> _logger;

    public CommunityNotificationDispatcher(
        IServiceScopeFactory scopeFactory,
        ILogger<CommunityNotificationDispatcher> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }
    private readonly Channel<CommunityNotificationPayload> _queue = Channel.CreateBounded<CommunityNotificationPayload>(
        new BoundedChannelOptions(256) { SingleReader = true, FullMode = BoundedChannelFullMode.Wait });

    public bool TryEnqueue(CommunityNotificationPayload payload)
    {
        if (_queue.Writer.TryWrite(payload))
        {
            return true;
        }

        _logger.LogWarning("Hàng đợi thông báo Community đã đầy, bỏ qua thông báo cho UserId {UserId}", payload.UserId);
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
                    await using var scope = _scopeFactory.CreateAsyncScope();
                    var client = scope.ServiceProvider.GetRequiredService<ICommunityNotificationClient>();
                    await client.SendNotificationAsync(payload, stoppingToken);
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    _logger.LogError(exception, "Lỗi khi gửi thông báo Community cho UserId {UserId}", payload.UserId);
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }
}
