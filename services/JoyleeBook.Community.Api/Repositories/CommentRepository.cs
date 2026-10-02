using Microsoft.EntityFrameworkCore;
using JoyleeBook.Community.Api.Data;
using JoyleeBook.Community.Api.Entities;
using JoyleeBook.Community.Api.Repositories.Interfaces;

namespace JoyleeBook.Community.Api.Repositories;

public class CommentRepository(CommunityDbContext context) : ICommentRepository
{
    public async Task<Comment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await context.Comments.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<(IReadOnlyList<Comment> Items, int TotalCount)> GetPageAsync(
        Guid? seriesId,
        Guid? chapterId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = context.Comments.AsNoTracking();

        if (seriesId.HasValue)
        {
            query = query.Where(c => c.SeriesId == seriesId.Value);
        }

        if (chapterId.HasValue)
        {
            query = query.Where(c => c.ChapterId == chapterId.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(c => c.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task AddAsync(Comment comment, CancellationToken cancellationToken = default)
    {
        await context.Comments.AddAsync(comment, cancellationToken);
    }

    public void Update(Comment comment)
    {
        context.Comments.Update(comment);
    }

    public void Delete(Comment comment)
    {
        context.Comments.Remove(comment);
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await context.SaveChangesAsync(cancellationToken);
    }
}
