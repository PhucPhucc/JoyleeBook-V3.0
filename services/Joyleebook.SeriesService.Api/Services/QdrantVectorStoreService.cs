using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using JoyleeBook.SeriesService.Api.Common;
using JoyleeBook.SeriesService.Api.Options;
using JoyleeBook.SeriesService.Api.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace JoyleeBook.SeriesService.Api.Services;

public sealed class QdrantVectorStoreService : IVectorStoreService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private static volatile bool _collectionInitialized;

    private readonly HttpClient _httpClient;
    private readonly VectorSearchOptions _options;
    private readonly ILogger<QdrantVectorStoreService> _logger;

    public QdrantVectorStoreService(
        HttpClient httpClient,
        IOptions<VectorSearchOptions> options,
        ILogger<QdrantVectorStoreService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<Result> EnsureCollectionAsync(CancellationToken cancellationToken)
    {
        if (_collectionInitialized)
        {
            return Result.Success();
        }

        var cfg = _options;
        var collectionPath = $"collections/{Uri.EscapeDataString(cfg.CollectionName)}";

        try
        {
            using var checkResponse = await _httpClient.GetAsync(collectionPath, cancellationToken);
            if (checkResponse.IsSuccessStatusCode)
            {
                _collectionInitialized = true;
                return Result.Success();
            }

            if (checkResponse.StatusCode != HttpStatusCode.NotFound)
            {
                _logger.LogWarning(
                    "Qdrant trả mã {StatusCode} khi kiểm tra collection {Collection}.",
                    (int)checkResponse.StatusCode,
                    cfg.CollectionName);
                return Result.Failure(
                    Error.Unavailable("VECTOR_DB_ERROR", $"Vector DB trả mã lỗi {(int)checkResponse.StatusCode}."));
            }

            var createRequest = new CreateCollectionRequest(
                new VectorParams(
                    Size: cfg.VectorDimensions > 0 ? cfg.VectorDimensions : 768,
                    Distance: "Cosine"));

            using var createResponse = await _httpClient.PutAsJsonAsync(
                collectionPath,
                createRequest,
                JsonOptions,
                cancellationToken);

            // Chấp nhận cả 409 nếu một tiến trình khác vừa tạo đồng thời.
            if (!createResponse.IsSuccessStatusCode && createResponse.StatusCode != HttpStatusCode.Conflict)
            {
                _logger.LogWarning(
                    "Không thể khởi tạo collection Qdrant {Collection} (HTTP {StatusCode}).",
                    cfg.CollectionName,
                    (int)createResponse.StatusCode);
                return Result.Failure(
                    Error.Unavailable("VECTOR_DB_INIT_FAILED", "Không thể khởi tạo collection trên Vector DB."));
            }

            await CreatePayloadIndexSafeAsync(collectionPath, "isPublish", "bool", cancellationToken);
            await CreatePayloadIndexSafeAsync(collectionPath, "genreIds", "keyword", cancellationToken);

            _collectionInitialized = true;
            _logger.LogInformation("Đã khởi tạo collection Qdrant '{Collection}' (size={Dimensions}, Cosine).",
                cfg.CollectionName, cfg.VectorDimensions);
            return Result.Success();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogError(ex, "Không thể kết nối tới Vector DB (Qdrant) khi kiểm tra collection '{Collection}'.", cfg.CollectionName);
            return Result.Failure(
                Error.Unavailable("VECTOR_DB_UNREACHABLE", "Không thể kết nối tới Vector DB."));
        }
    }

    public async Task<Result<long>> GetPointCountAsync(CancellationToken cancellationToken)
    {
        var ensureResult = await EnsureCollectionAsync(cancellationToken);
        if (ensureResult.IsFailure)
        {
            return Result<long>.Failure(ensureResult.Error);
        }

        var cfg = _options;
        var collectionPath = $"collections/{Uri.EscapeDataString(cfg.CollectionName)}";

        try
        {
            using var response = await _httpClient.GetAsync(collectionPath, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _collectionInitialized = false;
                return Result<long>.Failure(
                    Error.Unavailable("VECTOR_DB_ERROR", $"Vector DB trả mã lỗi {(int)response.StatusCode}."));
            }

            var info = await response.Content.ReadFromJsonAsync<QdrantCollectionEnvelope>(JsonOptions, cancellationToken);
            return Result<long>.Success(info?.Result?.PointsCount ?? 0);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogError(ex, "Lỗi khi đọc số lượng bản ghi từ collection Qdrant '{Collection}'.", cfg.CollectionName);
            return Result<long>.Failure(
                Error.Unavailable("VECTOR_DB_UNREACHABLE", "Không thể kết nối tới Vector DB."));
        }
    }

    public async Task<Result> UpsertStoryPointAsync(
        Guid seriesId,
        float[] vector,
        StoryVectorPayload payload,
        CancellationToken cancellationToken)
    {
        var ensureResult = await EnsureCollectionAsync(cancellationToken);
        if (ensureResult.IsFailure)
        {
            return ensureResult;
        }

        var cfg = _options;
        var path = $"collections/{Uri.EscapeDataString(cfg.CollectionName)}/points?wait=true";

        var body = new UpsertPointsRequest([
            new QdrantPoint(
                Id: seriesId.ToString(),
                Vector: vector,
                Payload: new QdrantStoryPayload(
                    SeriesId: payload.SeriesId.ToString(),
                    Title: payload.Title,
                    IsPublish: payload.IsPublish,
                    Status: payload.Status,
                    GenreIds: payload.GenreIds.Select(g => g.ToString()).ToList(),
                    UpdatedAtUtc: payload.UpdatedAtUtc.ToString("O")))
        ]);

        try
        {
            using var response = await _httpClient.PutAsJsonAsync(path, body, JsonOptions, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    _collectionInitialized = false;
                }

                _logger.LogWarning(
                    "Qdrant trả mã {StatusCode} khi upsert vector cho Series {SeriesId}.",
                    (int)response.StatusCode,
                    seriesId);
                return Result.Failure(
                    Error.Unavailable("VECTOR_DB_UPSERT_FAILED", $"Cập nhật Vector DB thất bại (HTTP {(int)response.StatusCode})."));
            }

            return Result.Success();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogError(ex, "Không thể kết nối tới Vector DB khi upsert Series {SeriesId}.", seriesId);
            return Result.Failure(
                Error.Unavailable("VECTOR_DB_UNREACHABLE", "Không thể kết nối tới Vector DB."));
        }
    }

    public async Task<Result> DeleteStoryPointAsync(Guid seriesId, CancellationToken cancellationToken)
    {
        var ensureResult = await EnsureCollectionAsync(cancellationToken);
        if (ensureResult.IsFailure)
        {
            return ensureResult;
        }

        var cfg = _options;
        var path = $"collections/{Uri.EscapeDataString(cfg.CollectionName)}/points/delete?wait=true";
        var body = new DeletePointsRequest([seriesId.ToString()]);

        try
        {
            using var response = await _httpClient.PostAsJsonAsync(path, body, JsonOptions, cancellationToken);
            if (!response.IsSuccessStatusCode && response.StatusCode != HttpStatusCode.NotFound)
            {
                _logger.LogWarning(
                    "Qdrant trả mã {StatusCode} khi xóa vector của Series {SeriesId}.",
                    (int)response.StatusCode,
                    seriesId);
                return Result.Failure(
                    Error.Unavailable("VECTOR_DB_DELETE_FAILED", $"Xóa bản ghi Vector DB thất bại (HTTP {(int)response.StatusCode})."));
            }

            return Result.Success();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogError(ex, "Không thể kết nối tới Vector DB khi xóa vector của Series {SeriesId}.", seriesId);
            return Result.Failure(
                Error.Unavailable("VECTOR_DB_UNREACHABLE", "Không thể kết nối tới Vector DB."));
        }
    }

    public async Task<Result<IReadOnlyList<VectorScoredMatch>>> RecommendSimilarStoriesAsync(
        Guid seriesId,
        int limit,
        float scoreThreshold,
        CancellationToken cancellationToken)
    {
        var ensureResult = await EnsureCollectionAsync(cancellationToken);
        if (ensureResult.IsFailure)
        {
            return Result<IReadOnlyList<VectorScoredMatch>>.Failure(ensureResult.Error);
        }

        var cfg = _options;
        var path = $"collections/{Uri.EscapeDataString(cfg.CollectionName)}/points/recommend";
        var body = new RecommendPointsRequest(
            Positive: [seriesId.ToString()],
            Limit: Math.Clamp(limit, 1, 50),
            ScoreThreshold: scoreThreshold,
            Filter: BuildPublishedFilter(genreId: null),
            WithPayload: false,
            WithVector: false);

        try
        {
            using var response = await _httpClient.PostAsJsonAsync(path, body, JsonOptions, cancellationToken);

            // Khi truyện nguồn chưa có vector trong Qdrant (404/400), trả danh sách rỗng để kích hoạt fallback theo thể loại (AC-02).
            if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.BadRequest)
            {
                return Result<IReadOnlyList<VectorScoredMatch>>.Success([]);
            }

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Qdrant trả mã {StatusCode} khi gợi ý truyện tương tự cho Series {SeriesId}.",
                    (int)response.StatusCode,
                    seriesId);
                return Result<IReadOnlyList<VectorScoredMatch>>.Failure(
                    Error.Unavailable("VECTOR_DB_RECOMMEND_FAILED", $"Truy vấn Vector DB thất bại (HTTP {(int)response.StatusCode})."));
            }

            var envelope = await response.Content.ReadFromJsonAsync<QdrantScoredPointsEnvelope>(JsonOptions, cancellationToken);
            var matches = ParseScoredMatches(envelope?.Result, excludeSeriesId: seriesId);
            return Result<IReadOnlyList<VectorScoredMatch>>.Success(matches);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(ex, "Không thể kết nối tới Vector DB khi tìm truyện tương tự cho Series {SeriesId}.", seriesId);
            return Result<IReadOnlyList<VectorScoredMatch>>.Failure(
                Error.Unavailable("VECTOR_DB_UNREACHABLE", "Không thể kết nối tới Vector DB."));
        }
    }

    public async Task<Result<IReadOnlyList<VectorScoredMatch>>> SearchByVectorAsync(
        float[] queryVector,
        int limit,
        float scoreThreshold,
        Guid? genreId,
        CancellationToken cancellationToken)
    {
        var ensureResult = await EnsureCollectionAsync(cancellationToken);
        if (ensureResult.IsFailure)
        {
            return Result<IReadOnlyList<VectorScoredMatch>>.Failure(ensureResult.Error);
        }

        var cfg = _options;
        var path = $"collections/{Uri.EscapeDataString(cfg.CollectionName)}/points/search";
        var body = new SearchPointsRequest(
            Vector: queryVector,
            Limit: Math.Clamp(limit, 1, 50),
            ScoreThreshold: scoreThreshold,
            Filter: BuildPublishedFilter(genreId),
            WithPayload: false,
            WithVector: false);

        try
        {
            using var response = await _httpClient.PostAsJsonAsync(path, body, JsonOptions, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    _collectionInitialized = false;
                }

                _logger.LogWarning(
                    "Qdrant trả mã {StatusCode} khi tìm kiếm ngữ nghĩa trên collection '{Collection}'.",
                    (int)response.StatusCode,
                    cfg.CollectionName);
                return Result<IReadOnlyList<VectorScoredMatch>>.Failure(
                    Error.Unavailable("VECTOR_DB_SEARCH_FAILED", $"Tìm kiếm trên Vector DB thất bại (HTTP {(int)response.StatusCode})."));
            }

            var envelope = await response.Content.ReadFromJsonAsync<QdrantScoredPointsEnvelope>(JsonOptions, cancellationToken);
            var matches = ParseScoredMatches(envelope?.Result);
            return Result<IReadOnlyList<VectorScoredMatch>>.Success(matches);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogError(ex, "Không thể kết nối tới Vector DB khi tìm kiếm ngữ nghĩa.");
            return Result<IReadOnlyList<VectorScoredMatch>>.Failure(
                Error.Unavailable("VECTOR_DB_UNREACHABLE", "Không thể kết nối tới Vector DB."));
        }
    }

    private static QdrantFilter BuildPublishedFilter(Guid? genreId)
    {
        var must = new List<QdrantFieldCondition>(capacity: genreId.HasValue ? 2 : 1)
        {
            new("isPublish", new QdrantMatchValue(true))
        };

        if (genreId.HasValue && genreId.Value != Guid.Empty)
        {
            must.Add(new QdrantFieldCondition("genreIds", new QdrantMatchValue(genreId.Value.ToString())));
        }

        return new QdrantFilter(must);
    }

    private static IReadOnlyList<VectorScoredMatch> ParseScoredMatches(
        IReadOnlyList<QdrantScoredPoint>? points,
        Guid? excludeSeriesId = null)
    {
        if (points is null || points.Count == 0)
        {
            return [];
        }

        var results = new List<VectorScoredMatch>(points.Count);
        foreach (var point in points)
        {
            if (Guid.TryParse(point.Id, out var id)
                && id != Guid.Empty
                && (!excludeSeriesId.HasValue || id != excludeSeriesId.Value))
            {
                results.Add(new VectorScoredMatch(id, Math.Round(point.Score, 4)));
            }
        }

        return results;
    }

    private async Task CreatePayloadIndexSafeAsync(
        string collectionPath,
        string fieldName,
        string fieldSchema,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await _httpClient.PutAsJsonAsync(
                $"{collectionPath}/index?wait=true",
                new CreateFieldIndexRequest(fieldName, fieldSchema),
                JsonOptions,
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogDebug(ex, "Bỏ qua lỗi khởi tạo payload index '{FieldName}' trên Qdrant.", fieldName);
        }
    }

    private sealed record VectorParams(int Size, string Distance);
    private sealed record CreateCollectionRequest(VectorParams Vectors);
    private sealed record CreateFieldIndexRequest(
        [property: JsonPropertyName("field_name")] string FieldName,
        [property: JsonPropertyName("field_schema")] string FieldSchema);
    private sealed record QdrantStoryPayload(
        string SeriesId,
        string Title,
        bool IsPublish,
        string Status,
        IReadOnlyList<string> GenreIds,
        string UpdatedAtUtc);
    private sealed record QdrantPoint(string Id, float[] Vector, QdrantStoryPayload Payload);
    private sealed record UpsertPointsRequest(IReadOnlyList<QdrantPoint> Points);
    private sealed record DeletePointsRequest(IReadOnlyList<string> Points);
    private sealed record QdrantMatchValue(object Value);
    private sealed record QdrantFieldCondition(string Key, QdrantMatchValue Match);
    private sealed record QdrantFilter(IReadOnlyList<QdrantFieldCondition> Must);
    private sealed record RecommendPointsRequest(
        IReadOnlyList<string> Positive,
        int Limit,
        [property: JsonPropertyName("score_threshold")] float ScoreThreshold,
        QdrantFilter Filter,
        [property: JsonPropertyName("with_payload")] bool WithPayload,
        [property: JsonPropertyName("with_vector")] bool WithVector);
    private sealed record SearchPointsRequest(
        float[] Vector,
        int Limit,
        [property: JsonPropertyName("score_threshold")] float ScoreThreshold,
        QdrantFilter Filter,
        [property: JsonPropertyName("with_payload")] bool WithPayload,
        [property: JsonPropertyName("with_vector")] bool WithVector);
    private sealed record QdrantScoredPoint(string? Id, double Score);
    private sealed record QdrantScoredPointsEnvelope(IReadOnlyList<QdrantScoredPoint>? Result);
    private sealed record QdrantCollectionResult(
        [property: JsonPropertyName("points_count")] long? PointsCount);
    private sealed record QdrantCollectionEnvelope(QdrantCollectionResult? Result);
}
