using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.Extensions.Options;
using JoyleeBook.MediaService.Api.Common;
using JoyleeBook.MediaService.Api.Configurations;
using JoyleeBook.MediaService.Api.DTOs;
using JoyleeBook.MediaService.Api.Interfaces;

namespace JoyleeBook.MediaService.Api.Services;

public sealed class CloudinaryService : ICloudinaryService
{
    private readonly Cloudinary _cloudinary;
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];

    public CloudinaryService(IOptions<CloudinaryOptions> options)
    {
        var config = options.Value;
        var account = new Account(config.CloudName, config.ApiKey, config.ApiSecret);
        _cloudinary = new Cloudinary(account);
        _cloudinary.Api.Secure = true;
    }

    public async Task<Result<bool>> DeleteMediaAsync(string publicId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(publicId))
        {
            return Result<bool>.Failure(ResultError.Validation("Media.InvalidId", "PublicId không được để trống."));
        }

        try
        {
            var deleteParams = new DeletionParams(publicId);
            var result = await _cloudinary.DestroyAsync(deleteParams);
            return Result<bool>.Success(result.Result == "ok");
        }
        catch (Exception ex)
        {
            return Result<bool>.Failure(ResultError.Failure("Media.DeleteException", ex.Message));
        }
    }

    public async Task<Result<UploadMediaResponse>> UploadMediaAsync(
        IFormFile file,
        string folder,
        string publicId,
        long maxFileSizeInBytes,
        CancellationToken cancellationToken = default)
    {
        if (file is null || file.Length == 0)
        {
            return Result<UploadMediaResponse>.Failure(
                ResultError.Validation("Media.FileEmpty", "File tải lên không được để trống."));
        }
        if (file.Length > maxFileSizeInBytes)
        {
            var maxMb = maxFileSizeInBytes / (1024 * 1024);
            return Result<UploadMediaResponse>.Failure(
                ResultError.Validation("Media.FileTooLarge", $"Dung lượng ảnh vượt quá giới hạn cho phép ({maxMb}MB)."));
        }
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            return Result<UploadMediaResponse>.Failure(
                ResultError.Validation("Media.InvalidFormat", "Định dạng file không hợp lệ. Chỉ chấp nhận JPG, JPEG, PNG, WEBP."));
        }
        if (string.IsNullOrWhiteSpace(publicId))
        {
            return Result<UploadMediaResponse>.Failure(
                ResultError.Validation("Media.InvalidId", "ID định danh ảnh không hợp lệ."));
        }
        try
        {
            await using var stream = file.OpenReadStream();
            var uploadParams = new ImageUploadParams
            {
                File = new FileDescription(file.FileName, stream),
                Folder = folder,
                PublicId = publicId,  // Chuẩn hóa tên file theo ID (userId hoặc seriesId)
                Overwrite = true,     // Tự động ghi đè ảnh cũ nếu đã tồn tại
                Transformation = new Transformation().Quality("auto").FetchFormat("auto")
            };
            var uploadResult = await _cloudinary.UploadAsync(uploadParams, cancellationToken);
            if (uploadResult.Error is not null)
            {
                return Result<UploadMediaResponse>.Failure(
                    ResultError.Failure("Media.CloudinaryError", uploadResult.Error.Message));
            }
            return Result<UploadMediaResponse>.Success(
                new UploadMediaResponse(uploadResult.SecureUrl.ToString(), uploadResult.PublicId));
        }
        catch (Exception ex)
        {
            return Result<UploadMediaResponse>.Failure(
                ResultError.Failure("Media.UploadException", $"Lỗi trong quá trình upload: {ex.Message}"));
        }
    }
}
