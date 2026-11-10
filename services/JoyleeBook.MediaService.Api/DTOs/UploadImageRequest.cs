using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace JoyleeBook.MediaService.Api.DTOs;

public sealed class UploadImageRequest
{
    [Required(ErrorMessage = "File ảnh không được để trống.")]
    public IFormFile File { get; set; } = null!;

    /// <summary>
    /// Thư mục lưu trữ trên Cloudinary (vd: "joyleebook/series-covers", "joyleebook/avatars", hoặc "joyleebook/general").
    /// </summary>
    public string? Folder { get; set; }

    /// <summary>
    /// Định danh tùy chọn nếu muốn ghi đè (vd: UserId cho avatar). Nếu để trống sẽ sinh GUID ngẫu nhiên.
    /// </summary>
    public string? PublicId { get; set; }
}

