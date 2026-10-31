using JoyleeBook.Analytics.Api.Messaging;

namespace JoyleeBook.Analytics.Api.Services.Interfaces;

public interface IInteractionPublisher
{
    /// <summary>
    /// Đưa các message lên broker và chờ broker xác nhận đã route vào queue; không ghi database.
    /// Trả false khi broker không nhận (mất kết nối, timeout, không route được).
    /// </summary>
    Task<bool> PublishAsync(IReadOnlyList<InteractionRecordedMessage> messages, CancellationToken cancellationToken);
}
