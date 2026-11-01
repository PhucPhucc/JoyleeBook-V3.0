namespace JoyleeBook.SeriesService.Api.Options;

public sealed class GeminiEmbeddingOptions
{
    public const string SectionName = "Gemini";

    public string BaseUrl { get; set; } = "https://generativelanguage.googleapis.com/";
    public string ApiKey { get; set; } = string.Empty;
    public string EmbeddingModel { get; set; } = "gemini-embedding-001";
    public int OutputDimensionality { get; set; } = 768;
}
