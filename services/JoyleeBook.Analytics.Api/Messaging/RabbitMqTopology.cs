using RabbitMQ.Client;

namespace JoyleeBook.Analytics.Api.Messaging;

/// <summary>
/// Topology theo docs/RabbitMQ.md: topic exchange <c>joyleebook.events</c>, queue durable của Analytics và dead-letter riêng.
/// Publisher và consumer cùng khai báo (idempotent) để message <c>mandatory</c> luôn có queue nhận, kể cả khi consumer chưa chạy.
/// </summary>
public static class RabbitMqTopology
{
    public const string Exchange = "joyleebook.events";
    public const string DeadLetterExchange = "joyleebook.events.dlx";
    public const string InteractionQueue = "joyleebook.analytics.interactions";
    public const string InteractionDeadLetterQueue = "joyleebook.analytics.interactions.dead";
    public const string InteractionRecordedRoutingKey = "interaction.recorded.v1";

    public static async Task DeclareAsync(IChannel channel, CancellationToken cancellationToken)
    {
        await channel.ExchangeDeclareAsync(Exchange, ExchangeType.Topic, durable: true, autoDelete: false,
            cancellationToken: cancellationToken);
        await channel.ExchangeDeclareAsync(DeadLetterExchange, ExchangeType.Topic, durable: true, autoDelete: false,
            cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(InteractionDeadLetterQueue, durable: true, exclusive: false, autoDelete: false,
            cancellationToken: cancellationToken);
        await channel.QueueBindAsync(InteractionDeadLetterQueue, DeadLetterExchange, InteractionRecordedRoutingKey,
            cancellationToken: cancellationToken);

        // Message bị nack không requeue (sai định dạng/version) đi sang dead-letter giữ nguyên routing key.
        await channel.QueueDeclareAsync(InteractionQueue, durable: true, exclusive: false, autoDelete: false,
            arguments: new Dictionary<string, object?> { ["x-dead-letter-exchange"] = DeadLetterExchange },
            cancellationToken: cancellationToken);
        await channel.QueueBindAsync(InteractionQueue, Exchange, InteractionRecordedRoutingKey,
            cancellationToken: cancellationToken);
    }
}
