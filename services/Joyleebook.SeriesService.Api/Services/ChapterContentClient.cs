using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using JoyleeBook.SeriesService.Api.Authentication;
using JoyleeBook.SeriesService.Api.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace JoyleeBook.SeriesService.Api.Services;

public sealed partial class ChapterContentClient : IChapterContentClient
{
    private readonly HttpClient _httpClient;
    private readonly GatewayTrustOptions _trustOptions;
    private readonly ILogger<ChapterContentClient> _logger;

    public ChapterContentClient(
        HttpClient httpClient,
        IOptions<GatewayTrustOptions> trustOptions,
        ILogger<ChapterContentClient> logger)
    {
        _httpClient = httpClient;
        _trustOptions = trustOptions.Value;
        _logger = logger;
    }
    private const int MaxChaptersForEmbedding = 10;
    private const int MaxCharsPerChapter = 400;

    public async Task<bool> HideChaptersBySeriesAsync(Guid seriesId, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, $"internal/chapters/series/{seriesId}/hide");
        request.Headers.Add(GatewayHeaderAuthenticationHandler.HeaderGatewayKey, _trustOptions.Key);
        request.Headers.Add("X-Service-Name", "series");

        try
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                return true;
            }

            _logger.LogWarning("Chapters trả mã {StatusCode} khi ẩn toàn bộ chương cho Series {SeriesId}",
                (int)response.StatusCode, seriesId);
            return false;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(ex, "Không thể gọi Chapters API để ẩn chương cho Series {SeriesId}", seriesId);
            return false;
        }
    }

    public async Task<IReadOnlyList<PublishedChapterSnippet>> GetPublishedChapterSnippetsAsync(
        Guid seriesId,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await _httpClient.PostAsJsonAsync(
                "internal/chapters/export-content",
                new ExportContentContract(seriesId, null),
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Chapters API trả mã {StatusCode} khi đọc nội dung chương để tạo embedding cho Series {SeriesId}.",
                    (int)response.StatusCode,
                    seriesId);
                return [];
            }

            var payload = await response.Content.ReadFromJsonAsync<ExportContentResponseContract>(cancellationToken);
            if (payload?.Chapters is null || payload.Chapters.Count == 0)
            {
                return [];
            }

            return payload.Chapters
                .OrderBy(c => c.SortOrder)
                .Take(MaxChaptersForEmbedding)
                .Select(c => new PublishedChapterSnippet(
                    c.SortOrder,
                    c.Title,
                    ExtractPlainExcerpt(c.Content, MaxCharsPerChapter)))
                .ToList();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            _logger.LogWarning(ex, "Không thể tải nội dung chương cho Series {SeriesId}; tiếp tục tạo embedding từ metadata Series.", seriesId);
            return [];
        }
    }

    private static string ExtractPlainExcerpt(string? html, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return string.Empty;
        }

        var withoutTags = HtmlTagRegex().Replace(html, " ");
        var decoded = WebUtility.HtmlDecode(withoutTags);
        var normalized = WhitespaceRegex().Replace(decoded, " ").Trim();

        return normalized.Length <= maxLength
            ? normalized
            : normalized[..maxLength];
    }

    [GeneratedRegex("<[^>]+>", RegexOptions.Compiled)]
    private static partial Regex HtmlTagRegex();

    [GeneratedRegex(@"\s+", RegexOptions.Compiled)]
    private static partial Regex WhitespaceRegex();

    private sealed record ExportContentContract(Guid SeriesId, IReadOnlyList<Guid>? ChapterIds);
    private sealed record ChapterItemContract(Guid Id, int SortOrder, string Title, string Content);
    private sealed record ExportContentResponseContract(Guid SeriesId, IReadOnlyList<ChapterItemContract> Chapters);
}
