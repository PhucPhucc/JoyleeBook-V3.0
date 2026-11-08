using System.ComponentModel.DataAnnotations;

using System.Globalization;

namespace JoyleeBook.Web.Shared.Models.Series;

public class SeriesResponse
{
    public Guid Id { get; set; }
    public Guid AuthorId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string CoverImageUrl { get; set; } = string.Empty;
    public int Status { get; set; }
    public bool IsPublish { get; set; }
    public bool IsDeleted { get; set; }
    public bool IsLocked { get; set; }
    public string? LockedReason { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public string StatusLabel => Status switch
    {
        0 => JsonTranslationCatalog.Get(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName, "Series.Status.Completed"),
        1 => JsonTranslationCatalog.Get(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName, "Series.Status.Ongoing"),
        _ => JsonTranslationCatalog.Get(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName, "Series.Status.Unknown")
    };

    public List<JoyleeBook.Web.Shared.Models.Genre.GenreResponse> Genres { get; set; } = new();

    // Chỉ endpoint của tác giả trả Metrics; null với endpoint công khai và endpoint quản trị.
    public SeriesMetrics? Metrics { get; set; }
}

// Series API lấy số chapter từ Chapters API và đánh giá từ Community API; từng trường null khi nguồn lỗi.
public class SeriesMetrics
{
    public int? ChapterCount { get; set; }
    public int? PublishedChapterCount { get; set; }
    public double? AverageRating { get; set; }
    public int? RatingCount { get; set; }
}
