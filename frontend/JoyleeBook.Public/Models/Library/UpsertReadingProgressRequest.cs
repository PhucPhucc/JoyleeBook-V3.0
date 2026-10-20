namespace JoyleeBook.Public.Models.Library;

public sealed record UpsertReadingProgressRequest(
    Guid SeriesId,
    Guid ChapterId,
    float ScrollPercentage,
    bool IsCompleted = false,
    DateTime? ReadAtUtc = null);
