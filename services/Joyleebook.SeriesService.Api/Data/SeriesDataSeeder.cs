using Joyleebook.SeriesService.Api.Entities;
using JoyleeBook.SeriesService.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace JoyleeBook.SeriesService.Api.Data;

public sealed class SeriesDataSeeder(SeriesDbContext database, ILogger<SeriesDataSeeder> logger)
{
    // GUID mẫu khớp với ChapterDataSeeder
    public static readonly Guid SampleSeriesId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid SampleAuthorId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (await database.Series.AnyAsync(cancellationToken))
        {
            return;
        }

        logger.LogInformation("Bắt đầu khởi tạo dữ liệu mẫu (Seed Data) cho Series API...");

        var sampleSeries = new List<Series>
        {
            new()
            {
                Id = SampleSeriesId,
                AuthorId = SampleAuthorId,
                Title = "Bí Mật Cổ Trấn Giữa Sương Mù",
                Description = "Một chuyến hành trình khám phá những bí ẩn cổ xưa bị lãng quên giữa vùng núi tuyết cực Bắc. Nơi đây từng là ngã tư giao thương sầm uất nhưng giờ chỉ còn lại những tàn tích phủ đầy sương mờ...",
                CoverImageUrl = "https://images.unsplash.com/photo-1518709268805-4e9042af9f23?q=80&w=600&auto=format&fit=crop",
                Status = StatusEnum.Ongoing,
                IsPublish = true,
                IsDeleted = false,
                CreatedAt = DateTime.UtcNow.AddDays(-30),
                UpdatedAt = DateTime.UtcNow.AddHours(-18)
            },
            new()
            {
                Id = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                AuthorId = SampleAuthorId,
                Title = "Hồi Ức Người Lữ Khách",
                Description = "Tập hợp những câu chuyện ngắn được ghi chép lại bởi một lữ khách lang thang qua khắp các miền đất lạ.",
                CoverImageUrl = "https://images.unsplash.com/photo-1544716278-ca5e3f4abd8c?q=80&w=600&auto=format&fit=crop",
                Status = StatusEnum.Completed,
                IsPublish = true,
                IsDeleted = false,
                CreatedAt = DateTime.UtcNow.AddDays(-60),
                UpdatedAt = DateTime.UtcNow.AddDays(-10)
            }
        };

        if (!await database.Genres.AnyAsync(cancellationToken))
        {
            var sampleGenres = new List<Genre>
            {
                new() { Id = Guid.NewGuid(), Name = "Hành Động", Description = "Kịch tính, gay cấn, chiến đấu", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
                new() { Id = Guid.NewGuid(), Name = "Phiêu Lưu", Description = "Khám phá những vùng đất mới lạ", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
                new() { Id = Guid.NewGuid(), Name = "Lãng Mạn", Description = "Tình cảm lãng mạn, ngọt ngào", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
                new() { Id = Guid.NewGuid(), Name = "Hài Hước", Description = "Vui vẻ, hóm hỉnh, giải trí", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
                new() { Id = Guid.NewGuid(), Name = "Kỳ Ảo", Description = "Phép thuật, thế giới giả tưởng", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow }
            };

            await database.Genres.AddRangeAsync(sampleGenres, cancellationToken);
            await database.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Đã khởi tạo {Count} thể loại mẫu.", sampleGenres.Count);
        }

        await database.Series.AddRangeAsync(sampleSeries, cancellationToken);
        await database.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Đã khởi tạo thành công {Count} bộ truyện mẫu cho Series API.", sampleSeries.Count);
    }
}
