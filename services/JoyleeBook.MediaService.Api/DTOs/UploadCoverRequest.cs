using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.MediaService.Api.DTOs;

public sealed class UploadCoverRequest
{
    [Required(ErrorMessage = "File ảnh bìa không được để trống.")]
    public IFormFile File { get; set; } = null!;

    /// <summary>ID của Series (tùy chọn, nếu tạo mới chưa có ID thì hệ thống sẽ tự sinh Guid)</summary>
    public Guid? SeriesId { get; set; }
}
