using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Web.Models.Genre;

public class UpdateGenreRequest
{
    [Required(ErrorMessage = "Tên thể loại là bắt buộc.")]
    [StringLength(100, MinimumLength = 1, ErrorMessage = "Tên thể loại phải từ 1 đến 100 ký tự.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Mô tả không được vượt quá 500 ký tự.")]
    public string? Description { get; set; }
}
