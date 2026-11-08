using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using JoyleeBook.SeriesService.Api.Common;
using JoyleeBook.SeriesService.Api.Options;
using JoyleeBook.SeriesService.Api.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace JoyleeBook.SeriesService.Api.Services;

public sealed class GeminiEmbeddingService : IEmbeddingService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly HttpClient _httpClient;
    private readonly GeminiEmbeddingOptions _options;
    private readonly ILogger<GeminiEmbeddingService> _logger;

    public GeminiEmbeddingService(
        HttpClient httpClient,
        IOptions<GeminiEmbeddingOptions> options,
        ILogger<GeminiEmbeddingService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_options.ApiKey);

    public Task<Result<float[]>> GenerateDocumentEmbeddingAsync(
        string title,
        string documentText,
        CancellationToken cancellationToken) =>
        GenerateEmbeddingInternalAsync(
            documentText,
            taskType: "RETRIEVAL_DOCUMENT",
            title: string.IsNullOrWhiteSpace(title) ? null : title,
            cancellationToken);

    public Task<Result<float[]>> GenerateQueryEmbeddingAsync(
        string queryText,
        CancellationToken cancellationToken) =>
        GenerateEmbeddingInternalAsync(
            queryText,
            taskType: "RETRIEVAL_QUERY",
            title: null,
            cancellationToken);

    private async Task<Result<float[]>> GenerateEmbeddingInternalAsync(
        string text,
        string taskType,
        string? title,
        CancellationToken cancellationToken)
    {
        var cfg = _options;
        if (string.IsNullOrWhiteSpace(cfg.ApiKey))
        {
            return Result<float[]>.Failure(
                Error.Unavailable(
                    "EMBEDDING_NOT_CONFIGURED",
                    "Chưa cấu hình khóa dịch vụ AI Embedding (GEMINI_API_KEY)."));
        }

        var modelName = string.IsNullOrWhiteSpace(cfg.EmbeddingModel)
            ? "gemini-embedding-001"
            : cfg.EmbeddingModel.Trim();
        if (modelName.StartsWith("models/", StringComparison.OrdinalIgnoreCase))
        {
            modelName = modelName["models/".Length..];
        }

        var requestPayload = new EmbedContentRequest(
            Model: $"models/{modelName}",
            Content: new EmbedContentBody([new EmbedPart(text)]),
            TaskType: taskType,
            Title: title,
            OutputDimensionality: cfg.OutputDimensionality > 0 ? cfg.OutputDimensionality : 768);

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"v1beta/models/{Uri.EscapeDataString(modelName)}:embedContent")
        {
            Content = JsonContent.Create(requestPayload, options: JsonOptions)
        };
        // Truyền khóa qua header để URL log của HttpClient không bao giờ lộ secret.
        request.Headers.Add("x-goog-api-key", cfg.ApiKey);

        try
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Gemini Embedding API trả mã lỗi {StatusCode} cho model {Model} (taskType={TaskType}).",
                    (int)response.StatusCode,
                    modelName,
                    taskType);
                return Result<float[]>.Failure(
                    Error.Unavailable(
                        "EMBEDDING_API_ERROR",
                        $"Dịch vụ AI Embedding phản hồi mã lỗi {(int)response.StatusCode}."));
            }

            var body = await response.Content.ReadFromJsonAsync<EmbedContentResponse>(JsonOptions, cancellationToken);
            var values = body?.Embedding?.Values;
            if (values is null || values.Length == 0)
            {
                _logger.LogWarning("Gemini Embedding API trả về vector rỗng cho model {Model}.", modelName);
                return Result<float[]>.Failure(
                    Error.Unavailable("EMBEDDING_EMPTY_VECTOR", "Dịch vụ AI Embedding trả về vector rỗng."));
            }

            return Result<float[]>.Success(NormalizeL2(values));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogError(ex, "Không thể kết nối tới Gemini Embedding API (model={Model}).", modelName);
            return Result<float[]>.Failure(
                Error.Unavailable("EMBEDDING_UNREACHABLE", "Không thể kết nối tới dịch vụ AI Embedding."));
        }
    }

    private static float[] NormalizeL2(float[] vector)
    {
        double sumSquares = 0;
        for (var i = 0; i < vector.Length; i++)
        {
            sumSquares += (double)vector[i] * vector[i];
        }

        if (sumSquares <= 0)
        {
            return vector;
        }

        var norm = Math.Sqrt(sumSquares);
        var normalized = new float[vector.Length];
        for (var i = 0; i < vector.Length; i++)
        {
            normalized[i] = (float)(vector[i] / norm);
        }

        return normalized;
    }

    private sealed record EmbedPart(string Text);
    private sealed record EmbedContentBody(IReadOnlyList<EmbedPart> Parts);
    private sealed record EmbedContentRequest(
        string Model,
        EmbedContentBody Content,
        string TaskType,
        string? Title,
        int OutputDimensionality);
    private sealed record EmbeddingValues(float[]? Values);
    private sealed record EmbedContentResponse(EmbeddingValues? Embedding);
}
