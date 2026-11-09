namespace JoyleeBook.Web.Shared.Models.Series;

// GET /api/series/{id}/similar (US-64). SimilarityScore null khi kết quả lấy từ fallback cùng thể loại.
public class SimilarSeriesItem
{
    public SeriesResponse Series { get; set; } = new();
    public double? SimilarityScore { get; set; }
}

public class SimilarSeriesListResponse
{
    public Guid SourceSeriesId { get; set; }
    public bool IsFallbackByGenre { get; set; }
    public List<SimilarSeriesItem> Items { get; set; } = [];
}

// GET /api/series/semantic-search (US-65).
public class SemanticSearchItem
{
    public SeriesResponse Series { get; set; } = new();
    public double RelevanceScore { get; set; }
}

public class SemanticSearchResponse
{
    public string Query { get; set; } = string.Empty;
    public int TotalFound { get; set; }
    public List<SemanticSearchItem> Items { get; set; } = [];
}
