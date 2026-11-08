using System.Net.Http.Json;
using JoyleeBook.Export.Api.Common;
using JoyleeBook.Export.Api.Services.Interfaces;

namespace JoyleeBook.Export.Api.Services;

// Gọi endpoint nội bộ của Chapters API; endpoint chỉ trả chương đã xuất bản và không đi qua Gateway.
public sealed class ChapterContentClient : IChapterContentClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ChapterContentClient> _logger;

    public ChapterContentClient(HttpClient httpClient, ILogger<ChapterContentClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }
    public async Task<Result<ChapterContentBatch>> GetPublishedContentAsync(
        Guid seriesId,
        IReadOnlyCollection<Guid>? chapterIds,
        CancellationToken cancellationToken = default)
    {
        HttpResponseMessage response;
        try
        {
            response = await _httpClient.PostAsJsonAsync(
                "internal/chapters/export-content",
                new ExportContentRequest(seriesId, chapterIds),
                cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return Unavailable();
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                return Unavailable();
            }

            try
            {
                var contract = await response.Content.ReadFromJsonAsync<ExportContentResponse>(cancellationToken);
                if (contract is null || contract.Chapters is null)
                {
                    return Unavailable();
                }

                var chapters = contract.Chapters
                    .Where(chapter => chapter.Id != Guid.Empty)
                    .OrderBy(chapter => chapter.SortOrder)
                    .Select(chapter => new ChapterContent(chapter.Id, chapter.SortOrder, chapter.Title ?? string.Empty, chapter.Content ?? string.Empty))
                    .ToList();

                return Result<ChapterContentBatch>.Success(
                    new ChapterContentBatch(chapters, contract.TotalPublished, contract.Truncated));
            }
            catch (System.Text.Json.JsonException exception)
            {
                _logger.LogWarning(exception, "Phản hồi JSON không đúng hợp đồng.");
                return Unavailable();
            }
        }
    }

    private static Result<ChapterContentBatch> Unavailable() =>
        Result<ChapterContentBatch>.Failure(
            ResultError.Unavailable("Export.ChaptersUnavailable", "Không thể tải nội dung chương lúc này."));

    private sealed record ExportContentRequest(Guid SeriesId, IReadOnlyCollection<Guid>? ChapterIds);

    private sealed record ExportContentResponse(
        Guid SeriesId,
        IReadOnlyList<ChapterContract>? Chapters,
        int TotalPublished,
        bool Truncated);

    private sealed record ChapterContract(Guid Id, int SortOrder, string? Title, string? Content, DateTime? PublishedAt);
}
