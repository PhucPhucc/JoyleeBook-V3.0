using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using JoyleeBook.SeriesService.Api.Common;
using JoyleeBook.SeriesService.Api.Options;
using JoyleeBook.SeriesService.Api.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace JoyleeBook.SeriesService.Api.Services;

public sealed class QdrantVectorStoreService(
    HttpClient httpClient,
    IOptions<VectorSearchOptions> options,
    ILogger<QdrantVectorStoreService> logger) : IVectorStoreService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private static volatile bool _collectionInitialized;

    public async Task<Result> EnsureCollectionAsync(CancellationToken cancellationToken)
    {
        if (_collectionInitialized)
        {
            return Result.Success();
        }

        var cfg = options.Value;
        var collectionPath = $"collections/{Uri.EscapeDataString(cfg.CollectionName)}";

        try
        {
            using var checkResponse = await httpClient.GetAsync(collectionPath, cancellationToken);
            if (checkResponse.IsSuccessStatusCode)
            {
                _collectionInitialized = true;
                return Result.Success();
            }

            if (checkResponse.StatusCode != HttpStatusCode.NotFound)
            {
                logger.LogWarning(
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

            using var createResponse = await httpClient.PutAsJsonAsync(
                collectionPath,
                createRequest,
                JsonOptions,
                cancellationToken);

            // Chấp nhận cả 409 nếu một tiến trình khác vừa tạo đồng thời.
            if (!createResponse.IsSuccessStatusCode && createResponse.StatusCode != HttpStatusCode.Conflict)
            {
                logger.LogWarning(
                    "Không thể khởi tạo collection Qdrant {Collection} (HTTP {StatusCode}).",
                    cfg.CollectionName,
                    (int)createResponse.StatusCode);
                return Result.Failure(
                    Error.Unavailable("VECTOR_DB_INIT_FAILED", "Không thể khởi tạo collection trên Vector DB."));
            }

            await CreatePayloadIndexSafeAsync(collectionPath, "isPublish", "bool", cancellationToken);
            await CreatePayloadIndexSafeAsync(collectionPath, "genreIds", "keyword", cancellationToken);

            _collectionInitialized = true;
            logger.LogInformation("Đã khởi tạo collection Qdrant '{Collection}' (size={Dimensions}, Cosine).",
                cfg.CollectionName, cfg.VectorDimensions);
            return Result.Success();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogError(ex, "Không thể kết nối tới Vector DB (Qdrant) khi kiểm tra collection '{Collection}'.", cfg.CollectionName);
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

        var cfg = options.Value;
        var collectionPath = $"collections/{Uri.EscapeDataString(cfg.CollectionName)}";

        try
        {
            using var response = await httpClient.GetAsync(collectionPath, cancellationToken);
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
            logger.LogError(ex, "Lỗi khi đọc số lượng bản ghi từ collection Qdrant '{Collection}'.", cfg.CollectionName);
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

        var cfg = options.Value;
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
            using var response = await httpClient.PutAsJsonAsync(path, body, JsonOptions, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    _collectionInitialized = false;
                }

                logger.LogWarning(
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
            logger.LogError(ex, "Không thể kết nối tới Vector DB khi upsert Series {SeriesId}.", seriesId);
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

        var cfg = options.Value;
        var path = $"collections/{Uri.EscapeDataString(cfg.CollectionName)}/points/delete?wait=true";
        var body = new DeletePointsRequest([seriesId.ToString()]);

        try
        {
            using var response = await httpClient.PostAsJsonAsync(path, body, JsonOptions, cancellationToken);
            if (!response.IsSuccessStatusCode && response.StatusCode != HttpStatusCode.NotFound)
            {
                logger.LogWarning(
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
            logger.LogError(ex, "Không thể kết nối tới Vector DB khi xóa vector của Series {SeriesId}.", seriesId);
            return Result.Failure(
                Error.Unavailable("VECTOR_DB_UNREACHABLE", "Không thể kết nối tới Vector DB."));
        }
    }

    private async Task CreatePayloadIndexSafeAsync(
        string collectionPath,
        string fieldName,
        string fieldSchema,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.PutAsJsonAsync(
                $"{collectionPath}/index?wait=true",
                new CreateFieldIndexRequest(fieldName, fieldSchema),
                JsonOptions,
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogDebug(ex, "Bỏ qua lỗi khởi tạo payload index '{FieldName}' trên Qdrant.", fieldName);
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
    private sealed record QdrantCollectionResult(
        [property: JsonPropertyName("points_count")] long? PointsCount);
    private sealed record QdrantCollectionEnvelope(QdrantCollectionResult? Result);
}
