namespace JoyleeBook.Web.Shared.Models.Library;

public sealed record BookmarkStatusResponse(
    bool IsBookmarked,
    Guid? BookmarkId = null,
    DateTime? BookmarkedAtUtc = null
);
