namespace JoyleeBook.Community.Api.Entities;

// Entity bảng CommentReports: 1 lượt báo cáo vi phạm cho 1 bình luận
public class CommentReport
{
    public Guid Id { get; set; }

    public Guid CommentId { get; set; }

    public Guid ReporterUserId { get; set; }

    public string Reason { get; set; } = string.Empty;

    // Trạng thái xử lý, mặc định Pending (chờ kiểm duyệt)
    public CommentReportStatus Status { get; set; }

    public DateTime CreatedAt { get; set; }

    // Kết quả kiểm duyệt; null khi báo cáo còn Pending.
    public DateTime? HandledAt { get; set; }
    public Guid? HandledByUserId { get; set; }
    public string? ModeratorNote { get; set; }

    // Navigation tới bình luận bị báo cáo
    public Comment Comment { get; set; } = null!;
}
