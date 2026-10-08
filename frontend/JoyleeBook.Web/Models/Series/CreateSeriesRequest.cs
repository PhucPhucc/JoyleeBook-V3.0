using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Web.Models.Series;

public class CreateSeriesRequest
{
    [Required(ErrorMessage = "AuthorId không được để trống")]
    public Guid AuthorId { get; set; }

    [Required(ErrorMessage = "Tiêu đề không được để trống")]
    [StringLength(200, MinimumLength = 1, ErrorMessage = "Tiêu đề từ 1-200 ký tự")]
    public string Title { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Mô tả tối đa 1000 ký tự")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "URL ảnh bìa không được để trống")]
    [StringLength(200, ErrorMessage = "URL ảnh bìa tối đa 200 ký tự")]
    public string CoverImageUrl { get; set; } = string.Empty;

    public int Status { get; set; } = 1; // 0=Completed, 1=Ongoing

    public bool IsPublish { get; set; } = false;
    public List<Guid> GenreIds { get; set; } = new();
}
