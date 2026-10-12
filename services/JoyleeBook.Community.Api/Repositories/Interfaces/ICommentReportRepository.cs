using JoyleeBook.Community.Api.Entities;

namespace JoyleeBook.Community.Api.Repositories.Interfaces;

public interface ICommentReportRepository
{
    Task<bool> ExistsAsync(Guid commentId, Guid reporterUserId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<CommentReport> Items, int TotalCount)> GetPageAsync(CommentReportStatus? status, int page, int pageSize, CancellationToken cancellationToken = default);
    Task AddAsync(CommentReport report, CancellationToken cancellationToken = default);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
