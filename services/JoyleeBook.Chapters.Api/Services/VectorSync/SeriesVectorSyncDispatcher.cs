using System.Threading.Channels;
using JoyleeBook.Chapters.Api.Services.VectorSync.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace JoyleeBook.Chapters.Api.Services.VectorSync;

public sealed class SeriesVectorSyncDispatcher : BackgroundService, ISeriesVectorSyncQueue
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<SeriesVectorSyncDispatcher> _logger;

    public SeriesVectorSyncDispatcher(
        IServiceScopeFactory scopeFactory,
        ILogger<SeriesVectorSyncDispatcher> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }
    private const int MaxAttempts = 5;

    private readonly Channel<SyncWorkItem> _queue = Channel.CreateBounded<SyncWorkItem>(
        new BoundedChannelOptions(256)
        {
            SingleReader = true,
            FullMode = BoundedChannelFullMode.DropOldest
        });

    public bool TryEnqueue(Guid seriesId)
    {
        if (seriesId == Guid.Empty)
        {
            return false;
        }

        return _queue.Writer.TryWrite(new SyncWorkItem(seriesId, 0));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var item in _queue.Reader.ReadAllAsync(stoppingToken))
            {
                try
                {
                    await using var scope = _scopeFactory.CreateAsyncScope();
                    var client = scope.ServiceProvider.GetRequiredService<ISeriesVectorSyncClient>();
                    var succeeded = await client.NotifySeriesUpdatedAsync(item.SeriesId, stoppingToken);

                    if (!succeeded && item.Attempt + 1 < MaxAttempts)
                    {
                        ScheduleRetry(item with { Attempt = item.Attempt + 1 }, stoppingToken);
                    }
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    _logger.LogError(
                        exception,
                        "Lỗi khi gửi yêu cầu đồng bộ Vector DB cho SeriesId {SeriesId}.",
                        item.SeriesId);

                    if (item.Attempt + 1 < MaxAttempts)
                    {
                        ScheduleRetry(item with { Attempt = item.Attempt + 1 }, stoppingToken);
                    }
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    private void ScheduleRetry(SyncWorkItem retryItem, CancellationToken stoppingToken)
    {
        var delaySeconds = Math.Min(60, 5 * (1 << (retryItem.Attempt - 1)));
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(delaySeconds), stoppingToken);
                _queue.Writer.TryWrite(retryItem);
            }
            catch (OperationCanceledException)
            {
            }
        }, stoppingToken);
    }

    private sealed record SyncWorkItem(Guid SeriesId, int Attempt);
}
