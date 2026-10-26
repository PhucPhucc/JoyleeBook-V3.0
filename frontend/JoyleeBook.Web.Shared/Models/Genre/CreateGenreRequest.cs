using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Web.Shared.Models.Genre;

public class CreateGenreRequest
{
    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.GenreNameRequired))]
    [StringLength(100, MinimumLength = 1, ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.GenreNameLength))]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.GenreDescriptionLength))]
    public string? Description { get; set; }
}
