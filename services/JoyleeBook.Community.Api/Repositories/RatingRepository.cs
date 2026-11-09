using Microsoft.EntityFrameworkCore;
using JoyleeBook.Community.Api.Data;
using JoyleeBook.Community.Api.DTOs.Responses;
using JoyleeBook.Community.Api.Entities;
using JoyleeBook.Community.Api.Repositories.Interfaces;

namespace JoyleeBook.Community.Api.Repositories;

// Repository: chỉ truy cập DB bảng Ratings, không chứa nghiệp vụ
public class RatingRepository : IRatingRepository
{
    private readonly CommunityDbContext _context;

    public RatingRepository(CommunityDbContext context)
    {
        _context = context;
    }
    // Tìm đánh giá của 1 user cho 1 truyện (có tracking để còn sửa/xóa)
    public async Task<Rating?> GetByUserAndSeriesAsync(Guid seriesId, Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.Ratings
            .FirstOrDefaultAsync(r => r.SeriesId == seriesId && r.UserId == userId, cancellationToken);
    }

    // Thống kê đánh giá của 1 truyện
    public async Task<SeriesRatingSummaryResponse> GetSummaryBySeriesAsync(Guid seriesId, CancellationToken cancellationToken = default)
    {
        // GROUP BY Score ngay trong SQL => { số sao: số lượt }
        var counts = await _context.Ratings
            .Where(r => r.SeriesId == seriesId)
            .GroupBy(r => r.Score)
            .Select(g => new { Score = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Score, x => x.Count, cancellationToken);

        // Đủ 5 mức sao, mức nào không có lượt thì = 0
        var distribution = Enumerable.Range(1, 5)
            .ToDictionary(score => score, score => counts.GetValueOrDefault(score));

        // Tổng lượt và điểm trung bình (làm tròn 1 chữ số)
        var total = distribution.Values.Sum();
        var average = total > 0
            ? Math.Round(distribution.Sum(d => d.Key * d.Value) / (double)total, 1)
            : 0.0;

        return new SeriesRatingSummaryResponse(seriesId, average, total, distribution);
    }

    // Thống kê rút gọn nhiều truyện trong 1 truy vấn; truyện chưa có đánh giá không có trong kết quả
    public async Task<IReadOnlyList<SeriesRatingBriefResponse>> GetBriefsBySeriesAsync(
        IReadOnlyCollection<Guid> seriesIds,
        CancellationToken cancellationToken = default)
    {
        var rows = await _context.Ratings
            .Where(r => seriesIds.Contains(r.SeriesId))
            .GroupBy(r => r.SeriesId)
            .Select(g => new { SeriesId = g.Key, Total = g.Count(), Average = g.Average(r => (double)r.Score) })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new SeriesRatingBriefResponse(row.SeriesId, Math.Round(row.Average, 1), row.Total))
            .ToList();
    }

    // Add/Update/Delete chỉ đánh dấu thay đổi, SaveChangesAsync mới ghi xuống DB
    public async Task AddAsync(Rating rating, CancellationToken cancellationToken = default)
    {
        await _context.Ratings.AddAsync(rating, cancellationToken);
    }

    public void Update(Rating rating)
    {
        _context.Ratings.Update(rating);
    }

    public void Delete(Rating rating)
    {
        _context.Ratings.Remove(rating);
    }

    // Ghi mọi thay đổi xuống DB trong 1 transaction
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }
}
