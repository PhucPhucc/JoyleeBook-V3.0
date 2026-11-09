using Microsoft.EntityFrameworkCore;
using JoyleeBook.Community.Api.Data;
using JoyleeBook.Community.Api.Entities;
using JoyleeBook.Community.Api.Repositories.Interfaces;

namespace JoyleeBook.Community.Api.Repositories;

// Repository: chỉ truy cập DB bảng CommentReports
public class CommentReportRepository : ICommentReportRepository
{
    private readonly CommunityDbContext _context;

    public CommentReportRepository(CommunityDbContext context)
    {
        _context = context;
    }
    // Kiểm tra user này đã báo cáo bình luận này chưa (chống báo cáo trùng)
    public async Task<bool> ExistsAsync(Guid commentId, Guid reporterUserId, CancellationToken cancellationToken = default)
    {
        return await _context.CommentReports
            .AnyAsync(r => r.CommentId == commentId && r.ReporterUserId == reporterUserId, cancellationToken);
    }

    // Danh sách báo cáo cho kiểm duyệt viên, có phân trang
    public async Task<(IReadOnlyList<CommentReport> Items, int TotalCount)> GetPageAsync(
        CommentReportStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.CommentReports
            .AsNoTracking()
            // Include: JOIN lấy kèm nội dung bình luận bị báo cáo (cùng database nên được phép)
            .Include(r => r.Comment)
            .AsQueryable();

        // Lọc theo trạng thái nếu có (vd: chỉ Pending)
        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status.Value);
        }

        // Đếm tổng, rồi lấy 1 trang mới nhất trước
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public Task<CommentReport?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.CommentReports
            .AsNoTracking()
            .Include(r => r.Comment)
            .SingleOrDefaultAsync(r => r.Id == id, cancellationToken);

    // Cập nhật trạng thái và ẩn bình luận trong cùng transaction; điều kiện Status == Pending
    // để hai kiểm duyệt viên không ghi đè nhau.
    public async Task<bool> TryHandleAsync(Guid id, CommentReportStatus status, Guid moderatorId, string? note,
        DateTime handledAt, bool hideComment, CancellationToken cancellationToken = default)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        var updated = await _context.CommentReports
            .Where(r => r.Id == id && r.Status == CommentReportStatus.Pending)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(r => r.Status, status)
                .SetProperty(r => r.HandledAt, handledAt)
                .SetProperty(r => r.HandledByUserId, moderatorId)
                .SetProperty(r => r.ModeratorNote, note), cancellationToken);

        if (updated != 1)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        if (hideComment)
        {
            var commentId = await _context.CommentReports
                .Where(r => r.Id == id)
                .Select(r => r.CommentId)
                .SingleAsync(cancellationToken);

            await _context.Comments
                .Where(c => c.Id == commentId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(c => c.IsHidden, true), cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    // Đánh dấu thêm báo cáo, SaveChangesAsync mới ghi xuống DB
    public async Task AddAsync(CommentReport report, CancellationToken cancellationToken = default)
    {
        await _context.CommentReports.AddAsync(report, cancellationToken);
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }
}
