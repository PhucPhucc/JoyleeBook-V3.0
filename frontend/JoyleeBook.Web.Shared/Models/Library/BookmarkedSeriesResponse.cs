namespace JoyleeBook.Web.Shared.Models.Library;

public sealed record BookmarkedSeriesResponse(
    Guid Id,
    Guid SeriesId,
    DateTime BookmarkedAtUtc,
    string? Title = null,
    string? CoverImageUrl = null,
    ReadingProgressResponse? Progress = null
);
