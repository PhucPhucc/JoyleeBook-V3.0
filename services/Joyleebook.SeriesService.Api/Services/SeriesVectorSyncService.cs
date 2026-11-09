using System.Security.Cryptography;
using System.Text;
using JoyleeBook.SeriesService.Api.Entities;
using JoyleeBook.SeriesService.Api.Options;
using JoyleeBook.SeriesService.Api.Repositories.Interfaces;
using JoyleeBook.SeriesService.Api.Services.Interfaces;
using Joyleebook.SeriesService.Api.Entities;
using Microsoft.Extensions.Options;

namespace JoyleeBook.SeriesService.Api.Services;

public sealed class SeriesVectorSyncService : ISeriesVectorSyncService
{
    private const int MaxDocumentCharacters = 6500;

    private readonly ISeriesRepository _seriesRepository;
    private readonly ISeriesVectorSyncRepository _syncRepository;
    private readonly IChapterContentClient _chapterContentClient;
    private readonly IEmbeddingService _embeddingService;
    private readonly IVectorStoreService _vectorStoreService;
    private readonly IVectorSyncSignal _syncSignal;
    private readonly VectorSearchOptions _options;
    private readonly ILogger<SeriesVectorSyncService> _logger;

    public SeriesVectorSyncService(
        ISeriesRepository seriesRepository,
        ISeriesVectorSyncRepository syncRepository,
        IChapterContentClient chapterContentClient,
        IEmbeddingService embeddingService,
        IVectorStoreService vectorStoreService,
        IVectorSyncSignal syncSignal,
        IOptions<VectorSearchOptions> options,
        ILogger<SeriesVectorSyncService> logger)
    {
        _seriesRepository = seriesRepository;
        _syncRepository = syncRepository;
        _chapterContentClient = chapterContentClient;
        _embeddingService = embeddingService;
        _vectorStoreService = vectorStoreService;
        _syncSignal = syncSignal;
        _options = options.Value;
        _logger = logger;
    }

    public async Task ScheduleUpsertAsync(Guid seriesId, CancellationToken cancellationToken)
    {
        if (seriesId == Guid.Empty)
        {
            return;
        }

        await _syncRepository.EnqueueAsync(seriesId, VectorSyncOperation.Upsert, cancellationToken);
        _syncSignal.NotifyWorkAvailable();
    }

    public async Task ScheduleDeleteAsync(Guid seriesId, CancellationToken cancellationToken)
    {
        if (seriesId == Guid.Empty)
        {
            return;
        }

        await _syncRepository.EnqueueAsync(seriesId, VectorSyncOperation.Delete, cancellationToken);
        _syncSignal.NotifyWorkAvailable();
    }

    public async Task EnqueueMissingPublishedSeriesAsync(CancellationToken cancellationToken)
    {
        // Nếu Qdrant volume mới khởi tạo (0 bản ghi) nhưng SQL vẫn lưu trạng thái Synced cũ thì đặt lại về Pending.
        var pointCountResult = await _vectorStoreService.GetPointCountAsync(cancellationToken);
        if (pointCountResult.IsSuccess && pointCountResult.Value == 0)
        {
            await _syncRepository.ResetAllSyncedToPendingAsync(cancellationToken);
        }

        var publishedSeriesIds = await _seriesRepository.GetPublishedIdsAsync(cancellationToken);
        if (publishedSeriesIds.Count == 0)
        {
            return;
        }

        var trackedIds = (await _syncRepository.GetSyncedOrQueuedSeriesIdsAsync(cancellationToken)).ToHashSet();
        var missingIds = publishedSeriesIds.Where(id => !trackedIds.Contains(id)).ToList();

        foreach (var seriesId in missingIds)
        {
            await _syncRepository.EnqueueAsync(seriesId, VectorSyncOperation.Upsert, cancellationToken);
        }

        if (missingIds.Count > 0)
        {
            _logger.LogInformation("Đã xếp hàng đồng bộ Vector DB ban đầu cho {Count} bộ truyện đã xuất bản.", missingIds.Count);
            _syncSignal.NotifyWorkAvailable();
        }
    }

    public async Task<int> ProcessDueJobsBatchAsync(CancellationToken cancellationToken)
    {
        var cfg = _options;
        var maxRetries = cfg.MaxRetryCount > 0 ? cfg.MaxRetryCount : 10;
        var batchSize = cfg.BatchSize > 0 ? cfg.BatchSize : 10;

        var dueJobs = await _syncRepository.GetDueJobsAsync(
            DateTime.UtcNow,
            maxRetries,
            batchSize,
            cancellationToken);

        var succeeded = 0;
        foreach (var job in dueJobs)
        {
            if (await ProcessSingleSeriesSyncAsync(job.SeriesId, cancellationToken))
            {
                succeeded++;
            }
        }

        return succeeded;
    }

    public async Task<bool> ProcessSingleSeriesSyncAsync(Guid seriesId, CancellationToken cancellationToken)
    {
        var existingJob = await _syncRepository.GetBySeriesIdAsync(seriesId, cancellationToken);
        var series = await _seriesRepository.GetByIdAsync(seriesId, cancellationToken);

        // Nếu truyện đã bị xóa mềm hoặc hủy xuất bản thì xóa vector khỏi Qdrant để không lộ vào gợi ý/tìm kiếm.
        if (series is null || series.IsDeleted || !series.IsPublish)
        {
            var deleteResult = await _vectorStoreService.DeleteStoryPointAsync(seriesId, cancellationToken);
            if (deleteResult.IsFailure)
            {
                var delay = ComputeBackoff((existingJob?.AttemptCount ?? 0) + 1);
                _logger.LogError(
                    "Đồng bộ xóa Vector DB cho Series {SeriesId} thất bại ({ErrorCode}: {Description}). Lên lịch thử lại sau {DelaySeconds}s.",
                    seriesId,
                    deleteResult.Error.Code,
                    deleteResult.Error.Description,
                    (int)delay.TotalSeconds);

                await _syncRepository.MarkFailedAsync(
                    seriesId,
                    VectorSyncOperation.Delete,
                    $"{deleteResult.Error.Code}: {deleteResult.Error.Description}",
                    delay,
                    cancellationToken);
                return false;
            }

            await _syncRepository.MarkSyncedAsync(seriesId, VectorSyncOperation.Delete, contentHash: null, cancellationToken);
            _logger.LogInformation("Đã xóa bản ghi Vector DB của Series {SeriesId} (chưa xuất bản hoặc đã xóa).", seriesId);
            return true;
        }

        var chapters = await _chapterContentClient.GetPublishedChapterSnippetsAsync(seriesId, cancellationToken);
        var documentText = BuildSemanticDocument(series, chapters);
        var genreIds = series.Genres.Select(g => g.Id).OrderBy(id => id).ToList();
        var contentHash = ComputeContentHash(documentText, genreIds, series.Status);

        // Job vừa Enqueue luôn ở Pending, nên so hash với lần upsert thành công gần nhất thay vì yêu cầu Status = Synced.
        // ContentHash chỉ được ghi khi upsert thành công và bị xóa khi Qdrant bị reset, nên trùng hash nghĩa là vector trong Qdrant vẫn đúng.
        if (existingJob is { Operation: VectorSyncOperation.Upsert }
            && !string.IsNullOrEmpty(existingJob.ContentHash)
            && string.Equals(existingJob.ContentHash, contentHash, StringComparison.Ordinal))
        {
            await _syncRepository.MarkSyncedAsync(seriesId, VectorSyncOperation.Upsert, contentHash, cancellationToken);
            _logger.LogInformation("Nội dung Series {SeriesId} không đổi, bỏ qua gọi Gemini.", seriesId);
            return true;
        }

        var embeddingResult = await _embeddingService.GenerateDocumentEmbeddingAsync(
            series.Title,
            documentText,
            cancellationToken);

        if (embeddingResult.IsFailure)
        {
            var delay = ComputeBackoff((existingJob?.AttemptCount ?? 0) + 1);
            _logger.LogError(
                "Không thể tạo vector embedding cho Series {SeriesId} ({ErrorCode}: {Description}). Lên lịch thử lại sau {DelaySeconds}s.",
                seriesId,
                embeddingResult.Error.Code,
                embeddingResult.Error.Description,
                (int)delay.TotalSeconds);

            await _syncRepository.MarkFailedAsync(
                seriesId,
                VectorSyncOperation.Upsert,
                $"{embeddingResult.Error.Code}: {embeddingResult.Error.Description}",
                delay,
                cancellationToken);
            return false;
        }

        var payload = new StoryVectorPayload(
            SeriesId: series.Id,
            Title: series.Title,
            IsPublish: series.IsPublish,
            Status: series.Status.ToString(),
            GenreIds: genreIds,
            UpdatedAtUtc: series.UpdatedAt);

        var upsertResult = await _vectorStoreService.UpsertStoryPointAsync(
            series.Id,
            embeddingResult.Value!,
            payload,
            cancellationToken);

        if (upsertResult.IsFailure)
        {
            var delay = ComputeBackoff((existingJob?.AttemptCount ?? 0) + 1);
            _logger.LogError(
                "Không thể lưu vector của Series {SeriesId} vào Vector DB ({ErrorCode}: {Description}). Lên lịch thử lại sau {DelaySeconds}s.",
                seriesId,
                upsertResult.Error.Code,
                upsertResult.Error.Description,
                (int)delay.TotalSeconds);

            await _syncRepository.MarkFailedAsync(
                seriesId,
                VectorSyncOperation.Upsert,
                $"{upsertResult.Error.Code}: {upsertResult.Error.Description}",
                delay,
                cancellationToken);
            return false;
        }

        await _syncRepository.MarkSyncedAsync(series.Id, VectorSyncOperation.Upsert, contentHash, cancellationToken);
        _logger.LogInformation("Đồng bộ Vector DB thành công cho Series {SeriesId} ({Title}).", series.Id, series.Title);
        return true;
    }

    private static string BuildSemanticDocument(Series series, IReadOnlyList<PublishedChapterSnippet> chapters)
    {
        var sb = new StringBuilder(1024);
        sb.Append("Tên truyện: ").AppendLine(series.Title);

        var genreNames = series.Genres
            .Select(g => g.Name)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .ToList();
        if (genreNames.Count > 0)
        {
            sb.Append("Thể loại: ").AppendLine(string.Join(", ", genreNames));
        }

        sb.Append("Trạng thái: ")
          .AppendLine(series.Status == StatusEnum.Completed ? "Hoàn thành (Completed)" : "Đang ra (Ongoing)");

        if (!string.IsNullOrWhiteSpace(series.Description))
        {
            sb.Append("Mô tả nội dung: ").AppendLine(series.Description.Trim());
        }

        if (chapters.Count > 0)
        {
            sb.AppendLine("Nội dung các chương tiêu biểu:");
            foreach (var chapter in chapters)
            {
                if (sb.Length >= MaxDocumentCharacters)
                {
                    break;
                }

                sb.Append("- Chương ").Append(chapter.SortOrder).Append(": ").AppendLine(chapter.Title);
                if (!string.IsNullOrWhiteSpace(chapter.PlainTextExcerpt))
                {
                    sb.Append("  ").AppendLine(chapter.PlainTextExcerpt);
                }
            }
        }

        var fullText = sb.ToString();
        return fullText.Length <= MaxDocumentCharacters
            ? fullText
            : fullText[..MaxDocumentCharacters];
    }

    private static string ComputeContentHash(string documentText, IReadOnlyList<Guid> genreIds, StatusEnum status)
    {
        var raw = $"{status}|{string.Join(',', genreIds)}|{documentText}";
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(bytes);
    }

    private static TimeSpan ComputeBackoff(int attempt)
    {
        // Exponential backoff: 15s, 30s, 60s, 120s, 240s, tối đa 600s (10 phút).
        var exp = Math.Min(attempt - 1, 6);
        var seconds = Math.Min(600, 15 * (1 << Math.Max(0, exp)));
        return TimeSpan.FromSeconds(seconds);
    }
}
