using System.ComponentModel.DataAnnotations;
using Joyleebook.SeriesService.Api.Entities;
using Microsoft.AspNetCore.Http;

namespace JoyleeBook.SeriesService.Api.DTOs.Requests;

public sealed record UpdateSeriesRequest(
    [Required, StringLength(200, MinimumLength = 1)] string Title,
    [StringLength(1000)] string? Description,
    [StringLength(500, ErrorMessage = "Độ dài URL không được vượt quá 500 ký tự.")]
    string? CoverImageUrl,
    StatusEnum Status,
    bool IsPublish,
    List<Guid>? GenreIds = null,
    bool? IsLocked = null,
    string? LockedReason = null,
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
