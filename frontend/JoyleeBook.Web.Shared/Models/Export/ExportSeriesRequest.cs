namespace JoyleeBook.Web.Shared.Models.Export;

// Format: "pdf" | "epub"; ChapterIds null = xuất tất cả chương đã xuất bản.
public sealed record ExportSeriesRequest(string Format, IReadOnlyList<Guid>? ChapterIds);
