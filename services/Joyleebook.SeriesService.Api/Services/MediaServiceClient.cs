using System.Net.Http.Headers;
using System.Text.Json;
using JoyleeBook.SeriesService.Api.Authentication;
using JoyleeBook.SeriesService.Api.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JoyleeBook.SeriesService.Api.Services;

public sealed class MediaServiceClient : IMediaServiceClient
{
    private readonly HttpClient _httpClient;
    private readonly GatewayTrustOptions _trustOptions;
    private readonly ILogger<MediaServiceClient> _logger;

    public MediaServiceClient(
        HttpClient httpClient,
        IOptions<GatewayTrustOptions> trustOptions,
        ILogger<MediaServiceClient> logger)
    {
        _httpClient = httpClient;
        _trustOptions = trustOptions.Value;
        _logger = logger;
    }

    public async Task<string?> UploadImageAsync(
        IFormFile file,
        string folder,
        string? publicId = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var formData = new MultipartFormDataContent();
            var streamContent = new StreamContent(file.OpenReadStream());
            streamContent.Headers.ContentType = MediaTypeHeaderValue.Parse(
                string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType);
            formData.Add(streamContent, "File", file.FileName);
            formData.Add(new StringContent(folder), "Folder");
            if (!string.IsNullOrWhiteSpace(publicId))
            {
                formData.Add(new StringContent(publicId), "PublicId");
            }

            using var request = new HttpRequestMessage(HttpMethod.Post, "api/media/upload")
            {
                Content = formData
            };
            request.Headers.Add(GatewayHeaderAuthenticationHandler.HeaderGatewayKey, _trustOptions.Key);

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogWarning("MediaService upload failed with status {StatusCode}: {Error}",
                    response.StatusCode, errorBody);
                return null;
            }

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("url", out var urlProp) ||
                doc.RootElement.TryGetProperty("Url", out urlProp))
            {
                return urlProp.GetString();
            }

            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading image to MediaService");
            return null;
        }
    }
}

