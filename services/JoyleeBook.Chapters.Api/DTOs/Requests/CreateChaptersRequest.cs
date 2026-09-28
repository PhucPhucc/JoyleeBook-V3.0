using System.ComponentModel.DataAnnotations;
using JoyleeBook.Chapters.Api.Entities;

namespace JoyleeBook.Chapters.Api.DTOs.Requests;

public sealed record CreateChaptersRequest(
    [Required] Guid SeriesId,
    int Order,
    [Required, StringLength(200, MinimumLength = 1)] string Title,
    [Required, StringLength(5000)] string Content,
    ChapterStatus Status,
    DateTime IsPublish);
