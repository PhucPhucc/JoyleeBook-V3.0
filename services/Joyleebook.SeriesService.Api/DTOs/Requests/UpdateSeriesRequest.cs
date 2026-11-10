using System.ComponentModel.DataAnnotations;
using Joyleebook.SeriesService.Api.Entities;
using Microsoft.AspNetCore.Http;

namespace JoyleeBook.SeriesService.Api.DTOs.Requests;

public sealed record UpdateSeriesRequest(
    [Required, StringLength(200, MinimumLength = 1)] string Title,
    [StringLength(1000)] string? Description = null,
    [StringLength(500, ErrorMessage = "Độ dài URL không được vượt quá 500 ký tự.")] string? CoverImageUrl = null,
    StatusEnum Status = StatusEnum.Ongoing,
    bool IsPublish = false,
    List<Guid>? GenreIds = null,
    bool? IsLocked = null,
    string? LockedReason = null,
    IFormFile? CoverFile = null);
