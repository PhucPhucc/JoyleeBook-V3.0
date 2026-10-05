using JoyleeBook.Community.Api.Entities;

namespace JoyleeBook.Community.Api.Repositories.Interfaces;

public interface ICommentRepository
{
    Task<Comment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Comment> Items, int TotalCount)> GetPageAsync(Guid? seriesId, Guid? chapterId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task AddAsync(Comment comment, CancellationToken cancellationToken = default);
    void Update(Comment comment);
    void Delete(Comment comment);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
