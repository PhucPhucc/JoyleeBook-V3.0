using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace JoyleeBook.SeriesService.Api.DTOs.Requests;

public sealed record CreateSeriesRequest(
    [Required, StringLength(200, MinimumLength = 1)] string Title,
    [StringLength(1000)] string? Description = null,
    [StringLength(500, ErrorMessage = "Độ dài URL không được vượt quá 500 ký tự.")] string? CoverImageUrl = null,
    List<Guid>? GenreIds = null,
    IFormFile? CoverFile = null) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CoverFile is null && string.IsNullOrWhiteSpace(CoverImageUrl))
        {
            yield return new ValidationResult("Ảnh bìa là bắt buộc.", [nameof(CoverImageUrl), nameof(CoverFile)]);
        }
    }
}
