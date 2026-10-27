namespace JoyleeBook.Web.Shared.Models.Library;

public sealed record BookmarkedSeriesResponse(
    Guid Id,
    Guid UserId,
    Guid SeriesId,
    DateTime BookmarkedAtUtc,
    string? Title = null,
    string? CoverImageUrl = null,
    ReadingProgressResponse? Progress = null
);
