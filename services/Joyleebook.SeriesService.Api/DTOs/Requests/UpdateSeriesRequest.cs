using System.ComponentModel.DataAnnotations;
using Joyleebook.SeriesService.Api.Entities;

namespace JoyleeBook.SeriesService.Api.DTOs.Requests;

public sealed record UpdateSeriesRequest(
    [Required, StringLength(200, MinimumLength = 1)] string Title,
    [StringLength(1000)] string? Description,
    [Required(ErrorMessage = "Ảnh bìa là bắt buộc.")]
    [StringLength(500, ErrorMessage = "Độ dài URL không được vượt quá 500 ký tự.")]
    string CoverImageUrl,
    StatusEnum Status,
    bool IsPublish,
    List<Guid>? GenreIds = null,
    bool? IsLocked = null,
    string? LockedReason = null);
