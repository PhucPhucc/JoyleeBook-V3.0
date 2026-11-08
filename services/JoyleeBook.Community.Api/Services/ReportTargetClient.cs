using System.Net;
using System.Text.Json;
using JoyleeBook.Community.Api.Common;
using JoyleeBook.Community.Api.Entities;
using JoyleeBook.Community.Api.Services.Interfaces;

namespace JoyleeBook.Community.Api.Services;

// Gọi trực tiếp Series/Chapters để xác minh đối tượng; chỉ đọc API public, không chuyển tiếp danh tính người gửi report.
public sealed class ReportTargetClient : IReportTargetClient
{
    private readonly IHttpClientFactory _clients;

    public ReportTargetClient(IHttpClientFactory clients)
    {
        _clients = clients;
    }
    public async Task<Result<ReportTarget>> GetAsync(ReportTargetType type, Guid id, CancellationToken cancellationToken)
    {
        try
        {
            if (type == ReportTargetType.Series)
            {
                var series = await ReadAsync<SeriesTarget>("report-series", $"api/series/{id}", cancellationToken);
                if (series is null || !series.IsPublish || series.IsDeleted) return Missing();
                if (series.Id != id || series.AuthorId == Guid.Empty || string.IsNullOrWhiteSpace(series.Title))
                    return Unavailable();
                return Result<ReportTarget>.Success(new(id, id, series.AuthorId, series.Title));
            }

            var chapter = await ReadAsync<ChapterTarget>("report-chapters", $"api/chapters/{id}", cancellationToken);
            if (chapter is null || chapter.PublishedAt is null) return Missing();
            if (chapter.Id != id || chapter.SeriesId == Guid.Empty || chapter.AuthorId == Guid.Empty
                || string.IsNullOrWhiteSpace(chapter.Title)) return Unavailable();
            var parent = await ReadAsync<SeriesTarget>("report-series", $"api/series/{chapter.SeriesId}", cancellationToken);
            if (parent is null || !parent.IsPublish || parent.IsDeleted) return Missing();
            if (parent.Id != chapter.SeriesId) return Unavailable();
            return Result<ReportTarget>.Success(new(id, chapter.SeriesId, chapter.AuthorId, chapter.Title));
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { return Unavailable(); }
        catch (HttpRequestException) { return Unavailable(); }
        catch (JsonException) { return Unavailable(); }
    }

    private async Task<T?> ReadAsync<T>(string clientName, string path, CancellationToken cancellationToken)
    {
        using var client = _clients.CreateClient(clientName);
        using var response = await client.GetAsync(path, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound) return default;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(cancellationToken: cancellationToken)
            ?? throw new JsonException("Empty target response.");
    }

    private static Result<ReportTarget> Missing() => Result<ReportTarget>.Failure(
        Error.NotFound("Report.TargetNotFound", "Không tìm thấy nội dung công khai để báo cáo."));
    private static Result<ReportTarget> Unavailable() => Result<ReportTarget>.Failure(
        Error.Unavailable("Report.TargetUnavailable", "Chưa thể xác minh nội dung. Vui lòng thử lại sau."));

    private sealed record SeriesTarget(Guid Id, Guid AuthorId, string Title, bool IsPublish, bool IsDeleted);
    private sealed record ChapterTarget(Guid Id, Guid SeriesId, Guid AuthorId, string Title, DateTime? PublishedAt);
}
