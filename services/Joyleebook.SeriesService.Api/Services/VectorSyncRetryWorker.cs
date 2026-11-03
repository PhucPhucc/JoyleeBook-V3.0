using System.Threading.Channels;
using JoyleeBook.SeriesService.Api.Options;
using JoyleeBook.SeriesService.Api.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace JoyleeBook.SeriesService.Api.Services;

public sealed class VectorSyncRetryWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<VectorSearchOptions> options,
    ILogger<VectorSyncRetryWorker> logger) : BackgroundService, IVectorSyncSignal
{
    private readonly Channel<bool> _signal = Channel.CreateBounded<bool>(
        new BoundedChannelOptions(1) { SingleReader = true, FullMode = BoundedChannelFullMode.DropOldest });

    public void NotifyWorkAvailable() => _signal.Writer.TryWrite(true);

    public async ValueTask<bool> WaitForWorkOrTimeoutAsync(TimeSpan timeout, CancellationToken cancellationToken)
    {
        using var delayCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        delayCts.CancelAfter(timeout);

        try
        {
            return await _signal.Reader.WaitToReadAsync(delayCts.Token)
                && _signal.Reader.TryRead(out _);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return false;
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Chờ ngắn để SeriesDataSeeder và Chapters API khởi tạo xong dữ liệu mẫu.
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            return;
        }

        await RunInitialBackfillSafeAsync(stoppingToken);

        var intervalSeconds = Math.Max(5, options.Value.RetryIntervalSeconds);
        var pollInterval = TimeSpan.FromSeconds(intervalSeconds);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var syncService = scope.ServiceProvider.GetRequiredService<ISeriesVectorSyncService>();
                await syncService.ProcessDueJobsBatchAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Lỗi không mong muốn trong vòng lặp VectorSyncRetryWorker.");
            }

            try
            {
                await WaitForWorkOrTimeoutAsync(pollInterval, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }

    private async Task RunInitialBackfillSafeAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var syncService = scope.ServiceProvider.GetRequiredService<ISeriesVectorSyncService>();
            await syncService.EnqueueMissingPublishedSeriesAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Không thể kiểm tra danh sách Series cần backfill Vector DB lúc khởi động; worker sẽ tiếp tục thử lại ở chu kỳ sau.");
        }
    }
}
