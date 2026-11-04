using JoyleeBook.Community.Api.Entities;

namespace JoyleeBook.Community.Api.Repositories.Interfaces;

public interface IContentReportRepository
{
    Task<bool> ExistsAsync(ReportTargetType type, Guid targetId, Guid reporterId, CancellationToken cancellationToken);
    Task<bool> TryAddAsync(ContentReport report, CancellationToken cancellationToken);
    Task<(IReadOnlyList<ContentReport> Items, int TotalCount)> GetPageAsync(
        ReportTargetType? type, ContentReportStatus? status, int skip, int take, CancellationToken cancellationToken);
    Task<ContentReport?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    /// <summary>Chỉ cập nhật khi báo cáo còn Pending; trả false nếu đã có người xử lý trước.</summary>
    Task<bool> TryHandleAsync(Guid id, ContentReportStatus status, Guid moderatorId, string? note,
        DateTime handledAt, CancellationToken cancellationToken);
    Task<int> DeletePendingForChapterAsync(Guid chapterId, CancellationToken cancellationToken);
    Task<int> DeletePendingForStoryAsync(Guid storyId, CancellationToken cancellationToken);
}
