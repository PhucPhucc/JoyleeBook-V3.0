using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.MediaService.Api.DTOs;

public sealed class UploadAvatarRequest
{
    [Required(ErrorMessage = "File ảnh không được để trống.")]
    public IFormFile File { get; set; } = null!;

    /// <summary>ID của người dùng (tùy chọn, nếu không gửi sẽ lấy từ Header X-User-Id)</summary>
    public Guid? UserId { get; set; }
}
