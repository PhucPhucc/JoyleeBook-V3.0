using Microsoft.EntityFrameworkCore;
using JoyleeBook.Community.Api.Data;
using JoyleeBook.Community.Api.Entities;
using JoyleeBook.Community.Api.Repositories.Interfaces;

namespace JoyleeBook.Community.Api.Repositories;

// Repository: chỉ truy cập DB bảng Comments, không chứa nghiệp vụ
public class CommentRepository : ICommentRepository
{
    private readonly CommunityDbContext _context;

    public CommentRepository(CommunityDbContext context)
    {
        _context = context;
    }
    // Lấy 1 bình luận (có tracking vì Service sẽ sửa/xóa nó)
    public async Task<Comment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Comments.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    // Lấy 1 trang bình luận, lọc theo truyện hoặc chương
    public async Task<(IReadOnlyList<Comment> Items, int TotalCount)> GetPageAsync(
        Guid? seriesId,
        Guid? chapterId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        // Chỉ đọc => AsNoTracking cho nhẹ; query chưa chạy cho tới ToListAsync/CountAsync
        // Bình luận bị kiểm duyệt ẩn không hiển thị công khai.
        var query = _context.Comments.AsNoTracking().Where(c => !c.IsHidden);

        // Lọc theo bộ truyện (tab Thảo luận & Đánh giá)
        if (seriesId.HasValue)
        {
            query = query.Where(c => c.SeriesId == seriesId.Value);
        }

        // Lọc theo chương (cuối trang đọc)
        if (chapterId.HasValue)
        {
            query = query.Where(c => c.ChapterId == chapterId.Value);
        }

        // Đếm tổng để tính số trang
        var totalCount = await query.CountAsync(cancellationToken);
        // Mới nhất trước, bỏ qua các trang trước (Skip) rồi lấy đúng 1 trang (Take)
        var items = await query
            .OrderByDescending(c => c.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    // Add/Update/Delete chỉ đánh dấu thay đổi, SaveChangesAsync mới ghi xuống DB
    public async Task AddAsync(Comment comment, CancellationToken cancellationToken = default)
    {
        await _context.Comments.AddAsync(comment, cancellationToken);
    }

    public void Update(Comment comment)
    {
        _context.Comments.Update(comment);
    }

    public void Delete(Comment comment)
    {
        _context.Comments.Remove(comment);
    }

    // Ghi mọi thay đổi xuống DB trong 1 transaction
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }
}
