using System.Threading.Channels;
using JoyleeBook.Chapters.Api.Services.Notifications.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace JoyleeBook.Chapters.Api.Services.Notifications;

public sealed class ChapterNotificationDispatcher : BackgroundService, IChapterNotificationQueue
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ChapterNotificationDispatcher> _logger;

    public ChapterNotificationDispatcher(
        IServiceScopeFactory scopeFactory,
        ILogger<ChapterNotificationDispatcher> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }
    private readonly Channel<ChapterNotificationPayload> _queue = Channel.CreateBounded<ChapterNotificationPayload>(
        new BoundedChannelOptions(256) { SingleReader = true, FullMode = BoundedChannelFullMode.Wait });

    public bool TryEnqueue(ChapterNotificationPayload payload)
    {
        if (_queue.Writer.TryWrite(payload))
        {
            return true;
        }

        _logger.LogWarning("Hàng đợi thông báo chapters đã đầy, bỏ qua thông báo cho UserId {UserId}", payload.UserId);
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
                    var client = scope.ServiceProvider.GetRequiredService<IChapterNotificationClient>();
                    await client.SendNotificationAsync(payload, stoppingToken);
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    _logger.LogError(exception, "Lỗi khi gửi thông báo chapters cho UserId {UserId}", payload.UserId);
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }
}
