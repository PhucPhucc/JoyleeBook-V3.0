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
    private readonly Cloudinary? _cloudinary;
    private readonly ILogger<CloudinaryService> _logger;
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];

    public CloudinaryService(IOptions<CloudinaryOptions> options, ILogger<CloudinaryService> logger)
    {
        _logger = logger;
        var config = options.Value;
        if (!config.IsConfigured)
        {
            // Không ném lỗi ở constructor: thiếu cấu hình chỉ làm upload/xóa trả về 503 rõ ràng.
            return;
        }

        var account = new Account(config.CloudName, config.ApiKey, config.ApiSecret);
        _cloudinary = new Cloudinary(account);
        _cloudinary.Api.Secure = true;
    }

    private static readonly ResultError NotConfiguredError = ResultError.Unavailable(
        "Media.NotConfigured", "Dịch vụ lưu trữ ảnh chưa được cấu hình. Vui lòng liên hệ quản trị viên.");

    public async Task<Result<bool>> DeleteMediaAsync(string publicId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(publicId))
        {
            return Result<bool>.Failure(ResultError.Validation("Media.InvalidId", "PublicId không được để trống."));
        }

        if (_cloudinary is null)
        {
            return Result<bool>.Failure(NotConfiguredError);
        }

        try
        {
            var deleteParams = new DeletionParams(publicId);
            var result = await _cloudinary.DestroyAsync(deleteParams);
            return Result<bool>.Success(result.Result == "ok");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Không thể xóa asset Cloudinary {PublicId}.", publicId);
            return Result<bool>.Failure(ResultError.Failure(
                "Media.DeleteException", "Không thể xóa ảnh vào lúc này. Vui lòng thử lại."));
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
        if (_cloudinary is null)
        {
            return Result<UploadMediaResponse>.Failure(NotConfiguredError);
        }

        try
        {
            await using var stream = file.OpenReadStream();
            var uploadParams = new ImageUploadParams
            {
                File = new FileDescription(file.FileName, stream),
                Folder = folder,
                PublicId = publicId,  // ID asset do MediaService kiểm soát
                Overwrite = true,     // Tự động ghi đè ảnh cũ nếu đã tồn tại
                Transformation = new Transformation().Quality("auto").FetchFormat("auto")
            };
            var uploadResult = await _cloudinary.UploadAsync(uploadParams, cancellationToken);
            if (uploadResult.Error is not null)
            {
                _logger.LogWarning("Cloudinary từ chối upload asset {PublicId}: {CloudinaryError}",
                    publicId, uploadResult.Error.Message);
                return Result<UploadMediaResponse>.Failure(
                    ResultError.Failure("Media.CloudinaryError", "Không thể tải ảnh lên. Vui lòng thử lại."));
            }
            return Result<UploadMediaResponse>.Success(
                new UploadMediaResponse(uploadResult.SecureUrl.ToString(), uploadResult.PublicId));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Không thể upload asset Cloudinary {PublicId}.", publicId);
            return Result<UploadMediaResponse>.Failure(
                ResultError.Failure("Media.UploadException", "Không thể tải ảnh lên. Vui lòng thử lại."));
        }
    }
}
