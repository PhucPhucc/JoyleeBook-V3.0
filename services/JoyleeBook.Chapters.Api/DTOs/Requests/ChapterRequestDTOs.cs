using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Chapters.Api.DTOs.Requests;

public sealed record CreateChapterRequest(
    Guid SeriesId,

    [Required, StringLength(255, MinimumLength = 1)]
    string Title,

    [Required]
    string Content,

    int? SortOrder,

    DateTime? PublishedAt
);

public sealed record UpdateChapterRequest(
    [Required, StringLength(255, MinimumLength = 1)]
    string Title,

    [Required]
    string Content,

    int SortOrder,

    DateTime? PublishedAt
);