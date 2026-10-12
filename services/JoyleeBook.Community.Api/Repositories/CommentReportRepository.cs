using Microsoft.EntityFrameworkCore;
using JoyleeBook.Community.Api.Data;
using JoyleeBook.Community.Api.Entities;
using JoyleeBook.Community.Api.Repositories.Interfaces;

namespace JoyleeBook.Community.Api.Repositories;

// Repository: chỉ truy cập DB bảng CommentReports
public class CommentReportRepository(CommunityDbContext context) : ICommentReportRepository
{
    // Kiểm tra user này đã báo cáo bình luận này chưa (chống báo cáo trùng)
    public async Task<bool> ExistsAsync(Guid commentId, Guid reporterUserId, CancellationToken cancellationToken = default)
    {
        return await context.CommentReports
            .AnyAsync(r => r.CommentId == commentId && r.ReporterUserId == reporterUserId, cancellationToken);
    }

    // Danh sách báo cáo cho kiểm duyệt viên, có phân trang
    public async Task<(IReadOnlyList<CommentReport> Items, int TotalCount)> GetPageAsync(
        CommentReportStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = context.CommentReports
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

    // Đánh dấu thêm báo cáo, SaveChangesAsync mới ghi xuống DB
    public async Task AddAsync(CommentReport report, CancellationToken cancellationToken = default)
    {
        await context.CommentReports.AddAsync(report, cancellationToken);
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await context.SaveChangesAsync(cancellationToken);
    }
}
