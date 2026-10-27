using JoyleeBook.Community.Api.Entities;

namespace JoyleeBook.Community.Api.Services.Interfaces;

public interface IReportNotificationQueue
{
    // Không chờ Notification; trả false khi hàng đợi đầy và thông báo bị bỏ qua.
    bool TryEnqueue(ContentReport report);
}
