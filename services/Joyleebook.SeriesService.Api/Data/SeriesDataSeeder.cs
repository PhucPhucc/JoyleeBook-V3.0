using Joyleebook.SeriesService.Api.Entities;
using JoyleeBook.SeriesService.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace JoyleeBook.SeriesService.Api.Data;

/// <summary>
/// Seed Development: 25 thể loại (5 cơ bản + 20 mở rộng) và 12 Series mẫu (4 author x 3 Series). Danh sách đầy đủ ở docs/Seed-Data.md.
/// </summary>
public sealed class SeriesDataSeeder
{
    private readonly SeriesDbContext _database;
    private readonly ILogger<SeriesDataSeeder> _logger;

    public SeriesDataSeeder(SeriesDbContext database, ILogger<SeriesDataSeeder> logger)
    {
        _database = database;
        _logger = logger;
    }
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
            StatusEnum.Ongoing, false, 2, 1, [GenreRomanceId]),

        // 50 bộ truyện mới phủ khắp 25 thể loại (SeedSeriesId 11 -> 60)
        new(SeedSeriesId(11), SampleAuthorId, "Đại Đạo Tranh Phong",
            "Thiếu niên phàm trần mang theo tàn ngọc cổ xưa, bước lên con đường tu chân nghịch thiên cải mệnh, vấn đỉnh tiên đạo trường sinh giữa muôn vàn kiếp nạn.",
            StatusEnum.Ongoing, true, 40, 1, [SeedGenreId(1), SeedGenreId(13)], Cover(11)),
        new(SeedSeriesId(12), Author2Id, "Tuyệt Thế Vũ Thần",
            "Đan điền bị phế, thiếu niên tình cờ thức tỉnh Cửu Long Huyết Mạch, lấy võ nhập đạo, quét ngang thiên hạ, trấn áp chư thiên vạn tộc.",
            StatusEnum.Ongoing, true, 38, 2, [SeedGenreId(3), GenreActionId], Cover(12)),
        new(SeedSeriesId(13), Author3Id, "Tinh Hà Chiến Kỷ",
            "Kỷ nguyên du hành vũ trụ bùng nổ, hạm đội liên minh nhân loại chạm trán nền văn minh cơ giới ngoài hành tinh bên rìa ngân hà.",
            StatusEnum.Completed, true, 80, 15, [SeedGenreId(4), SeedGenreId(9)], Cover(13)),
        new(SeedSeriesId(14), Author4Id, "Tiếng Vọng Trong Đêm Đoạt Mệnh",
            "Mỗi khi nửa đêm chuông nhà thờ cũ vang lên, một cư dân trong thị trấn sương mù lại biến mất không dấu vết để lại bức huyết thư kỳ bí.",
            StatusEnum.Ongoing, true, 22, 1, [SeedGenreId(5), SeedGenreId(6)], Cover(14)),
        new(SeedSeriesId(15), SampleAuthorId, "Hào Môn Ẩn Hôn: Ảnh Hậu Trọng Sinh",
            "Kiếp trước bị trà xanh và cặn bã hại chết, kiếp này nàng trọng sinh trở lại đỉnh cao danh vọng, bắt tay cùng tổng tài thần bí vạch trần mọi âm mưu.",
            StatusEnum.Completed, true, 70, 5, [SeedGenreId(11), SeedGenreId(7), SeedGenreId(20)], Cover(15)),
        new(SeedSeriesId(16), Author2Id, "Kiếm Ma Tái Xuất: Tiếu Ngạo Giang Hồ",
            "Một truyền kỳ kiếm hiệp dựa trên thế giới cổ phong võ lâm, kiếm xuất phong vân biến sắc, ân oán tình thù đan xen giữa chính tà lưỡng đạo.",
            StatusEnum.Ongoing, true, 29, 3, [SeedGenreId(2), SeedGenreId(14)], Cover(16)),
        new(SeedSeriesId(17), Author3Id, "Toàn Chức Thần Cấp: Vinh Quang Trở Lại",
            "Cao thủ eSports hết thời mang theo tài khoản tân thủ quay trở lại đấu trường thực tế ảo, dùng kỹ năng tuyệt đỉnh dẫn dắt chiến đội vô địch.",
            StatusEnum.Ongoing, true, 35, 1, [SeedGenreId(12), SeedGenreId(13)], Cover(17)),
        new(SeedSeriesId(18), Author4Id, "Thanh Xuân Năm Ấy Chúng Ta Từng Bỏ Lỡ",
            "Ký ức ngọt ngào và day dứt của tuổi học trò dưới tán phượng vĩ sân trường năm mười bảy tuổi, cùng lời hứa chưa kịp nói thành câu.",
            StatusEnum.Completed, true, 90, 20, [SeedGenreId(15), GenreRomanceId], Cover(18)),
        new(SeedSeriesId(19), SampleAuthorId, "Mạt Thế: Ta Có Một Gian Siêu Thị",
            "Bão tuyết và zombie càn quét toàn cầu, trong khi người khác chật vật giành giật từng mẩu bánh mì thì hắn sở hữu siêu thị vô hạn tài nguyên.",
            StatusEnum.Ongoing, true, 19, 1, [SeedGenreId(19), SeedGenreId(18), SeedGenreId(13)], Cover(19)),
        new(SeedSeriesId(20), Author2Id, "Đại Minh Phong Hoa: Mưu Đoạt Giang Sơn",
            "Xuyên không về thời kỳ tranh đoạt ngai vàng phong ba bão táp, một cử nhân nghèo dùng mưu lược hiện đại khuấy đảo triều đình và sa trường.",
            StatusEnum.Ongoing, true, 45, 4, [SeedGenreId(8), SeedGenreId(9), SeedGenreId(10)], Cover(20)),
        new(SeedSeriesId(21), Author3Id, "Cửa Hàng Thú Cưng Kỳ Diệu",
            "Một tiệm thú cưng nhỏ trong ngõ vắng chuyên tiếp nhận các linh thú kỳ lạ từ dị giới, mang lại tiếng cười ấm áp cho khu phố bình dị.",
            StatusEnum.Ongoing, true, 16, 2, [SeedGenreId(16), GenreComedyId, GenreFantasyId], Cover(21)),
        new(SeedSeriesId(22), Author4Id, "Bóng Đêm Sau Lăng Kính",
            "Bác sĩ tâm lý tài ba dấn thân vào các vụ án mạng liên hoàn để tìm kiếm kẻ sát nhân mang nhân cách biến thái ẩn sau vẻ ngoài lịch thiệp.",
            StatusEnum.Completed, true, 65, 8, [SeedGenreId(17), SeedGenreId(6)], Cover(22)),
        new(SeedSeriesId(23), SampleAuthorId, "Vạn Giới Đăng Nhập: Thần Cấp Khởi Đầu",
            "Toàn dân thức tỉnh đăng nhập vào chư thiên vạn giới, người khác bắt đầu bằng đệ tử tạp dịch, hắn bắt đầu bằng chân truyền thần thú.",
            StatusEnum.Ongoing, true, 26, 1, [SeedGenreId(10), SeedGenreId(3), SeedGenreId(13)], Cover(23)),
        new(SeedSeriesId(24), Author2Id, "Nhất Kiếm Phá Cửu Châu",
            "Thiếu niên đơn thương độc mã ôm thanh kiếm rỉ sét, từ một trấn nhỏ biên thùy bước lên con đường trừ gian diệt bạo chấn động cửu châu.",
            StatusEnum.Completed, true, 75, 12, [SeedGenreId(2), GenreActionId], Cover(24)),
        new(SeedSeriesId(25), Author3Id, "Đỉnh Phong Thần Hào: Bắt Đầu Thưởng Trăm Tỷ",
            "Bị bạn gái chia tay trong mưa, hắn bất ngờ thức tỉnh hệ thống tiêu tiền nhận hoàn trả vô hạn, bắt đầu cuộc sống hào môn đỉnh nóc kịch trần.",
            StatusEnum.Ongoing, true, 31, 2, [SeedGenreId(7), SeedGenreId(13), GenreComedyId], Cover(25)),
        new(SeedSeriesId(26), Author4Id, "Thâm Uyên Xâm Lược: Pháo Đài Di Động",
            "Mặt đất sụp đổ bởi các vết nứt vực sâu, nhân loại chỉ có thể tồn tại trên những cỗ xe pháo đài khổng lồ di chuyển không ngừng nghỉ.",
            StatusEnum.Ongoing, true, 21, 3, [SeedGenreId(4), SeedGenreId(19), SeedGenreId(18)], Cover(26)),
        new(SeedSeriesId(27), SampleAuthorId, "Ngược Dòng Thời Gian Yêu Em",
            "Một bức thư cũ mở ra cánh cổng quay ngược thời gian mười năm trước, cho chàng trai cơ hội cứu lấy người con gái mình yêu thương nhất.",
            StatusEnum.Completed, true, 55, 6, [GenreRomanceId, SeedGenreId(10)], Cover(27)),
        new(SeedSeriesId(28), Author2Id, "Kẻ Khờ Thức Tỉnh Tại Dị Giới",
            "Giữa thế giới ma pháp thời Victoria đầy hơi nước và tà thần rình rập, một thanh niên xuyên không giả vờ làm kẻ khờ để từng bước thăng hoa.",
            StatusEnum.Ongoing, true, 33, 1, [GenreFantasyId, SeedGenreId(5), GenreAdventureId], Cover(28)),
        new(SeedSeriesId(29), Author3Id, "Hoang Đảo Dư Sinh: Bắt Đầu Một Chiếc Rìu",
            "Máy bay rơi xuống hòn đảo hoang dã nhiệt đới chưa từng được khai phá, những người sống sót phải đối mặt với dã thú và thử thách khắc nghiệt.",
            StatusEnum.Ongoing, true, 24, 2, [SeedGenreId(18), GenreAdventureId], Cover(29)),
        new(SeedSeriesId(30), Author4Id, "Cung Tỏa Trầm Hương: Trọng Sinh Nghịch Mệnh",
            "Từng bị giam cầm nơi lãnh cung cho đến chết, đích nữ thế gia tái sinh năm mười sáu tuổi, quyết tâm bảo vệ gia tộc và đòi lại công bằng.",
            StatusEnum.Completed, true, 85, 10, [SeedGenreId(20), SeedGenreId(11), SeedGenreId(8)], Cover(30)),
        new(SeedSeriesId(31), SampleAuthorId, "Vô Địch Bắt Đầu Từ Điểm Danh",
            "Mỗi ngày điểm danh tại một thánh địa cổ xưa, nhận được Thần Thể, Đế Binh, Tiên Pháp, cứ thế thong dong thành vô địch giữa hồng trần.",
            StatusEnum.Ongoing, true, 17, 1, [SeedGenreId(1), SeedGenreId(13)], Cover(31)),
        new(SeedSeriesId(32), Author2Id, "Hồ Sơ Vụ Án Bí Ẩn: Đội Trọng Án",
            "Hành trình phá án nghẹt thở của các chiến sĩ cảnh sát hình sự trước những thủ đoạn tinh vi của tội phạm công nghệ cao và án mạng kỳ bí.",
            StatusEnum.Ongoing, true, 27, 4, [SeedGenreId(6), GenreActionId], Cover(32)),
        new(SeedSeriesId(33), Author3Id, "Cơ Giáp Tinh Cầu: Chiến Binh Cuối Cùng",
            "Khi nền văn minh nhân loại lùi vào các chiến hạm ngầm, những phi công lái cơ giáp khổng lồ trở thành bức tường phòng ngự duy nhất.",
            StatusEnum.Completed, true, 62, 7, [SeedGenreId(4), GenreActionId], Cover(33)),
        new(SeedSeriesId(34), Author4Id, "Gió Thổi Mùa Thu Ấy",
            "Chuyện tình trong sáng của cô lớp trưởng nghiêm túc và cậu học sinh cá biệt chuyển trường, những rung động đầu đời khó phai mờ.",
            StatusEnum.Ongoing, true, 14, 1, [SeedGenreId(15), SeedGenreId(16), GenreRomanceId], Cover(34)),
        new(SeedSeriesId(35), SampleAuthorId, "Bác Sĩ Tâm Thần Tại Dị Giới",
            "Một bác sĩ tâm thần xuyên không đến thế giới kỳ ảo đầy rẫy ma pháp, phát hiện ra các dũng giả và ma vương đều mắc chứng rối loạn lo âu.",
            StatusEnum.Ongoing, true, 23, 2, [SeedGenreId(17), GenreFantasyId, GenreComedyId], Cover(35)),
        new(SeedSeriesId(36), Author2Id, "Huyền Môn Y Thánh: Đô Thị Quật Khởi",
            "Truyền nhân duy nhất của y thuật cổ truyền xuống núi vào thành phố, một cây kim châm cứu cứu sống vạn người, tạo dựng đế chế y dược chấn động.",
            StatusEnum.Completed, true, 58, 9, [SeedGenreId(7), SeedGenreId(1)], Cover(36)),
        new(SeedSeriesId(37), Author3Id, "Đại Đường Đệ Nhất Đế Sư",
            "Trở thành thái phó của hoàng thái tử thời kỳ cực thịnh, dạy dỗ thế hệ đế vương bằng tư duy chiến lược và kinh tế học thời đại mới.",
            StatusEnum.Ongoing, true, 36, 3, [SeedGenreId(8), SeedGenreId(10), SeedGenreId(9)], Cover(37)),
        new(SeedSeriesId(38), Author4Id, "Ngôi Nhà Ma Ám Giữa Rừng Sâu",
            "Nhóm bạn trẻ đi lạc vào căn biệt thự cổ thời Pháp thuộc giữa đại ngàn Tây Nguyên, phát hiện ra những bí mật kinh hoàng bị chôn vùi hàng thế kỷ.",
            StatusEnum.Completed, true, 48, 14, [SeedGenreId(5), GenreAdventureId], Cover(38)),
        new(SeedSeriesId(39), SampleAuthorId, "Đấu La: Song Sinh Thần Thú",
            "Tác phẩm đồng nhân hấp dẫn về một thiếu niên xuyên vào thế giới võ hồn, sở hữu hai đại linh thú thượng cổ làm chấn động Vũ Hồn Điện.",
            StatusEnum.Ongoing, true, 28, 1, [SeedGenreId(14), SeedGenreId(3)], Cover(39)),
        new(SeedSeriesId(40), Author2Id, "Đấu Trường Sinh Tử: Vương Giả Trở Lại",
            "Tựa game thực tế ảo huyền thoại mở lại máy chủ toàn cầu, huyền thoại bắn tỉa số một tái xuất dưới thân phận một tân binh ẩn danh.",
            StatusEnum.Ongoing, true, 32, 2, [SeedGenreId(12), GenreActionId], Cover(40)),
        new(SeedSeriesId(41), Author3Id, "Tiệm Tạp Hóa Thời Gian",
            "Một tiệm tạp hóa bí ẩn nơi bạn có thể đổi những ký ức đau buồn lấy một điều ước may mắn cho người mà bạn yêu thương.",
            StatusEnum.Completed, true, 95, 18, [GenreFantasyId, SeedGenreId(16)], Cover(41)),
        new(SeedSeriesId(42), Author4Id, "Băng Giá Tận Thế: Hầm Trú Ẩn Vô Hạn",
            "Nhiệt độ toàn cầu tụt dốc không phanh xuống âm 70 độ C, hắn thức tỉnh không gian trữ vật siêu cấp, ung dung uống trà nóng giữa bão tuyết.",
            StatusEnum.Ongoing, true, 15, 1, [SeedGenreId(19), SeedGenreId(18)], Cover(42)),
        new(SeedSeriesId(43), SampleAuthorId, "Thiên Kim Thật Càn Quét Hào Môn",
            "Bị thất lạc từ nhỏ và tráo đổi thân phận, thiên kim chân chính quay về gia tộc với vô số thân phận ẩn giấu khiến kẻ thù bạt vía.",
            StatusEnum.Ongoing, true, 22, 2, [SeedGenreId(20), SeedGenreId(7)], Cover(43)),
        new(SeedSeriesId(44), Author2Id, "Hành Giả Sa Mạc: Kiếm Khách Cô Đơn",
            "Một thanh kiếm, một bình rượu, một con ngựa gầy băng qua biển cát vô tận để truy lùng tung tích kẻ sát phụ giữa ân oán giang hồ.",
            StatusEnum.Completed, true, 72, 11, [SeedGenreId(2), GenreAdventureId], Cover(44)),
        new(SeedSeriesId(45), Author3Id, "Vũ Trụ Thám Hiểm Gia",
            "Theo chân phi thuyền Khát Vọng băng qua những lỗ sâu không gian kỳ ảo để lập bản đồ những dải ngân hà hoang sơ chưa ai từng đặt chân.",
            StatusEnum.Ongoing, true, 34, 4, [GenreAdventureId, SeedGenreId(4)], Cover(45)),
        new(SeedSeriesId(46), Author4Id, "Những Giấc Mơ Tan Vỡ Nơi Đô Thị",
            "Bức tranh chân thực về áp lực cuộc sống, cơm áo gạo tiền và tình cảm của thế hệ trẻ giữa lòng thành phố phồn hoa nhưng cô độc.",
            StatusEnum.Completed, true, 52, 16, [SeedGenreId(17), SeedGenreId(16)], Cover(46)),
        new(SeedSeriesId(47), SampleAuthorId, "Trọng Sinh Làm Trùm Công Nghệ",
            "Trọng sinh về thời điểm Internet sơ khai những năm 2000, kỹ sư trưởng nắm bắt mọi cơ hội vàng để kiến tạo tập đoàn công nghệ dẫn đầu thế giới.",
            StatusEnum.Ongoing, true, 37, 2, [SeedGenreId(11), SeedGenreId(7), SeedGenreId(4)], Cover(47)),
        new(SeedSeriesId(48), Author2Id, "Linh Dị Bát Quái Quán",
            "Vừa hành nghề trừ tà phong thủy gia truyền vừa phát sóng livestream bắt ma dở khóc dở cười, thu hút hàng triệu fan hâm mộ theo dõi.",
            StatusEnum.Ongoing, true, 18, 1, [SeedGenreId(5), GenreComedyId, SeedGenreId(7)], Cover(48)),
        new(SeedSeriesId(49), Author3Id, "Học Bá Dị Năng Hệ Thống",
            "Cậu học sinh đội sổ bất ngờ nhận được hệ thống giải bài tập thưởng siêu năng lực, từng bước thống trị các kỳ thi học sinh giỏi quốc tế.",
            StatusEnum.Completed, true, 64, 7, [SeedGenreId(15), SeedGenreId(13)], Cover(49)),
        new(SeedSeriesId(50), Author4Id, "Huyết Nguyệt Giáng Lâm: Thợ Săn Ác Quỷ",
            "Khi trăng máu xuất hiện trên bầu trời, cánh cổng địa ngục mở ra, biệt đội thợ săn mang theo vũ khí thánh tích bước vào cuộc chiến sinh tử.",
            StatusEnum.Ongoing, true, 25, 2, [GenreActionId, GenreFantasyId, SeedGenreId(5)], Cover(50)),
        new(SeedSeriesId(51), SampleAuthorId, "Bế Quan Mười Vạn Năm, Xuất Thế Đã Vô Địch",
            "Lão tổ tông bế quan nơi cấm địa sâu thẳm, sau mười vạn năm mở mắt bước ra thì phát hiện tông môn đã trở thành đệ nhất thiên hạ dưới trướng mình.",
            StatusEnum.Ongoing, true, 13, 1, [SeedGenreId(1), SeedGenreId(3)], Cover(51)),
        new(SeedSeriesId(52), Author2Id, "Cố Sự Dưới Mái Hiên Nhà Cũ",
            "Những mẩu chuyện bình dị bên tách trà sen thơm ngát, tình làng nghĩa xóm và những tình cảm chân thành dung dị qua từng mùa hoa nở.",
            StatusEnum.Completed, true, 88, 19, [SeedGenreId(16), GenreRomanceId], Cover(52)),
        new(SeedSeriesId(53), Author3Id, "Tam Quốc Chi Mưu Định Giang Sơn",
            "Xuyên việt thành một mưu sĩ dưới trướng Tào Tháo, dùng tài thao lược xuất quỷ nhập thần xoay chuyển đại cục Xích Bích chấn động lịch sử.",
            StatusEnum.Ongoing, true, 42, 3, [SeedGenreId(8), SeedGenreId(9)], Cover(53)),
        new(SeedSeriesId(54), Author4Id, "Đột Kích Vùng Đất Chết",
            "Đội đặc nhiệm tinh nhuệ được thả xuống khu vực phong tỏa nhiễm phóng xạ để giải cứu nhà khoa học nắm giữ phương thuốc giải độc bí mật.",
            StatusEnum.Completed, true, 56, 8, [SeedGenreId(9), GenreActionId, SeedGenreId(18)], Cover(54)),
        new(SeedSeriesId(55), SampleAuthorId, "Thợ Săn Tiền Thưởng Không Gian",
            "Lang bạt khắp các trạm không gian vũ trụ cùng chiếc phi thuyền cà tàng, nhận các hợp đồng săn lùng hải tặc nguy hiểm nhất thiên hà.",
            StatusEnum.Ongoing, true, 20, 1, [SeedGenreId(4), GenreAdventureId], Cover(55)),
        new(SeedSeriesId(56), Author2Id, "Bản Di Chúc Của Lão Gia",
            "Vụ án mạng bí ẩn ngay trong đêm công bố bản thừa kế gia tài kết xù của gia tộc danh giá, thám tử tư vào cuộc lật mở từng mặt nạ dối trá.",
            StatusEnum.Ongoing, true, 26, 3, [SeedGenreId(20), SeedGenreId(6)], Cover(56)),
        new(SeedSeriesId(57), Author3Id, "Hải Tặc Kiếm Thánh Truyền Kỳ",
            "Đồng nhân thế giới hải tặc, thiếu niên luyện kiếm thức tỉnh Bá Vương Sắc Khí Phách, cùng thanh hắc kiếm chém đôi đại dương mênh mông.",
            StatusEnum.Ongoing, true, 30, 2, [SeedGenreId(14), GenreAdventureId, GenreActionId], Cover(57)),
        new(SeedSeriesId(58), Author4Id, "Thần Cấp Mục Sư: Cứu Người Là Giết Địch",
            "Trong thế giới game trực tuyến, tên mục sư hỗ trợ này không bao giờ bơm máu bình thường mà dùng kỹ năng hồi máu để... sốc sát thương quái vật.",
            StatusEnum.Completed, true, 68, 6, [SeedGenreId(12), GenreComedyId, GenreFantasyId], Cover(58)),
        new(SeedSeriesId(59), SampleAuthorId, "Ánh Sáng Nơi Hầm Ngầm",
            "Sau thảm họa động đất sập mỏ sâu 500m, người thợ mỏ kỳ cựu dẫn dắt đồng đội chiến đấu với bóng tối và sự hoảng loạn để tìm lối thoát.",
            StatusEnum.Completed, true, 44, 13, [SeedGenreId(17), SeedGenreId(18)], Cover(59)),
        new(SeedSeriesId(60), Author2Id, "Xuyên Thành Phản Diện Sư Tôn Phải Làm Sao?",
            "Xuyên vào tiểu thuyết tu tiên thành nhân vật phản diện số phận bi thảm, hắn quyết tâm ôm đùi đồ nhi khí vận chi tử để bảo toàn tính mạng.",
            StatusEnum.Ongoing, true, 11, 1, [SeedGenreId(10), GenreComedyId, SeedGenreId(1)], Cover(60))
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
        var existingGenreIds = await _database.Genres
            .Where(genre => sampleGenreIds.Contains(genre.Id))
            .Select(genre => genre.Id)
            .ToListAsync(cancellationToken);
        var activeGenreNames = await _database.Genres
            .Where(genre => !genre.IsDeleted)
            .Select(genre => genre.Name)
            .ToListAsync(cancellationToken);
        var missingGenres = sampleGenres
            .Where(genre => !existingGenreIds.Contains(genre.Id)
                && !activeGenreNames.Contains(genre.Name, StringComparer.OrdinalIgnoreCase))
            .ToList();

        if (missingGenres.Count > 0)
        {
            await _database.Genres.AddRangeAsync(missingGenres, cancellationToken);
            await _database.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Đã khởi tạo {Count} thể loại mẫu.", missingGenres.Count);
        }

        var sampleSeriesIds = SampleSeries.Select(series => series.Id).ToList();
        var existingSeries = await _database.Series
            .Where(series => sampleSeriesIds.Contains(series.Id))
            .ToListAsync(cancellationToken);

        // Volume cũ: chuyển series mẫu từ author giả sang demo.author để hiện trong Author Studio.
        var legacySeries = existingSeries.Where(series => series.AuthorId == LegacyAuthorId).ToList();
        legacySeries.ForEach(series => series.AuthorId = SampleAuthorId);

        // Chỉ thêm Series mẫu còn thiếu theo Id, không sửa Series đã có.
        // Chỉ liên kết với thể loại mẫu thực sự tồn tại để tránh lỗi FK khi admin đã đổi dữ liệu thể loại.
        var availableGenreIds = await _database.Genres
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

        await _database.Series.AddRangeAsync(missingSeries, cancellationToken);
        await _database.SaveChangesAsync(cancellationToken);
        _logger.LogInformation(
            "Series seed: thêm {Added} bộ truyện mẫu, chuyển {Moved} bộ sang demo.author.",
            missingSeries.Count,
            legacySeries.Count);
    }
}
