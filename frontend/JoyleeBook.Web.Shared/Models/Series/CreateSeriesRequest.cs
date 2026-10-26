using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Web.Shared.Models.Series;

public class CreateSeriesRequest
{
    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.SeriesAuthorRequired))]
    public Guid AuthorId { get; set; }

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.SeriesTitleRequired))]
    [StringLength(200, MinimumLength = 1, ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.SeriesTitleLength))]
    public string Title { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.SeriesDescriptionLength))]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.SeriesCoverRequired))]
    [StringLength(500, ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.SeriesCoverLength))]
    public string CoverImageUrl { get; set; } = string.Empty;

    public int Status { get; set; } = 1; // 0=Completed, 1=Ongoing

    public bool IsPublish { get; set; } = false;
    public List<Guid> GenreIds { get; set; } = new();
}
