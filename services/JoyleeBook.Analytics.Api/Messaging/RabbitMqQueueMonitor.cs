using JoyleeBook.Analytics.Api.Services.Interfaces;

namespace JoyleeBook.Analytics.Api.Messaging;

public sealed class RabbitMqQueueMonitor(
    RabbitMqConnectionProvider connections,
    ILogger<RabbitMqQueueMonitor> logger) : IInteractionQueueMonitor
{
    public async Task<InteractionQueueStatus?> GetStatusAsync(CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(3));
        try
        {
            var connection = await connections.GetConnectionAsync(timeout.Token);
            await using var channel = await connection.CreateChannelAsync(cancellationToken: timeout.Token);
            // Topology do consumer/publisher khai báo; queue chưa tồn tại thì passive declare lỗi và trả null.
            var queue = await channel.QueueDeclarePassiveAsync(RabbitMqTopology.InteractionQueue, timeout.Token);
            var deadLetter = await channel.QueueDeclarePassiveAsync(RabbitMqTopology.InteractionDeadLetterQueue, timeout.Token);
            return new InteractionQueueStatus(queue.MessageCount, queue.ConsumerCount, deadLetter.MessageCount);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Không đọc được trạng thái queue tương tác.");
            return null;
        }
    }
}
