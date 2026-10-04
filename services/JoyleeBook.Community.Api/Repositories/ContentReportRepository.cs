using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using JoyleeBook.Community.Api.Data;
using JoyleeBook.Community.Api.Entities;
using JoyleeBook.Community.Api.Repositories.Interfaces;

namespace JoyleeBook.Community.Api.Repositories;

public sealed class ContentReportRepository(CommunityDbContext context) : IContentReportRepository
{
    public const string UniqueIndexName = "IX_ContentReports_TargetType_TargetId_ReporterUserId";

    public Task<bool> ExistsAsync(ReportTargetType type, Guid targetId, Guid reporterId, CancellationToken cancellationToken) =>
        context.ContentReports.AnyAsync(r => r.TargetType == type && r.TargetId == targetId
            && r.ReporterUserId == reporterId, cancellationToken);

    public async Task<bool> TryAddAsync(ContentReport report, CancellationToken cancellationToken)
    {
        context.ContentReports.Add(report);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException sql
            && sql.Errors.Cast<SqlError>().Any(e => e.Number is 2601 or 2627
                && e.Message.Contains(UniqueIndexName, StringComparison.Ordinal)))
        {
            context.Entry(report).State = EntityState.Detached;
            return false;
        }
    }

    public async Task<(IReadOnlyList<ContentReport> Items, int TotalCount)> GetPageAsync(
        ReportTargetType? type, ContentReportStatus? status, int skip, int take, CancellationToken cancellationToken)
    {
        var query = context.ContentReports.AsNoTracking();
        if (type.HasValue) query = query.Where(r => r.TargetType == type.Value);
        if (status.HasValue) query = query.Where(r => r.Status == status.Value);
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(r => r.CreatedAt).ThenBy(r => r.Id)
            .Skip(skip).Take(take).ToListAsync(cancellationToken);
        return (items, total);
    }
}
