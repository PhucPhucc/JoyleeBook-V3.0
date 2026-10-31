namespace JoyleeBook.Analytics.Api.Services.Interfaces;

public interface IInteractionQueueMonitor
{
    /// <summary>Số message đang chờ, số consumer và số message dead-letter; null khi broker không truy cập được.</summary>
    Task<InteractionQueueStatus?> GetStatusAsync(CancellationToken cancellationToken);
}

public sealed record InteractionQueueStatus(uint Pending, uint Consumers, uint DeadLettered);
