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

    /// <summary>Upload ảnh đại diện người dùng (Avatar: tối đa 2MB)</summary>
    [HttpPost("upload-avatar")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(UploadMediaResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult> UploadAvatar(
        [FromForm] UploadAvatarRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userId, out var effectiveUserId) || effectiveUserId == Guid.Empty)
        {
            return HandleResult(Result<UploadMediaResponse>.Failure(
                ResultError.Validation("Media.MissingUserId", "Cần cung cấp UserId hợp lệ để lưu ảnh đại diện.")));
        }

        const long maxAvatarSize = 2 * 1024 * 1024; // 2MB
        var result = await _cloudinaryService.UploadMediaAsync(
            request.File,
            folder: "joyleebook/avatars",
            publicId: effectiveUserId.ToString(), // Tên file trên Cloudinary là ID của user
            maxFileSizeInBytes: maxAvatarSize,
            cancellationToken: cancellationToken);

        return HandleResult(result);
    }

    /// <summary>Upload ảnh bìa truyện (Series Cover: tối đa 5MB)</summary>
    [HttpPost("upload-cover")]
    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin,Author")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(UploadMediaResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult> UploadCover(
        [FromForm] UploadCoverRequest request,
        CancellationToken cancellationToken)
    {
        // Media không nhận SeriesId nên không thể ghi đè asset của một Series khác.
        // Khi frontend gửi URL trả về để cập nhật Series, SeriesService tự kiểm tra quyền sở hữu Series đó.
        var publicId = Guid.NewGuid();

        const long maxCoverSize = 5 * 1024 * 1024; // 5MB
        var result = await _cloudinaryService.UploadMediaAsync(
            request.File,
            folder: "joyleebook/series-covers",
            publicId: publicId.ToString(),
            maxFileSizeInBytes: maxCoverSize,
            cancellationToken: cancellationToken);

        return HandleResult(result);
    }
}
