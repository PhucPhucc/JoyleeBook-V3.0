using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Web.Models.Chapter;

public class CreateChapterRequest
{
    [Required(ErrorMessage = "Vui lòng chọn bộ truyện.")]
    public Guid SeriesId { get; set; }

    [Required(ErrorMessage = "Tiêu đề chương không được để trống.")]
    [StringLength(255, MinimumLength = 1, ErrorMessage = "Tiêu đề phải từ 1 đến 255 ký tự.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Nội dung chương không được để trống.")]
    public string Content { get; set; } = string.Empty;

    public int? SortOrder { get; set; }

    public DateTime? PublishedAt { get; set; }

    public bool PublishImmediately { get; set; } = true;
}