using JoyleeBook.Community.Api.Entities;

namespace JoyleeBook.Community.Api.Services.Interfaces;

public interface IReportNotificationClient
{
    // Best-effort: trả false khi Notification lỗi, không bao giờ throw (trừ khi bị hủy).
    Task<bool> NotifyReportHandledAsync(ContentReport report, CancellationToken cancellationToken);
}
