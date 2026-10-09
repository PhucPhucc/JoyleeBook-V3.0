using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.MediaService.Api.DTOs;

public sealed class UploadAvatarRequest
{
    [Required(ErrorMessage = "File ảnh không được để trống.")]
    public IFormFile File { get; set; } = null!;

}
