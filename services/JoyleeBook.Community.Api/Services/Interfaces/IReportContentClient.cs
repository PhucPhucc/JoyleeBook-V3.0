using JoyleeBook.Community.Api.Common;
using JoyleeBook.Community.Api.Entities;

namespace JoyleeBook.Community.Api.Services.Interfaces;

// Gọi endpoint nội bộ của Series/Chapters để ẩn nội dung khi report được xác nhận vi phạm.
public interface IReportContentClient
{
    Task<Result> HideAsync(ReportTargetType type, Guid targetId, CancellationToken cancellationToken);
}
