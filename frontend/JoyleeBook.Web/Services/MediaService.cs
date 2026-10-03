using System.Net.Http.Headers;
using Microsoft.AspNetCore.Components.Forms;
using JoyleeBook.Web.Interfaces;
using JoyleeBook.Web.Models.Common;
using JoyleeBook.Web.Models.Media;
using JoyleeBook.Web.Services.Common;

namespace JoyleeBook.Web.Services;

public class MediaService : IMediaService
{
    private readonly IApiClient _apiClient;

    public MediaService(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    /// <summary>Upload ảnh bìa truyện (tối đa 5MB)</summary>
    public async Task<ApiResponse<UploadMediaResponse>> UploadCoverAsync(
        IBrowserFile file,
        Guid? seriesId = null,
        CancellationToken cancellationToken = default)
    {
        using var formData = new MultipartFormDataContent();

        // 1. Đọc stream từ IBrowserFile của Blazor (cho phép tối đa 5MB)
        var fileStream = file.OpenReadStream(maxAllowedSize: 5 * 1024 * 1024);
        var streamContent = new StreamContent(fileStream);
        streamContent.Headers.ContentType = new MediaTypeHeaderValue(file.ContentType);

        // Key "File" khớp chính xác với property File trong UploadCoverRequest của backend
        formData.Add(streamContent, "File", file.Name);

        // Nếu có seriesId thì gửi kèm để Cloudinary ghi đè file theo ID của truyện
        if (seriesId.HasValue && seriesId.Value != Guid.Empty)
        {
            formData.Add(new StringContent(seriesId.Value.ToString()), "SeriesId");
        }

        // Gọi qua Gateway
        return await _apiClient.PostMultipartAsync<UploadMediaResponse>(
            "/api/media/upload-cover",
            formData,
            cancellationToken);
    }

    /// <summary>Upload ảnh đại diện Avatar (tối đa 2MB)</summary>
    public async Task<ApiResponse<UploadMediaResponse>> UploadAvatarAsync(
        IBrowserFile file,
        Guid? userId = null,
        CancellationToken cancellationToken = default)
    {
        using var formData = new MultipartFormDataContent();

        // Đọc stream (cho phép tối đa 2MB)
        var fileStream = file.OpenReadStream(maxAllowedSize: 2 * 1024 * 1024);
        var streamContent = new StreamContent(fileStream);
        streamContent.Headers.ContentType = new MediaTypeHeaderValue(file.ContentType);

        formData.Add(streamContent, "File", file.Name);

        if (userId.HasValue && userId.Value != Guid.Empty)
        {
            formData.Add(new StringContent(userId.Value.ToString()), "UserId");
        }

        return await _apiClient.PostMultipartAsync<UploadMediaResponse>(
            "/api/media/upload-avatar",
            formData,
            cancellationToken);
    }
}
