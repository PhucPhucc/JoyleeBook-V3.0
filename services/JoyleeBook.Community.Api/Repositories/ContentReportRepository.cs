using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using JoyleeBook.Community.Api.Data;
using JoyleeBook.Community.Api.Entities;
using JoyleeBook.Community.Api.Repositories.Interfaces;

namespace JoyleeBook.Community.Api.Repositories;

public sealed class ContentReportRepository : IContentReportRepository
{
    private readonly CommunityDbContext _context;

    public ContentReportRepository(CommunityDbContext context)
    {
        _context = context;
    }
    public const string UniqueIndexName = "IX_ContentReports_TargetType_TargetId_ReporterUserId";

    public Task<bool> ExistsAsync(ReportTargetType type, Guid targetId, Guid reporterId, CancellationToken cancellationToken) =>
        _context.ContentReports.AnyAsync(r => r.TargetType == type && r.TargetId == targetId
            && r.ReporterUserId == reporterId, cancellationToken);

    public async Task<bool> TryAddAsync(ContentReport report, CancellationToken cancellationToken)
    {
        _context.ContentReports.Add(report);
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException sql
            && sql.Errors.Cast<SqlError>().Any(e => e.Number is 2601 or 2627
                && e.Message.Contains(UniqueIndexName, StringComparison.Ordinal)))
        {
            _context.Entry(report).State = EntityState.Detached;
            return false;
        }
    }

    public async Task<(IReadOnlyList<ContentReport> Items, int TotalCount)> GetPageAsync(
        ReportTargetType? type, ContentReportStatus? status, int skip, int take, CancellationToken cancellationToken)
    {
        var query = _context.ContentReports.AsNoTracking();
        if (type.HasValue) query = query.Where(r => r.TargetType == type.Value);
        if (status.HasValue) query = query.Where(r => r.Status == status.Value);
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(r => r.CreatedAt).ThenBy(r => r.Id)
            .Skip(skip).Take(take).ToListAsync(cancellationToken);
        return (items, total);
    }

    public Task<ContentReport?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        _context.ContentReports.AsNoTracking().SingleOrDefaultAsync(r => r.Id == id, cancellationToken);

    // Điều kiện Status == Pending trong cùng câu UPDATE để hai kiểm duyệt viên không ghi đè nhau.
    public async Task<bool> TryHandleAsync(Guid id, ContentReportStatus status, Guid moderatorId, string? note,
        DateTime handledAt, CancellationToken cancellationToken) =>
        await _context.ContentReports
            .Where(r => r.Id == id && r.Status == ContentReportStatus.Pending)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(r => r.Status, status)
                .SetProperty(r => r.HandledAt, handledAt)
                .SetProperty(r => r.HandledByUserId, moderatorId)
                .SetProperty(r => r.ModeratorNote, note), cancellationToken) == 1;

    public Task<int> DeletePendingForChapterAsync(Guid chapterId, CancellationToken cancellationToken) =>
        _context.ContentReports
            .Where(r => r.TargetType == ReportTargetType.Chapter
                && r.TargetId == chapterId
                && r.Status == ContentReportStatus.Pending)
            .ExecuteDeleteAsync(cancellationToken);

    // StoryId là Series.Id nên xóa series cũng dọn report Pending của mọi chapter thuộc series.
    public Task<int> DeletePendingForStoryAsync(Guid storyId, CancellationToken cancellationToken) =>
        _context.ContentReports
            .Where(r => r.StoryId == storyId && r.Status == ContentReportStatus.Pending)
            .ExecuteDeleteAsync(cancellationToken);
}
