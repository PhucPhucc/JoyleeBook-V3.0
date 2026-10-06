using JoyleeBook.Community.Api.Entities;

namespace JoyleeBook.Community.Api.Repositories.Interfaces;

public interface IContentReportRepository
{
    Task<bool> ExistsAsync(ReportTargetType type, Guid targetId, Guid reporterId, CancellationToken cancellationToken);
    Task<bool> TryAddAsync(ContentReport report, CancellationToken cancellationToken);
    Task<(IReadOnlyList<ContentReport> Items, int TotalCount)> GetPageAsync(
        ReportTargetType? type, ContentReportStatus? status, int skip, int take, CancellationToken cancellationToken);
}
