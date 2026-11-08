using JoyleeBook.Export.Api.Configurations;
using JoyleeBook.Export.Api.Models;
using JoyleeBook.Export.Api.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace JoyleeBook.Export.Api.Services;

// Tải ảnh bìa công khai (Cloudinary) với giới hạn scheme, host, kích thước và content-type; lỗi không làm fail export.
public sealed class CoverImageFetcher : ICoverImageFetcher
{
    private static readonly string[] AllowedMediaTypes = ["image/jpeg", "image/png"];

    private readonly HttpClient _httpClient;
    private readonly ExportOptions _options;
    private readonly ILogger<CoverImageFetcher> _logger;

    public CoverImageFetcher(
        HttpClient httpClient,
        IOptions<ExportOptions> options,
        ILogger<CoverImageFetcher> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<BookCover?> FetchAsync(string? coverImageUrl, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(coverImageUrl)
            || !Uri.TryCreate(coverImageUrl, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return null;
        }

        var settings = _options;
        if (settings.CoverAllowedHosts.Length > 0
            && !settings.CoverAllowedHosts.Any(host => string.Equals(host, uri.Host, StringComparison.OrdinalIgnoreCase)))
        {
            _logger.LogWarning("Bỏ qua ảnh bìa vì host {Host} không nằm trong danh sách cho phép.", uri.Host);
            return null;
        }

        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(settings.CoverTimeoutSeconds));

            using var response = await _httpClient.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var mediaType = response.Content.Headers.ContentType?.MediaType?.ToLowerInvariant();
            if (mediaType is null || !AllowedMediaTypes.Contains(mediaType))
            {
                return null;
            }

            if (response.Content.Headers.ContentLength is { } length && length > settings.CoverMaxBytes)
            {
                return null;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(timeout.Token);
            using var buffer = new MemoryStream();
            var chunk = new byte[16 * 1024];
            int read;
            while ((read = await stream.ReadAsync(chunk, timeout.Token)) > 0)
            {
                buffer.Write(chunk, 0, read);
                if (buffer.Length > settings.CoverMaxBytes)
                {
                    return null;
                }
            }

            return buffer.Length == 0 ? null : new BookCover(buffer.ToArray(), mediaType);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException or IOException)
        {
            _logger.LogWarning(exception, "Không tải được ảnh bìa; tiếp tục xuất file không có bìa.");
            return null;
        }
    }
}
