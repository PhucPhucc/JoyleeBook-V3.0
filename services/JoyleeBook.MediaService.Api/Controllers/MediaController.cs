using Microsoft.AspNetCore.Mvc;
using JoyleeBook.MediaService.Api.Common;
using JoyleeBook.MediaService.Api.DTOs;
using JoyleeBook.MediaService.Api.Interfaces;

namespace JoyleeBook.MediaService.Api.Controllers;

[Route("api/media")]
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
    public async Task<ActionResult> UploadAvatar(
        [FromForm] UploadAvatarRequest request,
        [FromHeader(Name = "X-User-Id")] string? headerUserId,
        CancellationToken cancellationToken)
    {
        // Ưu tiên lấy userId từ form, nếu không có thì lấy từ header Gateway X-User-Id
        var effectiveUserId = request.UserId ?? (Guid.TryParse(headerUserId, out var parsed) ? parsed : (Guid?)null);

        if (effectiveUserId is null || effectiveUserId == Guid.Empty)
        {
            return HandleResult(Result<UploadMediaResponse>.Failure(
                ResultError.Validation("Media.MissingUserId", "Cần cung cấp UserId hợp lệ để lưu ảnh đại diện.")));
        }

        const long maxAvatarSize = 2 * 1024 * 1024; // 2MB
        var result = await _cloudinaryService.UploadMediaAsync(
            request.File,
            folder: "joyleebook/avatars",
            publicId: effectiveUserId.Value.ToString(), // Tên file trên Cloudinary là ID của user
            maxFileSizeInBytes: maxAvatarSize,
            cancellationToken: cancellationToken);

        return HandleResult(result);
    }

    /// <summary>Upload ảnh bìa truyện (Series Cover: tối đa 5MB)</summary>
    [HttpPost("upload-cover")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(UploadMediaResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> UploadCover(
        [FromForm] UploadCoverRequest request,
        CancellationToken cancellationToken)
    {
        // Nếu client chưa truyền seriesId, tự động tạo mới 1 Guid định danh
        var effectiveSeriesId = (request.SeriesId.HasValue && request.SeriesId.Value != Guid.Empty)
            ? request.SeriesId.Value
            : Guid.NewGuid();

        const long maxCoverSize = 5 * 1024 * 1024; // 5MB
        var result = await _cloudinaryService.UploadMediaAsync(
            request.File,
            folder: "joyleebook/series-covers",
            publicId: effectiveSeriesId.ToString(), // Tên file trên Cloudinary là ID của series
            maxFileSizeInBytes: maxCoverSize,
            cancellationToken: cancellationToken);

        return HandleResult(result);
    }
}
