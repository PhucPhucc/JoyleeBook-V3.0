using JoyleeBook.Community.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace JoyleeBook.Community.Api.Data;

/// <summary>
/// Seed Development: đánh giá sao của reader/author demo cho các Series mẫu đã xuất bản.
/// UserId khớp Authentication DemoDataSeeder, SeriesId khớp Series SeriesDataSeeder; danh sách ở docs/Seed-Data.md.
/// </summary>
public sealed class RatingDataSeeder
{
    private readonly CommunityDbContext _database;
    private readonly ILogger<RatingDataSeeder> _logger;

    public RatingDataSeeder(CommunityDbContext database, ILogger<RatingDataSeeder> logger)
    {
        _database = database;
        _logger = logger;
    }
    private static Guid UserId(int number) => Guid.Parse($"d0000000-0000-4000-8000-{number:D12}");

    private static Guid SeriesId(int number) => Guid.Parse($"e0000000-0000-4000-8000-{number:D12}");

    private static readonly Guid SampleSeriesId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid CompletedSeriesId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    // (Series, user, số sao); tác giả không tự đánh giá Series của mình.
    private static readonly (Guid SeriesId, int User, int Score)[] SampleRatings =
    [
        (SampleSeriesId, 1, 5), (SampleSeriesId, 4, 4), (SampleSeriesId, 5, 5), (SampleSeriesId, 7, 4), (SampleSeriesId, 8, 5),
        (CompletedSeriesId, 1, 4), (CompletedSeriesId, 4, 5), (CompletedSeriesId, 9, 4),
        (SeriesId(2), 1, 5), (SeriesId(2), 2, 4), (SeriesId(2), 5, 4), (SeriesId(2), 8, 5),
        (SeriesId(3), 1, 5), (SeriesId(3), 4, 3), (SeriesId(3), 8, 4),
        (SeriesId(5), 1, 4), (SeriesId(5), 2, 5), (SeriesId(5), 5, 5), (SeriesId(5), 9, 4),
        (SeriesId(6), 1, 3), (SeriesId(6), 4, 4), (SeriesId(6), 9, 4),
        (SeriesId(8), 1, 5), (SeriesId(8), 4, 4), (SeriesId(8), 5, 4), (SeriesId(8), 7, 5),
        (SeriesId(9), 1, 4), (SeriesId(9), 5, 4), (SeriesId(9), 8, 3)
    ];

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var seriesIds = SampleRatings.Select(rating => rating.SeriesId).Distinct().ToList();
        var existingPairs = (await _database.Ratings
                .Where(rating => seriesIds.Contains(rating.SeriesId))
                .Select(rating => new { rating.SeriesId, rating.UserId })
                .ToListAsync(cancellationToken))
            .Select(pair => (pair.SeriesId, pair.UserId))
            .ToHashSet();

        // Chỉ thêm lượt đánh giá còn thiếu; không sửa điểm người dùng đã đổi.
        var now = DateTime.UtcNow;
        var missing = SampleRatings
            .Where(seed => !existingPairs.Contains((seed.SeriesId, UserId(seed.User))))
            .Select((seed, index) => new Rating
            {
                Id = Guid.NewGuid(),
                SeriesId = seed.SeriesId,
                UserId = UserId(seed.User),
                Score = seed.Score,
                CreatedAt = now.AddHours(-(index + 1) * 5),
                UpdatedAt = now.AddHours(-(index + 1) * 5)
            })
            .ToList();
        if (missing.Count == 0)
        {
            return;
        }

        await _database.Ratings.AddRangeAsync(missing, cancellationToken);
        await _database.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Đã khởi tạo {Count} đánh giá mẫu.", missing.Count);
    }
}
