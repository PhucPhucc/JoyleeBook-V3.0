using JoyleeBook.MediaService.Api.Common;
using JoyleeBook.MediaService.Api.DTOs;

namespace JoyleeBook.MediaService.Api.Interfaces;

public interface ICloudinaryService
{
    Task<Result<UploadMediaResponse>> UploadMediaAsync(
        IFormFile file,
        string folder,
        string publicId,
        long maxFileSizeInBytes,
        CancellationToken cancellationToken = default);

    Task<Result<bool>> DeleteMediaAsync(string publicId, CancellationToken cancellationToken = default);
}
