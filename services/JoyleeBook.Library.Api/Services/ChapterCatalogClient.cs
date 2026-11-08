using System.Net;
using System.Net.Http.Json;
using JoyleeBook.Library.Api.Common;
using JoyleeBook.Library.Api.Services.Interfaces;

namespace JoyleeBook.Library.Api.Services;

public sealed class ChapterCatalogClient : IChapterCatalogClient
{
    private readonly HttpClient _httpClient;

    public ChapterCatalogClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }
    public async Task<Result<PublishedChapter>> GetPublishedChapterAsync(
        Guid chapterId,
        CancellationToken cancellationToken = default)
    {
        HttpResponseMessage response;

        try
        {
            response = await _httpClient.GetAsync($"api/chapters/{chapterId}", cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return Result<PublishedChapter>.Failure(
                Error.Unavailable("ReadingProgress.ChaptersUnavailable", "Không thể xác minh chapter lúc này."));
        }

        using (response)
        {
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return Result<PublishedChapter>.Failure(
                    Error.NotFound("ReadingProgress.ChapterNotFound", "Chapter không tồn tại hoặc chưa được xuất bản."));
            }

            if (!response.IsSuccessStatusCode)
            {
                return Result<PublishedChapter>.Failure(
                    Error.Unavailable("ReadingProgress.ChaptersUnavailable", "Không thể xác minh chapter lúc này."));
            }

            try
            {
                var chapter = await response.Content.ReadFromJsonAsync<ChapterContract>(cancellationToken);
                if (chapter is null || chapter.Id == Guid.Empty || chapter.SeriesId == Guid.Empty)
                {
                    return Result<PublishedChapter>.Failure(
                        Error.Failure("ReadingProgress.InvalidChapterResponse", "Phản hồi chapter không hợp lệ."));
                }

                return Result<PublishedChapter>.Success(
                    new PublishedChapter(chapter.Id, chapter.SeriesId, chapter.SortOrder));
            }
            catch (System.Text.Json.JsonException)
            {
                return Result<PublishedChapter>.Failure(
                    Error.Failure("ReadingProgress.InvalidChapterResponse", "Phản hồi chapter không hợp lệ."));
            }
        }
    }

    public async Task<Result<IReadOnlyList<PublishedChapter>>> GetPublishedChaptersBySeriesAsync(
        Guid seriesId,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        HttpResponseMessage response;

        try
        {
            response = await _httpClient.GetAsync(
                $"api/chapters?seriesId={seriesId}&page=1&pageSize={Math.Clamp(pageSize, 1, 100)}",
                cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return ChaptersUnavailable<IReadOnlyList<PublishedChapter>>();
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                return ChaptersUnavailable<IReadOnlyList<PublishedChapter>>();
            }

            try
            {
                var page = await response.Content.ReadFromJsonAsync<ChapterPageContract>(cancellationToken);
                if (page?.Items is null)
                {
                    return InvalidChapterResponse<IReadOnlyList<PublishedChapter>>();
                }

                var chapters = page.Items
                    .Where(chapter => chapter.Id != Guid.Empty && chapter.SeriesId == seriesId)
                    .OrderBy(chapter => chapter.SortOrder)
                    .Select(chapter => new PublishedChapter(chapter.Id, chapter.SeriesId, chapter.SortOrder))
                    .ToList();

                return Result<IReadOnlyList<PublishedChapter>>.Success(chapters);
            }
            catch (System.Text.Json.JsonException)
            {
                return InvalidChapterResponse<IReadOnlyList<PublishedChapter>>();
            }
        }
    }

    private static Result<T> ChaptersUnavailable<T>() =>
        Result<T>.Failure(
            Error.Unavailable("ReadingProgress.ChaptersUnavailable", "Không thể xác minh chapter lúc này."));

    private static Result<T> InvalidChapterResponse<T>() =>
        Result<T>.Failure(
            Error.Failure("ReadingProgress.InvalidChapterResponse", "Phản hồi chapter không hợp lệ."));

    private sealed record ChapterContract(Guid Id, Guid SeriesId, int SortOrder);
    private sealed record ChapterPageContract(IReadOnlyList<ChapterContract> Items);
}
