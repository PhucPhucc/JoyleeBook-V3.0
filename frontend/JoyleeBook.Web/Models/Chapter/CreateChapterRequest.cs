using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Web.Models.Chapter;

public class CreateChapterRequest
{
    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.ChapterSeriesRequired))]
    public Guid SeriesId { get; set; }

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.ChapterTitleRequired))]
    [StringLength(255, MinimumLength = 1, ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.ChapterTitleLength))]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.ChapterContentRequired))]
    public string Content { get; set; } = string.Empty;

    public int? SortOrder { get; set; }

    public DateTime? PublishedAt { get; set; }

    public bool PublishImmediately { get; set; } = true;
}
