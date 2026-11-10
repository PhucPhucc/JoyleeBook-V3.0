using Microsoft.AspNetCore.Http;

namespace JoyleeBook.SeriesService.Api.Services.Interfaces;

public interface IMediaServiceClient
{
    Task<string?> UploadImageAsync(
        IFormFile file,
        string folder,
        string? publicId = null,
        CancellationToken cancellationToken = default);
}

