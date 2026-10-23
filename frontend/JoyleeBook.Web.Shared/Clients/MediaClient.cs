using System.Net.Http.Headers;
using Microsoft.AspNetCore.Components.Forms;
using JoyleeBook.Web.Shared.Clients.Interfaces;
using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Models.Media;
using JoyleeBook.Web.Shared.Http;

namespace JoyleeBook.Web.Shared.Clients;

public class MediaClient : IMediaClient
{
    private readonly IApiClient _apiClient;

    public MediaClient(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    /// <summary>Upload ảnh bìa truyện (tối đa 5MB)</summary>
    public async Task<ApiResponse<UploadMediaResponse>> UploadCoverAsync(
        IBrowserFile file,
        CancellationToken cancellationToken = default)
    {
        using var formData = new MultipartFormDataContent();

        // 1. Đọc stream từ IBrowserFile của Blazor (cho phép tối đa 5MB)
        var fileStream = file.OpenReadStream(maxAllowedSize: 5 * 1024 * 1024);
        var streamContent = new StreamContent(fileStream);
        streamContent.Headers.ContentType = CreateContentType(file.ContentType);

        // Key "File" khớp chính xác với property File trong UploadCoverRequest của backend
        formData.Add(streamContent, "File", file.Name);

        // Gọi qua Gateway
        return await _apiClient.PostMultipartAsync<UploadMediaResponse>(
            "/api/media/upload-cover",
            formData,
            cancellationToken);
    }

    /// <summary>Upload ảnh đại diện Avatar (tối đa 2MB)</summary>
    public async Task<ApiResponse<UploadMediaResponse>> UploadAvatarAsync(
        IBrowserFile file,
        CancellationToken cancellationToken = default)
    {
        using var formData = new MultipartFormDataContent();

        // Đọc stream (cho phép tối đa 2MB)
        var fileStream = file.OpenReadStream(maxAllowedSize: 2 * 1024 * 1024);
        var streamContent = new StreamContent(fileStream);
        streamContent.Headers.ContentType = CreateContentType(file.ContentType);

        formData.Add(streamContent, "File", file.Name);

        return await _apiClient.PostMultipartAsync<UploadMediaResponse>(
            "/api/media/upload-avatar",
            formData,
            cancellationToken);
    }

    // Trình duyệt có thể gửi ContentType rỗng (vd. chọn "All files"); Media API kiểm tra theo phần mở rộng.
    private static MediaTypeHeaderValue CreateContentType(string? contentType) =>
        MediaTypeHeaderValue.TryParse(contentType, out var parsed)
            ? parsed
            : new MediaTypeHeaderValue("application/octet-stream");
}
