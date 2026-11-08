using JoyleeBook.Community.Api.Entities;

namespace JoyleeBook.Community.Api.Repositories.Interfaces;

public interface ICommentReportRepository
{
    Task<bool> ExistsAsync(Guid commentId, Guid reporterUserId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<CommentReport> Items, int TotalCount)> GetPageAsync(CommentReportStatus? status, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<CommentReport?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> TryHandleAsync(Guid id, CommentReportStatus status, Guid moderatorId, string? note,
        DateTime handledAt, bool hideComment, CancellationToken cancellationToken = default);
    Task AddAsync(CommentReport report, CancellationToken cancellationToken = default);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
