using JoyleeBook.Notifications.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace JoyleeBook.Notifications.Api.Data;

/// <summary>
/// Seed Development: mỗi tài khoản demo có ít nhất 2 thông báo (đã đọc và chưa đọc).
/// UserId khớp Authentication DemoDataSeeder; danh sách ở docs/Seed-Data.md.
/// </summary>
public sealed class NotificationDataSeeder(NotificationDbContext database, ILogger<NotificationDataSeeder> logger)
{
    private sealed record NotificationSeed(
        int User,
        int Number,
        NotificationType Type,
        string Title,
        string Message,
        int CreatedHoursAgo,
        bool IsRead)
    {
        // Id cố định theo (user, thứ tự) để chạy lại không thêm trùng.
        public Guid Id => Guid.Parse($"f0000000-0000-4000-8000-{User:D4}{Number:D8}");

        public Guid UserId => Guid.Parse($"d0000000-0000-4000-8000-{User:D12}");
    }

    private const string WelcomeTitle = "Chào mừng đến JoyleeBook";
    private const string WelcomeMessage = "Tài khoản của bạn đã sẵn sàng. Khám phá thư viện truyện và bắt đầu đọc ngay hôm nay.";

    private static readonly NotificationSeed[] SampleNotifications =
    [
        .. Enumerable.Range(1, 9).Select(user =>
            new NotificationSeed(user, 1, NotificationType.System, WelcomeTitle, WelcomeMessage, 72, true)),

        // Reader: chương mới của truyện đang đọc.
        new(1, 2, NotificationType.System, "Chương mới: Kiếm Khách Phương Nam", "Chương 05: Môn phái Hắc Phong vừa được xuất bản.", 20, false),
        new(1, 3, NotificationType.System, "Chương mới: Thợ Săn Rồng Cuối Cùng", "Chương 05: Hang ổ đầu tiên vừa được xuất bản.", 2, false),
        new(4, 2, NotificationType.System, "Chương mới: Bí Mật Cổ Trấn Giữa Sương Mù", "Chương 25: Chân tướng hé lộ vừa được xuất bản.", 18, false),
        new(5, 2, NotificationType.System, "Chương mới: Chuyến Tàu Qua Mùa Hạ", "Chương 05: Lời hứa năm ấy vừa được xuất bản.", 22, false),

        // Admin, Censor: việc kiểm duyệt.
        new(3, 2, NotificationType.Moderation, "Có báo cáo nội dung mới", "2 báo cáo vi phạm đang chờ xử lý trong trang quản trị.", 5, false),
        new(6, 2, NotificationType.Moderation, "Bình luận bị báo cáo", "Một bình luận trong «Lớp Học Siêu Quậy» bị báo cáo, vui lòng kiểm tra.", 4, false),
        new(6, 3, NotificationType.Moderation, "Đã xử lý báo cáo", "Báo cáo bình luận trong «Nhật Ký Quán Cà Phê Mèo» đã được đóng.", 30, true),

        // Author: trạng thái Series đã xuất bản và bản nháp.
        new(2, 2, NotificationType.SubmissionStatus, "Series đã được xuất bản", "«Bí Mật Cổ Trấn Giữa Sương Mù» đang hiển thị công khai với độc giả.", 48, true),
        new(2, 3, NotificationType.SubmissionStatus, "Bản nháp chưa xuất bản", "«Những Lá Thư Chưa Gửi» vẫn là bản nháp; xuất bản để độc giả có thể đọc.", 6, false),
        new(7, 2, NotificationType.SubmissionStatus, "Series đã được xuất bản", "«Kiếm Khách Phương Nam» đang hiển thị công khai với độc giả.", 40, true),
        new(7, 3, NotificationType.SubmissionStatus, "Bản nháp chưa xuất bản", "«Học Viện Tinh Linh» vẫn là bản nháp; xuất bản để độc giả có thể đọc.", 8, false),
        new(8, 2, NotificationType.SubmissionStatus, "Series đã được xuất bản", "«Chuyến Tàu Qua Mùa Hạ» đang hiển thị công khai với độc giả.", 36, true),
        new(8, 3, NotificationType.SubmissionStatus, "Bản nháp chưa xuất bản", "«Vương Quốc Dưới Lòng Biển» vẫn là bản nháp; xuất bản để độc giả có thể đọc.", 7, false),
        new(9, 2, NotificationType.SubmissionStatus, "Series đã được xuất bản", "«Thợ Săn Rồng Cuối Cùng» đang hiển thị công khai với độc giả.", 30, true),
        new(9, 3, NotificationType.SubmissionStatus, "Bản nháp chưa xuất bản", "«Bản Tình Ca Mùa Đông» vẫn là bản nháp; xuất bản để độc giả có thể đọc.", 3, false)
    ];

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var ids = SampleNotifications.Select(seed => seed.Id).ToList();
        var existingIds = (await database.Notifications
                .Where(notification => ids.Contains(notification.Id))
                .Select(notification => notification.Id)
                .ToListAsync(cancellationToken))
            .ToHashSet();

        // Chỉ thêm thông báo còn thiếu theo Id; giữ trạng thái đã đọc người dùng đã đổi.
        var now = DateTime.UtcNow;
        var missing = SampleNotifications
            .Where(seed => !existingIds.Contains(seed.Id))
            .Select(seed =>
            {
                var createdAt = now.AddHours(-seed.CreatedHoursAgo);
                return new Notification
                {
                    Id = seed.Id,
                    UserId = seed.UserId,
                    Type = seed.Type,
                    Title = seed.Title,
                    Message = seed.Message,
                    ReadAt = seed.IsRead ? createdAt.AddHours(1) : null,
                    CreatedAt = createdAt,
                    UpdatedAt = createdAt
                };
            })
            .ToList();
        if (missing.Count == 0)
        {
            return;
        }

        await database.Notifications.AddRangeAsync(missing, cancellationToken);
        await database.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Đã khởi tạo {Count} thông báo mẫu.", missing.Count);
    }
}
