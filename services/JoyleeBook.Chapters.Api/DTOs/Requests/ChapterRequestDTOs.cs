using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Chapters.Api.DTOs.Requests;

public sealed record CreateChapterRequest(
    Guid SeriesId,
    [property: Required, StringLength(255, MinimumLength = 1)] string Title,
    [property: Required] string Content,
    int? SortOrder,
    DateTime? PublishedAt
);

public sealed record UpdateChapterRequest(
    [property: Required, StringLength(255, MinimumLength = 1)] string Title,
    [property: Required] string Content,
    int SortOrder,
    DateTime? PublishedAt
);

