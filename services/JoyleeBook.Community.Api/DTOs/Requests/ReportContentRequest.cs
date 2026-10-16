using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Community.Api.DTOs.Requests;

/// <summary>
/// Frontend đọc đối tượng qua Gateway (Series/Chapters) rồi gửi kèm snapshot; Community không gọi service khác.
/// <see cref="StoryId"/> là Series.Id (với report Series thì bằng Id đối tượng),
/// <see cref="Title"/> và <see cref="AuthorId"/> là tiêu đề/tác giả của chính đối tượng bị báo cáo.
/// </summary>
public sealed record ReportContentRequest(
    [Required, StringLength(500)] string Reason,
    [Required] Guid StoryId,
    [Required, StringLength(250)] string Title,
    [Required] Guid AuthorId);
