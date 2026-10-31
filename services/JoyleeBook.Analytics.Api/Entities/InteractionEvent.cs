namespace JoyleeBook.Analytics.Api.Entities;

/// <summary>
/// Một tương tác đã được consumer ghi từ hàng đợi. <see cref="Id"/> là <c>EventId</c> của message nên giao lại
/// cùng message không tạo bản ghi thứ hai. SeriesId/ChapterId/UserId là ID tham chiếu, không có khóa ngoại liên database.
/// </summary>
public sealed class InteractionEvent
{
    public Guid Id { get; set; }

    public InteractionType Type { get; set; }

    /// <summary>Thành phần được tương tác, ví dụ <c>series-card</c>, <c>reader-next</c> hoặc <c>chapter</c> cho lượt đọc.</summary>
    public string Target { get; set; } = string.Empty;

    public Guid? SeriesId { get; set; }

    public Guid? ChapterId { get; set; }

    /// <summary>Null khi khách chưa đăng nhập.</summary>
    public Guid? UserId { get; set; }

    /// <summary>Thời điểm tương tác xảy ra (UTC).</summary>
    public DateTime OccurredAtUtc { get; set; }

    /// <summary>Thời điểm consumer ghi vào database (UTC); chênh lệch với <see cref="OccurredAtUtc"/> là độ trễ hàng đợi.</summary>
    public DateTime RecordedAtUtc { get; set; }
}

public enum InteractionType
{
    Read = 0,
    Click = 1
}
