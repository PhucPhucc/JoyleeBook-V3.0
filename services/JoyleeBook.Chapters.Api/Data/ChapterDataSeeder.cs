using JoyleeBook.Chapters.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace JoyleeBook.Chapters.Api.Data;

public sealed class ChapterDataSeeder(ChaptersDbContext database, ILogger<ChapterDataSeeder> logger)
{
    // GUID mặc định đại diện cho bộ truyện mẫu để test
    public static readonly Guid SampleSeriesId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid SampleAuthorId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var sampleSeriesIds = new[]
        {
            SampleSeriesId,
            Guid.Parse("33333333-3333-3333-3333-333333333333")
        };

        var hasChanges = false;
        foreach (var sId in sampleSeriesIds)
        {
            if (!await database.Chapters.AnyAsync(c => c.SeriesId == sId, cancellationToken))
            {
                logger.LogInformation("Khởi tạo 25 chương mẫu cho bộ truyện {SeriesId}...", sId);
                var chapters = GenerateSampleChapters(sId, SampleAuthorId);
                await database.Chapters.AddRangeAsync(chapters, cancellationToken);
                hasChanges = true;
            }
        }

        if (hasChanges)
        {
            await database.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Đã khởi tạo thành công chương mẫu cho tất cả bộ truyện mẫu.");
        }
    }

    /// <summary>
    /// Helper sinh danh sách 25 chương mẫu với nội dung phong phú theo đúng Design System.
    /// </summary>
    public static List<Chapter> GenerateSampleChapters(Guid seriesId, Guid authorId)
    {
        var titles = new Dictionary<int, string>
        {
            [1] = "Khởi hành giữa sương mù",
            [2] = "Quán trọ ven ngã tư",
            [3] = "Bóng người trên đồi vắng",
            [4] = "Bức thư phong kín",
            [5] = "Lối mòn trong rừng phong",
            [6] = "Cổ trấn lúc nửa đêm",
            [7] = "Lời nguyền của pho tượng đá",
            [8] = "Dấu vết dưới lòng giếng cạn",
            [9] = "Hồi ức người lữ khách",
            [10] = "Thanh bảo kiếm rỉ sét",
            [11] = "Đêm mưa tại cổ miếu",
            [12] = "Mật đạo phía sau thác nước",
            [13] = "Cạm bẫy nơi hẻm núi",
            [14] = "Tiếng vọng trong đêm sương",
            [15] = "Bản thảo của người đã khuất",
            [16] = "Lời thú tội trước bình minh",
            [17] = "Gió lốc nơi hồ nước băng",
            [18] = "Ánh trăng tan trên mặt tuyết",
            [19] = "Bí mật dòng tộc họ Vương",
            [20] = "Ngọn lửa trong thành cổ",
            [21] = "Thủy triều dâng nơi bến vắng",
            [22] = "Bóng ma quá khứ",
            [23] = "Cuộc hội ngộ bất ngờ",
            [24] = "Manh mối cuối cùng",
            [25] = "Chân tướng hé lộ"
        };

        var now = DateTime.UtcNow;
        var chapters = new List<Chapter>();

        for (var i = 1; i <= 25; i++)
        {
            var titleName = titles.TryGetValue(i, out var t) ? t : $"Hành trình phần {i}";
            var daysAgo = 30 - i;
            var created = now.AddDays(-daysAgo);

            // Các chương 16, 17 xuất bản trong 1-2 ngày gần đây để test dot 'Mới'
            DateTime? published = i switch
            {
                17 => now.AddHours(-18),      // Hôm qua (Mới)
                16 => now.AddDays(-2),        // 2 ngày trước (Mới)
                15 => now.AddDays(-5),        // 5 ngày trước
                14 => now.AddDays(-7),        // 1 tuần trước
                _ => created.AddHours(2)      // Các chương cũ hơn
            };

            chapters.Add(new Chapter
            {
                Id = Guid.NewGuid(),
                SeriesId = seriesId,
                AuthorId = authorId,
                SortOrder = i,
                Title = $"Chương {i:D2}: {titleName}",
                Content = $"Đây là nội dung mẫu của Chương {i:D2} thuộc bộ truyện. Chương này chứa các tình tiết hấp dẫn mở đầu cho chuỗi sự kiện ly kỳ tiếp theo...",
                CreatedAt = created,
                UpdatedAt = created,
                DeletedAt = null,
                PublishedAt = published,
                Status = published.HasValue ? ChapterStatus.Published : ChapterStatus.Draft
            });
        }

        return chapters;
    }
}
