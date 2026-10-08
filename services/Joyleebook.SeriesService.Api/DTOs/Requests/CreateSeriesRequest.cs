using System.ComponentModel.DataAnnotations;
using Joyleebook.SeriesService.Api.Entities;

namespace JoyleeBook.SeriesService.Api.DTOs.Requests;

public sealed record CreateSeriesRequest(
    [Required] Guid AuthorId,
    [Required, StringLength(200, MinimumLength = 1)] string Title,
    [StringLength(1000)] string? Description,
    [Required(ErrorMessage = "Ảnh bìa là bắt buộc.")]
    [StringLength(500, ErrorMessage = "Độ dài URL không được vượt quá 500 ký tự.")]
    [Url(ErrorMessage = "Đường dẫn ảnh bìa không đúng định dạng URL.")]
    [RegularExpression(@"^https:\/\/res\.cloudinary\.com\/.*", ErrorMessage = "Ảnh bìa phải được lưu trữ trên Cloudinary (HTTPS).")]
    string CoverImageUrl,
    StatusEnum Status,
    bool IsPublish,
    List<Guid>? GenreIds = null);
