namespace JoyleeBook.Community.Api.Entities;

// Entity bảng Comments: 1 dòng = 1 bình luận trên 1 chương
public class Comment
{
    public Guid Id { get; set; }

    // Lưu thêm SeriesId để lấy bình luận của cả bộ truyện
    public Guid SeriesId { get; set; }

    public Guid ChapterId { get; set; }

    public Guid UserId { get; set; }

    // Lưu sẵn tên người viết để hiển thị, không phải gọi sang Authentication service
    public string Username { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    // Navigation: các báo cáo của bình luận này
    public ICollection<CommentReport> Reports { get; set; } = [];
}
