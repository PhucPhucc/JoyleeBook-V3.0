using JoyleeBook.Notifications.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace JoyleeBook.Notifications.Api.Data;

/// <summary>
/// Seed Development: mỗi tài khoản demo có ít nhất 2 thông báo (đã đọc và chưa đọc).
/// UserId khớp Authentication DemoDataSeeder; danh sách ở docs/Seed-Data.md.
/// </summary>
public sealed class NotificationDataSeeder
{
    private readonly NotificationDbContext _database;
    private readonly ILogger<NotificationDataSeeder> _logger;

    public NotificationDataSeeder(NotificationDbContext database, ILogger<NotificationDataSeeder> logger)
    {
        _database = database;
        _logger = logger;
    }
    private sealed record NotificationSeed(
        int User,
        int Number,
        NotificationType Type,
        string Title,
        string Message,
        int CreatedHoursAgo,
        bool IsRead,
        string? Url = null)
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
            new NotificationSeed(user, 1, NotificationType.System, WelcomeTitle, WelcomeMessage, 72, true, "/")),

        // Reader: chương mới của truyện đang đọc.
        new(1, 2, NotificationType.System, "Chương mới: Kiếm Khách Phương Nam", "Chương 05: Môn phái Hắc Phong vừa được xuất bản.", 20, false,
            "/series/e0000000-0000-4000-8000-000000000002"),
        new(1, 3, NotificationType.System, "Chương mới: Thợ Săn Rồng Cuối Cùng", "Chương 05: Hang ổ đầu tiên vừa được xuất bản.", 2, false,
            "/series/e0000000-0000-4000-8000-000000000008"),
        new(4, 2, NotificationType.System, "Chương mới: Bí Mật Cổ Trấn Giữa Sương Mù", "Chương 25: Chân tướng hé lộ vừa được xuất bản.", 18, false,
            "/series/11111111-1111-1111-1111-111111111111"),
        new(5, 2, NotificationType.System, "Chương mới: Chuyến Tàu Qua Mùa Hạ", "Chương 05: Lời hứa năm ấy vừa được xuất bản.", 22, false,
            "/series/e0000000-0000-4000-8000-000000000005"),

        // Admin, Censor: việc kiểm duyệt.
        new(3, 2, NotificationType.Moderation, "Có báo cáo nội dung mới", "2 báo cáo vi phạm đang chờ xử lý trong trang quản trị.", 5, false),
        new(6, 2, NotificationType.Moderation, "Bình luận bị báo cáo", "Một bình luận trong «Lớp Học Siêu Quậy» bị báo cáo, vui lòng kiểm tra.", 4, false),
        new(6, 3, NotificationType.Moderation, "Đã xử lý báo cáo", "Báo cáo bình luận trong «Nhật Ký Quán Cà Phê Mèo» đã được đóng.", 30, true),

        // Author: trạng thái Series đã xuất bản và bản nháp.
        new(2, 2, NotificationType.SubmissionStatus, "Series đã được xuất bản", "«Bí Mật Cổ Trấn Giữa Sương Mù» đang hiển thị công khai với độc giả.", 48, true,
            "/studio/series/11111111-1111-1111-1111-111111111111"),
        new(2, 3, NotificationType.SubmissionStatus, "Bản nháp chưa xuất bản", "«Những Lá Thư Chưa Gửi» vẫn là bản nháp; xuất bản để độc giả có thể đọc.", 6, false,
            "/studio/series/e0000000-0000-4000-8000-000000000001"),
        new(7, 2, NotificationType.SubmissionStatus, "Series đã được xuất bản", "«Kiếm Khách Phương Nam» đang hiển thị công khai với độc giả.", 40, true,
            "/studio/series/e0000000-0000-4000-8000-000000000002"),
        new(7, 3, NotificationType.SubmissionStatus, "Bản nháp chưa xuất bản", "«Học Viện Tinh Linh» vẫn là bản nháp; xuất bản để độc giả có thể đọc.", 8, false,
            "/studio/series/e0000000-0000-4000-8000-000000000004"),
        new(8, 2, NotificationType.SubmissionStatus, "Series đã được xuất bản", "«Chuyến Tàu Qua Mùa Hạ» đang hiển thị công khai với độc giả.", 36, true,
            "/studio/series/e0000000-0000-4000-8000-000000000005"),
        new(8, 3, NotificationType.SubmissionStatus, "Bản nháp chưa xuất bản", "«Vương Quốc Dưới Lòng Biển» vẫn là bản nháp; xuất bản để độc giả có thể đọc.", 7, false,
            "/studio/series/e0000000-0000-4000-8000-000000000007"),
        new(9, 2, NotificationType.SubmissionStatus, "Series đã được xuất bản", "«Thợ Săn Rồng Cuối Cùng» đang hiển thị công khai với độc giả.", 30, true,
            "/studio/series/e0000000-0000-4000-8000-000000000008"),
        new(9, 3, NotificationType.SubmissionStatus, "Bản nháp chưa xuất bản", "«Bản Tình Ca Mùa Đông» vẫn là bản nháp; xuất bản để độc giả có thể đọc.", 3, false,
            "/studio/series/e0000000-0000-4000-8000-000000000010")
    ];

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var ids = SampleNotifications.Select(seed => seed.Id).ToList();
        var existing = await _database.Notifications
            .Where(notification => ids.Contains(notification.Id))
            .ToListAsync(cancellationToken);
        var existingIds = existing.Select(notification => notification.Id).ToHashSet();
        var seedsById = SampleNotifications.ToDictionary(seed => seed.Id);

        // Chỉ thêm thông báo còn thiếu theo Id; giữ trạng thái đã đọc và URL người dùng đã đổi.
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
                    Url = seed.Url,
                    ReadAt = seed.IsRead ? createdAt.AddHours(1) : null,
                    CreatedAt = createdAt,
                    UpdatedAt = createdAt
                };
            })
            .ToList();

        // Volume cũ chưa có Url: bổ sung cho đúng các bản ghi seed đang null.
        var updated = 0;
        foreach (var notification in existing)
        {
            if (seedsById.TryGetValue(notification.Id, out var seed)
                && seed.Url is not null
                && string.IsNullOrWhiteSpace(notification.Url))
            {
                notification.Url = seed.Url;
                updated++;
            }
        }

        if (missing.Count == 0 && updated == 0)
        {
            return;
        }

        if (missing.Count > 0)
        {
            await _database.Notifications.AddRangeAsync(missing, cancellationToken);
        }

        await _database.SaveChangesAsync(cancellationToken);
        _logger.LogInformation(
            "Đã khởi tạo {Created} thông báo mẫu và bổ sung URL cho {Updated} thông báo cũ.",
            missing.Count,
            updated);
    }
}
