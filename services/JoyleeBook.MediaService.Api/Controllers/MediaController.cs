using Microsoft.AspNetCore.Mvc;
using JoyleeBook.MediaService.Api.Common;
using JoyleeBook.MediaService.Api.DTOs;
using JoyleeBook.MediaService.Api.Interfaces;

namespace JoyleeBook.MediaService.Api.Controllers;

[Route("api/media")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class MediaController : BaseApiController
{
    private readonly ICloudinaryService _cloudinaryService;

    public MediaController(ICloudinaryService cloudinaryService)
    {
        _cloudinaryService = cloudinaryService;
    }

    /// <summary>Upload ảnh (dùng chung cho Series, User, v.v., tối đa 5MB)</summary>
    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(UploadMediaResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult> Upload(
        [FromForm] UploadImageRequest request,
        CancellationToken cancellationToken)
    {
        var folder = string.IsNullOrWhiteSpace(request.Folder) ? "joyleebook/general" : request.Folder.Trim();
        var publicId = string.IsNullOrWhiteSpace(request.PublicId) ? Guid.NewGuid().ToString() : request.PublicId.Trim();

        const long maxFileSize = 5 * 1024 * 1024; // 5MB
        var result = await _cloudinaryService.UploadMediaAsync(
            request.File,
            folder: folder,
            publicId: publicId,
            maxFileSizeInBytes: maxFileSize,
            cancellationToken: cancellationToken);

        return HandleResult(result);
    }
}
