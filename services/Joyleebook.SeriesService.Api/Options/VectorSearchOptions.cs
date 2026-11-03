namespace JoyleeBook.SeriesService.Api.Options;

public sealed class VectorSearchOptions
{
    public const string SectionName = "VectorDb";

    public string BaseUrl { get; set; } = "http://localhost:6333/";
    public string CollectionName { get; set; } = "joyleebook_stories";
    public int VectorDimensions { get; set; } = 768;
    public float SimilarScoreThreshold { get; set; } = 0.45f;
    public float SearchScoreThreshold { get; set; } = 0.35f;
    public int RetryIntervalSeconds { get; set; } = 20;
    public int MaxRetryCount { get; set; } = 10;
    public int BatchSize { get; set; } = 10;
}
