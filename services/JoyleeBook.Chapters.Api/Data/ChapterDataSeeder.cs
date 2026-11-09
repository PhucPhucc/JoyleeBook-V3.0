using JoyleeBook.Chapters.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace JoyleeBook.Chapters.Api.Data;

public sealed class ChapterDataSeeder
{
    private readonly ChaptersDbContext _database;
    private readonly ILogger<ChapterDataSeeder> _logger;

    public ChapterDataSeeder(ChaptersDbContext database, ILogger<ChapterDataSeeder> logger)
    {
        _database = database;
        _logger = logger;
    }
    // GUID mặc định đại diện cho bộ truyện mẫu để test; SampleAuthorId là demo.author trong Authentication.
    public static readonly Guid SampleSeriesId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid SampleAuthorId = Guid.Parse("d0000000-0000-4000-8000-000000000002");
    // AuthorId giả của bản seed cũ, không tồn tại trong AuthenticationDb.
    private static readonly Guid LegacyAuthorId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private sealed record ShortSeriesSeed(int Number, Guid AuthorId, bool IsPublished, string[] Titles)
    {
        // Khớp với SeriesDataSeeder.SeedSeriesId bên Series API.
        public Guid SeriesId => Guid.Parse($"e0000000-0000-4000-8000-{Number:D12}");
    }

    private static Guid AuthorId(int number) => Guid.Parse($"d0000000-0000-4000-8000-{number:D12}");

    // Series bổ sung chỉ có vài chương; series bản nháp có chương Draft. Danh sách đầy đủ ở docs/Seed-Data.md.
    private static readonly ShortSeriesSeed[] ShortSeries =
    [
        new(1, SampleAuthorId, false, ["Chiếc hộp trên gác mái", "Lá thư đầu tiên", "Người lính không tên"]),
        new(2, AuthorId(7), true, ["Làng chài bốc cháy", "Thanh kiếm gãy", "Lão ăn mày bên bến đò", "Quyết đấu dưới mưa", "Môn phái Hắc Phong"]),
        new(3, AuthorId(7), true, ["Ngày mưa đầu tiên", "Cuốn sách không tên tác giả", "Vị khách trở lại", "Trang cuối còn bỏ trống", "Tiệm sách đóng cửa"]),
        new(4, AuthorId(7), false, ["Lá thư nhập học nhầm", "Khế ước đầu tiên", "Tinh linh không chịu nghe lời"]),
        new(5, AuthorId(8), true, ["Vé tàu một chiều", "Ga Đồng Hới lúc nửa đêm", "Bức ảnh cũ trong ví", "Biển Quy Nhơn", "Lời hứa năm ấy"]),
        new(6, AuthorId(8), true, ["Ông chủ ghét mèo", "Mười hai chú mèo", "Vị khách khó tính", "Đêm mất điện", "Quán vẫn mở cửa"]),
        new(7, AuthorId(8), false, ["Chuyến lặn định mệnh", "Thành phố dưới đáy biển", "Người canh cổng san hô"]),
        new(8, AuthorId(9), true, ["Tiếng gầm trên núi", "Người thợ săn già", "Đệ tử bất đắc dĩ", "Vảy rồng đỏ", "Hang ổ đầu tiên"]),
        new(9, AuthorId(9), true, ["Cô chủ nhiệm mới", "Kế hoạch đuổi cô giáo", "Hội thao náo loạn", "Bài kiểm tra bất ngờ", "Lớp trưởng nổi loạn"]),
        new(10, AuthorId(9), false, ["Ga tàu Đà Lạt", "Bó hoa thạch thảo", "Bản nhạc không lời"])
    ];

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
            var existingChapters = await _database.Chapters
                .Where(c => c.SeriesId == sId)
                .ToListAsync(cancellationToken);

            if (existingChapters.Count == 0)
            {
                _logger.LogInformation("Khởi tạo 25 chương mẫu cho bộ truyện {SeriesId}...", sId);
                var chapters = GenerateSampleChapters(sId, SampleAuthorId);
                await _database.Chapters.AddRangeAsync(chapters, cancellationToken);
                hasChanges = true;
                continue;
            }

            // Volume cũ: chuyển chương mẫu từ author giả sang demo.author; chỉ làm mới nội dung seed cũ
            // để không ghi đè chương demo.author tự viết sau này.
            foreach (var chapter in existingChapters.Where(c => c.AuthorId == LegacyAuthorId))
            {
                chapter.AuthorId = SampleAuthorId;
                if (IsShortSeedContent(chapter))
                {
                    chapter.Content = GenerateChapterContent(chapter.SortOrder);
                    chapter.UpdatedAt = DateTime.UtcNow;
                }

                hasChanges = true;
            }
        }

        foreach (var seed in ShortSeries)
        {
            if (await _database.Chapters.AnyAsync(c => c.SeriesId == seed.SeriesId, cancellationToken))
            {
                continue;
            }

            await _database.Chapters.AddRangeAsync(GenerateShortSeriesChapters(seed), cancellationToken);
            hasChanges = true;
        }

        if (hasChanges)
        {
            await _database.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Đã khởi tạo thành công chương mẫu cho các bộ truyện mẫu.");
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
                Content = GenerateChapterContent(i),
                CreatedAt = created,
                UpdatedAt = created,
                DeletedAt = null,
                PublishedAt = published,
                Status = published.HasValue ? ChapterStatus.Published : ChapterStatus.Draft
            });
        }

        return chapters;
    }

    private static List<Chapter> GenerateShortSeriesChapters(ShortSeriesSeed seed)
    {
        var now = DateTime.UtcNow;
        var count = seed.Titles.Length;
        return seed.Titles.Select((title, index) =>
        {
            var sortOrder = index + 1;
            // Chương mới nhất xuất bản hôm qua để hiện dot 'Mới'; các chương trước cách nhau 3 ngày.
            var created = now.AddDays(-(count - sortOrder) * 3 - 1);
            DateTime? published = seed.IsPublished ? created.AddHours(2) : null;
            return new Chapter
            {
                Id = Guid.NewGuid(),
                SeriesId = seed.SeriesId,
                AuthorId = seed.AuthorId,
                SortOrder = sortOrder,
                Title = $"Chương {sortOrder:D2}: {title}",
                Content = GenerateChapterContent(sortOrder + seed.Number),
                CreatedAt = created,
                UpdatedAt = created,
                DeletedAt = null,
                PublishedAt = published,
                Status = published.HasValue ? ChapterStatus.Published : ChapterStatus.Draft
            };
        }).ToList();
    }

    private static bool IsShortSeedContent(Chapter chapter) =>
        chapter.Content.StartsWith("Đây là nội dung mẫu của Chương", StringComparison.Ordinal)
        || chapter.Content.Length < 1_000;

    private static string GenerateChapterContent(int chapterNumber)
    {
        var passages = new[]
        {
            "Sương sớm phủ kín con đường lát đá dẫn vào cổ trấn. Những mái ngói xám nối nhau khuất dần sau màn trắng, chỉ để lại tiếng chuông gió thỉnh thoảng rung lên trước hiên nhà. Người lữ khách kéo cao cổ áo, bước chậm và lắng nghe từng âm thanh vọng lại từ những ngõ nhỏ không một bóng người.",
            "Quán trà ở đầu phố đã mở cửa nhưng bên trong chỉ có một ngọn đèn dầu. Bà chủ đặt xuống bàn một chén nước nóng, ánh mắt vẫn hướng về phía cánh cửa như đang chờ ai đó. Khi được hỏi về con đường phía bắc, bà im lặng hồi lâu rồi mới bảo rằng sau khi trời tối, không ai trong trấn đi qua cây cầu đá.",
            "Trên bức tường cũ treo một tấm bản đồ đã ngả màu. Nhiều địa danh bị mực đen che kín, riêng khu rừng bên kia sông được khoanh bằng một nét đỏ run rẩy. Ở góc giấy có hàng chữ nhỏ nhắc đến một ngôi miếu bỏ hoang và chiếc chuông chưa từng được đánh suốt ba mươi năm.",
            "Gió từ thung lũng thổi tới mang theo mùi đất ẩm và lá mục. Dưới chân cầu, dòng nước chảy chậm đến mức phản chiếu rõ từng đám mây. Một chiếc thuyền gỗ mắc giữa đám lau sậy, trên mạn thuyền còn nguyên dấu tay bám đầy bùn như thể người chèo vừa vội vã rời đi.",
            "Ở quảng trường trung tâm, pho tượng đá quay lưng về phía cổng trấn. Không ai nhớ người thợ đã tạc nó, nhưng trẻ con đều thuộc lời dặn không được nhìn vào đôi mắt tượng lúc trăng lên. Những câu chuyện như thế thường bị người lớn cười bỏ, dù chính họ luôn đóng chặt cửa trước khi tiếng mõ canh ba vang lên.",
            "Người lữ khách tìm thấy bức thư trong ngăn kéo của căn phòng trọ. Phong bì không ghi tên người nhận, dấu sáp đã vỡ từ lâu, còn nét chữ bên trong nhòe đi vì nước. Chỉ một câu vẫn đọc được trọn vẹn: nếu nghe thấy tiếng bước chân trên mái nhà, hãy tắt đèn và đừng trả lời bất kỳ tiếng gọi nào.",
            "Đêm xuống nhanh hơn dự tính. Mưa gõ lên cửa sổ thành một nhịp đều đặn, rồi đột ngột ngừng hẳn. Trong khoảng lặng ấy, tiếng ván gỗ ngoài hành lang kêu lên từng tiếng một, tiến dần về phía căn phòng cuối cùng. Ngọn lửa trong đèn dầu nghiêng sang một bên dù tất cả cửa đều đã đóng.",
            "Buổi sáng để lại nhiều câu hỏi hơn câu trả lời. Trên nền đất trước quán trọ xuất hiện một hàng dấu chân kéo dài đến giếng cạn, nhưng không có dấu nào quay trở lại. Người gác trấn cúi xuống quan sát rồi lặng lẽ dùng chổi xóa chúng đi, từ chối giải thích dù chỉ một lời.",
            "Con đường xuyên rừng hẹp và dốc, hai bên là những thân cây cao che kín bầu trời. Càng đi sâu, tiếng chim càng thưa dần, thay vào đó là âm thanh như tiếng ai kéo một vật nặng qua lớp lá khô. Mỗi khi đoàn người dừng lại, âm thanh ấy cũng biến mất, chỉ còn tiếng thở của chính họ.",
            "Sau khúc quanh thứ ba, ngôi miếu hiện ra giữa khoảng đất trống. Mái ngói đã sụp một nửa nhưng cánh cửa vẫn nguyên vẹn, trên đó buộc những dải vải đỏ đã bạc màu. Bên trong, bụi phủ dày trên bàn thờ, ngoại trừ một vệt sạch vừa đủ cho bàn tay người đặt xuống.",
            "Cuốn sổ tìm được dưới chân tượng ghi chép những ngày tháng cách nhau đúng mười ba năm. Mỗi lần đến chu kỳ, trong trấn lại có một người biến mất và một căn nhà bị bỏ hoang. Trang cuối cùng còn mới, viết tên ba người đang sống trong quán trọ đêm qua, trong đó có cả người lữ khách.",
            "Họ quyết định quay về trước khi mặt trời lặn, nhưng những dấu sơn trên thân cây đều biến mất. Chiếc la bàn xoay liên tục, còn con đường dưới chân dường như cứ dẫn trở lại ngôi miếu. Đến lần thứ tư nhìn thấy cánh cửa đỏ, không ai còn cho rằng mình chỉ đi lạc.",
            "Một tiếng chuông vọng qua rừng, trầm và xa, làm đàn quạ đồng loạt bay lên. Người già nhất trong đoàn nhận ra âm thanh ấy đến từ tháp chuông giữa cổ trấn, nơi dây chuông đã bị cắt từ nhiều năm trước. Ông nói họ chỉ còn một cách: tiếp tục đi về phía âm thanh thay vì tìm đường cũ.",
            "Khi bóng tối tràn xuống, họ tìm thấy một lối mòn chưa từng xuất hiện trên bản đồ. Những phiến đá dọc đường khắc cùng một biểu tượng hình con mắt khép kín. Ở cuối lối mòn là cánh cổng gỗ thấp, phía sau thấp thoáng ánh đèn và tiếng người trò chuyện như một khu chợ đang họp.",
            "Nhưng khi bước qua cổng, tất cả âm thanh lập tức biến mất. Những quầy hàng phủ bụi đứng im dưới hàng trăm chiếc đèn lồng chưa được thắp sáng. Giữa khu chợ có một người ngồi quay lưng, trước mặt đặt ba chiếc hộp và một tấm biển yêu cầu khách phải để lại một ký ức để đổi lấy đường về.",
            "Không ai muốn mở những chiếc hộp, song tiếng chuông mỗi lúc một gần. Người lữ khách nhớ đến bức thư và nhận ra dấu sáp trên phong bì giống hệt biểu tượng khắc trên hộp giữa. Khi đầu ngón tay vừa chạm vào nắp, một luồng gió lạnh quét qua khu chợ và tất cả đèn lồng cùng sáng.",
            "Trong ánh sáng vàng nhạt, những bóng người xuất hiện sau các quầy hàng. Họ mặc quần áo thuộc nhiều thời đại khác nhau nhưng cùng nhìn về một hướng. Người ngồi giữa chợ chậm rãi quay lại, để lộ gương mặt giống hệt bức chân dung treo trong phòng trọ, chỉ trẻ hơn hàng chục tuổi.",
            "Câu chuyện được kể trong đêm ấy nối những sự kiện rời rạc thành một đường thẳng đáng sợ. Cổ trấn không bị nguyền bởi một linh hồn, mà bởi lời hứa những người sáng lập đã cố tình quên đi. Mỗi thế hệ giữ lại sự bình yên bằng cách trao cho khu rừng một cái tên, một ký ức và một người canh cổng mới.",
            "Trước bình minh, họ phải lựa chọn giữa việc đóng lại cánh cổng hoặc mang sự thật trở về. Không có lựa chọn nào bảo đảm tất cả cùng sống sót. Ngoài khu chợ, tiếng mưa bắt đầu rơi trên tán cây, che lấp tiếng bước chân của thứ gì đó đang tiến lại rất nhanh.",
            "Người lữ khách gấp cuốn sổ, cất bức thư vào túi áo rồi nhìn những người còn lại. Không cần ai lên tiếng, họ đều hiểu hành trình từ đây sẽ khác hẳn lúc khởi đầu. Phía đông, một vệt sáng mỏng xuất hiện sau núi, còn tiếng chuông cuối cùng ngân dài như lời cảnh báo cho chương tiếp theo."
        };

        return string.Join(
            "\n\n",
            Enumerable.Range(0, 24).Select(index =>
                passages[(index + chapterNumber - 1) % passages.Length]));
    }
}
