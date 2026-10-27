namespace JoyleeBook.Web.Shared.Models.Chapter;

// Số chương theo lô (GET /api/chapters/series-stats?seriesIds=...), tối đa 100 Id mỗi lần.
// Khách chỉ được đếm chương đã xuất bản nên trang công khai dùng PublishedChapters.
public sealed record SeriesChapterStatsResponse(Guid SeriesId, int PublishedChapters, int TotalChapters);
