using System.ComponentModel.DataAnnotations;
using Joyleebook.SeriesService.Api.Entities;

namespace JoyleeBook.SeriesService.Api.DTOs.Requests;

public sealed record CreateSeriesRequest(
    [Required] Guid AuthorId,
    [Required, StringLength(200, MinimumLength = 1)] string Title,
    [StringLength(1000)] string? Description,
    [Required, StringLength(200)] string CoverImageUrl,
    StatusEnum Status,
    bool IsPublish);
