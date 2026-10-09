using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.MediaService.Api.DTOs;

public sealed class UploadCoverRequest
{
    [Required(ErrorMessage = "File ảnh bìa không được để trống.")]
    public IFormFile File { get; set; } = null!;
}
