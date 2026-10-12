using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.SeriesService.Api.DTOs.Requests;

public sealed record UpdateGenreRequest(
    [Required(ErrorMessage = "Tên thể loại là bắt buộc.")]
    [StringLength(100, MinimumLength = 1, ErrorMessage = "Tên thể loại phải từ 1 đến 100 ký tự.")]
    string Name,

    [StringLength(500, ErrorMessage = "Mô tả không được vượt quá 500 ký tự.")]
    string? Description);

