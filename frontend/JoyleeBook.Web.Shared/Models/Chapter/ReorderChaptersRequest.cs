namespace JoyleeBook.Web.Shared.Models.Chapter;

public sealed record ReorderChapterItem(
    Guid ChapterId,
    int SortOrder
);

public sealed record ReorderChaptersRequest(
    Guid SeriesId,
    List<ReorderChapterItem> Chapters
);
