using System.Threading.Channels;
using JoyleeBook.Community.Api.Services.Interfaces;

namespace JoyleeBook.Community.Api.Services;

// Gửi thông báo kết quả xử lý báo cáo ngoài vòng đời request: kiểm duyệt viên không phải chờ Notification
// và việc hủy request không ảnh hưởng. Best-effort: thông báo còn trong hàng đợi sẽ mất khi API dừng.
public sealed class ReportNotificationDispatcher : BackgroundService, IReportNotificationQueue
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ReportNotificationDispatcher> _logger;

    public ReportNotificationDispatcher(
        IServiceScopeFactory scopeFactory,
        ILogger<ReportNotificationDispatcher> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }
    private readonly Channel<ReportNotificationPayload> _queue = Channel.CreateBounded<ReportNotificationPayload>(
        new BoundedChannelOptions(256) { SingleReader = true, FullMode = BoundedChannelFullMode.Wait });

    public bool TryEnqueue(ReportNotificationPayload payload)
    {
        if (_queue.Writer.TryWrite(payload))
            return true;
        _logger.LogWarning("Hàng đợi thông báo đầy, bỏ qua thông báo cho user {UserId}", payload.ReporterUserId);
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
                    var client = scope.ServiceProvider.GetRequiredService<IReportNotificationClient>();
                    await client.NotifyReportHandledAsync(payload, stoppingToken);
                }
                // Lỗi bất ngờ không được thoát khỏi BackgroundService, nếu không .NET 8 sẽ dừng cả API.
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    _logger.LogError(exception, "Lỗi khi gửi thông báo cho user {UserId}", payload.ReporterUserId);
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }
}
