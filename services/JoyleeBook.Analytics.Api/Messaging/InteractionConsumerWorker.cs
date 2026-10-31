using System.Threading.Channels;
using JoyleeBook.Analytics.Api.Entities;
using JoyleeBook.Analytics.Api.Repositories.Interfaces;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace JoyleeBook.Analytics.Api.Messaging;

/// <summary>
/// Đọc <c>interaction.recorded.v1</c> từ queue rồi ghi AnalyticsDb theo lô, tách hẳn khỏi request đã trả 202.
/// Chỉ ack sau khi database commit; database lỗi thì message được trả lại queue sau một khoảng chờ, broker giữ tới khi ghi được.
/// Message sai hợp đồng đi sang dead-letter. Giao lại cùng message không tạo bản ghi trùng vì Id = EventId.
/// </summary>
public sealed class InteractionConsumerWorker(
    RabbitMqConnectionProvider connections,
    IServiceScopeFactory scopes,
    IOptions<RabbitMqOptions> options,
    TimeProvider time,
    ILogger<InteractionConsumerWorker> logger) : BackgroundService
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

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
                logger.LogWarning(exception, "Consumer tương tác mất kết nối RabbitMQ; thử lại sau {Seconds} giây.",
                    RetryDelay.TotalSeconds);
            }

            try
            {
                await Task.Delay(RetryDelay, time, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private async Task ConsumeAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        var connection = await connections.GetConnectionAsync(stoppingToken);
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
        logger.LogInformation("Đang nhận tương tác từ queue {Queue}.", RabbitMqTopology.InteractionQueue);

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
            logger.LogWarning("Message tương tác sai hợp đồng (delivery {Tag}) được chuyển sang dead-letter.", invalid.Tag);
            await channel.BasicNackAsync(invalid.Tag, multiple: false, requeue: false, stoppingToken);
        }

        var valid = batch.Where(d => d.Message is not null).ToList();
        if (valid.Count == 0)
            return;

        // Lô theo đúng thứ tự giao nên ack/nack "multiple" tới tag cuối chỉ chạm các message của lô này.
        var lastTag = valid[^1].Tag;
        try
        {
            var recordedAt = time.GetUtcNow().UtcDateTime;
            var events = valid.Select(d => ToEntity(d.Message!, recordedAt)).ToList();
            await using var scope = scopes.CreateAsyncScope();
            var repository = scope.ServiceProvider.GetRequiredService<IInteractionEventRepository>();
            var added = await repository.AddMissingAsync(events, stoppingToken);
            await channel.BasicAckAsync(lastTag, multiple: true, stoppingToken);
            logger.LogDebug("Đã ghi {Added}/{Received} tương tác.", added, valid.Count);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Đang dừng: không ack, broker giao lại khi channel đóng.
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Không ghi được {Count} tương tác; trả lại queue sau {Seconds} giây.",
                valid.Count, RetryDelay.TotalSeconds);
            await Task.Delay(RetryDelay, time, stoppingToken);
            await channel.BasicNackAsync(lastTag, multiple: true, requeue: true, stoppingToken);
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
