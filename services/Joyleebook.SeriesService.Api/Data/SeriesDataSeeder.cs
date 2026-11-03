using Joyleebook.SeriesService.Api.Entities;
using JoyleeBook.SeriesService.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace JoyleeBook.SeriesService.Api.Data;

/// <summary>
/// Seed Development: 25 thể loại (5 cơ bản + 20 mở rộng) và 12 Series mẫu (4 author x 3 Series). Danh sách đầy đủ ở docs/Seed-Data.md.
/// </summary>
public sealed class SeriesDataSeeder(SeriesDbContext database, ILogger<SeriesDataSeeder> logger)
{
    // GUID mẫu khớp với ChapterDataSeeder; AuthorId khớp với Authentication DemoDataSeeder.
    public static readonly Guid SampleSeriesId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid SampleAuthorId = Guid.Parse("d0000000-0000-4000-8000-000000000002");
    public static readonly Guid Author2Id = Guid.Parse("d0000000-0000-4000-8000-000000000007");
    public static readonly Guid Author3Id = Guid.Parse("d0000000-0000-4000-8000-000000000008");
    public static readonly Guid Author4Id = Guid.Parse("d0000000-0000-4000-8000-000000000009");
    // AuthorId giả của bản seed cũ, không tồn tại trong AuthenticationDb.
    private static readonly Guid LegacyAuthorId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    public static readonly Guid GenreActionId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    public static readonly Guid GenreAdventureId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    public static readonly Guid GenreRomanceId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    public static readonly Guid GenreComedyId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    public static readonly Guid GenreFantasyId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");

    private static Guid SeedGenreId(int number) => Guid.Parse($"f0000000-0000-4000-8000-{number:D12}");

    private sealed record SeriesSeed(
        Guid Id,
        Guid AuthorId,
        string Title,
        string Description,
        StatusEnum Status,
        bool IsPublish,
        int CreatedDaysAgo,
        int UpdatedDaysAgo,
        Guid[] GenreIds,
        string? CoverImageUrl = null);

    private static Guid SeedSeriesId(int number) => Guid.Parse($"e0000000-0000-4000-8000-{number:D12}");

    private static string Cover(int number) => $"https://picsum.photos/seed/joyleebook-{number:D2}/600/900";

    private static readonly SeriesSeed[] SampleSeries =
    [
        // demo.author
        new(SampleSeriesId, SampleAuthorId, "Bí Mật Cổ Trấn Giữa Sương Mù",
            "Một chuyến hành trình khám phá những bí ẩn cổ xưa bị lãng quên giữa vùng núi tuyết cực Bắc. Nơi đây từng là ngã tư giao thương sầm uất nhưng giờ chỉ còn lại những tàn tích phủ đầy sương mờ...",
            StatusEnum.Ongoing, true, 30, 1, [GenreActionId, GenreAdventureId],
            "https://images.unsplash.com/photo-1518709268805-4e9042af9f23?q=80&w=600&auto=format&fit=crop"),
        new(Guid.Parse("33333333-3333-3333-3333-333333333333"), SampleAuthorId, "Hồi Ức Người Lữ Khách",
            "Tập hợp những câu chuyện ngắn được ghi chép lại bởi một lữ khách lang thang qua khắp các miền đất lạ.",
            StatusEnum.Completed, true, 60, 10, [GenreAdventureId, GenreFantasyId],
            "https://images.unsplash.com/photo-1544716278-ca5e3f4abd8c?q=80&w=600&auto=format&fit=crop"),
        new(SeedSeriesId(1), SampleAuthorId, "Những Lá Thư Chưa Gửi",
            "Bản nháp: chồng thư cũ tìm thấy trên gác mái hé lộ mối tình dang dở của bà ngoại thời chiến.",
            StatusEnum.Ongoing, false, 5, 2, [GenreRomanceId]),

        // demo.author2
        new(SeedSeriesId(2), Author2Id, "Kiếm Khách Phương Nam",
            "Chàng thiếu niên làng chài mang thanh kiếm gãy của cha lên đường tìm kẻ đã thiêu rụi quê hương, giữa thời loạn lạc khi các môn phái tranh giành bá quyền.",
            StatusEnum.Ongoing, true, 25, 1, [GenreActionId, GenreAdventureId], Cover(2)),
        new(SeedSeriesId(3), Author2Id, "Tiệm Sách Cuối Con Đường",
            "Một tiệm sách nhỏ chỉ mở cửa vào những ngày mưa, nơi mỗi vị khách đều tìm thấy cuốn sách viết về chính cuộc đời mình.",
            StatusEnum.Completed, true, 45, 8, [GenreRomanceId, GenreFantasyId], Cover(3)),
        new(SeedSeriesId(4), Author2Id, "Học Viện Tinh Linh",
            "Bản nháp: cô gái không có phép thuật vô tình được nhận vào học viện dành cho những người khế ước với tinh linh.",
            StatusEnum.Ongoing, false, 4, 1, [GenreFantasyId]),

        // demo.author3
        new(SeedSeriesId(5), Author3Id, "Chuyến Tàu Qua Mùa Hạ",
            "Mùa hè năm mười bảy tuổi, hai người bạn thân lên chuyến tàu đêm xuyên Việt để thực hiện lời hứa với người bạn đã khuất.",
            StatusEnum.Ongoing, true, 20, 2, [GenreRomanceId, GenreAdventureId], Cover(5)),
        new(SeedSeriesId(6), Author3Id, "Nhật Ký Quán Cà Phê Mèo",
            "Những câu chuyện dở khóc dở cười tại quán cà phê có mười hai chú mèo và một ông chủ ghét mèo.",
            StatusEnum.Completed, true, 50, 12, [GenreComedyId], Cover(6)),
        new(SeedSeriesId(7), Author3Id, "Vương Quốc Dưới Lòng Biển",
            "Bản nháp: thợ lặn trẻ phát hiện thành phố cổ dưới đáy biển vẫn còn người sinh sống.",
            StatusEnum.Ongoing, false, 3, 1, [GenreFantasyId, GenreAdventureId]),

        // demo.author4
        new(SeedSeriesId(8), Author4Id, "Thợ Săn Rồng Cuối Cùng",
            "Khi loài rồng trở lại sau ngàn năm, người thợ săn rồng cuối cùng còn sống buộc phải nhận một đệ tử không biết cầm kiếm.",
            StatusEnum.Ongoing, true, 15, 1, [GenreFantasyId, GenreActionId], Cover(8)),
        new(SeedSeriesId(9), Author4Id, "Lớp Học Siêu Quậy",
            "Lớp 11A7 nổi tiếng quậy nhất trường đón cô giáo chủ nhiệm mới, người còn quậy hơn cả học trò.",
            StatusEnum.Ongoing, true, 18, 3, [GenreComedyId], Cover(9)),
        new(SeedSeriesId(10), Author4Id, "Bản Tình Ca Mùa Đông",
            "Bản nháp: nghệ sĩ dương cầm mất thính giác gặp cô gái bán hoa ở ga tàu Đà Lạt.",
            StatusEnum.Ongoing, false, 2, 1, [GenreRomanceId])
    ];

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var sampleGenres = new List<Genre>
        {
            // 5 thể loại cơ bản ban đầu
            new() { Id = GenreActionId, Name = "Hành Động", Description = "Kịch tính, gay cấn, chiến đấu", CreatedAt = now, UpdatedAt = now },
            new() { Id = GenreAdventureId, Name = "Phiêu Lưu", Description = "Khám phá những vùng đất mới lạ", CreatedAt = now, UpdatedAt = now },
            new() { Id = GenreRomanceId, Name = "Lãng Mạn", Description = "Tình cảm lãng mạn, ngọt ngào", CreatedAt = now, UpdatedAt = now },
            new() { Id = GenreComedyId, Name = "Hài Hước", Description = "Vui vẻ, hóm hỉnh, giải trí", CreatedAt = now, UpdatedAt = now },
            new() { Id = GenreFantasyId, Name = "Kỳ Ảo", Description = "Phép thuật, thế giới giả tưởng", CreatedAt = now, UpdatedAt = now },

            // 20 thể loại bổ sung
            new() { Id = SeedGenreId(1), Name = "Tiên Hiệp", Description = "Tu chân luyện khí, cầu đạo trường sinh, nghịch thiên cải mệnh", CreatedAt = now, UpdatedAt = now },
            new() { Id = SeedGenreId(2), Name = "Kiếm Hiệp", Description = "Ân oán giang hồ, võ công tuyệt kỹ, hành hiệp trượng nghĩa", CreatedAt = now, UpdatedAt = now },
            new() { Id = SeedGenreId(3), Name = "Huyền Huyễn", Description = "Thế giới huyền bí, ma pháp, đấu khí và dị năng kỳ vĩ", CreatedAt = now, UpdatedAt = now },
            new() { Id = SeedGenreId(4), Name = "Khoa Huyễn", Description = "Khoa học viễn tưởng, công nghệ tương lai, du hành vũ trụ và AI", CreatedAt = now, UpdatedAt = now },
            new() { Id = SeedGenreId(5), Name = "Kinh Dị", Description = "Rùng rợn, giật gân, siêu nhiên huyền bí và tâm lý sợ hãi", CreatedAt = now, UpdatedAt = now },
            new() { Id = SeedGenreId(6), Name = "Trinh Thám", Description = "Phá án, suy luận logic, giải mã những bí ẩn và âm mưu ly kỳ", CreatedAt = now, UpdatedAt = now },
            new() { Id = SeedGenreId(7), Name = "Đô Thị", Description = "Cuộc sống hiện đại, thương trường, đời sống thị thành và lập nghiệp", CreatedAt = now, UpdatedAt = now },
            new() { Id = SeedGenreId(8), Name = "Lịch Sử", Description = "Bối cảnh dã sử, triều chính tranh quyền, tái hiện dòng chảy thời gian", CreatedAt = now, UpdatedAt = now },
            new() { Id = SeedGenreId(9), Name = "Quân Sự", Description = "Chiến thuật tác chiến, quân đội, vũ khí và chiến tranh quy mô", CreatedAt = now, UpdatedAt = now },
            new() { Id = SeedGenreId(10), Name = "Xuyên Không", Description = "Vượt qua thời không đến một thế giới, thời đại hoặc thân phận mới", CreatedAt = now, UpdatedAt = now },
            new() { Id = SeedGenreId(11), Name = "Trọng Sinh", Description = "Tái sinh làm lại cuộc đời cùng ký ức tiền kiếp, xoay chuyển vận mệnh", CreatedAt = now, UpdatedAt = now },
            new() { Id = SeedGenreId(12), Name = "Võng Du", Description = "Thế giới trò chơi thực tế ảo, cày cấp, săn boss và thi đấu eSports", CreatedAt = now, UpdatedAt = now },
            new() { Id = SeedGenreId(13), Name = "Hệ Thống", Description = "Sở hữu bảng trạng thái, nhận nhiệm vụ và phần thưởng tăng tiến", CreatedAt = now, UpdatedAt = now },
            new() { Id = SeedGenreId(14), Name = "Đồng Nhân", Description = "Sáng tác dựa trên thế giới, nhân vật từ tác phẩm gốc nổi tiếng", CreatedAt = now, UpdatedAt = now },
            new() { Id = SeedGenreId(15), Name = "Học Đường", Description = "Thanh xuân vườn trường, tình bạn, tình yêu tuổi học trò trong sáng", CreatedAt = now, UpdatedAt = now },
            new() { Id = SeedGenreId(16), Name = "Đời Thường", Description = "Những lát cắt cuộc sống bình dị, nhẹ nhàng, ấm áp và gần gũi", CreatedAt = now, UpdatedAt = now },
            new() { Id = SeedGenreId(17), Name = "Tâm Lý", Description = "Đào sâu vào nội tâm, xung đột cảm xúc và diễn biến tâm lý phức tạp", CreatedAt = now, UpdatedAt = now },
            new() { Id = SeedGenreId(18), Name = "Sinh Tồn", Description = "Vượt qua nghịch cảnh, thử thách sống còn trước tự nhiên và thảm họa", CreatedAt = now, UpdatedAt = now },
            new() { Id = SeedGenreId(19), Name = "Mạt Thế", Description = "Bối cảnh tận thế, virus, biến dị, quái vật và trật tự nhân loại mới", CreatedAt = now, UpdatedAt = now },
            new() { Id = SeedGenreId(20), Name = "Gia Đấu", Description = "Mưu lược gia tộc, tranh đoạt quyền lực chốn hào môn hoặc hậu trạch", CreatedAt = now, UpdatedAt = now }
        };

        // Chỉ thêm thể loại mẫu còn thiếu theo Id; bỏ qua tên đã được admin dùng để không vi phạm unique index.
        var sampleGenreIds = sampleGenres.Select(genre => genre.Id).ToList();
        var existingGenreIds = await database.Genres
            .Where(genre => sampleGenreIds.Contains(genre.Id))
            .Select(genre => genre.Id)
            .ToListAsync(cancellationToken);
        var activeGenreNames = await database.Genres
            .Where(genre => !genre.IsDeleted)
            .Select(genre => genre.Name)
            .ToListAsync(cancellationToken);
        var missingGenres = sampleGenres
            .Where(genre => !existingGenreIds.Contains(genre.Id)
                && !activeGenreNames.Contains(genre.Name, StringComparer.OrdinalIgnoreCase))
            .ToList();

        if (missingGenres.Count > 0)
        {
            await database.Genres.AddRangeAsync(missingGenres, cancellationToken);
            await database.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Đã khởi tạo {Count} thể loại mẫu.", missingGenres.Count);
        }

        var sampleSeriesIds = SampleSeries.Select(series => series.Id).ToList();
        var existingSeries = await database.Series
            .Where(series => sampleSeriesIds.Contains(series.Id))
            .ToListAsync(cancellationToken);

        // Volume cũ: chuyển series mẫu từ author giả sang demo.author để hiện trong Author Studio.
        var legacySeries = existingSeries.Where(series => series.AuthorId == LegacyAuthorId).ToList();
        legacySeries.ForEach(series => series.AuthorId = SampleAuthorId);

        // Chỉ thêm Series mẫu còn thiếu theo Id, không sửa Series đã có.
        // Chỉ liên kết với thể loại mẫu thực sự tồn tại để tránh lỗi FK khi admin đã đổi dữ liệu thể loại.
        var availableGenreIds = await database.Genres
            .Where(genre => sampleGenreIds.Contains(genre.Id) && !genre.IsDeleted)
            .Select(genre => genre.Id)
            .ToListAsync(cancellationToken);
        var existingSeriesIds = existingSeries.Select(series => series.Id).ToHashSet();
        var missingSeries = SampleSeries
            .Where(seed => !existingSeriesIds.Contains(seed.Id))
            .Select(seed => new Series
            {
                Id = seed.Id,
                AuthorId = seed.AuthorId,
                Title = seed.Title,
                Description = seed.Description,
                CoverImageUrl = seed.CoverImageUrl ?? string.Empty,
                Status = seed.Status,
                IsPublish = seed.IsPublish,
                IsDeleted = false,
                CreatedAt = now.AddDays(-seed.CreatedDaysAgo),
                UpdatedAt = now.AddDays(-seed.UpdatedDaysAgo),
                SeriesGenres = seed.GenreIds
                    .Where(availableGenreIds.Contains)
                    .Select(genreId => new SeriesGenre { SeriesId = seed.Id, GenreId = genreId })
                    .ToList()
            })
            .ToList();

        if (legacySeries.Count == 0 && missingSeries.Count == 0)
        {
            return;
        }

        await database.Series.AddRangeAsync(missingSeries, cancellationToken);
        await database.SaveChangesAsync(cancellationToken);
        logger.LogInformation(
            "Series seed: thêm {Added} bộ truyện mẫu, chuyển {Moved} bộ sang demo.author.",
            missingSeries.Count,
            legacySeries.Count);
    }
}
