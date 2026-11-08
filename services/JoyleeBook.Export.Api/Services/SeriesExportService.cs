using JoyleeBook.Export.Api.Common;
using JoyleeBook.Export.Api.Configurations;
using JoyleeBook.Export.Api.DTOs.Requests;
using JoyleeBook.Export.Api.Models;
using JoyleeBook.Export.Api.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace JoyleeBook.Export.Api.Services;

// Điều phối một lần xuất: validate yêu cầu → Series (ẩn danh) → Chapters (nội bộ) → bìa → convert → builder.
public sealed class SeriesExportService : ISeriesExportService
{
    private readonly ISeriesCatalogClient _seriesClient;
    private readonly IChapterContentClient _chapterClient;
    private readonly ICoverImageFetcher _coverFetcher;
    private readonly IHtmlContentConverter _converter;
    private readonly IEnumerable<IBookBuilder> _builders;
    private readonly ExportOptions _options;
    private readonly ILogger<SeriesExportService> _logger;

    public SeriesExportService(
        ISeriesCatalogClient seriesClient,
        IChapterContentClient chapterClient,
        ICoverImageFetcher coverFetcher,
        IHtmlContentConverter converter,
        IEnumerable<IBookBuilder> builders,
        IOptions<ExportOptions> options,
        ILogger<SeriesExportService> logger)
    {
        _seriesClient = seriesClient;
        _chapterClient = chapterClient;
        _coverFetcher = coverFetcher;
        _converter = converter;
        _builders = builders;
        _options = options.Value;
        _logger = logger;
    }
    public async Task<Result<ExportedFile>> ExportAsync(
        Guid seriesId, ExportSeriesRequest request, CancellationToken cancellationToken = default)
    {
        if (seriesId == Guid.Empty)
        {
            return Result<ExportedFile>.Failure(
                ResultError.Validation("Export.SeriesIdRequired", "seriesId không hợp lệ."));
        }

        if (!TryParseFormat(request.Format, out var format))
        {
            return Result<ExportedFile>.Failure(
                ResultError.Validation("Export.InvalidFormat", "Định dạng phải là \"pdf\" hoặc \"epub\"."));
        }

        var maxChapters = _options.MaxChapters;
        IReadOnlyCollection<Guid>? chapterIds = null;
        if (request.ChapterIds is { Count: > 0 })
        {
            chapterIds = request.ChapterIds.Where(id => id != Guid.Empty).Distinct().ToList();
            if (chapterIds.Count == 0)
            {
                return Result<ExportedFile>.Failure(
                    ResultError.Validation("Export.EmptySelection", "Danh sách chương đã chọn không hợp lệ."));
            }

            if (chapterIds.Count > maxChapters)
            {
                return Result<ExportedFile>.Failure(
                    ResultError.Validation("Export.TooManyChapters", $"Chỉ xuất tối đa {maxChapters} chương mỗi lần."));
            }
        }

        var seriesResult = await _seriesClient.GetPublishedSeriesAsync(seriesId, cancellationToken);
        if (seriesResult.IsFailure)
        {
            return Result<ExportedFile>.Failure(seriesResult.Error);
        }

        var series = seriesResult.Value!;

        var chaptersResult = await _chapterClient.GetPublishedContentAsync(seriesId, chapterIds, cancellationToken);
        if (chaptersResult.IsFailure)
        {
            return Result<ExportedFile>.Failure(chaptersResult.Error);
        }

        var batch = chaptersResult.Value!;
        if (chapterIds is null && batch.Truncated)
        {
            return Result<ExportedFile>.Failure(
                ResultError.Validation(
                    "Export.TooManyChapters",
                    $"Bộ truyện có {batch.TotalPublished} chương đã xuất bản; chỉ xuất tối đa {maxChapters} chương mỗi lần, vui lòng chọn chương."));
        }

        // Kiểm tra lựa chọn trước: id không thuộc truyện/chưa xuất bản là lỗi dữ liệu phía người dùng (422).
        if (chapterIds is not null)
        {
            var returned = batch.Chapters.Select(chapter => chapter.Id).ToHashSet();
            var missing = chapterIds.Count(id => !returned.Contains(id));
            if (missing > 0)
            {
                return Result<ExportedFile>.Failure(
                    ResultError.Unprocessable(
                        "Export.ChaptersNotInSeries",
                        $"{missing} chương đã chọn không thuộc bộ truyện này hoặc chưa được xuất bản."));
            }
        }

        if (batch.Chapters.Count == 0)
        {
            return Result<ExportedFile>.Failure(
                ResultError.NotFound("Export.NoPublishedChapters", "Bộ truyện chưa có chương đã xuất bản nào."));
        }

        var cover = await _coverFetcher.FetchAsync(series.CoverImageUrl, cancellationToken);

        var chapters = batch.Chapters
            .Select(chapter => new BookChapter(chapter.Id, chapter.SortOrder, chapter.Title, _converter.Convert(chapter.Content)))
            .ToList();

        var source = new BookSource(
            new BookSeries(series.Id, series.Title, series.Description, series.Genres, StatusLabel(series.Status), series.UpdatedAt),
            cover,
            chapters,
            DateTime.UtcNow);

        var builder = _builders.FirstOrDefault(candidate => candidate.Format == format)
            ?? throw new InvalidOperationException($"Chưa đăng ký builder cho định dạng {format}.");

        var file = builder.Build(source);
        _logger.LogInformation(
            "Đã xuất series {SeriesId} định dạng {Format} với {ChapterCount} chương ({Bytes} bytes).",
            seriesId, format, chapters.Count, file.Content.Length);
        return Result<ExportedFile>.Success(file);
    }

    private static bool TryParseFormat(string? value, out ExportFormat format)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "pdf":
                format = ExportFormat.Pdf;
                return true;
            case "epub":
                format = ExportFormat.Epub;
                return true;
            default:
                format = default;
                return false;
        }
    }

    // StatusEnum của Series API: 0 = Completed, 1 = Ongoing.
    private static string StatusLabel(int status) => status switch
    {
        0 => "Hoàn thành",
        1 => "Đang tiến hành",
        _ => string.Empty
    };
}
