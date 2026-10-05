using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Web.Models.Chapter;

public class UpdateChapterRequest
{
    [Required(ErrorMessage = "Tiêu đề không được để trống.")]
    [StringLength(255, MinimumLength = 1, ErrorMessage = "Tiêu đề từ 1 đến 255 ký tự.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Nội dung không được để trống.")]
    public string Content { get; set; } = string.Empty;

    public int SortOrder { get; set; }

    public DateTime? PublishedAt { get; set; }
}
