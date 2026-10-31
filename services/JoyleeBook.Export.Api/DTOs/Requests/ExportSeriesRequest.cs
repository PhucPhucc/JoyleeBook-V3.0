namespace JoyleeBook.Export.Api.DTOs.Requests;

// Format: "pdf" hoặc "epub". ChapterIds null/rỗng = xuất mọi chương đã xuất bản.
public sealed record ExportSeriesRequest(string? Format, IReadOnlyList<Guid>? ChapterIds);
