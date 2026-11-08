using System.Net;
using System.Net.Http.Json;
using JoyleeBook.Export.Api.Common;
using JoyleeBook.Export.Api.Services.Interfaces;

namespace JoyleeBook.Export.Api.Services;

// Gọi Series API trực tiếp và ẩn danh (không chuyển tiếp X-User-*): chỉ truyện đã xuất bản mới trả 200.
public sealed class SeriesCatalogClient : ISeriesCatalogClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<SeriesCatalogClient> _logger;

    public SeriesCatalogClient(HttpClient httpClient, ILogger<SeriesCatalogClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }
    public async Task<Result<SeriesSummary>> GetPublishedSeriesAsync(Guid seriesId, CancellationToken cancellationToken = default)
    {
        HttpResponseMessage response;
        try
        {
            response = await _httpClient.GetAsync($"api/series/{seriesId}", cancellationToken);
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
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return Result<SeriesSummary>.Failure(
                    ResultError.NotFound("Export.SeriesNotFound", "Không tìm thấy bộ truyện hoặc truyện chưa được xuất bản."));
            }

            if (!response.IsSuccessStatusCode)
            {
                return Unavailable();
            }

            try
            {
                var contract = await response.Content.ReadFromJsonAsync<SeriesContract>(cancellationToken);
                if (contract is null || contract.Id == Guid.Empty || !contract.IsPublish || contract.IsDeleted)
                {
                    return Result<SeriesSummary>.Failure(
                        ResultError.NotFound("Export.SeriesNotFound", "Không tìm thấy bộ truyện hoặc truyện chưa được xuất bản."));
                }

                var genres = (contract.Genres ?? [])
                    .Select(genre => genre.Name?.Trim())
                    .Where(name => !string.IsNullOrEmpty(name))
                    .Select(name => name!)
                    .ToList();

                return Result<SeriesSummary>.Success(new SeriesSummary(
                    contract.Id,
                    contract.Title ?? string.Empty,
                    contract.Description ?? string.Empty,
                    contract.CoverImageUrl,
                    contract.Status,
                    genres,
                    contract.UpdatedAt));
            }
            catch (System.Text.Json.JsonException exception)
            {
                _logger.LogWarning(exception, "Phản hồi JSON không đúng hợp đồng.");
                return Unavailable();
            }
        }
    }

    private static Result<SeriesSummary> Unavailable() =>
        Result<SeriesSummary>.Failure(
            ResultError.Unavailable("Export.SeriesUnavailable", "Không thể tải thông tin bộ truyện lúc này."));

    // Status: 0 = Completed, 1 = Ongoing (enum số của Series API).
    private sealed record SeriesContract(
        Guid Id,
        string? Title,
        string? Description,
        string? CoverImageUrl,
        int Status,
        bool IsPublish,
        bool IsDeleted,
        DateTime UpdatedAt,
        IReadOnlyList<GenreContract>? Genres);

    private sealed record GenreContract(Guid Id, string? Name);
}
