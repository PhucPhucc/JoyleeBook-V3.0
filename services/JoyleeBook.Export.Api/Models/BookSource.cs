using System.Text.RegularExpressions;

namespace JoyleeBook.Export.Api.Models;

public sealed record BookSeries(
    Guid Id,
    string Title,
    string Description,
    IReadOnlyList<string> Genres,
    string StatusLabel,
    DateTime UpdatedAt);

public sealed partial record BookChapter(Guid Id, int SortOrder, string Title, IReadOnlyList<ContentBlock> Blocks)
{
    // Tiêu đề hiển thị: nếu tác giả đã đặt tên dạng "Chương 01: ..." thì giữ nguyên, tránh lặp "Chương 1: Chương 01: ...".
    public string Heading => TitledWithNumber().IsMatch(Title) ? Title.Trim() : $"Chương {SortOrder}: {Title}";

    [GeneratedRegex(@"^\s*(chương|chapter|ch\.)\s*\d+", RegexOptions.IgnoreCase)]
    private static partial Regex TitledWithNumber();
}

public sealed record BookCover(byte[] Content, string MediaType)
{
    public string Extension => MediaType == "image/png" ? "png" : "jpg";
}

public sealed record BookSource(
    BookSeries Series,
    BookCover? Cover,
    IReadOnlyList<BookChapter> Chapters,
    DateTime ExportedAtUtc);
