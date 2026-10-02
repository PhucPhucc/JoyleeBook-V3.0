using Microsoft.EntityFrameworkCore;
using JoyleeBook.Community.Api.Data;
using JoyleeBook.Community.Api.Entities;
using JoyleeBook.Community.Api.Repositories.Interfaces;

namespace JoyleeBook.Community.Api.Repositories;

public class CommentReportRepository(CommunityDbContext context) : ICommentReportRepository
{
    public async Task<bool> ExistsAsync(Guid commentId, Guid reporterUserId, CancellationToken cancellationToken = default)
    {
        return await context.CommentReports
            .AnyAsync(r => r.CommentId == commentId && r.ReporterUserId == reporterUserId, cancellationToken);
    }

    public async Task<(IReadOnlyList<CommentReport> Items, int TotalCount)> GetPageAsync(
        CommentReportStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = context.CommentReports
            .AsNoTracking()
            .Include(r => r.Comment)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task AddAsync(CommentReport report, CancellationToken cancellationToken = default)
    {
        await context.CommentReports.AddAsync(report, cancellationToken);
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await context.SaveChangesAsync(cancellationToken);
    }
}
