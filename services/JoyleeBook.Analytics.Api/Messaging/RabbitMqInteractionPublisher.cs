using System.Text.Json;
using JoyleeBook.Analytics.Api.Services.Interfaces;
using RabbitMQ.Client;

namespace JoyleeBook.Analytics.Api.Messaging;

/// <summary>
/// Publisher bật publisher confirms + <c>mandatory</c>: chỉ báo thành công khi broker đã lưu và route message tới queue.
/// Các request lần lượt dùng chung một channel (khóa <c>_gate</c>); trong một request, cả lô được publish liên tiếp rồi
/// chờ xác nhận chung. Lỗi giữa lô có thể để lại một phần message đã vào queue dù trả false, nên caller retry phải gửi lại
/// cùng EventId để consumer bỏ qua bản trùng.
/// </summary>
public sealed class RabbitMqInteractionPublisher : IInteractionPublisher, IAsyncDisposable
{
    private readonly RabbitMqConnectionProvider _connections;
    private readonly ILogger<RabbitMqInteractionPublisher> _logger;

    public RabbitMqInteractionPublisher(
        RabbitMqConnectionProvider connections,
        ILogger<RabbitMqInteractionPublisher> logger)
    {
        _connections = connections;
        _logger = logger;
    }
    private static readonly TimeSpan PublishTimeout = TimeSpan.FromSeconds(5);
    private readonly SemaphoreSlim _gate = new(1, 1);
    private IChannel? _channel;

    public async Task<bool> PublishAsync(
        IReadOnlyList<InteractionRecordedMessage> messages,
        CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(PublishTimeout);
        try
        {
            await _gate.WaitAsync(timeout.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return false;
        }

        try
        {
            var channel = await GetChannelAsync(timeout.Token);
            // Gửi cả lô rồi chờ xác nhận chung, thay vì chờ từng message một.
            var confirmations = messages.Select(message => channel.BasicPublishAsync(
                RabbitMqTopology.Exchange,
                RabbitMqTopology.InteractionRecordedRoutingKey,
                mandatory: true,
                basicProperties: new BasicProperties
                {
                    MessageId = message.EventId.ToString(),
                    Type = message.Type,
                    ContentType = "application/json",
                    DeliveryMode = DeliveryModes.Persistent,
                    Timestamp = new AmqpTimestamp(new DateTimeOffset(message.OccurredAt).ToUnixTimeSeconds())
                },
                body: JsonSerializer.SerializeToUtf8Bytes(message, InteractionRecordedMessage.SerializerOptions),
                cancellationToken: timeout.Token).AsTask());
            await Task.WhenAll(confirmations);
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "RabbitMQ không nhận {Count} tương tác.", messages.Count);
            await ResetChannelAsync();
            return false;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<IChannel> GetChannelAsync(CancellationToken cancellationToken)
    {
        if (_channel is { IsOpen: true } channel)
            return channel;

        await ResetChannelAsync();
        var connection = await _connections.GetConnectionAsync(cancellationToken);
        channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
            cancellationToken);
        await RabbitMqTopology.DeclareAsync(channel, cancellationToken);
        _channel = channel;
        return channel;
    }

    private async Task ResetChannelAsync()
    {
        if (_channel is null)
            return;

        try
        {
            await _channel.DisposeAsync();
        }
        catch (Exception exception)
        {
            _logger.LogDebug(exception, "Bỏ qua lỗi khi đóng channel publisher.");
        }

        _channel = null;
    }

    public async ValueTask DisposeAsync()
    {
        await ResetChannelAsync();
        _gate.Dispose();
    }
}
