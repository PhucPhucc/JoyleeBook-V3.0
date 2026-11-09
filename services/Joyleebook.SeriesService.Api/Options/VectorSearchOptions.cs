namespace JoyleeBook.SeriesService.Api.Options;

public sealed class VectorSearchOptions
{
    public const string SectionName = "VectorDb";

    public string BaseUrl { get; set; } = "http://localhost:6333/";
    public string CollectionName { get; set; } = "joyleebook_stories";
    public int VectorDimensions { get; set; } = 768;
    // Ngưỡng tuyệt đối (Cosine). Đo trên dữ liệu seed với gemini-embedding-001 768 chiều:
    // cặp truyện bất kỳ đạt 0.67–0.77, cặp thật sự giống từ ~0.78; câu tìm khớp ý đạt ~0.63–0.76, nhiễu ~0.52–0.60.
    public float SimilarScoreThreshold { get; set; } = 0.78f;
    public float SearchScoreThreshold { get; set; } = 0.60f;
    // Ngưỡng tương đối: chỉ giữ kết quả có điểm >= điểm cao nhất - margin. 0 = tắt.
    public double SimilarRelativeMargin { get; set; } = 0.06;
    public double SearchRelativeMargin { get; set; } = 0.06;
    public int RetryIntervalSeconds { get; set; } = 20;
    public int MaxRetryCount { get; set; } = 10;
    public int BatchSize { get; set; } = 10;
}
