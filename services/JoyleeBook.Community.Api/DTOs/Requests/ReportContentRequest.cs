using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Community.Api.DTOs.Requests;

// Community tự đọc Series/Chapters để lấy tiêu đề, tác giả và StoryId; client chỉ gửi lý do.
public sealed record ReportContentRequest(
    [Required, StringLength(500)] string Reason);
