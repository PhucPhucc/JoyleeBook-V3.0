using System.Threading.Channels;
using JoyleeBook.Analytics.Api.Entities;
using JoyleeBook.Analytics.Api.Repositories.Interfaces;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace JoyleeBook.Analytics.Api.Messaging;

/// <summary>
/// Đọc <c>interaction.recorded.v1</c> từ queue rồi ghi AnalyticsDb theo lô, tách hẳn khỏi request đã trả 202.
/// Chỉ ack sau khi database commit; database mất kết nối thì message được trả lại queue sau một khoảng chờ, broker giữ tới
/// khi ghi được. Message sai hợp đồng, hoặc vẫn ghi lỗi sau <see cref="MaxWriteAttempts"/> lần dù database vẫn kết nối được,
/// đi sang dead-letter để không chặn các message phía sau. Giao lại cùng message không tạo bản ghi trùng vì Id = EventId.
/// </summary>
public sealed class InteractionConsumerWorker : BackgroundService
{
    private readonly RabbitMqConnectionProvider _connections;
    private readonly IServiceScopeFactory _scopes;
    private readonly IOptions<RabbitMqOptions> _options;
    private readonly TimeProvider _time;
    private readonly ILogger<InteractionConsumerWorker> _logger;

    public InteractionConsumerWorker(
        RabbitMqConnectionProvider connections,
        IServiceScopeFactory scopes,
        IOptions<RabbitMqOptions> options,
        TimeProvider time,
        ILogger<InteractionConsumerWorker> logger)
    {
        _connections = connections;
        _scopes = scopes;
        _options = options;
        _time = time;
        _logger = logger;
    }
    private const int MaxWriteAttempts = 5;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

    // Số lần ghi lỗi của từng EventId khi database vẫn kết nối được; chỉ vòng đọc duy nhất truy cập nên không cần khóa.
    private readonly Dictionary<Guid, int> _failedAttempts = [];

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ConsumeAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                _logger.LogWarning(exception, "Consumer tương tác mất kết nối RabbitMQ; thử lại sau {Seconds} giây.",
                    RetryDelay.TotalSeconds);
            }

            try
            {
                await Task.Delay(RetryDelay, _time, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private async Task ConsumeAsync(CancellationToken stoppingToken)
    {
        var settings = _options.Value;
        var connection = await _connections.GetConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await RabbitMqTopology.DeclareAsync(channel, stoppingToken);
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: settings.PrefetchCount, global: false, stoppingToken);

        // Prefetch giới hạn số message chưa ack, nên hàng đợi nội bộ không bao giờ phải chặn quá lâu.
        var deliveries = Channel.CreateBounded<Delivery>(new BoundedChannelOptions(settings.PrefetchCount)
        {
            SingleReader = true,
            SingleWriter = true
        });
        channel.ChannelShutdownAsync += (_, _) =>
        {
            deliveries.Writer.TryComplete();
            return Task.CompletedTask;
        };

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, args) =>
        {
            // Body chỉ hợp lệ trong lúc handler chạy nên giải mã ngay tại đây.
            var message = InteractionRecordedMessage.TryDeserialize(args.Body.Span);
            await deliveries.Writer.WriteAsync(new Delivery(args.DeliveryTag, message), stoppingToken);
        };
        await channel.BasicConsumeAsync(RabbitMqTopology.InteractionQueue, autoAck: false, consumer, stoppingToken);
        _logger.LogInformation("Đang nhận tương tác từ queue {Queue}.", RabbitMqTopology.InteractionQueue);

        var batchWindow = TimeSpan.FromMilliseconds(Math.Max(50, settings.BatchWindowMilliseconds));
        var batch = new List<Delivery>(settings.PrefetchCount);
        while (await deliveries.Reader.WaitToReadAsync(stoppingToken))
        {
            await FillBatchAsync(deliveries.Reader, batch, settings.PrefetchCount, batchWindow, stoppingToken);
            await FlushAsync(channel, batch, stoppingToken);
            batch.Clear();
        }

        throw new InvalidOperationException("Channel consumer đã đóng.");
    }

    private static async Task FillBatchAsync(
        ChannelReader<Delivery> reader,
        List<Delivery> batch,
        int maxSize,
        TimeSpan window,
        CancellationToken stoppingToken)
    {
        using var windowToken = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        windowToken.CancelAfter(window);
        try
        {
            while (batch.Count < maxSize)
            {
                if (reader.TryRead(out var delivery))
                {
                    batch.Add(delivery);
                    continue;
                }

                if (!await reader.WaitToReadAsync(windowToken.Token))
                    return;
            }
        }
        catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
        {
            // Hết thời gian gom: ghi phần đã có.
        }
    }

    private async Task FlushAsync(IChannel channel, List<Delivery> batch, CancellationToken stoppingToken)
    {
        foreach (var invalid in batch.Where(d => d.Message is null))
        {
            _logger.LogWarning("Message tương tác sai hợp đồng (delivery {Tag}) được chuyển sang dead-letter.", invalid.Tag);
            await channel.BasicNackAsync(invalid.Tag, multiple: false, requeue: false, stoppingToken);
        }

        var valid = batch.Where(d => d.Message is not null).ToList();
        if (valid.Count == 0)
            return;

        // Lô theo đúng thứ tự giao nên ack/nack "multiple" tới tag cuối chỉ chạm các message của lô này.
        var lastTag = valid[^1].Tag;
        if (await TryWriteAsync(valid, stoppingToken))
        {
            await channel.BasicAckAsync(lastTag, multiple: true, stoppingToken);
            foreach (var delivery in valid)
                _failedAttempts.Remove(delivery.Message!.EventId);
            return;
        }

        // Database không kết nối được là lỗi tạm thời: trả cả lô lại queue, không tính vào số lần thử.
        if (!await IsDatabaseAvailableAsync(stoppingToken))
        {
            _logger.LogError("Không ghi được {Count} tương tác vì database không kết nối được; trả lại queue sau {Seconds} giây.",
                valid.Count, RetryDelay.TotalSeconds);
            await Task.Delay(RetryDelay, _time, stoppingToken);
            await channel.BasicNackAsync(lastTag, multiple: true, requeue: true, stoppingToken);
            return;
        }

        // Database vẫn chạy nên lỗi nằm ở dữ liệu: ghi từng message để cô lập message hỏng, phần còn lại vẫn được ghi.
        var retry = new List<Delivery>();
        foreach (var delivery in valid)
        {
            var eventId = delivery.Message!.EventId;
            if (await TryWriteAsync([delivery], stoppingToken))
            {
                await channel.BasicAckAsync(delivery.Tag, multiple: false, stoppingToken);
                _failedAttempts.Remove(eventId);
                continue;
            }

            var attempts = _failedAttempts.GetValueOrDefault(eventId) + 1;
            if (attempts < MaxWriteAttempts)
            {
                _failedAttempts[eventId] = attempts;
                retry.Add(delivery);
                continue;
            }

            _logger.LogError("Tương tác {EventId} ghi lỗi {Attempts} lần; chuyển sang dead-letter.", eventId, attempts);
            _failedAttempts.Remove(eventId);
            await channel.BasicNackAsync(delivery.Tag, multiple: false, requeue: false, stoppingToken);
        }

        if (retry.Count == 0)
            return;

        await Task.Delay(RetryDelay, _time, stoppingToken);
        foreach (var delivery in retry)
            await channel.BasicNackAsync(delivery.Tag, multiple: false, requeue: true, stoppingToken);
    }

    private async Task<bool> TryWriteAsync(IReadOnlyList<Delivery> deliveries, CancellationToken stoppingToken)
    {
        try
        {
            var recordedAt = _time.GetUtcNow().UtcDateTime;
            var events = deliveries.Select(d => ToEntity(d.Message!, recordedAt)).ToList();
            await using var scope = _scopes.CreateAsyncScope();
            var repository = scope.ServiceProvider.GetRequiredService<IInteractionEventRepository>();
            var added = await repository.AddMissingAsync(events, stoppingToken);
            _logger.LogDebug("Đã ghi {Added}/{Received} tương tác.", added, deliveries.Count);
            return true;
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Đang dừng: không ack, broker giao lại khi channel đóng.
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Không ghi được {Count} tương tác.", deliveries.Count);
            return false;
        }
    }

    private async Task<bool> IsDatabaseAvailableAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = _scopes.CreateAsyncScope();
            var repository = scope.ServiceProvider.GetRequiredService<IInteractionEventRepository>();
            return await repository.CanConnectAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static InteractionEvent ToEntity(InteractionRecordedMessage message, DateTime recordedAtUtc) => new()
    {
        Id = message.EventId,
        Type = message.Data.Kind,
        Target = message.Data.Target,
        SeriesId = message.Data.SeriesId,
        ChapterId = message.Data.ChapterId,
        UserId = message.Data.UserId,
        OccurredAtUtc = DateTime.SpecifyKind(message.OccurredAt, DateTimeKind.Utc),
        RecordedAtUtc = recordedAtUtc
    };

    private sealed record Delivery(ulong Tag, InteractionRecordedMessage? Message);
}
